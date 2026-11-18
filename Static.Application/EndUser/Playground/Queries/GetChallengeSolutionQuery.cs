using Static.Application.Common.CurrentUserService;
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
/// teachers and administrators also reach drafts.
/// </summary>
public sealed record GetChallengeSolutionQuery(
    Guid ChallengeId) : IQuery<ChallengeSolutionDto>;

public sealed class GetChallengeSolutionQueryValidator : AbstractValidator<GetChallengeSolutionQuery>
{
    public GetChallengeSolutionQueryValidator()
    {
        RuleFor(x => x.ChallengeId).NotEmpty();
    }
}

internal sealed class GetChallengeSolutionQueryHandler(
    ICurrentUserService currentUser,
    IGenericRepository<CodingChallenge> challengeRepo)
    : IQueryHandler<GetChallengeSolutionQuery, ChallengeSolutionDto>
{
    public async Task<Result<ChallengeSolutionDto>> Handle(
        GetChallengeSolutionQuery request, CancellationToken cancellationToken)
    {
        // Staff may use lessons that are still drafts; decided here, from who is asking,
        // rather than trusted from whoever sent the request.
        var includeDrafts = currentUser.IsStaff;

        var solution = await challengeRepo.GetAllNoTracking()
            .Where(c => c.Id == request.ChallengeId && (includeDrafts || c.Lesson.IsPublished))
            .Select(c => new ChallengeSolutionDto(c.Id, c.SolutionCode))
            .FirstOrDefaultAsync(cancellationToken);

        if (solution is null)
            return PlaygroundErrors.ChallengeNotFound;

        return Result<ChallengeSolutionDto>.From(solution);
    }
}
