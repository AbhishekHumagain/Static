using Static.Application.EndUser.Playground;
using Static.Domain.Entities.Playground;
using Static.EntityFrameworkCore.Repository.Guid;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.Backoffice.Playground.Commands;

/// <summary>Soft-deletes a code example by id.</summary>
public sealed record DeleteCodeExampleCommand(Guid Id) : ICommand;

internal sealed class DeleteCodeExampleCommandHandler(IGenericRepository<CodeExample> exampleRepo)
    : ICommandHandler<DeleteCodeExampleCommand>
{
    public async Task<Result> Handle(
        DeleteCodeExampleCommand request, CancellationToken cancellationToken)
    {
        var example = await exampleRepo.GetAsync(request.Id, cancellationToken: cancellationToken);

        if (example is null)
            return PlaygroundErrors.CodeExampleNotFound;

        await exampleRepo.DeleteAsync(request.Id, cancellationToken);
        return Result.Success();
    }
}
