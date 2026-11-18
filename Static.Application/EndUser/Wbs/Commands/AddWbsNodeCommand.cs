using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Wbs;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Commands;

/// <summary>Adds a new node to an existing WBS document.</summary>
public sealed record AddWbsNodeCommand(
    Guid         DocumentId,
    Guid?        ParentNodeId,
    string       Title,
    string       Description,
    WbsNodeType  NodeType,
    string       WbsCode,
    int          OrderIndex,
    string?      Color,
    int?         DurationDays,
    string?      AssignedTo) : ICommand<Guid>;

public sealed class AddWbsNodeCommandValidator : AbstractValidator<AddWbsNodeCommand>
{
    public AddWbsNodeCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.WbsCode).MaximumLength(20);
        RuleFor(x => x.Color).MaximumLength(7);
        RuleFor(x => x.AssignedTo).MaximumLength(200);
        RuleFor(x => x.DurationDays).GreaterThan(0).When(x => x.DurationDays.HasValue);
    }
}

internal sealed class AddWbsNodeCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<WbsDocument> documentRepo,
    IGenericRepository<WbsNode> nodeRepo)
    : ICommandHandler<AddWbsNodeCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        AddWbsNodeCommand request, CancellationToken cancellationToken)
    {
        var document = await documentRepo.GetAsync(request.DocumentId, cancellationToken: cancellationToken);

        if (document is null || document.IsDeleted)
            return WbsErrors.DocumentNotFound;

        if (document.OwnerId != currentUser.UserId)
            return WbsErrors.Forbidden;

        // Determine depth level from parent
        int level = 0;
        if (request.ParentNodeId.HasValue)
        {
            // The parent must be a node of this same document. Looked up by id alone, a
            // node could be attached under a node of someone else's document, and an id
            // that matched nothing fell through to a foreign-key error.
            var parent = await nodeRepo.GetAllNoTracking()
                .Where(n => n.Id == request.ParentNodeId.Value
                         && n.DocumentId == request.DocumentId
                         && !n.IsDeleted)
                .Select(n => new { n.Level })
                .FirstOrDefaultAsync(cancellationToken);

            if (parent is null)
                return WbsErrors.NodeNotFound;

            level = parent.Level + 1;
        }

        var node = new WbsNode
        {
            Id           = Guid.NewGuid(),
            DocumentId   = request.DocumentId,
            ParentNodeId = request.ParentNodeId,
            Title        = request.Title,
            Description  = request.Description,
            NodeType     = request.NodeType,
            Status       = WbsNodeStatus.NotStarted,
            WbsCode      = request.WbsCode,
            OrderIndex   = request.OrderIndex,
            Level        = level,
            Color        = request.Color,
            DurationDays = request.DurationDays,
            AssignedTo   = request.AssignedTo
        };

        await nodeRepo.InsertAsync(node, cancellationToken);
        return Result<Guid>.From(node.Id);
    }
}
