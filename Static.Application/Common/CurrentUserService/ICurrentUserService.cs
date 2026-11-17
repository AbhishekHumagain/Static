using Static.Helper.Constants.EnumCollections;

namespace Static.Application.Common.CurrentUserService;

public interface ICurrentUserService : UserSession.CurrentUser.Guid.ICurrentUserService<StaticRole>
{
    /// <summary>Teacher or SuperAdmin: the roles whose documents can be published to students.</summary>
    bool IsStaff { get; }
}