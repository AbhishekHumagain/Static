using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Logging;
using Static.Application.Common.Interfaces;

namespace Static.Infrastructure.Services.CodeExecution;

/// <summary>
/// Runs Python with the interpreter installed in the API's own container.
/// <para>
/// This is a restricted child process, <b>not a sandbox</b>. What it does to contain the
/// code a user submits:
/// </para>
/// <list type="bullet">
/// <item>an empty environment, so none of the API's settings (connection strings,
/// Keycloak credentials) are inherited — and the API marks itself non-dumpable at
/// startup, so they cannot be read back out of /proc either;</item>
/// <item>its own throwaway working directory, deleted afterwards;</item>
/// <item>limits on CPU time, memory and file size, a wall-clock timeout that kills the
/// whole process tree, and a cap on captured output;</item>
/// <item>a cap on how many run at once, so a class pressing Run together cannot take
/// every core.</item>
/// </list>
/// <para>
/// What it does not do: the code still runs as the API's user and can reach the
/// container's network. Where untrusted users can run code, prefer the Piston provider
/// (<c>CodeExecution:Provider=Piston</c>), which executes in a separate isolated service.
/// </para>
/// </summary>
internal sealed class LocalPythonExecutionService(
    ILogger<LocalPythonExecutionService> logger) : ICodeExecutionService
{
    private const int TimeoutSeconds     = 10;
    private const int MaxOutputChars     = 64 * 1024;
    private const int MemoryLimitKb      = 512 * 1024;
    private const int FileSizeLimitKb    = 2 * 1024;
    private const int MaxConcurrentRuns  = 4;

    private static readonly SemaphoreSlim Slots = new(MaxConcurrentRuns, MaxConcurrentRuns);

    public async Task<CodeExecutionResult> ExecuteAsync(
        string code, string language, CancellationToken ct = default)
    {
        await Slots.WaitAsync(ct);

        var workDir = Path.Combine(Path.GetTempPath(), $"playground_{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(workDir);
            await File.WriteAllTextAsync(Path.Combine(workDir, "main.py"), code, ct);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));

            using var process = new Process { StartInfo = StartInfoFor(workDir) };
            process.Start();

            // Read both streams while waiting: a child that fills a pipe nobody is reading
            // blocks forever.
            var stdoutTask = ReadCappedAsync(process.StandardOutput, cts.Token);
            var stderrTask = ReadCappedAsync(process.StandardError, cts.Token);

            try
            {
                await process.WaitForExitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                // Cancelling the wait does not stop the child. Without this a runaway
                // script — and anything it spawned — keeps its core until the container
                // restarts.
                Kill(process);
                throw;
            }

            var stdout = await stdoutTask;
            var stderr = await stderrTask;

            logger.LogDebug("Python executed, exit={Code}, stdout={Len} chars", process.ExitCode, stdout.Length);

            return new CodeExecutionResult(
                Output: stdout,
                Error: stderr,
                ExitCode: process.ExitCode,
                Language: "python",
                Version: "3.x");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("Python execution timed out after {Seconds}s", TimeoutSeconds);
            return Failed($"Execution timed out after {TimeoutSeconds} seconds.");
        }
        catch (OperationCanceledException)
        {
            throw; // the request itself was abandoned
        }
        catch (Exception ex)
        {
            // The details stay in the log. A raw exception message can name paths and
            // settings on the server, which the person running code has no business seeing.
            logger.LogError(ex, "Python execution failed unexpectedly");
            return Failed("The code could not be run. Please try again.");
        }
        finally
        {
            try { if (Directory.Exists(workDir)) Directory.Delete(workDir, recursive: true); }
            catch (Exception ex) { logger.LogWarning(ex, "Could not remove {WorkDir}", workDir); }

            Slots.Release();
        }
    }

    private static ProcessStartInfo StartInfoFor(string workDir)
    {
        var startInfo = new ProcessStartInfo
        {
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
            CreateNoWindow         = true,
            WorkingDirectory       = workDir
        };

        // -I: isolated mode — ignore PYTHON* variables and the user's site directory.
        // -B: write no .pyc files.
        if (OperatingSystem.IsWindows())
        {
            startInfo.FileName = "python3";
            startInfo.ArgumentList.Add("-I");
            startInfo.ArgumentList.Add("-B");
            startInfo.ArgumentList.Add("main.py");
        }
        else
        {
            // The limits are set by a shell and inherited by the interpreter it becomes.
            // Each is attempted separately because not every platform supports every one
            // (macOS has no -v); a limit that cannot be set must not stop the run.
            startInfo.FileName = "/bin/sh";
            startInfo.ArgumentList.Add("-c");
            startInfo.ArgumentList.Add(
                $"ulimit -t {TimeoutSeconds} 2>/dev/null; " +
                $"ulimit -v {MemoryLimitKb} 2>/dev/null; " +
                $"ulimit -f {FileSizeLimitKb} 2>/dev/null; " +
                "exec python3 -I -B main.py");
        }

        // Nothing is inherited from the API. What follows is the least Python needs.
        startInfo.Environment.Clear();
        startInfo.Environment["PATH"]             = "/usr/local/bin:/usr/bin:/bin";
        startInfo.Environment["HOME"]             = workDir;
        startInfo.Environment["TMPDIR"]           = workDir;
        startInfo.Environment["LANG"]             = "C.UTF-8";
        startInfo.Environment["PYTHONIOENCODING"] = "utf-8";

        return startInfo;
    }

    /// <summary>
    /// Reads a stream to its end but keeps only the first <see cref="MaxOutputChars"/>.
    /// The rest is still read and discarded, so the child is never left blocked on a full
    /// pipe; a print loop then costs CPU until the timeout, not the API's memory.
    /// </summary>
    private static async Task<string> ReadCappedAsync(StreamReader reader, CancellationToken ct)
    {
        var kept      = new StringBuilder();
        var buffer    = new char[4096];
        var truncated = false;

        int read;
        while ((read = await reader.ReadAsync(buffer.AsMemory(), ct)) > 0)
        {
            var room = MaxOutputChars - kept.Length;
            if (room <= 0) { truncated = true; continue; }

            kept.Append(buffer, 0, Math.Min(read, room));
            if (read > room) truncated = true;
        }

        if (truncated) kept.Append("\n… output truncated");
        return kept.ToString();
    }

    private void Kill(Process process)
    {
        try
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not stop a timed-out Python process");
        }
    }

    private static CodeExecutionResult Failed(string message) =>
        new(Output: string.Empty, Error: message, ExitCode: -1, Language: "python", Version: "3.x");
}
