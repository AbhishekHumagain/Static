using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Commands;

/// <summary>
/// Reparents a WBS node (and implicitly all its descendants) to a new parent,
/// and assigns it a new order position among its new siblings.
///
/// This is the primary "drag to a different branch" operation for the draw.io canvas.
/// </summary>
public sealed record MoveWbsNodeCommand(
    Guid  NodeId,
    Guid  DocumentId,
    Guid? NewParentId,
    int   NewOrderIndex) : ICommand<bool>;

internal sealed class MoveWbsNodeCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<WbsDocument> documentRepo,
    IGenericRepository<WbsNode> nodeRepo)
    : ICommandHandler<MoveWbsNodeCommand, bool>
{
    public async Task<Result<bool>> Handle(
        MoveWbsNodeCommand request, CancellationToken cancellationToken)
    {
        var document = await documentRepo.GetAsync(request.DocumentId, cancellationToken: cancellationToken);

        if (document is null || document.IsDeleted)
            return WbsErrors.DocumentNotFound;

        if (document.OwnerId != currentUser.UserId)
            return WbsErrors.Forbidden;

        var allNodes = await nodeRepo.GetAll()
            .Where(n => n.DocumentId == request.DocumentId && !n.IsDeleted)
            .ToListAsync(cancellationToken);

        var node = allNodes.FirstOrDefault(n => n.Id == request.NodeId);
        if (node is null)
            return WbsErrors.NodeNotFound;

        // Determine new depth level
        int newLevel = 0;
        if (request.NewParentId is { } newParentId)
        {
            // A node cannot be its own parent, nor move under one of its descendants:
            // either would cut the subtree loose from the document.
            if (newParentId == request.NodeId || IsDescendant(allNodes, request.NodeId, newParentId))
                return WbsErrors.CircularReference;

            // allNodes holds this document's nodes only, so a parent that is not found
            // here belongs to another document or does not exist.
            var newParent = allNodes.FirstOrDefault(n => n.Id == newParentId);
            if (newParent is null)
                return WbsErrors.NodeNotFound;

            newLevel = newParent.Level + 1;
        }

        int levelDelta = newLevel - node.Level;

        // Collect all descendants so we can shift their levels too
        var descendants = CollectDescendants(allNodes, request.NodeId);

        // Update the moved node
        node.ParentNodeId = request.NewParentId;
        node.OrderIndex   = request.NewOrderIndex;
        node.Level        = newLevel;
        nodeRepo.Update(node);

        // Shift descendants' levels
        foreach (var desc in descendants)
        {
            desc.Level += levelDelta;
            nodeRepo.Update(desc);
        }

        return Result<bool>.From(true);
    }

    private static bool IsDescendant(List<WbsNode> all, Guid ancestorId, Guid candidateId)
    {
        var visited = new HashSet<Guid>();
        var queue   = new Queue<Guid>(all.Where(n => n.ParentNodeId == ancestorId).Select(n => n.Id));

        while (queue.Count > 0)
        {
            var id = queue.Dequeue();
            if (!visited.Add(id)) continue;
            if (id == candidateId) return true;
            foreach (var child in all.Where(n => n.ParentNodeId == id))
                queue.Enqueue(child.Id);
        }
        return false;
    }

    private static List<WbsNode> CollectDescendants(List<WbsNode> all, Guid rootId)
    {
        var result  = new List<WbsNode>();
        var visited = new HashSet<Guid>();
        var queue   = new Queue<Guid>(all.Where(n => n.ParentNodeId == rootId).Select(n => n.Id));

        while (queue.Count > 0)
        {
            var id = queue.Dequeue();
            if (!visited.Add(id)) continue;
            var node = all.FirstOrDefault(n => n.Id == id);
            if (node is null) continue;
            result.Add(node);
            foreach (var child in all.Where(n => n.ParentNodeId == id))
                queue.Enqueue(child.Id);
        }
        return result;
    }
}
