using System.Reflection;
using NetArchTest.Rules;
using Xunit;
using System.Xml.Linq;
namespace Hv.ArchitectureTests;
public class ModuleBoundariesTests
{
    private static readonly string[] Modules = ["Identity", "Rooms", "Reservations", "Billing", "Notifications", "Reporting", "Website"];
    [Fact] public void Reservations_obeys_layer_boundaries()
    {
        var types=Types.InAssembly(Assembly.Load("Hv.Reservations"));
        Assert.True(types.That().ResideInNamespace("Hv.Reservations.Presentation").ShouldNot().HaveDependencyOnAny("Hv.Reservations.Application","Hv.Reservations.Domain","Hv.Reservations.Infrastructure","Microsoft.EntityFrameworkCore","Npgsql").GetResult().IsSuccessful);
        Assert.True(types.That().ResideInNamespace("Hv.Reservations.Application").ShouldNot().HaveDependencyOnAny("Hv.Reservations.Infrastructure","Hv.Reservations.Presentation","Microsoft.EntityFrameworkCore","Npgsql").GetResult().IsSuccessful);
    }
    [Fact] public void Billing_pricing_obeys_layer_boundaries()
    {
        var types=Types.InAssembly(Assembly.Load("Hv.Billing"));
        Assert.True(types.That().ResideInNamespace("Hv.Billing.Presentation").ShouldNot().HaveDependencyOnAny("Hv.Billing.Application","Hv.Billing.Domain","Hv.Billing.Infrastructure","Microsoft.EntityFrameworkCore","Npgsql").GetResult().IsSuccessful);
        Assert.True(types.That().ResideInNamespace("Hv.Billing.Application").ShouldNot().HaveDependencyOnAny("Hv.Billing.Infrastructure","Hv.Billing.Presentation","Microsoft.EntityFrameworkCore","Npgsql").GetResult().IsSuccessful);
    }
    [Fact] public void Website_content_obeys_layer_boundaries()
    {
        var types=Types.InAssembly(Assembly.Load("Hv.Website"));
        Assert.True(types.That().ResideInNamespace("Hv.Website.Presentation").ShouldNot().HaveDependencyOnAny(
            "Hv.Website.Infrastructure","Hv.Website.Application","Hv.Website.Domain","Microsoft.EntityFrameworkCore","Npgsql","SkiaSharp").GetResult().IsSuccessful);
        Assert.True(types.That().ResideInNamespace("Hv.Website.Application").ShouldNot().HaveDependencyOnAny(
            "Hv.Website.Infrastructure","Hv.Website.Presentation","Microsoft.EntityFrameworkCore","Npgsql","SkiaSharp").GetResult().IsSuccessful);
        Assert.True(types.That().ResideInNamespace("Hv.Website.Domain").ShouldNot().HaveDependencyOnAny(
            "Hv.Website.Application","Hv.Website.Infrastructure","Microsoft.AspNetCore","Npgsql","SkiaSharp").GetResult().IsSuccessful);
    }
    [Fact] public void Rooms_inventory_obeys_module_layers()
    {
        var rooms = Types.InAssembly(Assembly.Load("Hv.Rooms"));
        Assert.True(rooms.That().ResideInNamespace("Hv.Rooms.Presentation").ShouldNot()
            .HaveDependencyOnAny("Hv.Rooms.Domain","Hv.Rooms.Infrastructure","Hv.Rooms.Application","Microsoft.EntityFrameworkCore","Npgsql").GetResult().IsSuccessful);
        Assert.True(rooms.That().ResideInNamespace("Hv.Rooms.Application").ShouldNot()
            .HaveDependencyOnAny("Hv.Rooms.Infrastructure","Hv.Rooms.Presentation","Microsoft.EntityFrameworkCore","Npgsql").GetResult().IsSuccessful);
        Assert.True(rooms.That().ResideInNamespace("Hv.Rooms.Domain").ShouldNot()
            .HaveDependencyOnAny("Hv.Rooms.Application","Hv.Rooms.Infrastructure","Microsoft.EntityFrameworkCore","Microsoft.AspNetCore","Npgsql").GetResult().IsSuccessful);
    }
    [Fact] public void Identity_presentation_and_authentication_application_respect_layer_boundaries()
    {
        var assembly = Assembly.Load("Hv.Identity");
        var presentation = Types.InAssembly(assembly).That().ResideInNamespace("Hv.Identity.Presentation")
            .ShouldNot().HaveDependencyOnAny("Hv.Identity.Infrastructure", "Hv.Identity.Application", "Hv.Identity.Domain", "Microsoft.EntityFrameworkCore", "Npgsql").GetResult();
        Assert.True(presentation.IsSuccessful);
        var application = Types.InAssembly(assembly).That().ResideInNamespace("Hv.Identity.Application")
            .ShouldNot().HaveDependencyOnAny("Hv.Identity.Infrastructure", "Microsoft.EntityFrameworkCore", "Npgsql", "Microsoft.AspNetCore.Http").GetResult();
        Assert.True(application.IsSuccessful);
    }
    [Fact] public void Host_security_endpoints_do_not_access_module_contexts_directly()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src", "Modules"))) root = root.Parent;
        Assert.NotNull(root);
        var host = Path.Combine(root!.FullName, "src", "HospedajeVargas.Api");
        var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        var apiAssembly = Assembly.LoadFrom(Path.Combine(host, "bin", configuration, "net10.0", "HospedajeVargas.Api.dll"));
        var result = Types.InAssembly(apiAssembly).That().ResideInNamespace("HospedajeVargas.Api.Security")
            .ShouldNot().HaveDependencyOnAny("Hv.Identity.Infrastructure", "Hv.Reporting.Infrastructure").GetResult();
        Assert.True(result.IsSuccessful);
        foreach (var file in Directory.GetFiles(host, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(host, file).Replace('\\', '/');
            if (relative == "Program.cs" || relative == "Orchestration/AuthenticationInfrastructure.cs" ||
                relative.StartsWith("MigrationRunner/", StringComparison.Ordinal) || relative.StartsWith("Jobs/", StringComparison.Ordinal) ||
                relative.StartsWith("obj/", StringComparison.Ordinal) || relative.StartsWith("bin/", StringComparison.Ordinal)) continue;
            var source = File.ReadAllText(file);
            Assert.DoesNotContain("IdentityDbContext", source, StringComparison.Ordinal);
            Assert.DoesNotContain("ReportingDbContext", source, StringComparison.Ordinal);
            Assert.DoesNotContain("Hv.Identity.Infrastructure", source, StringComparison.Ordinal);
            Assert.DoesNotContain("Hv.Reporting.Infrastructure", source, StringComparison.Ordinal);
        }
    }
    [Fact] public void Implementations_do_not_reference_other_implementations()
    {
        foreach (var module in Modules) {
            var assembly = Assembly.Load($"Hv.{module}");
            foreach (var other in Modules.Where(name => name != module))
                Assert.DoesNotContain(assembly.GetReferencedAssemblies(), reference => reference.Name == $"Hv.{other}");
        }
    }
    [Fact] public void Contracts_do_not_depend_on_other_modules_or_infrastructure()
    {
        foreach (var module in Modules) {
            var assembly = Assembly.Load($"Hv.{module}.Contracts");
            Assert.True(Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "StackExchange.Redis").GetResult().IsSuccessful);
            Assert.DoesNotContain(assembly.GetReferencedAssemblies(), reference => reference.Name!.StartsWith("Hv.") && reference.Name != "Hv.BuildingBlocks");
        }
    }
    [Fact] public void All_seven_modules_and_building_blocks_exist()
    {
        foreach (var module in Modules) { Assert.NotNull(Assembly.Load($"Hv.{module}")); Assert.NotNull(Assembly.Load($"Hv.{module}.Contracts")); }
        Assert.DoesNotContain(Assembly.Load("Hv.BuildingBlocks").GetReferencedAssemblies(), reference => reference.Name!.StartsWith("Hv."));
    }
    [Fact] public void Project_reference_graph_is_acyclic_and_preserves_module_ownership()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src", "Modules"))) root = root.Parent;
        Assert.NotNull(root);
        var projects = Directory.GetFiles(Path.Combine(root!.FullName, "src"), "*.csproj", SearchOption.AllDirectories);
        var graph = projects.ToDictionary(Path.GetFullPath, project => XDocument.Load(project).Descendants("ProjectReference")
            .Select(element => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(project)!, element.Attribute("Include")!.Value))).ToArray(), StringComparer.OrdinalIgnoreCase);
        var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var active = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Visit(string project)
        {
            Assert.True(active.Add(project), $"Dependencia circular: {project}");
            foreach (var reference in graph[project]) { Assert.True(graph.ContainsKey(reference)); if (!done.Contains(reference)) Visit(reference); }
            active.Remove(project); done.Add(project);
        }
        foreach (var project in projects) if (!done.Contains(project)) Visit(project);
        foreach (var module in Modules)
        {
            var dir = Path.Combine(root.FullName, "src", "Modules", module);
            var implementation = Path.GetFullPath(Path.Combine(dir, "Implementation", $"Hv.{module}.csproj"));
            var contract = Path.GetFullPath(Path.Combine(dir, "Contracts", $"Hv.{module}.Contracts.csproj"));
            Assert.Contains(contract, graph[implementation]);
            Assert.All(graph[implementation], reference => Assert.True(reference == contract || reference.EndsWith("Hv.BuildingBlocks.csproj")));
            Assert.All(graph[contract], reference => Assert.EndsWith("Hv.BuildingBlocks.csproj", reference));
        }
    }
}
