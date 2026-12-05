using System.Text.Json;

namespace ClearMeasure.Bootcamp.UnitTests.Smoke;

/// <summary>Loads <c>scripts/smoke/smoke-checks.json</c> from the repository root.</summary>
public static class SmokeChecksFile
{
    /// <summary>The repository root (the folder containing <c>src/ChurchBulletin.sln</c>).</summary>
    public static string RepoRoot => FindRepoRoot();

    /// <summary>Reads and deserializes the smoke checks file.</summary>
    public static List<SmokeCheck> Load()
    {
        var jsonPath = Path.Combine(RepoRoot, "scripts", "smoke", "smoke-checks.json");
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        return JsonSerializer.Deserialize<List<SmokeCheck>>(File.ReadAllText(jsonPath), options)!;
    }

    /// <summary>Walks up from the test assembly location to the folder containing <c>src/ChurchBulletin.sln</c>.</summary>
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (true)
        {
            if (File.Exists(Path.Combine(dir.FullName, "src", "ChurchBulletin.sln")))
            {
                return dir.FullName;
            }

            dir = dir.Parent!;
        }
    }
}
