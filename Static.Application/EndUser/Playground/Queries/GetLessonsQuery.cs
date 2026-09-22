using Static.Application.EndUser.Playground.Dtos;
using Static.Domain.Enums;
using Static.MediatR.Query;

namespace Static.Application.EndUser.Playground.Queries;

/// <summary>
/// Returns lessons, optionally filtered by category.
/// Students only see published lessons; teachers (<paramref name="IncludeUnpublished"/>) also see drafts.
/// </summary>
public sealed record GetLessonsQuery(
    LessonCategory? Category = null,
    bool IncludeUnpublished = false) : IQuery<List<LessonSummaryDto>>;
