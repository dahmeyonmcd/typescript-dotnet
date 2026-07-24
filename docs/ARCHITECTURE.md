# Architecture

TypeScript.NET turns a TypeScript module into a native .NET library. The pipeline is a straight
line of small, single-purpose components connected by an intermediate representation (IR).

## Pipeline

```text
  .ts files
     │
     ▼
  Bundler ............ merges files, strips cross-file imports        (TypeScript.NET.Bundler)
     │
     ▼
  Lexer .............. tokenizes (strings/comments/regex are opaque)  (TypeScript.NET.Core)
     │
     ├──▶ Parser ..... extracts exported functions ──▶ IR            (TypeScript.NET.Core → .IR)
     │
     └──▶ Transpiler .. strips type annotations ──▶ JavaScript        (TypeScript.NET.Core)
                          │
                          ▼
  Code generator ..... IR + JavaScript ──▶ C# / F# / Markdown         (TypeScript.NET.Generator.*)
     │
     ├──▶ Compiler ... façade over the whole pipeline                 (TypeScript.NET.Compiler)
     │
     └──▶ Packaging .. wraps output in a NuGet project                (TypeScript.NET.Packaging)

  At run time the generated binding calls an IJsRuntime:
     Jint (in-process) │ Node (subprocess) │ WebView (host bridge)    (TypeScript.NET.Runtime.*)
```

## Projects

| Layer            | Project(s)                                                        |
| ---------------- | ---------------------------------------------------------------- |
| Contracts        | `TypeScript.NET.Abstractions` (`IJsRuntime`), `TypeScript.NET.IR` |
| Front end        | `TypeScript.NET.Core` (lexer, parser, transpiler), `.Bundler`    |
| Code generation  | `.CodeGeneration`, `.Generator.CSharp` / `.FSharp` / `.Markdown`  |
| Composition      | `.Plugins` (generator registry), `.Compiler` (pipeline façade)   |
| Runtimes         | `.Runtime` (shared marshaling), `.Runtime.Jint` / `.Node` / `.WebView` |
| Packaging & tool | `.Packaging` (NuGet scaffolding), `.Cli` (`tsnet`)               |

## Key design decisions

- **The IR is the contract between phases.** Parser output (`TsModule`) is all a generator needs;
  generators never see raw source.
- **Generators are plugins.** They implement `ICodeGenerator` and are resolved by name from
  `GeneratorRegistry`, so adding a language is one new class plus one registration.
- **Bindings depend only on `IJsRuntime`.** The same generated assembly runs on Jint, Node, or a
  WebView without regeneration — the runtime is injected at construction.
- **Type stripping is position-based, not regex-based.** The transpiler only erases annotations in
  three grammatical positions (see the README's *Supported subset*), so real JavaScript is never
  disturbed.
- **The WebView runtime is a bridge, not a UI.** The platform web view is the host's
  responsibility; the runtime owns only the JSON marshaling over `IWebViewBridge`.
