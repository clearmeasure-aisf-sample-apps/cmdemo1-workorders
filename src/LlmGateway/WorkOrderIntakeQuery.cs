using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using MediatR;

namespace ClearMeasure.Bootcamp.LlmGateway;

/// <summary>
/// Reads a free-text facility request into a draft work order with the intake parser model. Remotable so the
/// Blazor WASM page asks the server, which holds the model server address and key: the key never reaches the browser.
/// </summary>
[RequiresFeature(FeatureFlagNames.AiAssistant)]
public record WorkOrderIntakeQuery(string Request) : IRequest<WorkOrderIntakeResult>, IRemotableRequest;
