using Static.Application.Common.Interfaces;
using Static.Application.EndUser.Playground;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Playground.Commands;

internal sealed class SaveCodeExampleCommandHandler(
    IGenericRepository<CodeExample> exampleRepo,
    ICodeExecutionService executionService)
    : ICommandHandler<SaveCodeExampleCommand, SaveCodeExampleResult>
{
    public async Task<Result<SaveCodeExampleResult>> Handle(
        SaveCodeExampleCommand request, CancellationToken cancellationToken)
    {
        var example = await exampleRepo.FirstOrDefaultAsync(
            e => e.Id == request.Id, cancellationToken: cancellationToken);

        if (example is null)
            return PlaygroundErrors.CodeExampleNotFound;

        // Auto-run the code and capture output as ExpectedOutput
        var execution = await executionService.ExecuteAsync(
            request.Code, example.Language, cancellationToken);

        var output = execution.ExitCode == 0
            ? execution.Output
            : execution.Error;

        example.Code           = request.Code;
        example.ExpectedOutput = output.Trim();

        exampleRepo.Update(example);

        return Result<SaveCodeExampleResult>.From(new SaveCodeExampleResult(
            Code:             example.Code,
            ExpectedOutput:   example.ExpectedOutput,
            ExecutionSuccess: execution.ExitCode == 0,
            ExitCode:         execution.ExitCode));
    }
}
