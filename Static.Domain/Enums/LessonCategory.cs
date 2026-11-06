namespace Static.Domain.Enums;

/// <summary>
/// Subject areas of the Programming Concepts section. The numbers are stored in the
/// database, so existing values must never be renumbered — add new ones at the end.
/// </summary>
public enum LessonCategory
{
    OOP = 1,
    SOLID = 2,
    DesignPatterns = 3,
    CleanCode = 4,
    AcidPrinciples = 5,
    CapTheorem = 6,
    EngineeringPractices = 7,
    SoftwareArchitecture = 8,
    GameTheory = 9,
    SoftwareTesting = 10,
    SoftwareMethodologies = 11
}
