using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.BuildGates;

/// <summary>
/// The release's prepare hook, the script it calls and the Build workflow's artifacts have to agree, or
/// <c>GET /_build</c> answers nulls without anything failing.
/// </summary>
[TestFixture]
public class BuildFactsWorkflowTests
{
    private const string PreparePath = "scripts/ci/release-prepare.ps1";

    private const string ScriptPath = "scripts/Write-BuildFacts.ps1";

    // The release is std-release (pipeline standard std-v1.4, rollout step 12): pipeline.json release.prepare runs
    // scripts/ci/release-prepare.ps1 after the Build's packages are downloaded and before the image is built.
    [Test]
    public void PipelineConfig_WhenRead_RunsThePrepareHookBeforeTheImageBuild()
    {
        var config = RepositoryCheckout.Current.ReadText("pipeline.json");

        config.ShouldContain("\"prepare\": \"pwsh -NoProfile -File scripts/ci/release-prepare.ps1\"");
        config.ShouldContain("\"dockerfile\": \"Dockerfile\"");
        config.ShouldContain("\"name\": \"churchbulletin-nuget-packages\"");
    }

    [Test]
    public void PrepareHook_WhenRead_StampsTheFactsAfterExtractingTheUi()
    {
        var prepare = RepositoryCheckout.Current.ReadText(PreparePath);

        var extract = prepare.IndexOf("Copy-Item -Path (Join-Path $dll.DirectoryName '*') -Destination ./built", StringComparison.Ordinal);
        var stamp = prepare.IndexOf("& ./scripts/Write-BuildFacts.ps1", StringComparison.Ordinal);
        extract.ShouldBeGreaterThan(-1);
        stamp.ShouldBeGreaterThan(extract);
    }

    [Test]
    public void PrepareHook_WhenRead_WritesTheFactsIntoTheImageFolder()
    {
        var call = WriteBuildFactsCall();

        call.ShouldContain("-RunId $env:RUN_ID");
        // The image is built from ./built (Dockerfile: COPY /built/ /app): the file is written there, not into a zip.
        call.ShouldContain("-OutputPath 'built/build-facts.json'");
        call.ShouldNotContain("-Package");
    }

    [TestCase("DownloadArtifacts")]
    [TestCase("Version")]
    [TestCase("RunId")]
    [TestCase("BuiltAt")]
    [TestCase("OutputPath")]
    public void PrepareHook_WhenRead_CallsTheScriptWithAParameterItHas(string parameter)
    {
        var script = RepositoryCheckout.Current.ReadText(ScriptPath);

        WriteBuildFactsCall().ShouldContain($"-{parameter}");
        script.ShouldMatch($@"\[(string|switch)\]\${parameter}\b");
    }

    [TestCase("test-results-linux")]
    [TestCase("test-results-acceptance")]
    [TestCase("code-coverage-linux")]
    [TestCase("crap-metrics-linux")]
    [TestCase("qodana-report")]
    public void BuildWorkflow_WhenRead_UploadsTheArtifactTheScriptReads(string artifact)
    {
        var yaml = WorkflowFile.Read(RepositoryCheckout.Current, "build.yml").Text;
        var script = RepositoryCheckout.Current.ReadText(ScriptPath);

        yaml.ShouldContain($"name: {artifact}");
        script.ShouldContain($"'{artifact}'");
    }

    private static string WriteBuildFactsCall() =>
        RepositoryCheckout.Current.ReadText(PreparePath)
            .Split('\n')
            .Single(line => line.StartsWith("& ./scripts/Write-BuildFacts.ps1", StringComparison.Ordinal));
}
