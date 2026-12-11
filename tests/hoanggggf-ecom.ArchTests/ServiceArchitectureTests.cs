using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using TUnit.Core;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Shop.ArchTests;

public sealed class ServiceArchitectureTests
{
    [Test]
    public void Domain_does_not_depend_on_infrastructure()
    {
        var assemblies = ServiceProjects(ServiceRoot())
            .Select(project => System.Reflection.Assembly.Load(Path.GetFileNameWithoutExtension(project)))
            .ToArray();
        var architecture = new ArchLoader().LoadAssemblies(assemblies).Build();

        var domain = Types().That().ResideInNamespaceMatching(@"(^|\.)Domain(\.|$)");
        var infrastructure = Types().That().ResideInNamespaceMatching(@"(^|\.)Infrastructure(\.|$)");
        var rule = domain.Should().NotDependOnAny(infrastructure);
        if (!rule.HasNoViolations(architecture))
        {
            throw new InvalidOperationException("Service Domain types must not depend on Infrastructure types.");
        }
    }

    [Test]
    public async Task Services_do_not_reference_each_others_projects(CancellationToken cancellationToken)
    {
        var root = ServiceRoot();
        var pathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var services = ServiceProjects(root).ToDictionary(
            project => project,
            project => Path.GetRelativePath(root, project).Split(Path.DirectorySeparatorChar)[0],
            pathComparer);
        var violations = new List<string>();

        foreach (var (project, service) in services)
        {
            foreach (var reference in await ReadProjectReferences(project, cancellationToken))
            {
                if (services.TryGetValue(reference, out var owner) && !pathComparer.Equals(owner, service))
                {
                    violations.Add($"{project} -> {reference}");
                }
            }
        }

        if (violations.Count > 0)
        {
            throw new InvalidOperationException(
                "Cross-service project references are forbidden:" + Environment.NewLine +
                string.Join(Environment.NewLine, violations));
        }
    }

    private static string ServiceRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "hoanggggf-ecom.slnx")))
            {
                return Path.Combine(directory.FullName, "src", "Services");
            }
        }

        throw new DirectoryNotFoundException("The architecture tests must run from the solution checkout.");
    }

    private static string[] ServiceProjects(string root)
    {
        var projects = Directory.GetFiles(root, "*.csproj", SearchOption.AllDirectories);
        return projects.Length > 0
            ? projects
            : throw new InvalidOperationException($"No service projects were found in {root}.");
    }

    private static async Task<string[]> ReadProjectReferences(string project, CancellationToken cancellationToken)
    {
        var configuration = typeof(ServiceArchitectureTests).Assembly
            .GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration ?? "Debug";
        var startInfo = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add("msbuild");
        startInfo.ArgumentList.Add(project);
        startInfo.ArgumentList.Add("-nologo");
        startInfo.ArgumentList.Add($"-property:Configuration={configuration}");
        startInfo.ArgumentList.Add("-getItem:ProjectReference");

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Could not start MSBuild.");
        var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            throw;
        }

        var output = await outputTask;
        var error = await errorTask;
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"MSBuild could not evaluate {project}:{Environment.NewLine}{output}{error}");
        }

        using var json = JsonDocument.Parse(output);
        return json.RootElement.GetProperty("Items").GetProperty("ProjectReference")
            .EnumerateArray().Select(reference => reference.GetProperty("FullPath").GetString()!).ToArray();
    }
}
