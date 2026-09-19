using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Playground;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Playground.Commands;

/// <summary>
/// Replaces the guided walkthrough steps of a code example.
/// Each step: { line, title, explanation, predict?, answer?, output?, variables?: [{ name, value }] }.
/// </summary>
public sealed record UpdateWalkthroughCommand(Guid ExampleId, JsonElement Steps) : ICommand;

public sealed class UpdateWalkthroughCommandValidator : AbstractValidator<UpdateWalkthroughCommand>
{
    public UpdateWalkthroughCommandValidator()
    {
        RuleFor(x => x.ExampleId).NotEmpty();
        RuleFor(x => x.Steps)
            .Must(PlaygroundJson.IsArray).WithMessage("Steps must be a JSON array.")
            .Must(s => s.ValueKind != JsonValueKind.Array || s.EnumerateArray().All(IsValidStep))
            .WithMessage("Each step needs a positive 'line' number and an 'explanation'.");
    }

    private static bool IsValidStep(JsonElement step) =>
        step.ValueKind == JsonValueKind.Object &&
        step.TryGetProperty("line", out var line) && line.TryGetInt32(out var n) && n > 0 &&
        step.TryGetProperty("explanation", out var text) && text.ValueKind == JsonValueKind.String;
}

internal sealed class UpdateWalkthroughCommandHandler(IGenericRepository<CodeExample> exampleRepo)
    : ICommandHandler<UpdateWalkthroughCommand>
{
    public async Task<Result> Handle(UpdateWalkthroughCommand request, CancellationToken cancellationToken)
    {
        var example = await exampleRepo.GetAll()
            .FirstOrDefaultAsync(e => e.Id == request.ExampleId, cancellationToken);

        if (example is null)
            return PlaygroundErrors.CodeExampleNotFound;

        example.WalkthroughSteps = request.Steps.GetRawText();
        exampleRepo.Update(example);
        return Result.Success();
    }
}
