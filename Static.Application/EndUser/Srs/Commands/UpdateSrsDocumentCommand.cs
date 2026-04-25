using FluentValidation;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Srs;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Srs.Commands;

/// <summary>Updates the metadata of an existing SRS document owned by the authenticated user.</summary>
public sealed record UpdateSrsDocumentCommand(
    Guid              Id,
    string            Title,
    string            Description,
    SrsDocumentStatus Status,
    string            Version) : ICommand<Guid>;

public sealed class UpdateSrsDocumentCommandValidator : AbstractValidator<UpdateSrsDocumentCommand>
{
    public UpdateSrsDocumentCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Version).NotEmpty().MaximumLength(20);
    }
}

internal sealed class UpdateSrsDocumentCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<SrsDocument> documentRepo)
    : ICommandHandler<UpdateSrsDocumentCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        UpdateSrsDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await documentRepo.GetAsync(request.Id, cancellationToken: cancellationToken);

        if (document is null)
            return SrsErrors.DocumentNotFound;

        if (document.OwnerId != currentUser.UserId)
            return SrsErrors.Forbidden;

        document.Title       = request.Title;
        document.Description = request.Description;
        document.Status      = request.Status;
        document.Version     = request.Version;

        documentRepo.Update(document);
        return Result<Guid>.From(document.Id);
    }
}
