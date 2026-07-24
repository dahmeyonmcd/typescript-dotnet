using System.Globalization;
using TypeScript.NET.Abstractions;
using TypeScript.NET.CodeGeneration;
using TypeScript.NET.Compiler;
using TypeScript.NET.Core;
using TypeScript.NET.Packaging;
using TypeScript.NET.Runtime.Jint;
using TypeScript.NET.Runtime.Node;

namespace TypeScript.NET.Cli
{
    internal static class Program
    {
        public static int Main(string[] args)
        {
            try
            {
                return (args.FirstOrDefault()) switch
                {
                    "generate" => Generate(args.Skip(1).ToArray()),
                    "run" => Run(args.Skip(1).ToArray()),
                    "pack" => Pack(args.Skip(1).ToArray()),
                    "generators" => ListGenerators(),
                    "--help" or "-h" or "help" or null => Usage(),
                    var cmd => Fail($"Unknown command '{cmd}'."),
                };
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"error: {ex.Message}");
                return 1;
            }
        }

        // tsnet generate <input.ts...> [--lang <name>] [--out <file>] [--namespace <ns>]
        private static int Generate(string[] args)
        {
            var (positionals, options) = SplitArgs(args);
            if (positionals.Count == 0) return Fail("generate requires at least one TypeScript file.");

            string lang = options.GetValueOrDefault("--lang", "csharp");
            string ns = options.GetValueOrDefault("--namespace", "TypeScript.NET.Generated");
            string? output = options.GetValueOrDefault("--out");
            string moduleName = Pascalize(Path.GetFileNameWithoutExtension(positionals[0]));

            var compiler = new TypeScriptCompiler();
            var result = compiler.Compile(new CompilationRequest(positionals, moduleName, lang, ns));

            if (output is null)
            {
                Console.WriteLine(result.Output);
            }
            else
            {
                File.WriteAllText(output, result.Output);
                Console.WriteLine($"Generated {result.Module.Functions.Count} binding(s) [{lang}] -> {output}");
            }
            return 0;
        }

        // tsnet run <input.ts> <functionName> [args...] [--runtime jint|node]
        private static int Run(string[] args)
        {
            string runtimeName = "jint";
            var filtered = new List<string>();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--runtime" && i + 1 < args.Length) { runtimeName = args[++i]; continue; }
                filtered.Add(args[i]);
            }
            if (filtered.Count < 2) return Fail("run requires a TypeScript file and a function name.");

            string input = filtered[0];
            string function = filtered[1];
            object?[] callArgs = filtered.Skip(2).Select(ParseArgument).ToArray();

            string javaScript = TypeScriptTranspiler.ToJavaScript(File.ReadAllText(input));

            using IJsRuntime runtime = CreateRuntime(runtimeName);
            runtime.LoadModule(javaScript);
            Console.WriteLine(Format(runtime.Invoke(function, callArgs)));
            return 0;
        }

        // tsnet pack <input.ts...> --id <PackageId> [--lang csharp] [--namespace ns] [--out dir] [--version v]
        private static int Pack(string[] args)
        {
            var (positionals, options) = SplitArgs(args);
            if (positionals.Count == 0) return Fail("pack requires at least one TypeScript file.");
            if (!options.TryGetValue("--id", out string? packageId))
                return Fail("pack requires --id <PackageId>.");

            string lang = options.GetValueOrDefault("--lang", "csharp");
            string ns = options.GetValueOrDefault("--namespace", "TypeScript.NET.Generated");
            string version = options.GetValueOrDefault("--version", "1.0.0");
            string moduleName = Pascalize(Path.GetFileNameWithoutExtension(positionals[0]));
            string outDir = options.GetValueOrDefault("--out", Path.Combine(Directory.GetCurrentDirectory(), packageId));

            var compiler = new TypeScriptCompiler();
            var result = compiler.Compile(new CompilationRequest(positionals, moduleName, lang, ns));

            var metadata = new PackageMetadata(packageId, moduleName, ns, version)
            {
                AbstractionsProjectPath = options.GetValueOrDefault("--ref-abstractions"),
                RuntimeProjectPath = options.GetValueOrDefault("--ref-runtime"),
            };
            var project = new NuGetPackager().Emit(outDir, result.Output, result.FileExtension, metadata);

            Console.WriteLine($"Scaffolded NuGet library '{packageId}':");
            Console.WriteLine($"  project: {project.ProjectFile}");
            Console.WriteLine($"  source:  {project.SourceFile}");
            Console.WriteLine($"  readme:  {project.ReadmeFile}");
            Console.WriteLine("Run 'dotnet pack' in that directory to build the .nupkg (requires the runtime packages).");
            return 0;
        }

        private static int ListGenerators()
        {
            foreach (var name in new TypeScriptCompiler().Generators.OrderBy(n => n))
                Console.WriteLine(name);
            return 0;
        }

        private static IJsRuntime CreateRuntime(string name) => name.ToLowerInvariant() switch
        {
            "jint" => new JintJsRuntime(),
            "node" => new NodeJsRuntime(),
            _ => throw new ArgumentException($"Unknown runtime '{name}'. Use 'jint' or 'node'."),
        };

        private static int Usage()
        {
            Console.WriteLine(
                """
                tsnet — generate native .NET libraries from TypeScript

                Usage:
                  tsnet generate <input.ts...> [--lang <name>] [--out <file>] [--namespace <ns>]
                      Generate bindings/docs. --lang is one of: csharp (default), fsharp, markdown.
                      Multiple input files are bundled into one module.

                  tsnet run <input.ts> <functionName> [args...] [--runtime jint|node]
                      Transpile the module and invoke one exported function. Default runtime: jint.

                  tsnet pack <input.ts...> --id <PackageId> [--lang csharp] [--namespace ns]
                             [--out <dir>] [--version <v>]
                             [--ref-abstractions <csproj>] [--ref-runtime <csproj>]
                      Scaffold a NuGet-ready .NET library project around the generated binding.
                      Pass --ref-* to reference local projects (a buildable in-repo package).

                  tsnet generators
                      List the available code generators.

                Examples:
                  tsnet generate samples/Calculator/calculator.ts --out Calculator.g.cs
                  tsnet generate samples/Calculator/calculator.ts --lang markdown --out Calculator.md
                  tsnet run samples/Calculator/calculator.ts add 2 3
                  tsnet run samples/Calculator/calculator.ts add 2 3 --runtime node
                  tsnet pack samples/Calculator/calculator.ts --id Acme.Calculator
                """);
            return 0;
        }

        private static int Fail(string message)
        {
            Console.Error.WriteLine($"error: {message}");
            Console.Error.WriteLine("Run 'tsnet --help' for usage.");
            return 1;
        }

        // Splits argv into positional arguments and "--name value" options.
        private static (List<string> Positionals, Dictionary<string, string> Options) SplitArgs(string[] args)
        {
            var positionals = new List<string>();
            var options = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].StartsWith("--", StringComparison.Ordinal))
                {
                    string flag = args[i];
                    string value = i + 1 < args.Length ? args[++i] : string.Empty;
                    options[flag] = value;
                }
                else
                {
                    positionals.Add(args[i]);
                }
            }
            return (positionals, options);
        }

        private static object? ParseArgument(string raw)
        {
            if (bool.TryParse(raw, out bool b)) return b;
            if (double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out double d)) return d;
            return raw;
        }

        private static string Format(object? value) => value switch
        {
            null => "null",
            bool b => b ? "true" : "false",
            double d => d.ToString(CultureInfo.InvariantCulture),
            System.Collections.IEnumerable e and not string =>
                "[" + string.Join(", ", e.Cast<object?>().Select(Format)) + "]",
            _ => value.ToString() ?? "null",
        };

        private static string Pascalize(string name) =>
            string.IsNullOrEmpty(name) ? name : char.ToUpperInvariant(name[0]) + name[1..];
    }
}
