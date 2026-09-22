using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Static.Application.EndUser.Playground.Dtos;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Playground.Queries;

/// <summary>
/// Returns the reference solution of a challenge. Students only reach published lessons;
/// <paramref name="IncludeUnpublished"/> lets teachers see drafts.
/// </summary>
public sealed record GetChallengeSolutionQuery(
    Guid ChallengeId,
    bool IncludeUnpublished = false) : IQuery<ChallengeSolutionDto>;

public sealed class GetChallengeSolutionQueryValidator : AbstractValidator<GetChallengeSolutionQuery>
{
    public GetChallengeSolutionQueryValidator()
    {
        RuleFor(x => x.ChallengeId).NotEmpty();
    }
}

internal sealed class GetChallengeSolutionQueryHandler(IGenericRepository<CodingChallenge> challengeRepo)
    : IQueryHandler<GetChallengeSolutionQuery, ChallengeSolutionDto>
{
    public async Task<Result<ChallengeSolutionDto>> Handle(
        GetChallengeSolutionQuery request, CancellationToken cancellationToken)
    {
        var solution = await challengeRepo.GetAllNoTracking()
            .Where(c => c.Id == request.ChallengeId && (request.IncludeUnpublished || c.Lesson.IsPublished))
            .Select(c => new ChallengeSolutionDto(c.Id, c.SolutionCode))
            .FirstOrDefaultAsync(cancellationToken);

        if (solution is null)
            return PlaygroundErrors.ChallengeNotFound;

        return Result<ChallengeSolutionDto>.From(solution);
    }
}
