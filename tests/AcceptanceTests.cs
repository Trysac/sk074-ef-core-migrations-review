using System.Globalization;
using Xunit;

namespace Trysac.EfCoreMigrationsReview.Tests;

/// <summary>Checks of the documented acceptance criteria.</summary>
public class AcceptanceTests
{
    private static string Root([System.Runtime.CompilerServices.CallerFilePath] string here = "")
    {
        var dir = new DirectoryInfo(Path.GetDirectoryName(here) ?? AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "README.md")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new InvalidOperationException("repository root not found");
    }

    private static string Read(string relative) =>
        File.ReadAllText(Path.Combine(Root(), relative));

    [Theory]
    [InlineData("--format json")]
    [InlineData("--format md")]
    public void FormatFlagsAreAccepted(string flag)
    {
        using var dir = new TempDir();
        dir.Write("A.cs", "public class A { }");
        var args = new List<string> { "scan", dir.Root };
        args.AddRange(flag.Split(' '));
        using var output = new StringWriter(CultureInfo.InvariantCulture);
        Assert.Equal(0, Cli.Run(args, output, TextWriter.Null));
    }

    [Fact]
    public void ReadmeHasRequiredSectionsAndFitsTheLimit()
    {
        var text = Read("README.md");
        Assert.Contains("## Install", text, StringComparison.Ordinal);
        Assert.Contains("## Usage", text, StringComparison.Ordinal);
        Assert.Contains("## Exit codes", text, StringComparison.Ordinal);
        Assert.True(text.Split('\n').Length <= 71);
    }

    [Theory]
    [InlineData("pro/ef-core-migrations-review/")]
    [InlineData("templates/report.md")]
    [InlineData("pro/listing.md")]
    public void PrivatePackPathsAreNotReferencedByThePublicSkill(string privatePath)
    {
        // The private pack is removed before publishing; only its path names are checked here.
        Assert.DoesNotContain(privatePath, Read("skill/ef-core-migrations-review/SKILL.md"), StringComparison.Ordinal);
    }

    [Fact]
    public void DocsAndSkillExist()
    {
        Assert.NotEmpty(Read("docs/usage.md"));
        Assert.NotEmpty(Read("docs/rules.md"));
        var skill = Read("skill/ef-core-migrations-review/SKILL.md");
        Assert.Contains("Use when", skill, StringComparison.Ordinal);
    }
}
