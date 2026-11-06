using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Static.Domain.Entities.Playground;
using Static.Domain.Enums;

namespace Static.Infrastructure.Persistence.Seed;

/// <summary>
/// Seeds the built-in playground lessons and their learning-step content (content blocks,
/// walkthrough steps, challenges, quiz) from the embedded
/// <c>Data/playground-lesson-content.json</c>.
/// <para>
/// Lessons named in the catalogue that don't exist yet are created, which is how a new
/// subject area arrives. A lesson's content is only seeded once — when it has never had any
/// content block, challenge or quiz question (soft-deleted rows count). Teacher edits and
/// deletions are never overwritten.
/// </para>
/// </summary>
internal static class PlaygroundLessonContentSeed
{
    private const string ResourceName = "Static.Infrastructure.PlaygroundLessonContent.json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task ApplyAsync(StaticDbContext db)
    {
        var catalog = Load();
        if (catalog.Count == 0) return;

        var lessonsWithContent = await db.LessonContentBlock.IgnoreQueryFilters().Select(b => b.LessonId)
            .Union(db.CodingChallenge.IgnoreQueryFilters().Select(c => c.LessonId))
            .Union(db.QuizQuestion.IgnoreQueryFilters().Select(q => q.LessonId))
            .ToListAsync();

        await CreateMissingLessonsAsync(db, catalog);

        var lessons = await db.Lesson
            .Include(l => l.CodeExamples)
            .Where(l => !lessonsWithContent.Contains(l.Id))
            .ToListAsync();

        foreach (var lesson in lessons)
        {
            var seed = catalog.FirstOrDefault(s => s.Category == lesson.Category && s.Title == lesson.Title);
            if (seed is null) continue;

            lesson.Difficulty       = seed.Difficulty;
            lesson.EstimatedMinutes = seed.EstimatedMinutes;
            lesson.GroupName        = seed.GroupName;

            var order = new Dictionary<LessonStep, int>();
            foreach (var block in seed.Blocks)
            {
                order[block.Step] = order.GetValueOrDefault(block.Step) + 1;
                db.LessonContentBlock.Add(new LessonContentBlock
                {
                    Id         = Guid.NewGuid(),
                    LessonId   = lesson.Id,
                    Step       = block.Step,
                    BlockType  = block.Type,
                    Title      = block.Title,
                    Data       = block.Data.GetRawText(),
                    OrderIndex = order[block.Step]
                });
            }

            foreach (var walkthrough in seed.Walkthroughs)
            {
                var example = lesson.CodeExamples.FirstOrDefault(e => !e.IsDeleted && e.Title == walkthrough.ExampleTitle);
                var steps   = example is null ? null : ResolveSteps(example.Code, walkthrough.Steps);
                if (steps is not null && example!.WalkthroughSteps is "[]" or "")
                    example.WalkthroughSteps = steps;
            }

            var challengeOrder = 0;
            foreach (var challenge in seed.Challenges)
            {
                db.CodingChallenge.Add(new CodingChallenge
                {
                    Id           = Guid.NewGuid(),
                    LessonId     = lesson.Id,
                    Title        = challenge.Title,
                    Instructions = challenge.Instructions,
                    Difficulty   = challenge.Difficulty,
                    StarterCode  = challenge.StarterCode,
                    SolutionCode = challenge.SolutionCode,
                    Hints        = JsonSerializer.Serialize(challenge.Hints, JsonOptions),
                    TestCases    = JsonSerializer.Serialize(challenge.TestCases, JsonOptions),
                    OrderIndex   = ++challengeOrder
                });
            }

            var quizOrder = 0;
            foreach (var question in seed.Quiz)
            {
                db.QuizQuestion.Add(new QuizQuestion
                {
                    Id                 = Guid.NewGuid(),
                    LessonId           = lesson.Id,
                    Question           = question.Question,
                    CodeSnippet        = question.CodeSnippet,
                    Options            = JsonSerializer.Serialize(question.Options, JsonOptions),
                    CorrectOptionIndex = question.CorrectOptionIndex,
                    Explanation        = question.Explanation,
                    OrderIndex         = ++quizOrder
                });
            }
        }

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Adds lessons the catalogue names but the database doesn't have yet, together with any
    /// code examples they bring. Matching is by category + title, so a lesson a teacher renamed
    /// is treated as a different one and left alone.
    /// </summary>
    private static async Task CreateMissingLessonsAsync(StaticDbContext db, List<LessonSeed> catalog)
    {
        var existing = await db.Lesson.IgnoreQueryFilters()
            .Select(l => new { l.Category, l.Title })
            .ToListAsync();

        var known = existing.Select(e => (e.Category, e.Title)).ToHashSet();
        var added = false;

        foreach (var seed in catalog)
        {
            if (known.Contains((seed.Category, seed.Title))) continue;

            var lesson = new Lesson
            {
                Id               = Guid.NewGuid(),
                Title            = seed.Title,
                Description      = seed.Description ?? string.Empty,
                Category         = seed.Category,
                OrderIndex       = seed.OrderIndex,
                GroupName        = seed.GroupName,
                Difficulty       = seed.Difficulty,
                EstimatedMinutes = seed.EstimatedMinutes,
                IsPublished      = true,
                CodeExamples     = seed.CodeExamples.Select((e, i) => new CodeExample
                {
                    Id             = Guid.NewGuid(),
                    Title          = e.Title,
                    Description    = e.Description,
                    Code           = e.Code,
                    Language       = e.Language,
                    ExpectedOutput = e.ExpectedOutput,
                    OrderIndex     = i + 1,
                    IsEditable     = true
                }).ToList()
            };

            db.Lesson.Add(lesson);
            added = true;
        }

        if (added) await db.SaveChangesAsync();
    }

    /// <summary>
    /// Turns each step's <c>match</c> text into the 1-based line number where it first appears
    /// in <paramref name="code"/>. Returns null if any step can't be located (e.g. a teacher has
    /// since rewritten the example), so a walkthrough never points at the wrong line.
    /// </summary>
    private static string? ResolveSteps(string code, List<JsonObject> steps)
    {
        var lines    = code.Replace("\r\n", "\n").Split('\n');
        var resolved = new JsonArray();

        foreach (var step in steps)
        {
            var match = step["match"]?.GetValue<string>();
            var index = match is null ? -1 : Array.FindIndex(lines, l => l.Contains(match, StringComparison.Ordinal));
            if (index < 0) return null;

            var copy = (JsonObject)step.DeepClone();
            copy.Remove("match");
            copy["line"] = index + 1;
            resolved.Add(copy);
        }

        return resolved.ToJsonString(JsonOptions);
    }

    private static List<LessonSeed> Load()
    {
        using var stream = typeof(PlaygroundLessonContentSeed).Assembly.GetManifestResourceStream(ResourceName);
        if (stream is null) return [];
        return JsonSerializer.Deserialize<CatalogSeed>(stream, JsonOptions)?.Lessons ?? [];
    }

    // ── JSON shapes ───────────────────────────────────────────────────────────

    private sealed record CatalogSeed(List<LessonSeed> Lessons);

    private sealed record LessonSeed(
        string Title,
        LessonCategory Category,
        string Difficulty,
        int EstimatedMinutes,
        List<BlockSeed> Blocks,
        List<WalkthroughSeed> Walkthroughs,
        List<ChallengeSeed> Challenges,
        List<QuizSeed> Quiz)
    {
        /// <summary>Shown under the lesson title; only used when the lesson is created.</summary>
        public string? Description { get; init; }
        /// <summary>Menu heading for categories whose lessons fall into families.</summary>
        public string? GroupName { get; init; }
        /// <summary>Position within its category; only used when the lesson is created.</summary>
        public int OrderIndex { get; init; }
        /// <summary>Code examples created with the lesson, for subjects that have code.</summary>
        public List<CodeExampleSeed> CodeExamples { get; init; } = [];
    }

    private sealed record CodeExampleSeed(
        string Title,
        string Description,
        string Code,
        string Language,
        string? ExpectedOutput);

    private sealed record BlockSeed(LessonStep Step, ContentBlockType Type, string? Title, JsonElement Data);

    private sealed record WalkthroughSeed(string ExampleTitle, List<JsonObject> Steps);

    private sealed record ChallengeSeed(
        string Title,
        string Difficulty,
        string Instructions,
        string StarterCode,
        string SolutionCode,
        List<string> Hints,
        List<TestCaseSeed> TestCases);

    private sealed record TestCaseSeed(string Name, string Code, string ExpectedOutput);

    private sealed record QuizSeed(
        string Question,
        string? CodeSnippet,
        List<string> Options,
        int CorrectOptionIndex,
        string Explanation);
}
