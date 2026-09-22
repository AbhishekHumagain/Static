using Microsoft.EntityFrameworkCore;
using Static.Domain.Entities.Playground;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;

namespace Static.Application.EndUser.Playground.Progress;

/// <summary>Reads and writes the jsonb columns of a <see cref="LessonProgress"/> row.</summary>
internal static class LessonProgressState
{
    public static HashSet<string> Visited(LessonProgress p) =>
        PlaygroundJson.ParseList<string>(p.VisitedSteps).ToHashSet();

    public static Dictionary<Guid, int> Answers(LessonProgress p)
    {
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<Dictionary<Guid, int>>(p.QuizAnswers) ?? [];
        }
        catch (System.Text.Json.JsonException)
        {
            return [];
        }
    }

    public static HashSet<Guid> ChallengesPassed(LessonProgress p) =>
        PlaygroundJson.ParseList<Guid>(p.ChallengesPassed).ToHashSet();

    public static void SetVisited(LessonProgress p, IEnumerable<string> steps) =>
        p.VisitedSteps = PlaygroundJson.Serialize(steps.OrderBy(s => Enum.Parse<LessonStep>(s)).ToList());

    public static void SetAnswers(LessonProgress p, Dictionary<Guid, int> answers) =>
        p.QuizAnswers = System.Text.Json.JsonSerializer.Serialize(answers);

    public static void SetChallengesPassed(LessonProgress p, IEnumerable<Guid> ids) =>
        p.ChallengesPassed = PlaygroundJson.Serialize(ids.ToList());

    /// <summary>
    /// Loads the user's tracked row for a lesson, creating it (not yet saved — the unit of work
    /// commits it) when this is the first thing they've done in that lesson.
    /// </summary>
    public static async Task<LessonProgress> GetOrCreateAsync(
        IGenericRepository<LessonProgress> repo, Guid userId, Guid lessonId, CancellationToken ct)
    {
        var progress = await repo.GetAll()
            .FirstOrDefaultAsync(p => p.UserId == userId && p.LessonId == lessonId, ct);
        if (progress is not null) return progress;

        progress = new LessonProgress { Id = Guid.NewGuid(), UserId = userId, LessonId = lessonId };
        await repo.InsertAsync(progress, ct);
        return progress;
    }

    /// <summary>Saves a row loaded by <see cref="GetOrCreateAsync"/> (new rows are already tracked).</summary>
    public static void MarkChanged(IGenericRepository<LessonProgress> repo, LessonProgress progress)
    {
        if (progress.CreationTime != default) repo.Update(progress);
    }
}
