using Static.Application.EndUser.Uml.Dtos;
using Static.MediatR.Query;

namespace Static.Application.EndUser.Uml.Queries;

/// <summary>Returns all diagrams owned by the authenticated user (summary list).</summary>
public sealed record GetUmlDiagramsQuery : IQuery<List<UmlDiagramSummaryDto>>;
