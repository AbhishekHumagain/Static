using Static.Domain.Common;
using Static.Domain.Enums;

namespace Static.Domain.Entities.Playground;

public class Lesson : BaseAuditableEntity
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public LessonCategory Category { get; set; }
    public int OrderIndex { get; set; }
    /// <summary>Must be explicitly set to true by a teacher before students can see this lesson.</summary>
    public bool IsPublished { get; set; } = false;

    public ICollection<CodeExample> CodeExamples { get; set; } = [];
}
