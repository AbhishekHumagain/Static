using Static.Results;
using Static.UserSession.CurrentUser.Service;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Static.MediatR.Behaviours.Logging;

public class LoggingBehaviour<TRequest, TResponse>(
    ILogger<LoggingBehaviour<TRequest, TResponse>> logger,
    ICurrentUserService currentUserService)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : IResult
{
    public virtual async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        logger.LogInformation("[Request Logging] Static Handling {@RequestName} request for {@UserId}.", requestName, currentUserService.UserId);
        var result = await next();
        if (!result.IsSuccess)
        {
            // A 4xx is the caller's mistake (not found, forbidden, invalid input) and happens
            // all day; logging it as an error buries the failures that are actually ours.
            var level = (int)result.Error.Code >= 500 ? LogLevel.Error : LogLevel.Warning;

            logger.Log(level, "[Request Logging] Static failed handling {@RequestName} request for {@UserId} with {@Error} Error.", requestName, currentUserService.UserId, result.Error);
        }

        logger.LogInformation("[Request Logging] Static Handled {@RequestName} request for {@UserId}.", requestName, currentUserService.UserId);
        return result;
    }
}