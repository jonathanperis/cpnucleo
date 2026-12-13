using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Architecture.Tests;

public class DapperRepositorySourceTests
{
    private static readonly string[] ForbiddenBareEnvelopeSenders =
    [
        "NotFoundAsync",
        "ConflictAsync",
        "ForbiddenAsync",
        "UnauthorizedAsync"
    ];

    [Fact]
    public void ProjectRepository_ShouldEnforceSqlAndCanonicalSortingInvariants()
    {
        var source = RepoPaths.Read("src/Infrastructure/Repositories/ProjectRepository.cs");
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();

        var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
            .ToDictionary(method => method.Identifier.ValueText, StringComparer.Ordinal);

        methods.Should().ContainKeys("GetAllAsync", "UpdateCoreAsync", "ValidateSortColumn", "ExistsAsync");

        var updateSql = methods["UpdateCoreAsync"].ToFullString();
        var setClauses = Regex.Matches(updateSql, @"SET\s+(?<set>[\s\S]*?)\s+WHERE\s+")
            .Select(match => match.Groups["set"].Value)
            .ToArray();
        setClauses.Should().NotBeEmpty("ProjectRepository must execute parameterized SET ... WHERE updates");
        foreach (var setClause in setClauses)
        {
            foreach (var immutable in new[] { "\"Id\" =", "\"CreatedAt\" =", "\"Active\" =", "\"DeletedAt\" =" })
                setClause.Should().NotContain(immutable, $"ProjectRepository updates must never write {immutable}");
            setClause.Should().Contain("\"UpdatedAt\" = GREATEST(@UpdatedAt", "ProjectRepository updates must keep timestamps monotonic");
        }

        updateSql.Should().Contain("FOR UPDATE", "ProjectRepository updates must lock the active visible row inside a transaction");
        updateSql.Should().Contain("EnsureCanWriteAsync", "ProjectRepository updates must authorize writes inside the transaction");

        var listSql = methods["GetAllAsync"].ToFullString();
        listSql.Should().Contain("ValidateSortColumn(pagination.SortColumn)");
        listSql.Should().Contain("ORDER BY \"{validSortColumn}\" {validSortOrder}, \"Id\" ASC");
        listSql.Should().Contain("@Search");
        listSql.Should().Contain("@Ids");
        listSql.Should().Contain("@OrganizationId");
        listSql.Should().Contain("@Offset");
        listSql.Should().Contain("@PageSize");
        listSql.Should().NotContain("{pagination.", "pagination values must stay parameterized, never interpolated into SQL");

        var validateSort = methods["ValidateSortColumn"].ToFullString();
        validateSort.Should().Contain("CachedPropertyNames.Value.TryGetValue");
    }

    [Fact]
    public void DapperRepositorySource_ShouldKeepCredentialColumnsUnsortable()
    {
        var source = RepoPaths.Read("src/Infrastructure/Repositories/DapperRepository.cs");
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();

        var unsortableField = root.DescendantNodes().OfType<FieldDeclarationSyntax>()
            .SingleOrDefault(field => field.Declaration.Variables.Any(variable => variable.Identifier.ValueText == "UnsortableColumns"));
        unsortableField.Should().NotBeNull("DapperRepository<T> must declare UnsortableColumns");

        var fieldText = unsortableField!.ToFullString();
        fieldText.Should().Contain("\"Password\"");
        fieldText.Should().Contain("\"Salt\"");

        var validateSort = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Single(method => method.Identifier.ValueText == "ValidateSortColumn")
            .ToFullString();
        validateSort.Should().Contain("UnsortableColumns.Contains", "ValidateSortColumn must exclude UnsortableColumns");
    }

    [Theory]
    [InlineData("src/WebApi")]
    [InlineData("src/IdentityApi")]
    public void ApiHosts_ShouldUseEnvelopeSendersInsteadOfBareFastEndpointsErrorHelpers(string hostDirectory)
    {
        var files = Directory.EnumerateFiles(RepoPaths.Path(hostDirectory), "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsBuildArtifact(path))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        var offenders = new List<string>();
        foreach (var path in files)
        {
            var root = CSharpSyntaxTree.ParseText(File.ReadAllText(path)).GetRoot();
            foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>()
                .Where(inv => inv.Expression is MemberAccessExpressionSyntax
                {
                    Expression: IdentifierNameSyntax { Identifier.ValueText: "Send" },
                    Name.Identifier.ValueText: var methodName
                } && ForbiddenBareEnvelopeSenders.Contains(methodName, StringComparer.Ordinal)))
            {
                var methodName = ((MemberAccessExpressionSyntax)invocation.Expression).Name.Identifier.ValueText;
                var line = invocation.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                offenders.Add($"{Path.GetRelativePath(RepoPaths.Root, path)}:{line} Send.{methodName}(...)");
            }
        }

        offenders.Should().BeEmpty("all HTTP error responses must go through Send.*EnvelopeAsync to preserve the ApiErrorResponse contract");
    }

    private static bool IsBuildArtifact(string path) =>
        Path.GetRelativePath(RepoPaths.Root, path)
            .Split(Path.DirectorySeparatorChar)
            .Any(segment => segment is "bin" or "obj" || segment.StartsWith('.'));
}
