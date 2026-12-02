using Asp.Versioning;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

[ApiController]
[ApiVersion("1.0")]
[Route("api/test-feature-probe")]
[RequiresFeature(FeatureFlagNames.VendorManagement)]
public sealed class FilterProbeController : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Get() => Ok("ok");
}
