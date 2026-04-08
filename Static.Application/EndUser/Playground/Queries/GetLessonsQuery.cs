using Static.Application.EndUser.Playground.Dtos;
using Static.Domain.Enums;
using Static.MediatR.Query;

namespace Static.Application.EndUser.Playground.Queries;

/// <summary>Returns all published lessons, optionally filtered by category.</summary>
public sealed record GetLessonsQuery(LessonCategory? Category = null) : IQuery<List<LessonSummaryDto>>;
