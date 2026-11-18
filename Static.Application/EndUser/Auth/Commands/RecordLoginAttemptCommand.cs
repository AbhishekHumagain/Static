using Static.Application.Common.Interfaces;
using Static.Domain.Enums;
using Static.MediatR.Command;
using Static.Results;

namespace Static.Application.EndUser.Auth.Commands;

/// <summary>
/// Writes one sign-in attempt to the audit trail the admin dashboard reads.
/// <para>
/// A command of its own because signing in is not transactional (it only talks to the
/// identity provider), so nothing it wrote would be saved. Sent from the sign-in handler,
/// this runs in its own unit of work.
/// </para>
/// </summary>
public sealed record RecordLoginAttemptCommand(string Username, LoginResultType Outcome, Guid? UserId = null)
    : ICommand;

internal sealed class RecordLoginAttemptCommandHandler(ILoginAuditService audit)
    : ICommandHandler<RecordLoginAttemptCommand>
{
    public async Task<Result> Handle(RecordLoginAttemptCommand request, CancellationToken cancellationToken)
    {
        await audit.LogLoginAttemptAsync(request.Username, request.Outcome, request.UserId);
        return Result.Success();
    }
}
