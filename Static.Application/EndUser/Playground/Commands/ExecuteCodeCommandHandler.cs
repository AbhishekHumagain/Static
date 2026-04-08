using Static.Application.Common.Interfaces;
using Static.Application.EndUser.Playground.Dtos;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Playground.Commands;

internal sealed class ExecuteCodeCommandHandler(ICodeExecutionService executionService)
    : ICommandHandler<ExecuteCodeCommand, ExecutionResultDto>
{
    public async Task<Result<ExecutionResultDto>> Handle(
        ExecuteCodeCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await executionService.ExecuteAsync(
                request.Code, request.Language, cancellationToken);

            return Result<ExecutionResultDto>.From(new ExecutionResultDto(
                Success: result.ExitCode == 0,
                Output: result.Output,
                Error: string.IsNullOrWhiteSpace(result.Error) ? null : result.Error,
                ExitCode: result.ExitCode,
                Language: result.Language,
                Version: result.Version));
        }
        catch (HttpRequestException)
        {
            return PlaygroundErrors.ExecutionFailed;
        }
    }
}
