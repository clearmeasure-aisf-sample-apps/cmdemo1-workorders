using ClearMeasure.Bootcamp.Core.Model.Intake;

namespace ClearMeasure.Bootcamp.LlmGateway;

/// <summary>
/// The answer to a <see cref="WorkOrderIntakeQuery"/>. A wrapper, because the single API cannot carry a null reply.
/// </summary>
/// <param name="Draft">The parsed draft, or <c>null</c> when the parser is not configured or its reply is not a draft.</param>
public record WorkOrderIntakeResult(WorkOrderIntakeDraft? Draft);
