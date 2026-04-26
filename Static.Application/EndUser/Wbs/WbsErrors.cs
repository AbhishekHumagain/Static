using System.Net;
using Static.Results;

namespace Static.Application.EndUser.Wbs;

internal static class WbsErrors
{
    public static readonly Error DocumentNotFound =
        new(HttpStatusCode.NotFound, "WBS document not found.");

    public static readonly Error NodeNotFound =
        new(HttpStatusCode.NotFound, "WBS node not found.");

    public static readonly Error TemplateNotFound =
        new(HttpStatusCode.NotFound, "WBS template not found.");

    public static readonly Error Forbidden =
        new(HttpStatusCode.Forbidden, "You do not have permission to access this WBS document.");

    public static readonly Error CannotDeleteRoot =
        new(HttpStatusCode.BadRequest, "The root node cannot be deleted. Delete the document instead.");

    public static readonly Error CircularReference =
        new(HttpStatusCode.BadRequest, "A node cannot be moved to one of its own descendants.");
}
