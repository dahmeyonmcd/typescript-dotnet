namespace TypeScript.NET.Packaging;

/// <summary>Metadata that drives the generated NuGet library project.</summary>
/// <param name="PackageId">The NuGet package id (also the project file name).</param>
/// <param name="ModuleName">The generated binding class name (e.g. <c>Calculator</c>).</param>
/// <param name="Namespace">The namespace the binding was generated into.</param>
/// <param name="Version">Package version.</param>
/// <param name="Authors">Package authors.</param>
/// <param name="Description">Package description.</param>
/// <param name="RuntimePackage">NuGet id of the runtime the package depends on for execution.</param>
/// <param name="RuntimePackageVersion">Version of <paramref name="RuntimePackage"/>.</param>
/// <param name="AbstractionsProjectPath">
/// When set, the emitted project references the abstractions and runtime as local
/// <c>ProjectReference</c>s (useful for building inside this repo) instead of package references.
/// </param>
/// <param name="RuntimeProjectPath">Local runtime project path, paired with <paramref name="AbstractionsProjectPath"/>.</param>
public sealed record PackageMetadata(
    string PackageId,
    string ModuleName,
    string Namespace = "TypeScript.NET.Generated",
    string Version = "1.0.0",
    string Authors = "TypeScript.NET",
    string Description = "A native .NET library generated from TypeScript.",
    string RuntimePackage = "Jint",
    string RuntimePackageVersion = "4.4.0",
    string? AbstractionsProjectPath = null,
    string? RuntimeProjectPath = null);
