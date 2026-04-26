using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Wbs;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Commands;

/// <summary>Updates the content and metadata of an existing WBS node.</summary>
public sealed record UpdateWbsNodeCommand(
    Guid          NodeId,
    Guid          DocumentId,
    string        Title,
    string        Description,
    WbsNodeType   NodeType,
    WbsNodeStatus Status,
    string        WbsCode,
    int           OrderIndex,
    string?       Color,
    int?          DurationDays,
    string?       AssignedTo,
    double?       PositionX,
    double?       PositionY) : ICommand<bool>;

public sealed class UpdateWbsNodeCommandValidator : AbstractValidator<UpdateWbsNodeCommand>
{
    public UpdateWbsNodeCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.WbsCode).MaximumLength(20);
        RuleFor(x => x.Color).MaximumLength(7);
        RuleFor(x => x.AssignedTo).MaximumLength(200);
        RuleFor(x => x.DurationDays).GreaterThan(0).When(x => x.DurationDays.HasValue);
    }
}

internal sealed class UpdateWbsNodeCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<WbsDocument> documentRepo,
    IGenericRepository<WbsNode> nodeRepo)
    : ICommandHandler<UpdateWbsNodeCommand, bool>
{
    public async Task<Result<bool>> Handle(
        UpdateWbsNodeCommand request, CancellationToken cancellationToken)
    {
        var document = await documentRepo.GetAsync(request.DocumentId, cancellationToken: cancellationToken);

        if (document is null || document.IsDeleted)
            return WbsErrors.DocumentNotFound;

        if (document.OwnerId != currentUser.UserId)
            return WbsErrors.Forbidden;

        var node = await nodeRepo.GetAll()
            .Where(n => n.Id == request.NodeId && n.DocumentId == request.DocumentId && !n.IsDeleted)
            .FirstOrDefaultAsync(cancellationToken);

        if (node is null)
            return WbsErrors.NodeNotFound;

        node.Title        = request.Title;
        node.Description  = request.Description;
        node.NodeType     = request.NodeType;
        node.Status       = request.Status;
        node.WbsCode      = request.WbsCode;
        node.OrderIndex   = request.OrderIndex;
        node.Color        = request.Color;
        node.DurationDays = request.DurationDays;
        node.AssignedTo   = request.AssignedTo;
        node.PositionX    = request.PositionX;
        node.PositionY    = request.PositionY;

        nodeRepo.Update(node);
        return Result<bool>.From(true);
    }
}
