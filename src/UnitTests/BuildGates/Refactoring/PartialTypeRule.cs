using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ClearMeasure.Bootcamp.UnitTests.BuildGates.Refactoring;

/// <summary>
/// Flags <c>partial</c> types, the move that spreads one oversized class over several files. A UI code-behind
/// (<c>X.razor.cs</c> / <c>X.xaml.cs</c> next to <c>X.razor</c> / <c>X.xaml</c>, declaring <c>X</c>), an MVUX
/// reactive model record, and a type a source generator needs to be partial are not violations.
/// </summary>
public sealed class PartialTypeRule : IStructureRule
{
    private static readonly string[] CodeBehindSuffixes = [".razor.cs", ".xaml.cs"];

    private static readonly string[] SourceGeneratorAttributes = ["GeneratedRegex", "LoggerMessage", "JsonSerializable", "JSImport"];

    private static readonly string[] MvuxFeedTypes = ["IFeed", "IListFeed", "IState", "IListState"];

    public string BaselineFileName => "partial-types.txt";

    public string Guidance =>
        "A partial type hides a Large Class instead of fixing it. Extract the concept into its own class instead.";

    public IEnumerable<StructureViolation> FindViolations(SourceSet sources) =>
        sources.Files
            .SelectMany(file => file.TypeDeclarations
                .OfType<TypeDeclarationSyntax>()
                .Where(type => type.Modifiers.Any(SyntaxKind.PartialKeyword))
                .Where(type => !IsMarkupCodeBehind(file, type, sources)
                               && !IsRequiredBySourceGenerator(type)
                               && !IsMvuxReactiveModel(type))
                .Select(file.ViolationAt))
            .Distinct();

    private static bool IsMarkupCodeBehind(SourceFile file, TypeDeclarationSyntax type, SourceSet sources)
    {
        if (type.Parent is TypeDeclarationSyntax)
        {
            return false;
        }

        foreach (var suffix in CodeBehindSuffixes)
        {
            if (!file.RelativePath.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var markupPath = file.RelativePath[..^".cs".Length];
            var componentName = Path.GetFileName(file.RelativePath[..^suffix.Length]);
            return sources.RazorComponents.Contains(markupPath)
                   && string.Equals(componentName, type.Identifier.Text, StringComparison.Ordinal);
        }

        return false;
    }

    private static bool IsMvuxReactiveModel(TypeDeclarationSyntax type) =>
        type is RecordDeclarationSyntax
        && type.Members.OfType<PropertyDeclarationSyntax>()
            .Any(prop => prop.Type is GenericNameSyntax generic
                         && MvuxFeedTypes.Contains(generic.Identifier.ValueText, StringComparer.Ordinal));

    private static bool IsRequiredBySourceGenerator(TypeDeclarationSyntax type) =>
        HasGeneratorAttribute(type.AttributeLists)
        || type.Members.Any(member =>
            member.Modifiers.Any(SyntaxKind.PartialKeyword) && HasGeneratorAttribute(member.AttributeLists));

    private static bool HasGeneratorAttribute(SyntaxList<AttributeListSyntax> attributeLists) =>
        attributeLists
            .SelectMany(list => list.Attributes)
            .Select(attribute => AttributeName(attribute.Name))
            .Any(name => SourceGeneratorAttributes.Contains(name, StringComparer.Ordinal));

    private static string AttributeName(NameSyntax name)
    {
        var simple = name is QualifiedNameSyntax qualified ? qualified.Right.Identifier.Text : name.ToString();
        return simple.EndsWith("Attribute", StringComparison.Ordinal) ? simple[..^"Attribute".Length] : simple;
    }
}
