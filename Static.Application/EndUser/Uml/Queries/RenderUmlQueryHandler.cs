using Static.Application.Common.Interfaces;
using Static.MediatR.Query;
using Static.Results;

namespace Static.Application.EndUser.Uml.Queries;

internal sealed class RenderUmlQueryHandler(IPlantUmlService plantUml)
    : IQueryHandler<RenderUmlQuery, string>
{
    public async Task<Result<string>> Handle(RenderUmlQuery request, CancellationToken cancellationToken)
    {
        var svg = await plantUml.RenderToSvgAsync(request.Content, cancellationToken);
        if (svg is null)
            return UmlErrors.RenderFailed;

        return Result<string>.From(svg);
    }
}
