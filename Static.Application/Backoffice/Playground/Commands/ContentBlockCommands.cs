using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Playground;
using Static.Domain.Entities.Playground;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Playground.Commands;

// ── Create ────────────────────────────────────────────────────────────────────

public sealed record CreateContentBlockCommand(
    Guid LessonId,
    LessonStep Step,
    ContentBlockType BlockType,
    string? Title,
    JsonElement Data,
    int OrderIndex) : ICommand<Guid>;

public sealed class CreateContentBlockCommandValidator : AbstractValidator<CreateContentBlockCommand>
{
    public CreateContentBlockCommandValidator()
    {
        RuleFor(x => x.LessonId).NotEmpty();
        RuleFor(x => x.Step).IsInEnum();
        RuleFor(x => x.BlockType).IsInEnum();
        RuleFor(x => x.Title).MaximumLength(200);
        RuleFor(x => x.OrderIndex).GreaterThanOrEqualTo(0);
        RuleFor(x => x)
            .Must(x => ContentBlockData.Validate(x.BlockType, x.Data) is null)
            .WithName("Data")
            .WithMessage(x => ContentBlockData.Validate(x.BlockType, x.Data)!);
    }
}

internal sealed class CreateContentBlockCommandHandler(
    IGenericRepository<Lesson> lessonRepo,
    IGenericRepository<LessonContentBlock> blockRepo)
    : ICommandHandler<CreateContentBlockCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateContentBlockCommand request, CancellationToken cancellationToken)
    {
        if (!await lessonRepo.AnyAsync(l => l.Id == request.LessonId, cancellationToken))
            return PlaygroundErrors.LessonNotFound;

        var block = new LessonContentBlock
        {
            Id         = Guid.NewGuid(),
            LessonId   = request.LessonId,
            Step       = request.Step,
            BlockType  = request.BlockType,
            Title      = request.Title,
            Data       = request.Data.GetRawText(),
            OrderIndex = request.OrderIndex
        };

        await blockRepo.InsertAsync(block, cancellationToken);
        return Result<Guid>.From(block.Id);
    }
}

// ── Update ────────────────────────────────────────────────────────────────────

public sealed record UpdateContentBlockCommand(
    Guid Id,
    LessonStep Step,
    ContentBlockType BlockType,
    string? Title,
    JsonElement Data,
    int OrderIndex) : ICommand;

public sealed class UpdateContentBlockCommandValidator : AbstractValidator<UpdateContentBlockCommand>
{
    public UpdateContentBlockCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Step).IsInEnum();
        RuleFor(x => x.BlockType).IsInEnum();
        RuleFor(x => x.Title).MaximumLength(200);
        RuleFor(x => x.OrderIndex).GreaterThanOrEqualTo(0);
        RuleFor(x => x)
            .Must(x => ContentBlockData.Validate(x.BlockType, x.Data) is null)
            .WithName("Data")
            .WithMessage(x => ContentBlockData.Validate(x.BlockType, x.Data)!);
    }
}

internal sealed class UpdateContentBlockCommandHandler(IGenericRepository<LessonContentBlock> blockRepo)
    : ICommandHandler<UpdateContentBlockCommand>
{
    public async Task<Result> Handle(UpdateContentBlockCommand request, CancellationToken cancellationToken)
    {
        var block = await blockRepo.GetAll()
            .FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken);

        if (block is null)
            return PlaygroundErrors.ContentBlockNotFound;

        block.Step       = request.Step;
        block.BlockType  = request.BlockType;
        block.Title      = request.Title;
        block.Data       = request.Data.GetRawText();
        block.OrderIndex = request.OrderIndex;

        blockRepo.Update(block);
        return Result.Success();
    }
}

// ── Delete ────────────────────────────────────────────────────────────────────

public sealed record DeleteContentBlockCommand(Guid Id) : ICommand;

internal sealed class DeleteContentBlockCommandHandler(IGenericRepository<LessonContentBlock> blockRepo)
    : ICommandHandler<DeleteContentBlockCommand>
{
    public async Task<Result> Handle(DeleteContentBlockCommand request, CancellationToken cancellationToken)
    {
        if (!await blockRepo.AnyAsync(b => b.Id == request.Id, cancellationToken))
            return PlaygroundErrors.ContentBlockNotFound;

        await blockRepo.DeleteAsync(request.Id, cancellationToken);
        return Result.Success();
    }
}

// ── Data shape validation ─────────────────────────────────────────────────────

/// <summary>Checks that a block's JSON payload has the fields its <see cref="ContentBlockType"/> needs.</summary>
internal static class ContentBlockData
{
    private const int MaxPayloadLength = 50_000;

    /// <returns>An error message, or null when the payload is valid.</returns>
    public static string? Validate(ContentBlockType type, JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object)
            return "Data must be a JSON object.";

        if (data.GetRawText().Length > MaxPayloadLength)
            return $"Data must be at most {MaxPayloadLength:N0} characters.";

        return type switch
        {
            ContentBlockType.Definition => RequireStrings(data, "term", "text"),
            ContentBlockType.RichText   => RequireStrings(data, "markdown"),
            ContentBlockType.Image      => RequireStrings(data, "url"),
            ContentBlockType.Video      => RequireStrings(data, "url"),
            ContentBlockType.Diagram    => RequireStrings(data, "plantUml"),
            ContentBlockType.Callout    => RequireStrings(data, "text"),
            ContentBlockType.KeyPoints  => RequireStringArray(data, "items"),
            ContentBlockType.Table      => ValidateTable(data),
            _                           => "Unknown block type."
        };
    }

    private static string? RequireStrings(JsonElement data, params string[] names)
    {
        foreach (var name in names)
        {
            if (!data.TryGetProperty(name, out var value) ||
                value.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(value.GetString()))
                return $"Data.{name} is required.";
        }
        return null;
    }

    private static string? RequireStringArray(JsonElement data, string name)
    {
        if (!data.TryGetProperty(name, out var value) || !PlaygroundJson.IsStringArray(value) ||
            value.GetArrayLength() == 0)
            return $"Data.{name} must be a non-empty array of strings.";
        return null;
    }

    private static string? ValidateTable(JsonElement data)
    {
        if (RequireStringArray(data, "headers") is { } error)
            return error;

        if (!data.TryGetProperty("rows", out var rows) || rows.ValueKind != JsonValueKind.Array ||
            !rows.EnumerateArray().All(PlaygroundJson.IsStringArray))
            return "Data.rows must be an array of string arrays.";

        return null;
    }
}
