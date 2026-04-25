namespace Static.Application.EndUser.Srs.Dtos;

public sealed record SrsSectionDto(
    Guid      Id,
    Guid      DocumentId,
    string    Title,
    string    Content,
    string    SectionKey,
    int       OrderIndex,
    bool      IsRequired,
    DateTime  CreationTime,
    DateTime? LastModificationTime);
