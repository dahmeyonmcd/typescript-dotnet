# ReactLibrary sample

`validation.ts` holds pure form-validation logic that a React front-end would import directly.
`tsnet` turns the same file into a strongly-typed .NET binding, so your backend enforces the
**identical** rules without a rewrite:

```bash
tsnet generate samples/ReactLibrary/validation.ts --out Validation.g.cs
tsnet run samples/ReactLibrary/validation.ts isValidEmail "a@b.com"   # => true
tsnet run samples/ReactLibrary/validation.ts passwordStrength "Aa1!aaaa" # => 4
```

Only the exported **functions** cross the boundary — JSX/components stay in the React app. This
sample also exercises regular expressions, which the transpiler preserves untouched.
