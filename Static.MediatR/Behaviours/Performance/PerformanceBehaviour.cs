using Static.Results;
using Static.UserSession.CurrentUser.Service;
using MediatR;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Static.MediatR.Behaviours.Performance;

public class PerformanceBehaviour<TRequest, TResponse>(
    ILogger<TRequest> logger,
    ICurrentUserService currentUserService)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : IResult
{
    private const int SlowRequestThresholdMs = 500;

    public virtual async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var startTimeStamp = Stopwatch.GetTimestamp();

        var response = await next();

        // TotalMilliseconds, not Milliseconds: the latter is only the 0-999 component, so a
        // request that took 1.2 s reported 200 ms and was never flagged.
        var elapsedMilliseconds = (long)Stopwatch.GetElapsedTime(startTimeStamp).TotalMilliseconds;

        if (elapsedMilliseconds <= SlowRequestThresholdMs) return response;

        // The request itself is deliberately not logged. Requests carry passwords, refresh
        // tokens and whole documents, and a slow login is exactly when one would be
        // written out. The name and the user are enough to find the handler to look at.
        logger.LogWarning(
            "[Long Running Request] {RequestName} from user with Id: {UserId} took {ElapsedMilliseconds}ms.",
            typeof(TRequest).Name, currentUserService.UserId, elapsedMilliseconds);

        return response;
    }
}