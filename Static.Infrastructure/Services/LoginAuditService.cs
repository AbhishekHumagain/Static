using Static.Infrastructure.Common;
using Static.Application.Common.Interfaces;
using Static.Domain.Entities;
using Static.Domain.Enums;
using Static.EntityFrameworkCore.Repository.Guid;
using Microsoft.AspNetCore.Http;

namespace Static.Infrastructure.Services;

public class LoginAuditService : ILoginAuditService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IGenericRepository<UserLoginAttempt> _loginAttemptRepository;

    public LoginAuditService(
        IHttpContextAccessor httpContextAccessor,
        IGenericRepository<UserLoginAttempt> loginAttemptRepository)
    {
        _httpContextAccessor = httpContextAccessor;
        _loginAttemptRepository = loginAttemptRepository;
    }

    public async Task LogLoginAttemptAsync(string usernameOrEmail, LoginResultType result, Guid? userId = null)
    {
        var context = _httpContextAccessor.HttpContext;
        var attempt = new UserLoginAttempt
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            // Both are whatever the caller sent, so they are cut to the column's length:
            // an over-long value must not turn a sign-in into a database error.
            UserNameOrEmailAddress = Truncate(usernameOrEmail, UserLoginAttempt.MaxUserNameOrEmailAddressLength),
            // The browser's address, not the reverse proxy's.
            ClientIpAddress = Truncate(
                context is null ? "Unknown" : ClientAddressResolver.Resolve(context),
                UserLoginAttempt.MaxClientIpAddressLength),
            BrowserInfo = Truncate(
                context?.Request.Headers["User-Agent"].ToString() ?? "Unknown",
                UserLoginAttempt.MaxBrowserInfoLength),
            Result = result,
            CreationTime = DateTime.UtcNow
        };

        await _loginAttemptRepository.InsertAsync(attempt);
    }

    private static string Truncate(string value, int length) =>
        value.Length <= length ? value : value[..length];
}
