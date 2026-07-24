using TypeScript.NET.Core;

namespace TypeScript.NET.Tests.Runtime;

/// <summary>The shared sample module used across the runtime tests, as transpiled JavaScript.</summary>
internal static class Calculator
{
    public const string TypeScript = """
        export function add(a: number, b: number): number { return a + b; }
        export function divide(a: number, b: number): number {
            if (b === 0) { throw new Error("Division by zero"); }
            return a / b;
        }
        export function sum(values: number[]): number {
            let total: number = 0;
            for (const v of values) { total = total + v; }
            return total;
        }
        export function greet(name: string): string { return `Hello, ${name}!`; }
        export function isEven(n: number): boolean { return n % 2 === 0; }
        """;

    public static string JavaScript => TypeScriptTranspiler.ToJavaScript(TypeScript);
}
