using TypeScript.NET.Packaging;
using Xunit;

namespace TypeScript.NET.Tests.Integration;

public class PackagingTests
{
    [Fact]
    public void Emits_project_source_and_readme()
    {
        string outDir = Path.Combine(Path.GetTempPath(), $"tsnet-pkg-{Guid.NewGuid():N}");
        try
        {
            var metadata = new PackageMetadata(
                PackageId: "Acme.Calculator",
                ModuleName: "Calculator",
                Namespace: "Acme",
                Version: "2.1.0",
                Description: "Calculator bindings.");

            var project = new NuGetPackager().Emit(outDir, "// generated", "cs", metadata);

            Assert.True(File.Exists(project.ProjectFile));
            Assert.True(File.Exists(project.SourceFile));
            Assert.True(File.Exists(project.ReadmeFile));
            Assert.EndsWith("Calculator.g.cs", project.SourceFile);

            string csproj = File.ReadAllText(project.ProjectFile);
            Assert.Contains("<PackageId>Acme.Calculator</PackageId>", csproj);
            Assert.Contains("<Version>2.1.0</Version>", csproj);
            Assert.Contains("<PackageReference Include=\"Jint\"", csproj);

            string readme = File.ReadAllText(project.ReadmeFile);
            Assert.Contains("# Acme.Calculator", readme);
            Assert.Contains("new Calculator(runtime)", readme);
        }
        finally
        {
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
        }
    }

    [Fact]
    public void Uses_project_references_in_local_mode()
    {
        string outDir = Path.Combine(Path.GetTempPath(), $"tsnet-pkg-{Guid.NewGuid():N}");
        try
        {
            var metadata = new PackageMetadata(
                PackageId: "Acme.Calculator",
                ModuleName: "Calculator",
                AbstractionsProjectPath: "/repo/Abstractions.csproj",
                RuntimeProjectPath: "/repo/Jint.csproj");

            var project = new NuGetPackager().Emit(outDir, "// generated", "cs", metadata);
            string csproj = File.ReadAllText(project.ProjectFile);

            Assert.Contains("<ProjectReference Include=\"/repo/Abstractions.csproj\" />", csproj);
            Assert.Contains("<ProjectReference Include=\"/repo/Jint.csproj\" />", csproj);
            Assert.DoesNotContain("PackageReference", csproj);
        }
        finally
        {
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
        }
    }
}
