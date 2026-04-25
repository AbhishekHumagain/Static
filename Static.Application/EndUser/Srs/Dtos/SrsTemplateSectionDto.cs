namespace Static.Application.EndUser.Srs.Dtos;

public sealed record SrsTemplateSectionDto(
    Guid   Id,
    string Title,
    string SectionKey,
    string SampleContent,
    string GuidanceNotes,
    int    OrderIndex,
    bool   IsRequired);
