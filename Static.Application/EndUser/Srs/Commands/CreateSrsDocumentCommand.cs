using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.Common.CurrentUserService;
using Static.Domain.Entities.Srs;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.Helper.Constants.EnumCollections;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Srs.Commands;

/// <summary>Creates a new SRS document, optionally seeding sections from a template.</summary>
public sealed record CreateSrsDocumentCommand(
    string         Title,
    string         Description,
    SrsMethodology Methodology,
    Guid?          TemplateId,
    string?        Version) : ICommand<Guid>;

public sealed class CreateSrsDocumentCommandValidator : AbstractValidator<CreateSrsDocumentCommand>
{
    public CreateSrsDocumentCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Version).MaximumLength(20);
    }
}

internal sealed class CreateSrsDocumentCommandHandler(
    ICurrentUserService currentUser,
    IGenericRepository<SrsDocument> documentRepo,
    IGenericRepository<SrsTemplate> templateRepo)
    : ICommandHandler<CreateSrsDocumentCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateSrsDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = new SrsDocument
        {
            Id               = Guid.NewGuid(),
            Title            = request.Title,
            Description      = request.Description,
            Methodology      = request.Methodology,
            Version          = request.Version ?? "1.0",
            OwnerId          = currentUser.UserId,
            TemplateId       = request.TemplateId,
            Status           = SrsDocumentStatus.Draft,
            IsTeacherContent = currentUser.IsUserRole(StaticRole.Teacher),
            IsPublished      = false
        };

        // If a template was chosen, pre-populate sections from its definitions
        if (request.TemplateId.HasValue)
        {
            var sectionDefinitions = await templateRepo.GetAll()
                .Where(t => t.Id == request.TemplateId.Value && t.IsActive && !t.IsDeleted)
                .SelectMany(t => t.SectionDefinitions.Where(s => !s.IsDeleted))
                .OrderBy(s => s.OrderIndex)
                .ToListAsync(cancellationToken);

            document.Sections = sectionDefinitions
                .Select(def => new SrsSection
                {
                    Id         = Guid.NewGuid(),
                    DocumentId = document.Id,
                    Title      = def.Title,
                    Content    = def.SampleContent,
                    SectionKey = def.SectionKey,
                    OrderIndex = def.OrderIndex,
                    IsRequired = def.IsRequired
                })
                .ToList();
        }

        await documentRepo.InsertAsync(document, cancellationToken);
        return Result<Guid>.From(document.Id);
    }
}
