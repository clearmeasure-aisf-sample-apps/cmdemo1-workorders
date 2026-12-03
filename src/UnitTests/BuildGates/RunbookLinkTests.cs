using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.BuildGates;

[TestFixture]
public class RunbookLinkTests
{
    private const string IndexPath = "docs/runbooks/README.md";

    public static string IndexDirectory =>
        Path.Combine(RepositoryCheckout.Current.Root, "docs", "runbooks");

    public static IReadOnlyList<string> RunbookFilePaths { get; } =
        Directory.EnumerateFiles(
                Path.Combine(RepositoryCheckout.Current.Root, "docs", "runbooks"))
            .Where(path => path.EndsWith(".md") && Path.GetFileName(path) is not ("README.md" or "game-day.md"))
            .ToList();

    public static IReadOnlyList<string> RunbookFileNames { get; } =
        RunbookFilePaths.Select(path => Path.GetFileName(path)!).ToList();

    public static IReadOnlyList<string> IndexRunbookLinks { get; } =
        RelativeLinks.Extract(RepositoryCheckout.Current.ReadText(IndexPath))
            .Where(IsRunbookTarget)
            .ToList();

    public static IReadOnlyList<string> IndexLinkNames { get; } =
        RelativeLinks.Extract(RepositoryCheckout.Current.ReadText(IndexPath))
            .Select(link => Path.GetFileName(link)!)
            .ToList();

    public static IReadOnlyList<RunbookFileLink> RunbookFileLinks { get; } =
        RunbookFilePaths
            .SelectMany(file => RelativeLinks.Extract(File.ReadAllText(file))
                .Where(IsRelativeFileLink)
                .Select(link => new RunbookFileLink(Path.GetDirectoryName(file)!, link)))
            .ToList();

    public sealed record RunbookFileLink(string Directory, string Link);

    [Test]
    public void ShouldContainRunbookLinks_WhenIndexIsRead()
    {
        RunbookFilePaths.ShouldNotBeEmpty();
        IndexRunbookLinks.ShouldNotBeEmpty();
    }

    [Test]
    public void ShouldExist_WhenRunbookLinkIsLinkedFromIndex([ValueSource(nameof(IndexRunbookLinks))] string link)
    {
        File.Exists(Path.GetFullPath(Path.Combine(IndexDirectory, link))).ShouldBeTrue();
    }

    [Test]
    public void ShouldBeLinkedFromIndex_WhenRunbookExists([ValueSource(nameof(RunbookFileNames))] string fileName)
    {
        IndexLinkNames.Contains(fileName).ShouldBeTrue();
    }

    [Test]
    public void ShouldHaveExactlyThreeNumberedSteps_WhenRunbookTriageSectionIsRead(
        [ValueSource(nameof(RunbookFilePaths))] string path)
    {
        var section = TriageSection.Extract(File.ReadAllText(path));
        section.ShouldNotBeNullOrEmpty();
        TriageSection.NumberedSteps(section!).ShouldBe(3);
    }

    [Test]
    public void ShouldResolveToExistingFiles_WhenRelativeLinkIsInRunbooks(
        [ValueSource(nameof(RunbookFileLinks))] RunbookFileLink fileLink)
    {
        File.Exists(Path.GetFullPath(Path.Combine(fileLink.Directory, fileLink.Link))).ShouldBeTrue();
    }

    private static bool IsRunbookTarget(string link)
    {
        return link.EndsWith(".md") && !link.StartsWith("../") && !link.StartsWith("docs/");
    }

    private static bool IsRelativeFileLink(string link)
    {
        return link.StartsWith("../") || link.EndsWith(".md") || link.StartsWith("docs/");
    }

    private static class TriageSection
    {
        public static string? Extract(string text)
        {
            var lines = text.Split('\n');
            var start = FindSectionStart(lines);

            return start < 0 ? null : string.Join('\n', lines[start..FindSectionEnd(lines, start)]);
        }

        public static int NumberedSteps(string section)
        {
            return section.Split('\n').Count(line => IsNumbered(line.TrimStart()));
        }

        private static int FindSectionStart(string[] lines)
        {
            var start = Array.FindIndex(lines, line => line.Trim() == "## Triage");

            return start < 0 ? -1 : start + 1;
        }

        private static int FindSectionEnd(string[] lines, int start)
        {
            var end = Array.FindIndex(lines, start, line => line.StartsWith("## "));

            return end < 0 ? lines.Length : end;
        }

        private static bool IsNumbered(string trimmed)
        {
            var digits = CountDigits(trimmed);

            return digits > 0 && digits < trimmed.Length - 1
                && trimmed[digits] == '.'
                && trimmed[digits + 1] == ' ';
        }

        private static int CountDigits(string trimmed)
        {
            var count = 0;

            while (count < trimmed.Length && trimmed[count] >= '1' && trimmed[count] <= '9')
            {
                count++;
            }

            return count;
        }
    }

    private static class RelativeLinks
    {
        public static List<string> Extract(string text)
        {
            var links = new List<string>();

            foreach (var line in text.Split('\n'))
            {
                var open = line.IndexOf("](", StringComparison.Ordinal);
                if (open < 0)
                {
                    continue;
                }

                var start = open + 2;
                var end = line.IndexOf(')', start);
                if (end < 0 || end <= start)
                {
                    continue;
                }

                var target = line[start..end];
                if (IsRelativeFileLink(target))
                {
                    links.Add(target);
                }
            }

            return links;
        }
    }
}
