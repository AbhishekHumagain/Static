using Static.Results;
using MediatR;
using System.Diagnostics;

//Todo For OpenTelemetry tracing.

namespace Static.MediatR.Behaviours.Tracing;

public class TracingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : IResult
{
    public virtual async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        using var activity = new ActivitySource("MediatR").StartActivity(typeof(TRequest).Name);

        try
        {
            var response = await next();

            activity?.SetTag("response.type", typeof(TResponse).Name);

            return response;
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            throw;
        }
    }

}