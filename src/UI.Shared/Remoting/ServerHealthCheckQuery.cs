using ClearMeasure.Bootcamp.Core;
using MediatR;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ClearMeasure.Bootcamp.UI.Shared.Remoting;

/// <summary>Remotable query asking UI.Server for its aggregated health status.</summary>
public record ServerHealthCheckQuery : IRequest<HealthStatus>, IRemotableRequest;
