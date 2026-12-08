using System.Security.Cryptography;
using System.Text;
using ClearMeasure.Bootcamp.LlmGateway;
using Microsoft.Extensions.AI;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.LlmGateway;

[TestFixture]
public class WorkOrderIntakePromptTests
{
    // SHA-256 of the system prompt in the training data of the intake parser model (common.system_prompt() of the
    // post-training lab, Dec 7 2026). The model was trained on exactly this text: any edit needs a retrained model.
    private const string TrainedSystemPromptSha256 = "60bb8698d7ad8eb4c4b739159a1ff4a8fafbb7286a2df4296369712587fb5f3f";

    [Test]
    public void Messages_ShouldSendTheSystemPromptTheModelWasTrainedOn()
    {
        var messages = WorkOrderIntakePrompt.Messages("Fix the sink", new DateOnly(2026, 4, 15));

        messages[0].Role.ShouldBe(ChatRole.System);
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(messages[0].Text)))
            .ShouldBe(TrainedSystemPromptSha256);
    }

    [Test]
    public void Messages_ShouldSendTodayAndTheRequestAsTheUserTurn()
    {
        var messages = WorkOrderIntakePrompt.Messages("  Sink in room 12 leaks, fix by Friday ", new DateOnly(2026, 4, 15));

        messages.Count.ShouldBe(2);
        messages[1].Role.ShouldBe(ChatRole.User);
        messages[1].Text.ShouldBe("Today: 2026-04-15 (Wednesday)\nRequest: Sink in room 12 leaks, fix by Friday");
    }

    [Test]
    public void Options_ShouldDecodeGreedilyWithRoomForOneJsonObject()
    {
        var options = WorkOrderIntakePrompt.Options;

        options.Temperature.ShouldBe(0f);
        options.MaxOutputTokens.ShouldBe(256);
    }
}
