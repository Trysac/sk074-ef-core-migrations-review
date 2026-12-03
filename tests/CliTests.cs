using System.Globalization;
using System.Text.Json;
using Xunit;

namespace Trysac.EfCoreMigrationsReview.Tests;

/// <summary>End-to-end tests of the command line and the renderers.</summary>
public class CliTests
{
    private static readonly (string Rule, string Pos, string Neg)[] Cases =
    [
        ("SK074-R01", Fx.Mig(Fx.Drop, Fx.Add), Fx.Mig("        migrationBuilder.Sql('INSERT INTO UsersBackup SELECT * FROM Users');\n" + Fx.Drop, Fx.Add)),
        ("SK074-R02", Fx.Mig(Fx.AlterNotNull, Fx.Add), Fx.Mig(Fx.AlterNotNull.Replace("nullable: false,", "nullable: false,\n            defaultValue: '',", StringComparison.Ordinal), Fx.Add)),
        ("SK074-R03", Fx.Cls("        foreach (var id in ids)\n        {\n            var o = context.Orders.Find(id);\n        }"), Fx.Cls("        var o = context.Orders.Find(1);")),
        ("SK074-R04", Fx.Cls("        var u = context.Users.AsNoTracking().ToList().Where(x => x.Active).ToList();"), Fx.Cls("        var u = context.Users.AsNoTracking().Where(x => x.Active).ToList();")),
        ("SK074-R05", Fx.Cls("        var u = context.Users.Where(x => x.Active).ToList();"), Fx.Cls("        var u = context.Users.AsNoTracking().Where(x => x.Active).ToList();")),
        ("SK074-R06", Fx.Mig(Fx.Add, null), Fx.Mig(Fx.Add, Fx.Add)),
        ("SK074-R07", Fx.Mig(Fx.Fk, Fx.Add), Fx.Mig(Fx.Index + "\n" + Fx.Fk, Fx.Add)),
    ];

    private static (int Code, string Out, string Err) Run(params string[] args)
    {
        using var output = new StringWriter(CultureInfo.InvariantCulture);
        using var error = new StringWriter(CultureInfo.InvariantCulture);
        var code = Cli.Run(args, output, error);
        return (code, output.ToString(), error.ToString());
    }

    [Fact]
    public void EveryRuleHasAPositiveAndANegativeEndToEndCase()
    {
        foreach (var (rule, pos, neg) in Cases)
        {
            using var dir = new TempDir();
            dir.Write("Case.cs", pos);
            var hit = Run("scan", dir.Root, "--format", "json");
            Assert.Equal(1, hit.Code);
            Assert.Contains("\"rule\": \"" + rule + "\"", hit.Out, StringComparison.Ordinal);
            dir.Write("Case.cs", neg);
            Assert.Equal(0, Run("scan", dir.Root).Code);
        }
    }

    [Fact]
    public void CleanProjectExitsZero()
    {
        using var dir = new TempDir();
        dir.Write("Repo.cs", Fx.Cls("        var u = context.Users.AsNoTracking().Where(x => x.Active).ToList();"));
        var result = Run("scan", dir.Root, "--format=md");
        Assert.Equal(0, result.Code);
        Assert.Equal("# EF Core review\n\nNo findings.\n", result.Out);
    }

    [Fact]
    public void MarkdownAndJsonListTheFinding()
    {
        using var dir = new TempDir();
        dir.Write("Migrations/Drop.cs", Fx.Mig(Fx.Drop, Fx.Add));
        var md = Run("scan", dir.Root);
        Assert.Equal(1, md.Code);
        Assert.Contains("| SK074-R01 | error | Migrations/Drop.cs:7 |", md.Out, StringComparison.Ordinal);
        var json = Run("scan", dir.Root, "--format", "json");
        using var doc = JsonDocument.Parse(json.Out);
        Assert.Equal(1, doc.RootElement.GetProperty("count").GetInt32());
        Assert.Equal(7, doc.RootElement.GetProperty("findings")[0].GetProperty("line").GetInt32());
    }

    [Fact]
    public void OutputIsByteIdenticalAcrossRuns()
    {
        using var dir = new TempDir();
        dir.Write("A.cs", Fx.Mig(Fx.Drop, null));
        dir.Write("B.cs", Fx.Mig(Fx.Fk, Fx.Add));
        Assert.Equal(Run("scan", dir.Root, "--format", "json"), Run("scan", dir.Root, "--format", "json"));
        Assert.Equal(Run("scan", dir.Root), Run("scan", dir.Root));
    }

    [Fact]
    public void UsageErrorsExitTwo()
    {
        using var dir = new TempDir();
        Assert.Equal(2, Run().Code);
        Assert.Equal(2, Run("nope").Code);
        Assert.Equal(2, Run("scan").Code);
        Assert.Equal(2, Run("scan", dir.Root, "--format", "xml").Code);
        Assert.Equal(2, Run("scan", dir.Root, "--format").Code);
        Assert.Equal(2, Run("scan", dir.Root, "--bogus").Code);
        Assert.Equal(2, Run("scan", dir.Root, dir.Root).Code);
        Assert.Equal(2, Run("rules", dir.Root).Code);
        var missing = Run("scan", Path.Combine(dir.Root, "missing"));
        Assert.Equal(2, missing.Code);
        Assert.Contains("path not found", missing.Err, StringComparison.Ordinal);
        Assert.Contains("usage:", Run("scan").Err, StringComparison.Ordinal);
    }

    [Fact]
    public void HelpAndRulesExitZero()
    {
        Assert.Equal(0, Run("--help").Code);
        Assert.Contains("efrev scan PATH", Run("-h").Out, StringComparison.Ordinal);
        var md = Run("rules");
        Assert.Equal(0, md.Code);
        Assert.Contains("SK074-R07", md.Out, StringComparison.Ordinal);
        var json = Run("rules", "--format", "json");
        using var doc = JsonDocument.Parse(json.Out);
        Assert.Equal(7, doc.RootElement.GetProperty("rules").GetArrayLength());
    }

    [Fact]
    public void NullArgumentsAreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => Cli.Run(null!, TextWriter.Null, TextWriter.Null));
        Assert.Throws<ArgumentNullException>(() => Cli.Run([], null!, TextWriter.Null));
        Assert.Throws<ArgumentNullException>(() => Cli.Run([], TextWriter.Null, null!));
    }

    [Fact]
    public void ReportEscapesAndValidates()
    {
        var tricky = new Finding("SK074-R01", "error", "a|b\"c.cs", 3, "m|n");
        var md = Report.FindingsToMarkdown([tricky]);
        Assert.Contains("a\\|b\"c.cs:3", md, StringComparison.Ordinal);
        Assert.Contains("m\\|n", md, StringComparison.Ordinal);
        using var doc = JsonDocument.Parse(Report.FindingsToJson([tricky]));
        Assert.Equal("a|b\"c.cs", doc.RootElement.GetProperty("findings")[0].GetProperty("file").GetString());
        Assert.Contains("\"count\": 0", Report.FindingsToJson([]), StringComparison.Ordinal);
        Assert.Throws<ArgumentNullException>(() => Report.FindingsToJson(null!));
        Assert.Throws<ArgumentNullException>(() => Report.FindingsToMarkdown(null!));
        Assert.Throws<ArgumentNullException>(() => Report.RulesToJson(null!));
        Assert.Throws<ArgumentNullException>(() => Report.RulesToMarkdown(null!));
    }
}
