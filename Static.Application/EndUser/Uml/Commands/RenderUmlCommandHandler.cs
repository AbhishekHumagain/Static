using Static.Application.Common.Interfaces;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Uml.Commands;

internal sealed class RenderUmlCommandHandler(IPlantUmlService plantUml)
    : ICommandHandler<RenderUmlCommand, string>
{
    public async Task<Result<string>> Handle(RenderUmlCommand request, CancellationToken cancellationToken)
    {
        var svg = await plantUml.RenderToSvgAsync(request.Content, cancellationToken);
        if (svg is null)
            return UmlErrors.RenderFailed;

        return Result<string>.From(svg);
    }
}
