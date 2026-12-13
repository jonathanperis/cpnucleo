using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Architecture.Tests;

public class WebApiEndpointSourceTests
{
    private static readonly string[] CancellationTokenNames = ["cancellationToken", "ct", "token"];

    [Theory]
    [InlineData("src/WebApi")]
    [InlineData("src/IdentityApi")]
    public void Api_Response_Dtos_Should_Not_Use_Required_Members(string hostPath)
    {
        var files = ModelSourceFiles(hostPath);
        files.Should().NotBeEmpty();

        var offenders = files
            .SelectMany(file => ParseTypes(file.Text)
                .Where(type => type.Identifier.ValueText == "Response" || type.Identifier.ValueText.EndsWith("Response", StringComparison.Ordinal))
                .SelectMany(type => RequiredMembers(type).Select(member => $"{file.RelativePath}:{member}")))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        offenders.Should().BeEmpty("FastEndpoints creates response DTOs reflectively before handlers assign properties, and required response members make that instantiation fail at runtime");
    }

    [Theory]
    [InlineData("src/WebApi")]
    [InlineData("src/IdentityApi")]
    public void Api_Request_Dtos_Should_Not_Use_Required_Members(string hostPath)
    {
        var files = ModelSourceFiles(hostPath);
        files.Should().NotBeEmpty();

        var offenders = files
            .SelectMany(file => ParseTypes(file.Text)
                .Where(type => type.Identifier.ValueText == "Request" || type.Identifier.ValueText.EndsWith("Request", StringComparison.Ordinal))
                .SelectMany(type => RequiredMembers(type).Select(member => $"{file.RelativePath}:{member}")))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        offenders.Should().BeEmpty("a missing required member makes System.Text.Json reject the body before validation, so clients get a serializer message naming internal types instead of the field error from the validator");
    }

    [Fact]
    public void WebApi_Endpoints_Should_Not_Pass_CancellationToken_As_FindAsync_Key()
    {
        var endpointFiles = Directory.GetFiles(
            RepoPaths.Path("src/WebApi/Endpoints"),
            "*.cs",
            SearchOption.AllDirectories);

        var offenders = new List<string>();
        foreach (var path in endpointFiles)
        {
            var root = CSharpSyntaxTree.ParseText(File.ReadAllText(path)).GetRoot();
            foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                var methodName = invocation.Expression switch
                {
                    MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText,
                    IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
                    _ => null
                };
                if (methodName != "FindAsync" || invocation.ArgumentList.Arguments.Count == 0)
                    continue;

                var firstArg = invocation.ArgumentList.Arguments[0].Expression;
                IEnumerable<ExpressionSyntax> keyExpressions = firstArg switch
                {
                    CollectionExpressionSyntax collection => collection.Elements.OfType<ExpressionElementSyntax>().Select(e => e.Expression),
                    ImplicitArrayCreationExpressionSyntax implicitArray => implicitArray.Initializer.Expressions,
                    ArrayCreationExpressionSyntax array when array.Initializer is not null => array.Initializer.Expressions,
                    _ => []
                };

                var hasCancellationToken = keyExpressions.Any(expr =>
                    expr is IdentifierNameSyntax id && CancellationTokenNames.Contains(id.Identifier.ValueText, StringComparer.OrdinalIgnoreCase));
                if (hasCancellationToken)
                {
                    var line = invocation.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    offenders.Add($"{Path.GetRelativePath(RepoPaths.Root, path)}:{line}");
                }
            }
        }

        offenders.OrderBy(x => x, StringComparer.Ordinal).Should().BeEmpty(
            "EF Core FindAsync key arrays must contain only entity key values; the cancellation token belongs only in the named cancellationToken argument");
    }

    private static (string RelativePath, string Text)[] ModelSourceFiles(string hostPath)
    {
        var directories = new[] { RepoPaths.Path(Path.Join(hostPath, "Endpoints")), RepoPaths.Path(Path.Join(hostPath, "Common", "Models")) }
            .Where(Directory.Exists);

        return directories
            .SelectMany(directory => Directory.GetFiles(directory, "*.cs", SearchOption.AllDirectories))
            .Select(path => (Path.GetRelativePath(RepoPaths.Root, path), File.ReadAllText(path)))
            .ToArray();
    }

    private static IEnumerable<TypeDeclarationSyntax> ParseTypes(string source) =>
        CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>();

    private static IEnumerable<string> RequiredMembers(TypeDeclarationSyntax type)
    {
        foreach (var prop in type.Members.OfType<PropertyDeclarationSyntax>())
        {
            if (prop.Modifiers.Any(m => m.IsKind(SyntaxKind.RequiredKeyword)))
                yield return $"{type.Identifier.ValueText}.{prop.Identifier.ValueText}";
        }

        foreach (var field in type.Members.OfType<FieldDeclarationSyntax>())
        {
            if (field.Modifiers.Any(m => m.IsKind(SyntaxKind.RequiredKeyword)))
            {
                foreach (var variable in field.Declaration.Variables)
                    yield return $"{type.Identifier.ValueText}.{variable.Identifier.ValueText}";
            }
        }
    }
}
