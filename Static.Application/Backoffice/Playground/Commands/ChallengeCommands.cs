using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Playground;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Playground.Commands;

/// <summary>A test case: <see cref="Code"/> is appended to the student's code and its stdout compared.</summary>
public sealed record ChallengeTestCaseInput(string Name, string Code, string ExpectedOutput);

public sealed class ChallengeTestCaseInputValidator : AbstractValidator<ChallengeTestCaseInput>
{
    public ChallengeTestCaseInputValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(5_000);
        RuleFor(x => x.ExpectedOutput).NotNull().MaximumLength(5_000);
    }
}

// ── Create ────────────────────────────────────────────────────────────────────

public sealed record CreateChallengeCommand(
    Guid LessonId,
    string Title,
    string Instructions,
    string Difficulty,
    string StarterCode,
    string SolutionCode,
    List<string> Hints,
    List<ChallengeTestCaseInput> TestCases,
    int OrderIndex,
    string Language = "python") : ICommand<Guid>;

public sealed class CreateChallengeCommandValidator : AbstractValidator<CreateChallengeCommand>
{
    public CreateChallengeCommandValidator()
    {
        RuleFor(x => x.LessonId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Instructions).NotEmpty().MaximumLength(5_000);
        RuleFor(x => x.Difficulty).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Language).NotEmpty().MaximumLength(50);
        RuleFor(x => x.StarterCode).NotNull().MaximumLength(10_000);
        RuleFor(x => x.SolutionCode).NotEmpty().MaximumLength(10_000);
        RuleFor(x => x.Hints).NotNull().Must(h => h.Count <= 10);
        RuleForEach(x => x.Hints).NotEmpty().MaximumLength(1_000);
        RuleFor(x => x.TestCases).NotEmpty().Must(t => t.Count <= 10)
            .WithMessage("A challenge needs between 1 and 10 test cases.");
        RuleForEach(x => x.TestCases).SetValidator(new ChallengeTestCaseInputValidator());
        RuleFor(x => x.OrderIndex).GreaterThanOrEqualTo(0);
    }
}

internal sealed class CreateChallengeCommandHandler(
    IGenericRepository<Lesson> lessonRepo,
    IGenericRepository<CodingChallenge> challengeRepo)
    : ICommandHandler<CreateChallengeCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateChallengeCommand request, CancellationToken cancellationToken)
    {
        if (!await lessonRepo.AnyAsync(l => l.Id == request.LessonId, cancellationToken))
            return PlaygroundErrors.LessonNotFound;

        var challenge = new CodingChallenge
        {
            Id           = Guid.NewGuid(),
            LessonId     = request.LessonId,
            Title        = request.Title,
            Instructions = request.Instructions,
            Difficulty   = request.Difficulty,
            Language     = request.Language,
            StarterCode  = request.StarterCode,
            SolutionCode = request.SolutionCode,
            Hints        = PlaygroundJson.Serialize(request.Hints),
            TestCases    = PlaygroundJson.Serialize(request.TestCases),
            OrderIndex   = request.OrderIndex
        };

        await challengeRepo.InsertAsync(challenge, cancellationToken);
        return Result<Guid>.From(challenge.Id);
    }
}

// ── Update ────────────────────────────────────────────────────────────────────

public sealed record UpdateChallengeCommand(
    Guid Id,
    string Title,
    string Instructions,
    string Difficulty,
    string StarterCode,
    string SolutionCode,
    List<string> Hints,
    List<ChallengeTestCaseInput> TestCases,
    int OrderIndex) : ICommand;

public sealed class UpdateChallengeCommandValidator : AbstractValidator<UpdateChallengeCommand>
{
    public UpdateChallengeCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Instructions).NotEmpty().MaximumLength(5_000);
        RuleFor(x => x.Difficulty).NotEmpty().MaximumLength(50);
        RuleFor(x => x.StarterCode).NotNull().MaximumLength(10_000);
        RuleFor(x => x.SolutionCode).NotEmpty().MaximumLength(10_000);
        RuleFor(x => x.Hints).NotNull().Must(h => h.Count <= 10);
        RuleForEach(x => x.Hints).NotEmpty().MaximumLength(1_000);
        RuleFor(x => x.TestCases).NotEmpty().Must(t => t.Count <= 10)
            .WithMessage("A challenge needs between 1 and 10 test cases.");
        RuleForEach(x => x.TestCases).SetValidator(new ChallengeTestCaseInputValidator());
        RuleFor(x => x.OrderIndex).GreaterThanOrEqualTo(0);
    }
}

internal sealed class UpdateChallengeCommandHandler(IGenericRepository<CodingChallenge> challengeRepo)
    : ICommandHandler<UpdateChallengeCommand>
{
    public async Task<Result> Handle(UpdateChallengeCommand request, CancellationToken cancellationToken)
    {
        var challenge = await challengeRepo.GetAll()
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (challenge is null)
            return PlaygroundErrors.ChallengeNotFound;

        challenge.Title        = request.Title;
        challenge.Instructions = request.Instructions;
        challenge.Difficulty   = request.Difficulty;
        challenge.StarterCode  = request.StarterCode;
        challenge.SolutionCode = request.SolutionCode;
        challenge.Hints        = PlaygroundJson.Serialize(request.Hints);
        challenge.TestCases    = PlaygroundJson.Serialize(request.TestCases);
        challenge.OrderIndex   = request.OrderIndex;

        challengeRepo.Update(challenge);
        return Result.Success();
    }
}

// ── Delete ────────────────────────────────────────────────────────────────────

public sealed record DeleteChallengeCommand(Guid Id) : ICommand;

internal sealed class DeleteChallengeCommandHandler(IGenericRepository<CodingChallenge> challengeRepo)
    : ICommandHandler<DeleteChallengeCommand>
{
    public async Task<Result> Handle(DeleteChallengeCommand request, CancellationToken cancellationToken)
    {
        if (!await challengeRepo.AnyAsync(c => c.Id == request.Id, cancellationToken))
            return PlaygroundErrors.ChallengeNotFound;

        await challengeRepo.DeleteAsync(request.Id, cancellationToken);
        return Result.Success();
    }
}
