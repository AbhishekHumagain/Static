using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Commands;

/// <summary>
/// Soft-deletes a WBS node and all of its descendants.
/// Root nodes (ParentNodeId == null) cannot be deleted — delete the document instead.
/// </summary>
public sealed record DeleteWbsNodeCommand(Guid NodeId, Guid DocumentId) : ICommand<bool>;

internal sealed class DeleteWbsNodeCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<WbsDocument> documentRepo,
    IGenericRepository<WbsNode> nodeRepo)
    : ICommandHandler<DeleteWbsNodeCommand, bool>
{
    public async Task<Result<bool>> Handle(
        DeleteWbsNodeCommand request, CancellationToken cancellationToken)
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

        if (node.ParentNodeId is null)
            return WbsErrors.CannotDeleteRoot;

        // Load all nodes for this document so we can find descendants
        var allNodes = await nodeRepo.GetAllNoTracking()
            .Where(n => n.DocumentId == request.DocumentId && !n.IsDeleted)
            .Select(n => new { n.Id, n.ParentNodeId })
            .ToListAsync(cancellationToken);

        // BFS to collect all descendant IDs
        var toDelete = new HashSet<Guid> { request.NodeId };
        var queue    = new Queue<Guid>([request.NodeId]);

        while (queue.Count > 0)
        {
            var parentId = queue.Dequeue();
            foreach (var child in allNodes.Where(n => n.ParentNodeId == parentId))
            {
                if (toDelete.Add(child.Id))
                    queue.Enqueue(child.Id);
            }
        }

        // One query for the whole subtree. Deleting id by id ran a lookup per node, so
        // removing a large branch cost as many round trips as it had nodes.
        await nodeRepo.DeleteAsync(n => toDelete.Contains(n.Id), cancellationToken);

        return Result<bool>.From(true);
    }
}
