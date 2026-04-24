using Static.MediatR.Query;

namespace Static.Application.EndUser.Uml.Queries;

/// <summary>Render a previously saved diagram to SVG by its ID.</summary>
public sealed record RenderSavedDiagramQuery(Guid Id) : IQuery<string>;
