using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Static.API.Controllers.Helper;

/// <summary>
/// This Controller Base For Back Office lite Endpoints
/// </summary>
[ApiController]
[Route("api-bo-lite/[controller]")]
public class ApiBoLiteControllerBase :  ControllerBase
{
    private ISender? _mediator;

    /// <summary>
    /// Mediator Service
    /// </summary>
    protected ISender Mediator => _mediator ??= HttpContext.RequestServices.GetRequiredService<ISender>();
}