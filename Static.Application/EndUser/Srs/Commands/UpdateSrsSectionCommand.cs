using FluentValidation;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Srs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Srs.Commands;

/// <summary>Updates the content and metadata of an existing SRS section.</summary>
public sealed record UpdateSrsSectionCommand(
    Guid   Id,
    Guid   DocumentId,
    string Title,
    string Content,
    string SectionKey,
    int    OrderIndex) : ICommand<Guid>;

public sealed class UpdateSrsSectionCommandValidator : AbstractValidator<UpdateSrsSectionCommand>
{
    public UpdateSrsSectionCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Content).MaximumLength(100_000);
    }
}

internal sealed class UpdateSrsSectionCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<SrsDocument> documentRepo,
    IGenericRepository<SrsSection> sectionRepo)
    : ICommandHandler<UpdateSrsSectionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        UpdateSrsSectionCommand request, CancellationToken cancellationToken)
    {
        var document = await documentRepo.GetAsync(request.DocumentId, cancellationToken: cancellationToken);

        if (document is null)
            return SrsErrors.DocumentNotFound;

        if (document.OwnerId != currentUser.UserId)
            return SrsErrors.Forbidden;

        var section = await sectionRepo.GetAsync(request.Id, cancellationToken: cancellationToken);

        if (section is null || section.DocumentId != request.DocumentId)
            return SrsErrors.SectionNotFound;

        section.Title      = request.Title;
        section.Content    = request.Content;
        section.SectionKey = request.SectionKey;
        section.OrderIndex = request.OrderIndex;

        sectionRepo.Update(section);
        return Result<Guid>.From(section.Id);
    }
}
