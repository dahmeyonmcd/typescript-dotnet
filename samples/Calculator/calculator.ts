// A tiny calculator module used as the end-to-end sample for TypeScript.NET.
// Every `export function` below becomes a strongly-typed method on the generated C# class.

export function add(a: number, b: number): number {
    return a + b;
}

export function subtract(a: number, b: number): number {
    return a - b;
}

export function multiply(a: number, b: number): number {
    return a * b;
}

export function divide(a: number, b: number): number {
    if (b === 0) {
        throw new Error("Division by zero");
    }
    return a / b;
}

// Demonstrates typed locals and array handling within the supported subset.
export function sum(values: number[]): number {
    let total: number = 0;
    for (const v of values) {
        total = total + v;
    }
    return total;
}

export function greet(name: string): string {
    return `Hello, ${name}!`;
}
