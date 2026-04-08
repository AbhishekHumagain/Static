using Static.Application.EndUser.Playground;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Playground.Commands;

internal sealed class UpdateCodeExampleCommandHandler(IGenericRepository<CodeExample> exampleRepo)
    : ICommandHandler<UpdateCodeExampleCommand>
{
    public async Task<Result> Handle(
        UpdateCodeExampleCommand request, CancellationToken cancellationToken)
    {
        var example = await exampleRepo.FirstOrDefaultAsync(
            e => e.Id == request.Id, cancellationToken: cancellationToken);

        if (example is null)
            return PlaygroundErrors.CodeExampleNotFound;

        example.Title = request.Title;
        example.Description = request.Description;
        example.Code = request.Code;
        example.ExpectedOutput = request.ExpectedOutput;
        example.OrderIndex = request.OrderIndex;
        example.IsEditable = request.IsEditable;

        exampleRepo.Update(example);
        return Result.Success();
    }
}
