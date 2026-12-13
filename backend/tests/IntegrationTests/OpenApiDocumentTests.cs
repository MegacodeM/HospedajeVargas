using Microsoft.OpenApi;
using System.Text.Json;
using Xunit;

namespace Hv.IntegrationTests;

public sealed class OpenApiDocumentTests
{
    [Fact]
    public void Versioned_document_is_parseable_and_passes_openapi_validation()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "docs", "api", "openapi.json"))) root = root.Parent;
        Assert.NotNull(root);
        var json = File.ReadAllText(Path.Combine(root.FullName, "docs", "api", "openapi.json"));
        var result = OpenApiDocument.Parse(json, "json", null);
        Assert.NotNull(result);
        Assert.NotNull(result.Diagnostic);
        Assert.Empty(result.Diagnostic.Errors);
        Assert.NotNull(result.Document);
        var errors = result.Document.Validate(ValidationRuleSet.GetDefaultRuleSet());
        Assert.True(!errors.Any(), string.Join(Environment.NewLine, errors.Select(e => e.ToString())));
    }

    [Fact]
    public void Versioned_document_preserves_special_wire_contracts()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "docs", "api", "openapi.json"))) root = root.Parent;
        Assert.NotNull(root);
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(root.FullName, "docs", "api", "openapi.json")));
        var doc = json.RootElement;
        var schemas = doc.GetProperty("components").GetProperty("schemas");
        var update = schemas.GetProperty("UpdateUser").GetProperty("required").EnumerateArray().Select(v => v.GetString()!).ToArray();
        Assert.Equal(["version"], update);
        Assert.Equal(0, schemas.GetProperty("PublicWebsiteResponse").GetProperty("properties").GetProperty("gallery").GetProperty("maxItems").GetInt32());
        var paths = doc.GetProperty("paths");
        var logout = paths.GetProperty("/api/v1/auth/logout").GetProperty("post").GetProperty("responses").GetProperty("204");
        Assert.False(logout.TryGetProperty("content", out _));
        var upload = paths.GetProperty("/api/v1/admin/rooms/{id}/photo").GetProperty("put").GetProperty("requestBody").GetProperty("content");
        Assert.True(upload.TryGetProperty("multipart/form-data", out _));
        var patch = paths.GetProperty("/api/v1/admin/rooms/{id}").GetProperty("patch").GetProperty("requestBody").GetProperty("content").GetProperty("application/json").GetProperty("schema");
        Assert.Equal("#/components/schemas/UpdateRoom", patch.GetProperty("$ref").GetString());
        var candidates = paths.GetProperty("/api/v1/operations/housekeeping-candidates").GetProperty("get");
        Assert.Contains(candidates.GetProperty("parameters").EnumerateArray(), p => p.GetProperty("name").GetString() == "pageSize");
        Assert.True(candidates.GetProperty("responses").TryGetProperty("403", out _));
    }
}
