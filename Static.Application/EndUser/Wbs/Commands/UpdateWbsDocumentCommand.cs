using FluentValidation;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Wbs;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Commands;

/// <summary>Updates the metadata of an existing WBS document (title, description, status, version).</summary>
public sealed record UpdateWbsDocumentCommand(
    Guid              Id,
    string            Title,
    string            Description,
    WbsDocumentStatus Status,
    string            Version) : ICommand<bool>;

public sealed class UpdateWbsDocumentCommandValidator : AbstractValidator<UpdateWbsDocumentCommand>
{
    public UpdateWbsDocumentCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Version).NotEmpty().MaximumLength(20);
    }
}

internal sealed class UpdateWbsDocumentCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<WbsDocument> documentRepo)
    : ICommandHandler<UpdateWbsDocumentCommand, bool>
{
    public async Task<Result<bool>> Handle(
        UpdateWbsDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await documentRepo.GetAsync(request.Id, cancellationToken: cancellationToken);

        if (document is null || document.IsDeleted)
            return WbsErrors.DocumentNotFound;

        if (document.OwnerId != currentUser.UserId)
            return WbsErrors.Forbidden;

        document.Title       = request.Title;
        document.Description = request.Description;
        document.Status      = request.Status;
        document.Version     = request.Version;

        documentRepo.Update(document);
        return Result<bool>.From(true);
    }
}
