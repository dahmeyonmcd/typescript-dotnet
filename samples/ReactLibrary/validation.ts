// Form-validation logic authored once in TypeScript and shared with a .NET backend.
// A React front-end and the generated C# binding call the exact same rules.

export function isValidEmail(email: string): boolean {
    return /^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(email);
}

export function isNonEmpty(value: string): boolean {
    return value.trim().length > 0;
}

// Returns a 0–4 strength score demonstrating regex handling through the transpiler.
export function passwordStrength(password: string): number {
    let score: number = 0;
    if (password.length >= 8) score = score + 1;
    if (/[A-Z]/.test(password)) score = score + 1;
    if (/[0-9]/.test(password)) score = score + 1;
    if (/[^A-Za-z0-9]/.test(password)) score = score + 1;
    return score;
}
