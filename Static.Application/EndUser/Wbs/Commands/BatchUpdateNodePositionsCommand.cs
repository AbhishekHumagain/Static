using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Commands;

/// <summary>Describes the desired canvas position for a single node.</summary>
public sealed record NodePositionUpdate(Guid NodeId, double PositionX, double PositionY);

/// <summary>
/// Batch-updates the canvas (x, y) positions of multiple nodes.
/// Called after the user finishes dragging nodes on the draw.io-style canvas.
/// Only nodes present in the request list are updated; others are untouched.
/// </summary>
public sealed record BatchUpdateNodePositionsCommand(
    Guid                     DocumentId,
    List<NodePositionUpdate> Positions) : ICommand<bool>;

internal sealed class BatchUpdateNodePositionsCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<WbsDocument> documentRepo,
    IGenericRepository<WbsNode> nodeRepo)
    : ICommandHandler<BatchUpdateNodePositionsCommand, bool>
{
    public async Task<Result<bool>> Handle(
        BatchUpdateNodePositionsCommand request, CancellationToken cancellationToken)
    {
        var document = await documentRepo.GetAsync(request.DocumentId, cancellationToken: cancellationToken);

        if (document is null || document.IsDeleted)
            return WbsErrors.DocumentNotFound;

        if (document.OwnerId != currentUser.UserId)
            return WbsErrors.Forbidden;

        var nodeIds = request.Positions.Select(p => p.NodeId).ToHashSet();

        var nodes = await nodeRepo.GetAll()
            .Where(n => n.DocumentId == request.DocumentId && nodeIds.Contains(n.Id) && !n.IsDeleted)
            .ToListAsync(cancellationToken);

        var posMap = request.Positions.ToDictionary(p => p.NodeId);

        foreach (var node in nodes)
        {
            if (!posMap.TryGetValue(node.Id, out var pos)) continue;
            node.PositionX = pos.PositionX;
            node.PositionY = pos.PositionY;
            nodeRepo.Update(node);
        }

        return Result<bool>.From(true);
    }
}
