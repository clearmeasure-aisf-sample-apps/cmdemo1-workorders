using System.Reflection;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model.StateCommands;

/// <summary>
/// Conformance test between the TLA+ model (docs/verification/formal/transitions.json) and the
/// C# state commands in src/Core/Model/StateCommands. Every non-abstract StateCommandBase subclass
/// must appear in transitions.json with the correct from/to, and vice versa.
/// </summary>
public class LifecycleModelConformanceTests
{
    private static readonly string RepoRoot = FindRepoRoot();

    [Test]
    public void ShouldMatchTransitionsJson_Exactly_WhenReflectingOverStateCommands()
    {
        var jsonPath = Path.Combine(RepoRoot, "docs", "verification", "formal", "transitions.json");
        var jsonTransitions = LoadTransitions(jsonPath);
        var codeTransitions = ReflectTransitions();
        codeTransitions.ShouldBeEquivalentTo(jsonTransitions);
    }

    [Test]
    public void ShouldFailWithUpdateSpecMessage_WhenNewStateCommandLacksModelEntry()
    {
        var jsonPath = Path.Combine(RepoRoot, "docs", "verification", "formal", "transitions.json");
        var jsonTransitions = LoadTransitions(jsonPath);
        var codeTransitions = ReflectTransitions();
        var missing = codeTransitions.Except(jsonTransitions, TransitionComparer.Instance).ToList();
        var missingMessage = "New state command(s) without a TLA+ model update found: " +
            string.Join(", ", missing.Select(t => t.ToString())) +
            ". Update docs/verification/formal/WorkOrderLifecycle.tla and transitions.json.";
        missing.Count.ShouldBe(0, missingMessage);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "src", "ChurchBulletin.sln")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Could not find repo root containing src/ChurchBulletin.sln");
    }

    private static readonly System.Text.Json.JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static List<Transition> LoadTransitions(string path)
    {
        var json = File.ReadAllText(path);
        var entries = System.Text.Json.JsonSerializer.Deserialize<List<Transition>>(json, JsonOpts)
            ?? throw new InvalidOperationException("transitions.json deserialized to null");
        return entries
            .OrderBy(t => t.Command, StringComparer.Ordinal)
            .ThenBy(t => t.From, StringComparer.Ordinal)
            .ThenBy(t => t.To, StringComparer.Ordinal)
            .ToList();
    }

    private static List<Transition> ReflectTransitions()
    {
        var coreAssembly = typeof(WorkOrderStatus).Assembly;
        var baseType = typeof(StateCommandBase);
        var commands = coreAssembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t != baseType && baseType.IsAssignableFrom(t))
            .Select(BuildTransition)
            .Where(t => t is not null)
            .Select(t => t!)
            .OrderBy(t => t.Command, StringComparer.Ordinal)
            .ThenBy(t => t.From, StringComparer.Ordinal)
            .ThenBy(t => t.To, StringComparer.Ordinal)
            .ToList();
        return commands;
    }

    private static Transition? BuildTransition(Type commandType)
    {
        var ctor = commandType.GetConstructor(BindingFlags.Public | BindingFlags.Instance, null,
            [typeof(WorkOrder), typeof(Employee)], null);
        if (ctor is null)
        {
            return null;
        }

        var workOrder = ObjectMother.DraftWorkOrder(ObjectMother.Creator());
        var currentUser = ObjectMother.Creator();
        var instance = ctor.Invoke([workOrder, currentUser]);
        var command = (StateCommandBase)instance;
        var beginStatus = command.GetBeginStatus();
        var endStatusMethod = commandType.GetMethod("GetEndStatus",
            BindingFlags.NonPublic | BindingFlags.Instance);
        var endStatus = endStatusMethod?.Invoke(instance, null) as WorkOrderStatus
            ?? throw new InvalidOperationException($"{commandType.Name} has no accessible GetEndStatus method");

        return new Transition
        {
            Command = commandType.Name,
            From = beginStatus.Key,
            To = endStatus.Key
        };
    }

    private sealed record Transition
    {
        public string Command { get; init; } = "";
        public string From { get; init; } = "";
        public string To { get; init; } = "";
        public override string ToString() => $"{Command} ({From} -> {To})";
    }

    private sealed class TransitionComparer : IEqualityComparer<Transition>
    {
        public static readonly TransitionComparer Instance = new();
        public bool Equals(Transition? x, Transition? y) =>
            x is not null && y is not null
            && x.Command == y.Command
            && x.From == y.From
            && x.To == y.To;
        public int GetHashCode(Transition obj) => HashCode.Combine(obj.Command, obj.From, obj.To);
    }
}
