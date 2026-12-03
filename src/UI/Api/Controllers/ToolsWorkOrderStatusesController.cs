using System.Net.Mime;
using Asp.Versioning;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClearMeasure.Bootcamp.UI.Api.Controllers;

/// <summary>
/// Returns all valid work order statuses for integrators and operators.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/tools/work-order-statuses")]
[Route($"{ApiRoutes.VersionedApiPrefix}/tools/work-order-statuses")]
[EnableRateLimiting(ApiRateLimiting.PolicyName)]
[RequiresFeature(FeatureFlagNames.ApiTools)]
public class ToolsWorkOrderStatusesController : ControllerBase
{
    /// <summary>
    /// Returns all valid work order statuses (code, key, friendlyName, sortBy) in sort order.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [Produces(MediaTypeNames.Application.Json)]
    [ProducesResponseType(typeof(WorkOrderStatusDto[]), StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        var statuses = WorkOrderStatus.GetAllItems()
            .Select(s => new WorkOrderStatusDto(s.Code, s.Key, s.Display, s.SortBy))
            .ToArray();

        return Ok(statuses);
    }
}

// ReSharper disable NotAccessedPositionalProperty.Global -- serialized by System.Text.Json via reflection; positional slots are the JSON contract
/// <summary>
/// Represents a single work order status entry for the discovery endpoint.
/// </summary>
/// <param name="Code">Database/ORM identity.</param>
/// <param name="Key">Stable JSON wire identity (part of the public contract).</param>
/// <param name="FriendlyName">Display name (value only; the JSON field name is part of the endpoint contract and must not be renamed).</param>
/// <param name="SortBy">Ordering of the status in the response.</param>
public record WorkOrderStatusDto(
    string Code,
    string Key,
    string FriendlyName,
    byte SortBy);
