namespace Static.Domain.Enums;

/// <summary>
/// The parts of the platform an administrator can switch on or off per role.
/// <para>Numeric values are persisted; never renumber them.</para>
/// </summary>
public enum PlatformFeature
{
    /// <summary>Programming Concepts: lessons, code examples, challenges and quizzes.</summary>
    Playground = 1,

    /// <summary>The UML diagram editor.</summary>
    Uml = 2,

    /// <summary>The SRS (requirements) document builder.</summary>
    Srs = 3,

    /// <summary>The WBS (work breakdown structure) planner.</summary>
    Wbs = 4
}
