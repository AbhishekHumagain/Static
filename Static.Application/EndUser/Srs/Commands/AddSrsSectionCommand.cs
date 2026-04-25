using FluentValidation;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Srs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Srs.Commands;

/// <summary>Adds a new section to an existing SRS document owned by the authenticated user.</summary>
public sealed record AddSrsSectionCommand(
    Guid   DocumentId,
    string Title,
    string Content,
    string SectionKey,
    int    OrderIndex,
    bool   IsRequired) : ICommand<Guid>;

public sealed class AddSrsSectionCommandValidator : AbstractValidator<AddSrsSectionCommand>
{
    public AddSrsSectionCommandValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Content).MaximumLength(100_000);
    }
}

internal sealed class AddSrsSectionCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<SrsDocument> documentRepo,
    IGenericRepository<SrsSection> sectionRepo)
    : ICommandHandler<AddSrsSectionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        AddSrsSectionCommand request, CancellationToken cancellationToken)
    {
        var document = await documentRepo.GetAsync(request.DocumentId, cancellationToken: cancellationToken);

        if (document is null)
            return SrsErrors.DocumentNotFound;

        if (document.OwnerId != currentUser.UserId)
            return SrsErrors.Forbidden;

        var section = new SrsSection
        {
            Id         = Guid.NewGuid(),
            DocumentId = request.DocumentId,
            Title      = request.Title,
            Content    = request.Content,
            SectionKey = request.SectionKey,
            OrderIndex = request.OrderIndex,
            IsRequired = request.IsRequired
        };

        await sectionRepo.InsertAsync(section, cancellationToken);
        return Result<Guid>.From(section.Id);
    }
}
