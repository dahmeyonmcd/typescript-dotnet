# TypeScript-to-.NET Packaging and Binding Generator

## Overview

The goal of this project is **not** to transpile JavaScript into C#. Instead, it is to enable JavaScript and TypeScript developers to maintain a single, idiomatic TypeScript codebase while automatically producing a high-quality .NET package that feels native to C# developers.

The TypeScript project remains the **single source of truth**.

Rather than attempting to reproduce JavaScript semantics in C#, the tool generates a strongly typed .NET API that exposes the TypeScript library through a JavaScript runtime or another execution backend.

This approach preserves maintainability, eliminates duplicate implementations, and allows a library to be distributed simultaneously through npm and NuGet.

---

# Vision

A developer should be able to write a standard TypeScript library:

```text
src/
    index.ts
    models.ts
    services.ts
package.json
tsconfig.json
```

and produce:

```text
MyLibrary.nupkg
MyLibrary.dll
MyLibrary.xml
MyLibrary.pdb
```

without writing any C# manually.

Consumers should experience the library as though it were originally written in C#.

---

# Core Philosophy

The project intentionally avoids becoming another transpiler.

Instead, it is a **binding generator**.

The generated C# is an interface over the original JavaScript implementation.

Execution always occurs through a runtime backend.

Possible backends include:

* Jint
* V8
* Node.js
* WebView2
* ClearScript
* Native browser runtime
* Future AOT runtime

Because the backend is abstracted, the generated API remains identical regardless of the execution engine.

---

# Primary Goals

## Single Source of Truth

Developers should only maintain:

* TypeScript
* package.json
* tsconfig.json

Everything else should be generated.

No duplicated logic.

No manually synchronized APIs.

---

## Native .NET Experience

The generated API should look like code written by an experienced C# developer.

Avoid exposing JavaScript concepts directly.

Instead of:

```text
JSObject.Invoke("add")
```

Developers should write:

```csharp
Math.Add(5, 10);
```

or

```csharp
await UserService.LoginAsync(...);
```

---

## Incremental Generation

Generated output should mirror the project structure.

Example:

```text
src/
    math.ts
    user.ts
    models.ts
```

becomes

```text
Generated/
    Math.g.cs
    User.g.cs
    Models.g.cs
```

This keeps:

* source control clean
* incremental builds fast
* generated code understandable

---

## Human-Readable Generated Code

Generated files should be intentionally readable.

Developers should be able to inspect them without needing to understand generator internals.

Although the files are regenerated, readability improves debugging and issue reporting.

---

# Project Architecture

## Stage 1 – TypeScript Compilation

Use the official TypeScript compiler.

Responsibilities:

* Parse project
* Resolve imports
* Resolve project references
* Build symbol table
* Perform type checking

This avoids implementing a custom parser.

---

## Stage 2 – Metadata Extraction

Using the TypeScript Compiler API, extract:

* modules
* exports
* interfaces
* classes
* enums
* namespaces
* generic parameters
* overloads
* decorators
* JSDoc comments
* visibility
* inheritance

This metadata becomes the intermediate representation.

---

## Stage 3 – Intermediate Representation (IR)

The IR should be language-neutral.

Example:

```text
Module
    Functions
    Classes
    Interfaces
    Enums
    Variables
    Constants
```

Avoid making the IR specific to C#.

Future generators could target:

* C#
* Java
* Kotlin
* Swift
* Rust

using the same metadata.

---

# Type Mapping

The generator should provide predictable mappings.

## Primitive Types

```text
number
↓

double
```

```text
boolean
↓

bool
```

```text
string
↓

string
```

```text
bigint
↓

BigInteger
```

```text
Date
↓

DateTime
```

```text
Array<T>
↓

IReadOnlyList<T>
```

```text
Map<K,V>
↓

Dictionary<K,V>
```

---

## Interfaces

TypeScript:

```typescript
interface User {
    id: number;
    name: string;
}
```

Generated:

```csharp
public partial record User
{
    public double Id { get; init; }

    public string Name { get; init; } = "";
}
```

---

## Classes

TypeScript classes become partial C# classes.

This allows extensions without modifying generated code.

---

## Enums

Enums become native C# enums whenever possible.

---

## Generics

Preserve generic parameters.

```typescript
Result<T>
```

↓

```csharp
Result<T>
```

---

## Namespaces

Modules map naturally to namespaces.

```text
src/math/vector.ts

↓

MyLibrary.Math.Vector
```

---

# Function Generation

TypeScript:

```typescript
export function add(a: number, b: number): number;
```

Generated:

```csharp
public static partial class Math
{
    public static partial double Add(double a, double b);
}
```

Implementation is generated separately and forwards the call to the configured runtime.

---

# Async Mapping

Promises become Tasks.

```typescript
Promise<User>
```

↓

```csharp
Task<User>
```

Promise<void>

↓

Task

---

# Documentation

JSDoc should become XML documentation.

```typescript
/**
 * Adds two numbers.
 */
```

↓

```csharp
/// <summary>
/// Adds two numbers.
/// </summary>
```

This enables IntelliSense without additional work.

---

# Runtime Layer

Generated APIs should not contain execution logic.

Instead they delegate to a runtime abstraction.

Example:

```text
Generated API
        │
Runtime Abstraction
        │
Backend
```

Example runtime interface:

```text
Invoke(module, function, arguments)

CreateObject(module)

DisposeObject(id)

GetProperty()

SetProperty()
```

Backends simply implement this contract.

---

# Package Generation

The project should emit:

```text
MyLibrary.csproj

Generated/

Runtime/

Resources/
    bundle.js

Manifest.g.cs
```

The bundled JavaScript becomes an embedded resource.

Consumers only reference the NuGet package.

No JavaScript files need to be copied manually.

---

# Build Pipeline

```text
TypeScript Source
        │
TypeScript Compiler
        │
Symbol Extraction
        │
Intermediate Representation
        │
Code Generator
        │
Generated C#
        │
Roslyn Compilation
        │
NuGet Package
```

---

# Build Modes

## Development

* Fast incremental generation
* Preserve formatting
* Debug-friendly output
* Source maps

## Release

* Tree shaking
* Minification
* Bundling
* Embedded resources
* Optimized runtime bindings

---

# Extensibility

Everything should be plugin-based.

Potential extension points include:

* Custom type mappings
* Naming conventions
* Runtime backends
* Additional code generators
* Source transformations
* Packaging targets

---

# Developer Experience

The ideal workflow is intentionally simple.

```text
npm install
npm run build
dotnet-pack
```

or

```text
ts2cs build
```

which internally:

1. Builds TypeScript
2. Bundles JavaScript
3. Extracts metadata
4. Generates C#
5. Creates a .NET project
6. Packs a NuGet package

No manual intervention should be required.

---

# Distribution Strategy

Every release produces two artifacts:

```
npm publish
```

and

```
dotnet pack
```

Both packages originate from the same codebase and version.

This ensures that JavaScript and .NET consumers always receive identical functionality.

---

# Long-Term Roadmap

## Phase 1

* Parse TypeScript
* Generate models
* Generate function bindings
* Bundle JavaScript
* Produce a working NuGet package

## Phase 2

* Classes
* Interfaces
* Generics
* XML documentation
* Incremental builds
* Source generators

## Phase 3

* Multiple runtime backends
* Plugin system
* Advanced type mappings
* Performance optimizations

## Phase 4

* Native Ahead-of-Time (AOT) support
* Direct IL generation
* Runtime specialization
* Cross-language generators using the shared intermediate representation

---

# Guiding Principle

The project's success should not be measured by how completely it translates JavaScript into C#. Instead, it should be measured by how naturally it allows developers from each ecosystem to work without leaving their preferred language.

TypeScript developers continue writing idiomatic TypeScript. C# developers consume an idiomatic .NET library. The generator bridges the two worlds, with TypeScript as the authoritative implementation and the generated .NET API serving as a stable, maintainable, and familiar interface.
