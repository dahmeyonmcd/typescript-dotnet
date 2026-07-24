using TypeScript.NET.Core;
using Xunit;

namespace TypeScript.NET.Tests.Unit;

public class ImportStripperTests
{
    [Fact]
    public void Removes_single_line_import()
    {
        var result = ImportStripper.Strip("import { add } from './math';\nexport function f() { return add(); }");
        Assert.DoesNotContain("import", result);
        Assert.Contains("export function f()", result);
    }

    [Fact]
    public void Removes_multiline_import_block()
    {
        var source = """
            import {
                a,
                b
            } from './x';
            export function f() { return 1; }
            """;
        var result = ImportStripper.Strip(source);
        Assert.DoesNotContain("import", result);
        Assert.DoesNotContain("from", result);
        Assert.Contains("export function f()", result);
    }

    [Fact]
    public void Leaves_import_like_text_inside_strings()
    {
        var result = ImportStripper.Strip("export function f() { return \"import x\"; }");
        Assert.Contains("\"import x\"", result);
    }
}
