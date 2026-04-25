using System.Net;
using Static.Results;

namespace Static.Application.EndUser.Srs;

internal static class SrsErrors
{
    public static readonly Error DocumentNotFound =
        new(HttpStatusCode.NotFound, "SRS document not found.");

    public static readonly Error SectionNotFound =
        new(HttpStatusCode.NotFound, "SRS section not found.");

    public static readonly Error TemplateSectionNotFound =
        new(HttpStatusCode.NotFound, "SRS template section not found.");

    public static readonly Error Forbidden =
        new(HttpStatusCode.Forbidden, "You do not have permission to access this SRS document.");

    public static readonly Error TemplateNotFound =
        new(HttpStatusCode.NotFound, "SRS template not found.");
}
