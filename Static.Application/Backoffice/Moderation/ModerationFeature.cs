namespace Static.Application.Backoffice.Moderation;

/// <summary>The kinds of content an administrator can moderate.</summary>
public enum ModerationFeature
{
    /// <summary>A Programming Concepts lesson.</summary>
    Playground = 1,

    /// <summary>A UML diagram.</summary>
    Uml = 2,

    /// <summary>A requirements (SRS) document.</summary>
    Srs = 3,

    /// <summary>A work breakdown structure.</summary>
    Wbs = 4
}

internal static class ModerationFeatureExtensions
{
    public static readonly ModerationFeature[] All =
    [
        ModerationFeature.Playground, ModerationFeature.Uml, ModerationFeature.Srs, ModerationFeature.Wbs
    ];

    /// <summary>How the content is named to the person who wrote it.</summary>
    public static string Noun(this ModerationFeature feature) => feature switch
    {
        ModerationFeature.Playground => "lesson",
        ModerationFeature.Uml        => "UML diagram",
        ModerationFeature.Srs        => "SRS document",
        ModerationFeature.Wbs        => "WBS document",
        _                            => "content"
    };

    /// <summary>Where the author can open it. Documents open directly; lessons by section.</summary>
    public static string Link(this ModerationFeature feature, Guid id) => feature switch
    {
        ModerationFeature.Uml => $"/sdlc/uml?doc={id}",
        ModerationFeature.Srs => $"/sdlc/srs?doc={id}",
        ModerationFeature.Wbs => $"/sdlc/wbs?doc={id}",
        _                     => "/playground"
    };
}
