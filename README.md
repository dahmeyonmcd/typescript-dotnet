# typescript-dotnet

Generate native .NET libraries from TypeScript projects with strongly typed C# (and F#) bindings,
pluggable JavaScript runtimes, and NuGet packaging.

You write a TypeScript module. `tsnet` reads its exported functions, generates a strongly-typed
binding, and embeds the transpiled JavaScript inside it. At runtime the generated class dispatches
each call through a pluggable [`IJsRuntime`](src/TypeScript.NET.Abstractions/IJsRuntime.cs) — by
default the in-process [Jint](https://github.com/sebastienros/jint) engine, so **no Node.js install
is required** — with Node and WebView runtimes also available.

```text
  .ts ──▶ Bundler ──▶ Parser ──▶ IR ──▶ Generator ──▶ Calculator.g.cs / .fs / .md
                         │                                   │
                         └──▶ Transpiler ──▶ JavaScript ─────┘ (embedded)
                                                             │
                        IJsRuntime  ◀────────────────────────┘   runs at call time
                    (Jint · Node · WebView)
```

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for the full component breakdown.

## Requirements

- [.NET SDK 10.0+](https://dotnet.microsoft.com/download)
- Node.js is optional — only the `node` runtime needs it; Jint is the default and needs nothing.

## Quick start

```bash
git clone <this-repo> && cd typescript-dotnet
dotnet build
dotnet test    # 51 tests across parser, transpiler, generators, runtimes, and packaging

# Execute a TypeScript function directly through a runtime
dotnet run --project src/TypeScript.NET.Cli -- run samples/Calculator/calculator.ts add 2 3
# => 5

# Same call, executed in a real Node.js process instead of Jint
dotnet run --project src/TypeScript.NET.Cli -- run samples/Calculator/calculator.ts add 2 3 --runtime node

# Generate bindings / docs
dotnet run --project src/TypeScript.NET.Cli -- generate samples/Calculator/calculator.ts --out Calculator.g.cs
dotnet run --project src/TypeScript.NET.Cli -- generate samples/Calculator/calculator.ts --lang fsharp   --out Calculator.g.fs
dotnet run --project src/TypeScript.NET.Cli -- generate samples/Calculator/calculator.ts --lang markdown --out Calculator.md

# Scaffold a NuGet-ready library project
dotnet run --project src/TypeScript.NET.Cli -- pack samples/Calculator/calculator.ts --id Acme.Calculator
```

## The `tsnet` CLI

The CLI project (`src/TypeScript.NET.Cli`) builds an executable named **`tsnet`**.

```text
tsnet generate <input.ts...> [--lang <name>] [--out <file>] [--namespace <ns>]
    Generate bindings/docs. --lang is one of: csharp (default), fsharp, markdown.
    Multiple input files are bundled into one module before generation.

tsnet run <input.ts> <functionName> [args...] [--runtime jint|node]
    Transpile the module and invoke one exported function. Default runtime: jint.
    Numeric and boolean arguments are parsed automatically.

tsnet pack <input.ts...> --id <PackageId> [--lang csharp] [--namespace ns]
           [--out <dir>] [--version <v>] [--ref-abstractions <csproj>] [--ref-runtime <csproj>]
    Scaffold a NuGet-ready .NET library project around the generated binding.
    Pass --ref-* to reference local projects (a buildable, in-repo package).

tsnet generators
    List the available code generators.
```

## What the generator produces

Given `samples/Calculator/calculator.ts`:

```ts
export function add(a: number, b: number): number {
    return a + b;
}

export function greet(name: string): string {
    return `Hello, ${name}!`;
}
```

`tsnet generate` produces a self-contained C# binding class:

```csharp
using TypeScript.NET.Abstractions;

namespace TypeScript.NET.Generated;

public sealed class Calculator
{
    private readonly IJsRuntime _runtime;

    public Calculator(IJsRuntime runtime)
    {
        _runtime = runtime ?? throw new System.ArgumentNullException(nameof(runtime));
        _runtime.LoadModule(ModuleSource);
    }

    public double Add(double a, double b) => _runtime.Invoke<double>("add", a, b);
    public string Greet(string name)      => _runtime.Invoke<string>("greet", name);

    private const string ModuleSource = @"..."; // transpiled JavaScript, embedded
}
```

Consume it from any .NET project — pick any runtime:

```csharp
using TypeScript.NET.Runtime.Jint;   // in-process, no dependencies
// using TypeScript.NET.Runtime.Node;   // real Node.js process
// using TypeScript.NET.Runtime.WebView; // WebView2 / WKWebView via a host bridge

using var runtime = new JintJsRuntime();
var calculator = new Calculator(runtime);

Console.WriteLine(calculator.Add(2, 3));      // 5
Console.WriteLine(calculator.Greet("World")); // Hello, World!
```

Because the binding depends only on `IJsRuntime`, the **same** generated library runs on every
runtime without regeneration.

## Runtimes

| Runtime  | Project                            | Notes                                                        |
| -------- | ---------------------------------- | ------------------------------------------------------------ |
| Jint     | `TypeScript.NET.Runtime.Jint`      | In-process, no external dependency. The default.             |
| Node     | `TypeScript.NET.Runtime.Node`      | Executes in a real `node` process; use for Node built-ins.   |
| WebView  | `TypeScript.NET.Runtime.WebView`   | Runs inside an OS web view via a host-supplied `IWebViewBridge` (WebView2 / WKWebView / Android WebView). |

## Code generators

| `--lang`   | Project                              | Output                                    |
| ---------- | ------------------------------------ | ----------------------------------------- |
| `csharp`   | `TypeScript.NET.Generator.CSharp`    | Strongly-typed C# binding class (`.cs`)   |
| `fsharp`   | `TypeScript.NET.Generator.FSharp`    | F# binding type (`.fs`)                   |
| `markdown` | `TypeScript.NET.Generator.Markdown`  | API reference document (`.md`)            |

Generators implement `ICodeGenerator` and are resolved by name from a `GeneratorRegistry`, so a new
language is one class plus one registration.

## Type mapping

| TypeScript          | C#         | F#      |
| ------------------- | ---------- | ------- |
| `number`            | `double`   | `float` |
| `string`            | `string`   | `string`|
| `boolean`           | `bool`     | `bool`  |
| `void`              | `void`     | `unit`  |
| `T[]` / `Array<T>`  | `T[]`      | `T[]`   |
| `any` / `unknown`   | `object?`  | `obj`   |
| named / object type | `object?`  | `obj`   |

camelCase function names become PascalCase members (`add` → `Add`).

## Supported TypeScript subset

The transpiler ([`TypeScriptTranspiler`](src/TypeScript.NET.Core/TypeScriptTranspiler.cs)) erases
type information in exactly three grammatical positions, so ordinary JavaScript — object literals
(`{ a: 1 }`), ternaries (`c ? a : b`), template strings, and regexes — is never disturbed:

- **Exported top-level `function` declarations** — parameter types, optional markers (`a?: T`),
  default values, and return types.
- **Typed local declarations** — `const` / `let` / `var x: T`, including destructuring patterns.
- **`interface` and `type` alias declarations** — erased entirely.

Function *bodies* may use the full JavaScript language. The bundler additionally strips cross-file
`import` statements when merging multiple files. Out of scope: classes, decorators, enums,
namespaces, value-level generics, and inline object *types* in parameter position.

## Project layout

| Path                                          | Role                                                      |
| --------------------------------------------- | --------------------------------------------------------- |
| `src/TypeScript.NET.Abstractions`             | `IJsRuntime` runtime contract                             |
| `src/TypeScript.NET.IR`                       | Intermediate representation (the type model)              |
| `src/TypeScript.NET.Core`                     | Lexer, transpiler, parser, import stripper                |
| `src/TypeScript.NET.Bundler`                  | Multi-file bundling                                       |
| `src/TypeScript.NET.CodeGeneration`           | `ICodeGenerator`, `CodeBuilder`                           |
| `generators/TypeScript.NET.Generator.CSharp`  | C# binding generator                                      |
| `generators/TypeScript.NET.Generator.FSharp`  | F# binding generator                                      |
| `generators/TypeScript.NET.Generator.Markdown`| Markdown docs generator                                   |
| `src/TypeScript.NET.Plugins`                  | Generator registry                                        |
| `src/TypeScript.NET.Compiler`                 | End-to-end pipeline façade                                |
| `src/TypeScript.NET.Runtime`                  | Shared JSON marshaling for runtimes                       |
| `runtimes/TypeScript.NET.Runtime.Jint`        | In-process Jint runtime (default)                         |
| `runtimes/TypeScript.NET.Runtime.Node`        | Node.js subprocess runtime                                |
| `runtimes/TypeScript.NET.Runtime.WebView`     | WebView bridge runtime                                    |
| `src/TypeScript.NET.Packaging`                | NuGet project scaffolding (uses `templates/`)             |
| `src/TypeScript.NET.Cli`                      | The `tsnet` command-line tool                             |
| `templates/`                                  | csproj / README / runtime templates for packaging         |
| `samples/`                                    | Calculator, Todo, ReactLibrary example modules            |
| `tests/`                                      | Unit, Generator, Runtime, and Integration test suites     |

## Testing

```bash
dotnet test
```

- **Unit** — lexer, transpiler, parser, import stripper.
- **Generator** — C#, F#, Markdown output and the generator registry.
- **Runtime** — Jint, Node (real subprocess), and WebView (bridge) executing the same module.
- **Integration** — the compiler pipeline, bundler, and NuGet packaging.

## License

See repository for license details.
