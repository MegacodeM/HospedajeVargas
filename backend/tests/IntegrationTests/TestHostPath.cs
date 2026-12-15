namespace Hv.IntegrationTests;

internal static class TestHostPath
{
    internal static string Resolve(DirectoryInfo solution)
    {
        var output = new DirectoryInfo(AppContext.BaseDirectory);
        var configuration = output.Parent!.Name;
        var dll = Path.Combine(solution.FullName, "src", "HospedajeVargas.Api", "bin",
            configuration, output.Name, "HospedajeVargas.Api.dll");
        return File.Exists(dll) ? dll : throw new FileNotFoundException("Build the API in the test configuration.", dll);
    }
}
