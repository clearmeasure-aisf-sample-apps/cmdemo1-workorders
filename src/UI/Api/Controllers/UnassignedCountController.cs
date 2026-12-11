using System.Net.Mime;
using Asp.Versioning;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClearMeasure.Bootcamp.UI.Api.Controllers;

/// <summary>
/// Live count of work orders awaiting assignment (Draft status), read through the normal query path
/// (<see cref="IBus"/> → <see cref="UnassignedCountQuery"/> → EF Core). Plain GET so a browser or the
/// badge poller can call it; anonymous, like the status-counts endpoint, and not rate limited.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/work-orders/unassigned-count")]
[Route($"{ApiRoutes.VersionedApiPrefix}/work-orders/unassigned-count")]
public sealed class UnassignedCountController(IBus bus) : ControllerBase
{
    /// <summary>Response body of the unassigned work order count endpoint.</summary>
    public sealed record UnassignedCountResponse(int Count);

    /// <summary>Returns <c>{ "count": n }</c> for work orders in Draft status.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Produces(MediaTypeNames.Application.Json)]
    [ProducesResponseType(typeof(UnassignedCountResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get()
    {
        var response = await bus.Send(new UnassignedCountQuery());
        return Ok(new UnassignedCountResponse(response.Count));
    }
}