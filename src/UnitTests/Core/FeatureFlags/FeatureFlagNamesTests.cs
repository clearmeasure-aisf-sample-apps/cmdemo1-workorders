using System.Reflection;
using System.Text.RegularExpressions;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.FeatureFlags;

[TestFixture]
public partial class FeatureFlagNamesTests
{
    private static readonly Regex KebabCase = KebabCaseRegex();

    [TestCaseSource(nameof(DeclaredConstants))]
    public void Constant_Should_BeKebabCaseAndInCatalog(string name, string key)
    {
        KebabCase.IsMatch(key).ShouldBeTrue($"{name} value '{key}' must be kebab-case");
        FeatureFlagNames.All.ShouldContain(key);
    }

    [Test]
    public void All_Should_ContainEveryDeclaredConstantWithoutDuplicates()
    {
        var keys = DeclaredConstants().Select(item => (string)item.Arguments[1]!).ToArray();

        FeatureFlagNames.All.Count.ShouldBe(keys.Length);
        FeatureFlagNames.All.ShouldBe(keys, ignoreOrder: true);
        FeatureFlagNames.All.Distinct(StringComparer.Ordinal).Count().ShouldBe(FeatureFlagNames.All.Count);
    }

    private static IEnumerable<TestCaseData> DeclaredConstants() =>
        typeof(FeatureFlagNames)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field is { IsLiteral: true, IsInitOnly: false } && field.FieldType == typeof(string))
            .Select(field => new TestCaseData(field.Name, (string)field.GetRawConstantValue()!)
                .SetName($"Constant_{field.Name}_Should_BeKebabCaseAndInCatalog"));

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.Compiled)]
    private static partial Regex KebabCaseRegex();
}
