using Static.Results;
using Static.UserSession.CurrentUser.Service;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Static.MediatR.Behaviours.UnhandledException;

public class UnhandledExceptionBehaviour<TRequest, TResponse>(
    ILogger<TRequest> logger,
    ICurrentUserService currentUserService)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : IResult
{
    public virtual async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        try
        {
            return await next();
        }
        catch (Exception ex)
        {
            // The exception itself is passed, not just its message: without the type and
            // stack trace a production failure cannot be traced to a line.
            logger.LogError(ex, "[Unhandled Exception] {RequestName} for UserId: {UserId} - Error: {ErrorMessage}",
                typeof(TRequest).Name,
                currentUserService.UserId,
                ex.Message);

            throw;
        }
    }
}