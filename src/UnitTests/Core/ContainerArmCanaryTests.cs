using System;
using System.IO;
using System.Text.Json.Nodes;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core;

[TestFixture]
public class ContainerArmCanaryTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir.Parent is not null)
        {
            var next = dir.Parent;
            if (File.Exists(Path.Combine(next.FullName, "src", "ChurchBulletin.sln")))
            {
                return next.FullName;
            }
            dir = next;
        }
        throw new InvalidOperationException("repo root not found");
    }

    private static JsonNode LoadArmJson()
    {
        var path = Path.Combine(FindRepoRoot(), "src", "Core", "ContainerARM.json");
        return JsonNode.Parse(File.ReadAllText(path))!;
    }

    [Test]
    public void CanaryWeightParameter_Should_ExistWithExpectedBounds()
    {
        var canary = LoadArmJson()!["parameters"]!["canaryWeight"]!;
        canary!["defaultValue"]!.GetValue<int>().ShouldBe(0);
        canary!["minValue"]!.GetValue<int>().ShouldBe(0);
        canary!["maxValue"]!.GetValue<int>().ShouldBe(100);
        canary!["type"]!.GetValue<string>().ShouldBe("int");
    }

    [Test]
    public void ActiveRevisionsMode_And_Traffic_Should_ReferenceCanaryWeight()
    {
        var props = LoadArmJson()!["resources"]![0]!["properties"]!;
        var configuration = props!["configuration"]!;
        configuration!["activeRevisionsMode"]!.GetValue<string>().ShouldContain("parameters('canaryWeight')");
        configuration!["ingress"]!["traffic"]!.GetValue<string>().ShouldContain("parameters('canaryWeight')");
    }

    [Test]
    public void ContainerArmTemplate_Should_ParseAsJson()
    {
        LoadArmJson()!.AsObject()!.ShouldNotBeNull();
    }

    [Test]
    public void SetCanaryTrafficScript_Should_ExistAndContainExpectedCommands()
    {
        var scriptPath = Path.Combine(FindRepoRoot(), "scripts", "canary", "Set-CanaryTraffic.ps1");
        File.Exists(scriptPath).ShouldBeTrue();
        var text = File.ReadAllText(scriptPath);
        text.ShouldContain("ingress traffic set");
        text.ShouldContain("-WhatIf");
    }
}
