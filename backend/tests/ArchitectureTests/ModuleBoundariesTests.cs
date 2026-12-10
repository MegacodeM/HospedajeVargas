using System.Reflection;
using NetArchTest.Rules;
using Xunit;
using System.Xml.Linq;
namespace Hv.ArchitectureTests;
public class ModuleBoundariesTests
{
    private static readonly string[] Modules = ["Identity", "Rooms", "Reservations", "Billing", "Notifications", "Reporting", "Website"];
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
