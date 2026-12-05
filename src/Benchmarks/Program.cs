using BenchmarkDotNet.Running;

namespace ClearMeasure.Bootcamp.Benchmarks;

/// <summary>
/// Entry point. Discovers the benchmark classes in this assembly and runs them with the
/// command-line arguments (filter, job, exporters, artifacts).
/// </summary>
public class Program
{
    /// <summary>
    /// Runs the discovered benchmarks with the passed CLI arguments.
    /// </summary>
    public static void Main(string[] args)
    {
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}
