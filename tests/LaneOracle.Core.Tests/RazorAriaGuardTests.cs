using System.Text.RegularExpressions;

namespace LaneOracle.Core.Tests;

public sealed partial class RazorAriaGuardTests
{
    [GeneratedRegex("""aria-(?:pressed|expanded|selected|checked|hidden|disabled)\s*=\s*"@(?:\((?<expr>(?:[^()]+|\((?<open>)|\)(?<-open>))+(?(open)(?!)))\)|(?<expr>[A-Za-z0-9_.]+))" """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex BooleanAriaBindingRegex();

    [Fact]
    public void GuardRegex_FlagsBareBooleanBindingsAndAcceptsExplicitStringLiterals()
    {
        Assert.False(IsValidAriaBinding("""aria-pressed="@isSelected" """));
        Assert.False(IsValidAriaBinding("""aria-pressed="@(ActiveTarget.Kind == CaptureTargetKind.Ban)" """));
        Assert.False(IsValidAriaBinding("""aria-pressed="@(HasTrait(trait))" """));
        Assert.True(IsValidAriaBinding("""aria-pressed="@(isSelected ? "true" : "false")" """));
        Assert.True(IsValidAriaBinding("""aria-pressed="@(HasTrait(trait) ? "true" : "false")" """));
    }

    [Fact]
    public void RazorComponents_UseExplicitStringLiteralsForBooleanAriaAttributes()
    {
        var repoRoot = FindRepoRoot();
        var webRoot = Path.Combine(repoRoot, "src", "LaneOracle.Web");
        var razorFiles = Directory.EnumerateFiles(webRoot, "*.razor", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        Assert.NotEmpty(razorFiles);

        var violations = new List<string>();
        foreach (var file in razorFiles)
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                foreach (Match match in BooleanAriaBindingRegex().Matches(lines[i]))
                {
                    if (!HasExplicitTrueFalseStrings(match.Groups["expr"].Value))
                    {
                        var relativePath = Path.GetRelativePath(repoRoot, file);
                        violations.Add($"{relativePath}:{i + 1}: {match.Value.Trim()}");
                    }
                }
            }
        }

        Assert.True(
            violations.Count == 0,
            "Blazor renders bool aria-* bindings as empty HTML attributes instead of \"true\"/\"false\". Use explicit string literals (e.g. @(flag ? \"true\" : \"false\")):\n"
            + string.Join(Environment.NewLine, violations));
    }

    private static bool IsValidAriaBinding(string snippet)
    {
        var match = BooleanAriaBindingRegex().Match(snippet);
        return match.Success && HasExplicitTrueFalseStrings(match.Groups["expr"].Value);
    }

    private static bool HasExplicitTrueFalseStrings(string expr) =>
        expr.Contains("\"true\"", StringComparison.Ordinal)
        && expr.Contains("\"false\"", StringComparison.Ordinal);

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LaneOracle.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate LaneOracle.slnx from test output directory.");
    }
}
