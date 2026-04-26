using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Wbs;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Helper.Constants.EnumCollections;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Wbs.Commands;

/// <summary>Creates a new WBS document, optionally cloning all nodes from a template.</summary>
public sealed record CreateWbsDocumentCommand(
    string         Title,
    string         Description,
    WbsMethodology Methodology,
    Guid?          TemplateId,
    string?        Version) : ICommand<Guid>;

public sealed class CreateWbsDocumentCommandValidator : AbstractValidator<CreateWbsDocumentCommand>
{
    public CreateWbsDocumentCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Version).MaximumLength(20);
    }
}

internal sealed class CreateWbsDocumentCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<WbsDocument> documentRepo,
    IGenericRepository<WbsTemplate> templateRepo)
    : ICommandHandler<CreateWbsDocumentCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateWbsDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = new WbsDocument
        {
            Id               = Guid.NewGuid(),
            Title            = request.Title,
            Description      = request.Description,
            Methodology      = request.Methodology,
            Version          = request.Version ?? "1.0",
            OwnerId          = currentUser.UserId,
            TemplateId       = request.TemplateId,
            Status           = WbsDocumentStatus.Draft,
            IsTeacherContent = currentUser.IsUserRole(StaticRole.Teacher),
            IsPublished      = false
        };

        if (request.TemplateId.HasValue)
        {
            // Load template nodes flat, then clone them preserving the tree structure.
            // We build a mapping from old template-node IDs to new document-node IDs
            // so that ParentNodeId references are correctly translated.
            var templateNodes = await templateRepo.GetAll()
                .Where(t => t.Id == request.TemplateId.Value && t.IsActive && !t.IsDeleted)
                .SelectMany(t => t.Nodes.Where(n => !n.IsDeleted))
                .OrderBy(n => n.Level)   // parents always before children
                .ThenBy(n => n.OrderIndex)
                .ToListAsync(cancellationToken);

            if (templateNodes.Count > 0)
            {
                var idMap = new Dictionary<Guid, Guid>();

                document.Nodes = templateNodes
                    .Select(tn =>
                    {
                        var newId = Guid.NewGuid();
                        idMap[tn.Id] = newId;

                        return new WbsNode
                        {
                            Id           = newId,
                            DocumentId   = document.Id,
                            ParentNodeId = tn.ParentNodeId.HasValue && idMap.TryGetValue(tn.ParentNodeId.Value, out var mappedParent)
                                           ? mappedParent
                                           : null,
                            Title        = tn.Title,
                            Description  = tn.Description,
                            NodeType     = tn.NodeType,
                            Status       = WbsNodeStatus.NotStarted,
                            WbsCode      = tn.WbsCode,
                            OrderIndex   = tn.OrderIndex,
                            Level        = tn.Level,
                            Color        = tn.Color
                        };
                    })
                    .ToList();
            }
        }

        await documentRepo.InsertAsync(document, cancellationToken);
        return Result<Guid>.From(document.Id);
    }
}
