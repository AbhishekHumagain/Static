using System.Runtime.InteropServices;

namespace Static.API.Configurations;

/// <summary>Operating-system level protection for the API process itself.</summary>
public static class ProcessHardening
{
    private const int PR_SET_DUMPABLE = 4;

    [DllImport("libc", SetLastError = true)]
    private static extern int prctl(int option, nuint arg2, nuint arg3, nuint arg4, nuint arg5);

    /// <summary>
    /// Marks the process non-dumpable (Linux only).
    /// <para>
    /// The playground runs user-submitted code as a child of this process, under the same
    /// user. By default any process can read another process of the same user through
    /// /proc — including <c>/proc/&lt;pid&gt;/environ</c>, which holds every setting this API
    /// was started with: the database connection string, the Keycloak admin password, the
    /// client secret. A non-dumpable process cannot be read that way. The process can still
    /// read its own entries, so nothing here changes for the runtime.
    /// </para>
    /// </summary>
    public static void HideProcessState()
    {
        if (!OperatingSystem.IsLinux()) return;

        try
        {
            if (prctl(PR_SET_DUMPABLE, 0, 0, 0, 0) != 0)
                Console.Error.WriteLine($"Could not mark the process non-dumpable (errno {Marshal.GetLastWin32Error()}).");
        }
        catch (Exception ex)
        {
            // Never a reason not to start: the child process environment is cleared regardless.
            Console.Error.WriteLine($"Could not mark the process non-dumpable: {ex.Message}");
        }
    }
}
