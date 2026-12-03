using System.Diagnostics;
using System.Text;
using ClearMeasure.Bootcamp.Core.Import;
using ClearMeasure.Bootcamp.UI.Server;
using ClearMeasure.Bootcamp.UI.Server.BuildFacts;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Fuzz;

/// <summary>
/// Fuzzing contract: for ANY input, each parser returns normally (a result, an error inside the
/// result, or null) — never an unexpected exception (no IndexOutOfRange, NullReference,
/// InvalidOperation, OutOfMemory, StackOverflow) and never a hang (over 2 s per input).
/// </summary>
[TestFixture]
[Category("Fuzz")]
public class ParserFuzzTests
{
    /// <summary>The CSV parser must survive any mutated upload text without throwing.</summary>
    [Test]
    public void ShouldNeverThrowUnexpectedException_WhenFuzzingCsvParser()
    {
        var failures = FuzzRunner.Run(FuzzCorpus.Csv, CsvParse, FuzzConfig.Iterations, FuzzConfig.Seed);
        failures.ShouldBeEmpty();
    }

    /// <summary>ApiPath.Parse must survive any mutated request path without throwing.</summary>
    [Test]
    public void ShouldNeverThrowUnexpectedException_WhenFuzzingApiPath()
    {
        var failures = FuzzRunner.Run(FuzzCorpus.ApiPaths, path => ApiPath.Parse(path), FuzzConfig.Iterations, FuzzConfig.Seed);
        failures.ShouldBeEmpty();
    }

    /// <summary>BuildFactsDocument.Parse must survive any mutated JSON text without throwing.</summary>
    [Test]
    public void ShouldNeverThrowUnexpectedException_WhenFuzzingBuildFacts()
    {
        var failures = FuzzRunner.Run(FuzzCorpus.BuildFacts, json => BuildFactsDocument.Parse(json), FuzzConfig.Iterations, FuzzConfig.Seed);
        failures.ShouldBeEmpty();
    }

    /// <summary>Regression: a lone surrogate in JSON text used to throw ArgumentException from JsonNode.Parse.</summary>
    [Test]
    [TestCase("\ud800")]
    [TestCase("\ud801")]
    [TestCase("{}\ud800")]
    public void ShouldReturnNull_WhenBuildFactsJsonContainsLoneSurrogate(string json) =>
        BuildFactsDocument.Parse(json).ShouldBeNull();

    /// <summary>Parses a mutated string through the bulk-import CSV parser (the fuzz target).</summary>
    private static void CsvParse(string input) =>
        WorkOrderBulkImportCsvParser.Parse(new MemoryStream(Encoding.UTF8.GetBytes(input)));
}

/// <summary>
/// Reads the fuzz configuration from the environment: <c>FUZZ_ITERATIONS</c> (default 5000) and
/// <c>FUZZ_SEED</c> (default 42). The seed is printed by <see cref="FuzzRunner.Run"/> so a
/// failure can be reproduced with the same seed and iteration count.
/// </summary>
internal static class FuzzConfig
{
    /// <summary>The number of mutated inputs per target (<c>FUZZ_ITERATIONS</c>, default 5000).</summary>
    public static int Iterations => EnvInt("FUZZ_ITERATIONS", 5000);

    /// <summary>The fixed random seed (<c>FUZZ_SEED</c>, default 42).</summary>
    public static int Seed => EnvInt("FUZZ_SEED", 42);

    private static int EnvInt(string name, int fallback)
    {
        var raw = Environment.GetEnvironmentVariable(name);
        return int.TryParse(raw, out var value) ? value : fallback;
    }
}

/// <summary>
/// Runs a fuzz campaign: mutates the seed corpus with a fixed-seed <see cref="Random"/>, feeds each
/// input to <paramref name="parse"/>, and collects any unexpected exception (with the input, escaped
/// and truncated to 200 chars) or any input taking over 2 s. An empty result means the contract held.
/// </summary>
internal static class FuzzRunner
{
    private const int MaxInputDisplayLength = 200;
    private static readonly TimeSpan PerInputBudget = TimeSpan.FromSeconds(2);

    /// <summary>Runs the campaign and returns one message per failure (empty when all inputs behaved).</summary>
    public static List<string> Run(string[] seeds, Action<string> parse, int iterations, int seed)
    {
        Console.WriteLine($"fuzz: seed={seed} iterations={iterations}");
        var failures = new List<string>();
        var rng = new Random(seed);
        foreach (var input in MutationFuzzer.Mutate(seeds, rng, iterations))
        {
            failures.Add(Collect(parse, input));
        }

        return failures.Where(m => m.Length > 0).ToList();
    }

    /// <summary>Feeds one input to the parser and returns a failure message, or an empty string when clean.</summary>
    private static string Collect(Action<string> parse, string input)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            parse(input);
        }
        catch (Exception ex)
        {
            return $"{ex.GetType().Name}({ex.Message}): {Describe(input)}";
        }
        finally
        {
            stopwatch.Stop();
        }

        return stopwatch.Elapsed > PerInputBudget ? $"timeout(>{PerInputBudget.TotalSeconds:0}s): {Describe(input)}" : string.Empty;
    }

    /// <summary>Renders an input for failure messages: escaped, truncated to 200 chars.</summary>
    private static string Describe(string input)
    {
        var shortInput = input.Length <= MaxInputDisplayLength ? input : input[..MaxInputDisplayLength] + "...";
        return "\"" + shortInput.Replace("\\", "\\\\").Replace("\"", "\\\"")
            .Replace("\n", "\\n").Replace("\r", "\\r").Replace("\0", "\\0") + "\"";
    }
}
