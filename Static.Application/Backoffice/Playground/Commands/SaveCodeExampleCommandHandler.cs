using Static.Application.EndUser.Playground;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Playground.Commands;

internal sealed class SaveCodeExampleCommandHandler(IGenericRepository<CodeExample> exampleRepo)
    : ICommandHandler<SaveCodeExampleCommand>
{
    public async Task<Result> Handle(
        SaveCodeExampleCommand request, CancellationToken cancellationToken)
    {
        var example = await exampleRepo.FirstOrDefaultAsync(
            e => e.Id == request.Id, cancellationToken: cancellationToken);

        if (example is null)
            return PlaygroundErrors.CodeExampleNotFound;

        example.Code = request.Code;
        example.ExpectedOutput = request.ExpectedOutput;

        exampleRepo.Update(example);
        return Result.Success();
    }
}
