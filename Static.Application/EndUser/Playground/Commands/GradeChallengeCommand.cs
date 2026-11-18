using System.Text;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Application.Common.Interfaces;
using Static.Application.EndUser.Playground.Dtos;
using Static.Application.EndUser.Playground.Progress;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Playground.Commands;

/// <summary>
/// Grades a student's "Try It" code: for each test case the student's code is executed
/// (with its own prints silenced), then the test snippet runs and its stdout is compared
/// with the expected output. When every test passes, the challenge is recorded in the
/// user's lesson progress.
/// Teachers and administrators can also test challenges in draft lessons.
/// </summary>
public sealed record GradeChallengeCommand(
    Guid ChallengeId,
    string Code) : ICommand<ChallengeRunResultDto>;

public sealed class GradeChallengeCommandValidator : AbstractValidator<GradeChallengeCommand>
{
    public GradeChallengeCommandValidator()
    {
        RuleFor(x => x.ChallengeId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(10_000);
    }
}

internal sealed record TestCaseDefinition(string Name, string Code, string ExpectedOutput);

internal sealed class GradeChallengeCommandHandler(
    IGenericRepository<CodingChallenge> challengeRepo,
    IGenericRepository<LessonProgress> progressRepo,
    ICurrentUserService currentUser,
    ICodeExecutionService executionService)
    : ICommandHandler<GradeChallengeCommand, ChallengeRunResultDto>
{
    private const int MaxTestCases = 10;

    public async Task<Result<ChallengeRunResultDto>> Handle(
        GradeChallengeCommand request, CancellationToken cancellationToken)
    {
        // Staff may use lessons that are still drafts; decided here, from who is asking,
        // rather than trusted from whoever sent the request.
        var includeDrafts = currentUser.IsStaff;

        var challenge = await challengeRepo.GetAllNoTracking()
            .Where(c => c.Id == request.ChallengeId && (includeDrafts || c.Lesson.IsPublished))
            .FirstOrDefaultAsync(cancellationToken);

        if (challenge is null)
            return PlaygroundErrors.ChallengeNotFound;

        var testCases = PlaygroundJson.ParseList<TestCaseDefinition>(challenge.TestCases)
            .Take(MaxTestCases)
            .ToList();

        var results = new List<TestCaseResultDto>(testCases.Count);
        try
        {
            foreach (var test in testCases)
            {
                var program = BuildTestProgram(request.Code, test.Code);
                var execution = await executionService.ExecuteAsync(
                    program, challenge.Language, cancellationToken);

                var actual   = Normalize(execution.Output);
                var expected = Normalize(test.ExpectedOutput);
                var error    = string.IsNullOrWhiteSpace(execution.Error) ? null : execution.Error.Trim();

                results.Add(new TestCaseResultDto(
                    test.Name,
                    execution.ExitCode == 0 && actual == expected,
                    expected,
                    actual,
                    error));
            }
        }
        catch (HttpRequestException)
        {
            return PlaygroundErrors.ExecutionFailed;
        }

        var passed    = results.Count(r => r.Passed);
        var allPassed = results.Count > 0 && passed == results.Count;

        if (allPassed)
        {
            var progress = await LessonProgressState.GetOrCreateAsync(
                progressRepo, currentUser.UserId, challenge.LessonId, cancellationToken);
            var done = LessonProgressState.ChallengesPassed(progress);
            if (done.Add(challenge.Id))
            {
                LessonProgressState.SetChallengesPassed(progress, done);
                LessonProgressState.MarkChanged(progressRepo, progress);
            }
        }

        return Result<ChallengeRunResultDto>.From(new ChallengeRunResultDto(
            allPassed,
            passed,
            results.Count,
            results));
    }

    /// <summary>
    /// Wraps the student's code so anything it prints while being defined is discarded —
    /// only the test snippet's output is graded. The code is embedded base64-encoded so no
    /// character in it can break the wrapper, and it is compiled as "main.py" so error line
    /// numbers match the editor.
    /// </summary>
    private static string BuildTestProgram(string studentCode, string testCode)
    {
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(studentCode));
        return $$"""
            import sys as _pg_sys, io as _pg_io, base64 as _pg_b64
            _pg_stdout = _pg_sys.stdout
            _pg_sys.stdout = _pg_io.StringIO()
            try:
                exec(compile(_pg_b64.b64decode("{{encoded}}").decode("utf-8"), "main.py", "exec"))
            finally:
                _pg_sys.stdout = _pg_stdout

            {{testCode}}

            """;
    }

    /// <summary>Ignores trailing whitespace on each line and surrounding blank lines.</summary>
    private static string Normalize(string? output) =>
        string.Join('\n', (output ?? string.Empty)
                .Replace("\r\n", "\n")
                .Split('\n')
                .Select(line => line.TrimEnd()))
            .Trim();
}
