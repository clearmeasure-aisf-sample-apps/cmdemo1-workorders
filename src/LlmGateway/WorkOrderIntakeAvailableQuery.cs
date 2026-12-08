using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using MediatR;

namespace ClearMeasure.Bootcamp.LlmGateway;

/// <summary>
/// Whether the intake parser is configured (<c>AI_Intake_Url</c> and <c>AI_Intake_ApiKey</c>) on the server, so the
/// work-order page shows its "describe the problem" box only where it can work. Remotable: the server answers.
/// </summary>
[RequiresFeature(FeatureFlagNames.AiAssistant)]
public record WorkOrderIntakeAvailableQuery : IRequest<bool>, IRemotableRequest;
