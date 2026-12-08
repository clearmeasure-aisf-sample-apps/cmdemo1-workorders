using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model.Intake;
using MediatR;

namespace ClearMeasure.Bootcamp.LlmGateway;

/// <summary>
/// Server-only: reads a free-text facility request into a draft work order with the intake parser model. Answers
/// <c>null</c> when the parser is not configured or its reply is not a draft. Not an <c>IRemotableRequest</c>.
/// </summary>
[RequiresFeature(FeatureFlagNames.AiAssistant)]
public record WorkOrderIntakeQuery(string Request) : IRequest<WorkOrderIntakeDraft?>;
