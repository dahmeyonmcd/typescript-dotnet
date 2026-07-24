using System.Diagnostics;
using System.Reflection;
using System.Text;

namespace TypeScript.NET.Packaging;

/// <summary>
/// Scaffolds a NuGet-ready .NET class library around a generated binding: a <c>.csproj</c>, the
/// generated source, and a package README. Optionally invokes <c>dotnet pack</c> to build the
/// <c>.nupkg</c>.
/// </summary>
public sealed class NuGetPackager
{
    /// <summary>Writes the project files for <paramref name="metadata"/> into <paramref name="outputDir"/>.</summary>
    public PackageProject Emit(string outputDir, string generatedSource, string fileExtension, PackageMetadata metadata)
    {
        Directory.CreateDirectory(outputDir);

        string sourceFile = Path.Combine(outputDir, $"{metadata.ModuleName}.g.{fileExtension}");
        File.WriteAllText(sourceFile, generatedSource);

        string readmePath = Path.Combine(outputDir, "README.md");
        File.WriteAllText(readmePath, Render("README.md.template", metadata));

        string csprojPath = Path.Combine(outputDir, $"{metadata.PackageId}.csproj");
        File.WriteAllText(csprojPath, Render("library.csproj.template", metadata));

        return new PackageProject(csprojPath, sourceFile, readmePath);
    }

    /// <summary>Runs <c>dotnet pack</c> on the emitted project and returns the produced package path.</summary>
    public string Pack(string csprojPath, string? outputDir = null)
    {
        outputDir ??= Path.Combine(Path.GetDirectoryName(csprojPath)!, "nupkg");
        Directory.CreateDirectory(outputDir);

        var psi = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add("pack");
        psi.ArgumentList.Add(csprojPath);
        psi.ArgumentList.Add("-o");
        psi.ArgumentList.Add(outputDir);

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start 'dotnet pack'.");
        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"dotnet pack failed:\n{stdout}\n{stderr}");

        return Directory.GetFiles(outputDir, "*.nupkg").FirstOrDefault()
            ?? throw new InvalidOperationException("dotnet pack produced no .nupkg file.");
    }

    private static string Render(string templateName, PackageMetadata m)
    {
        string template = ReadTemplate(templateName);
        return template
            .Replace("{{References}}", BuildReferences(m))
            .Replace("{{PackageId}}", m.PackageId)
            .Replace("{{ModuleName}}", m.ModuleName)
            .Replace("{{Namespace}}", m.Namespace)
            .Replace("{{Version}}", m.Version)
            .Replace("{{Authors}}", m.Authors)
            .Replace("{{Description}}", m.Description)
            .Replace("{{RuntimePackage}}", m.RuntimePackage)
            .Replace("{{RuntimePackageVersion}}", m.RuntimePackageVersion);
    }

    private static string BuildReferences(PackageMetadata m)
    {
        var sb = new StringBuilder();
        if (m.AbstractionsProjectPath is not null && m.RuntimeProjectPath is not null)
        {
            // Local build mode: reference the repo projects directly.
            sb.AppendLine($"    <ProjectReference Include=\"{m.AbstractionsProjectPath}\" />");
            sb.Append($"    <ProjectReference Include=\"{m.RuntimeProjectPath}\" />");
        }
        else
        {
            // Distribution mode: depend on published packages.
            sb.AppendLine("    <PackageReference Include=\"TypeScript.NET.Abstractions\" Version=\"1.0.0\" />");
            sb.Append($"    <PackageReference Include=\"{m.RuntimePackage}\" Version=\"{m.RuntimePackageVersion}\" />");
        }
        return sb.ToString();
    }

    private static string ReadTemplate(string logicalName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        string? resource = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith(logicalName, StringComparison.Ordinal));
        if (resource is null)
            throw new InvalidOperationException($"Embedded template '{logicalName}' was not found.");
        using var stream = assembly.GetManifestResourceStream(resource)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

/// <summary>Paths written by <see cref="NuGetPackager.Emit"/>.</summary>
public sealed record PackageProject(string ProjectFile, string SourceFile, string ReadmeFile);
