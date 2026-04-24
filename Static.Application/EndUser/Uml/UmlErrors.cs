using System.Net;
using Static.Results;

namespace Static.Application.EndUser.Uml;

internal static class UmlErrors
{
    public static readonly Error DiagramNotFound =
        new(HttpStatusCode.NotFound, "UML diagram not found.");

    public static readonly Error Forbidden =
        new(HttpStatusCode.Forbidden, "You do not have permission to access this diagram.");

    public static readonly Error RenderFailed =
        new(HttpStatusCode.BadGateway, "PlantUML render service is unavailable. Please try again.");
}
