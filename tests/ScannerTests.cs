using Xunit;

namespace Trysac.EfCoreMigrationsReview.Tests;

/// <summary>Unit tests of the rules: one positive and one negative case each.</summary>
public class ScannerTests
{
    private static string Ids(string source) =>
        string.Join(",", Scanner.ScanSource("f.cs", source).Select(f => f.RuleId));

    private static Finding One(string source) => Assert.Single(Scanner.ScanSource("f.cs", source));

    [Fact]
    public void DropColumnIsR01()
    {
        var f = One(Fx.Mig(Fx.Drop, Fx.Add));
        Assert.Equal("SK074-R01", f.RuleId);
        Assert.Equal(7, f.Line);
        Assert.Equal("error", f.Severity);
        Assert.Equal("f.cs", f.File);
    }

    [Fact]
    public void DropTableIsR01()
    {
        Assert.Equal("SK074-R01", Ids(Fx.Mig("        migrationBuilder.DropTable(name: 'Users');", Fx.Add)));
    }

    [Fact]
    public void DropWithBackupIsClean()
    {
        var up = "        migrationBuilder.Sql('INSERT INTO UsersBackup SELECT * FROM Users');\n        migrationBuilder.DropTable(name: 'Users');";
        Assert.Equal(string.Empty, Ids(Fx.Mig(up, Fx.Add)));
    }

    [Fact]
    public void AddColumnAndDropInDownAreClean()
    {
        Assert.Equal(string.Empty, Ids(Fx.Mig(Fx.Add, Fx.Add)));
        Assert.Equal(string.Empty, Ids(Fx.Mig(Fx.Add, Fx.Drop)));
    }

    [Fact]
    public void NotNullWithoutDefaultIsR02()
    {
        var f = One(Fx.Mig(Fx.AlterNotNull, Fx.Add));
        Assert.Equal("SK074-R02", f.RuleId);
        Assert.Equal(7, f.Line);
    }

    [Fact]
    public void NotNullWithDefaultIsClean()
    {
        var up = Fx.AlterNotNull.Replace("nullable: false,", "nullable: false,\n            defaultValue: '',", StringComparison.Ordinal);
        Assert.Equal(string.Empty, Ids(Fx.Mig(up, Fx.Add)));
    }

    [Fact]
    public void NotNullOnAlreadyRequiredColumnIsClean()
    {
        var up = Fx.AlterNotNull.Replace("            oldNullable: true);", "            oldMaxLength: 0);", StringComparison.Ordinal);
        Assert.Equal(string.Empty, Ids(Fx.Mig(up, Fx.Add)));
    }

    [Fact]
    public void ShorterMaxLengthIsR02()
    {
        var up = "        migrationBuilder.AlterColumn<string>(\n            name: 'Name',\n            table: 'Users',\n            maxLength: 50,\n            oldClrType: typeof(string),\n            oldMaxLength: 100);";
        Assert.Equal("SK074-R02", Ids(Fx.Mig(up, Fx.Add)));
        Assert.Equal(string.Empty, Ids(Fx.Mig(up.Replace("maxLength: 50", "maxLength: 200", StringComparison.Ordinal), Fx.Add)));
        Assert.Equal(string.Empty, Ids(Fx.Mig(up.Replace("oldMaxLength: 100", "oldNullable: true", StringComparison.Ordinal), Fx.Add)));
    }

    [Fact]
    public void QueryInsideForeachIsR03()
    {
        var f = One(Fx.Cls("        foreach (var id in ids)\n        {\n            var o = await context.Orders.FindAsync(id);\n        }"));
        Assert.Equal("SK074-R03", f.RuleId);
        Assert.Equal(7, f.Line);
    }

    [Fact]
    public void QueryInBracelessLoopIsR03()
    {
        var f = One(Fx.Cls("        foreach (var id in ids)\n            context.Orders.Find(id);"));
        Assert.Equal("SK074-R03", f.RuleId);
        Assert.Equal(6, f.Line);
    }

    [Fact]
    public void QueriesOutsideLoopsAreNotR03()
    {
        Assert.Equal(string.Empty, Ids(Fx.Cls("        var o = context.Orders.Find(1);")));
        Assert.Equal(string.Empty, Ids(Fx.Cls("        foreach (var o in orders)\n        {\n            total += o.Amount;\n        }")));
        Assert.Equal(string.Empty, Ids(Fx.Cls("        foreach (var o in context.Orders.AsNoTracking().Where(x => x.Id > 1))\n        {\n            total++;\n        }")));
    }

    [Fact]
    public void ToListBeforeWhereIsR04()
    {
        var f = One(Fx.Cls("        var u = context.Users.AsNoTracking().ToList().Where(x => x.Active).ToList();"));
        Assert.Equal("SK074-R04", f.RuleId);
        Assert.Equal(5, f.Line);
        Assert.Equal("SK074-R04", One(Fx.Cls("        var u = context.Users.AsNoTracking().ToList()\n            .Where(x => x.Active);")).RuleId);
        Assert.Equal("SK074-R04", One(Fx.Cls("        var u = (await context.Users.AsNoTracking().ToListAsync()).Where(x => x.Active);")).RuleId);
    }

    [Fact]
    public void WhereBeforeToListIsNotR04()
    {
        Assert.Equal(string.Empty, Ids(Fx.Cls("        var u = context.Users.AsNoTracking().Where(x => x.Active).ToList();")));
        Assert.Equal(string.Empty, Ids(Fx.Cls("        var n = context.Users.AsNoTracking().ToList().Count;")));
    }

    [Fact]
    public void ReadWithoutAsNoTrackingIsR05()
    {
        var f = One(Fx.Cls("        var u = context.Users.Where(x => x.Active).ToList();"));
        Assert.Equal("SK074-R05", f.RuleId);
        Assert.Equal(5, f.Line);
        Assert.Equal("SK074-R05", One(Fx.Cls("        var u = context.Users\n            .Where(x => x.Active)\n            .ToList();")).RuleId);
    }

    [Fact]
    public void TrackedReadsThatAreFineAreNotR05()
    {
        Assert.Equal(string.Empty, Ids(Fx.Cls("        var u = context.Users.AsNoTracking().Where(x => x.Active).ToList();")));
        Assert.Equal(string.Empty, Ids(Fx.Cls("        var u = context.Users.Where(x => x.Active).ToList();\n        context.SaveChanges();")));
        Assert.Equal(string.Empty, Ids(Fx.Cls("        var u = context.Users.Where(x => x.Active).Select(x => x.Name).ToList();")));
    }

    [Fact]
    public void MissingDownIsR06()
    {
        var f = One(Fx.Mig(Fx.Add, null));
        Assert.Equal("SK074-R06", f.RuleId);
        Assert.Equal(5, f.Line);
    }

    [Fact]
    public void EmptyDownIsR06()
    {
        var f = One(Fx.Mig(Fx.Add, "        // nothing"));
        Assert.Equal("SK074-R06", f.RuleId);
        Assert.Equal(10, f.Line);
        Assert.Equal("SK074-R06", Ids(Fx.Mig(Fx.Add, "        /* nothing */")));
    }

    [Fact]
    public void DownWithBodyIsClean()
    {
        Assert.Equal(string.Empty, Ids(Fx.Mig(Fx.Add, "        throw new NotSupportedException();")));
    }

    [Fact]
    public void ForeignKeyWithoutIndexIsR07()
    {
        var f = One(Fx.Mig(Fx.Fk, Fx.Add));
        Assert.Equal("SK074-R07", f.RuleId);
        Assert.Equal(7, f.Line);
        var arrayForm = Fx.Fk.Replace("column: 'UserId'", "columns: new[] { 'UserId' }", StringComparison.Ordinal);
        Assert.Equal("SK074-R07", Ids(Fx.Mig(arrayForm, Fx.Add)));
        var typed = Fx.Fk.Replace("column: 'UserId'", "columns: new string[] { 'UserId' }", StringComparison.Ordinal);
        Assert.Equal("SK074-R07", Ids(Fx.Mig(typed, Fx.Add)));
    }

    [Fact]
    public void ForeignKeyWithIndexIsClean()
    {
        Assert.Equal(string.Empty, Ids(Fx.Mig(Fx.Index + "\n" + Fx.Fk, Fx.Add)));
        Assert.Equal(string.Empty, Ids(Fx.Mig(Fx.Fk + "\n" + Fx.Index, Fx.Add)));
    }

    [Fact]
    public void IndexOnAnotherTableDoesNotCount()
    {
        var other = Fx.Index.Replace("table: 'Orders'", "table: 'Other'", StringComparison.Ordinal);
        Assert.Equal("SK074-R07", Ids(Fx.Mig(other + "\n" + Fx.Fk, Fx.Add)));
        var otherColumn = Fx.Index.Replace("column: 'UserId'", "column: 'Other'", StringComparison.Ordinal);
        Assert.Equal("SK074-R07", Ids(Fx.Mig(otherColumn + "\n" + Fx.Fk, Fx.Add)));
    }

    [Fact]
    public void ForeignKeyWithoutColumnIsIgnored()
    {
        var noColumn = Fx.Fk.Replace("            column: 'UserId',\n", string.Empty, StringComparison.Ordinal);
        Assert.Equal(string.Empty, Ids(Fx.Mig(noColumn, Fx.Add)));
    }

    [Fact]
    public void ExpressionBodiedMigrationIsHandled()
    {
        var source = "using Microsoft.EntityFrameworkCore.Migrations;\npublic class M : Migration\n{\n    protected override void Up(MigrationBuilder b) => b.DropTable(\"X\");\n    protected override void Down(MigrationBuilder b) => b.CreateTable(\"X\");\n}\n";
        Assert.Equal("SK074-R01", Ids(source));
    }

    [Fact]
    public void UnrelatedAndSnapshotSourcesAreClean()
    {
        Assert.Equal(string.Empty, Ids("public class Plain { }\n"));
        Assert.Equal(string.Empty, Ids("partial class Snap : ModelSnapshot { void BuildModel(ModelBuilder modelBuilder) { } }\n"));
        Assert.Equal(string.Empty, Ids(string.Empty));
    }

    [Fact]
    public void CommentedCodeIsIgnored()
    {
        Assert.Equal(string.Empty, Ids(Fx.Mig("        // migrationBuilder.DropTable(name: 'Users');\n" + Fx.Add, Fx.Add)));
    }

    [Fact]
    public void FindingsAreSortedByLineAndStable()
    {
        var source = Fx.Mig(Fx.Drop, null);
        Assert.Equal("SK074-R06,SK074-R01", Ids(source));
        Assert.Equal(Scanner.ScanSource("f.cs", source), Scanner.ScanSource("f.cs", source));
    }

    [Fact]
    public void ScanSourceValidatesInput()
    {
        Assert.Throws<ArgumentNullException>(() => Scanner.ScanSource(null!, "x"));
        Assert.Throws<ArgumentNullException>(() => Scanner.ScanSource("f.cs", null!));
        var error = Assert.Throws<EfrevException>(() => Scanner.ScanSource("f.cs", new string('a', (2 * 1024 * 1024) + 1)));
        Assert.Equal("input_too_large", error.Code);
    }

    [Fact]
    public void ScanPathReadsDirectoriesWithRelativeSortedPaths()
    {
        using var dir = new TempDir();
        dir.Write("Migrations/20240101_Drop.cs", Fx.Mig(Fx.Drop, Fx.Add));
        dir.Write("A.cs", Fx.Cls("        var u = context.Users.Where(x => x.Active).ToList();"));
        dir.Write("notes.txt", "x");
        dir.Write("obj/Skip.cs", Fx.Mig(Fx.Drop, Fx.Add));
        dir.Write("bin/Debug/Skip.cs", Fx.Mig(Fx.Drop, Fx.Add));
        var found = Scanner.ScanPath(dir.Root);
        Assert.Equal("A.cs,Migrations/20240101_Drop.cs", string.Join(",", found.Select(f => f.File)));
    }

    [Fact]
    public void ScanPathReadsASingleFile()
    {
        using var dir = new TempDir();
        dir.Write("Single.cs", Fx.Mig(Fx.Drop, Fx.Add));
        var found = Scanner.ScanPath(Path.Combine(dir.Root, "Single.cs"));
        Assert.Equal("Single.cs", Assert.Single(found).File);
        Assert.DoesNotContain(Scanner.ScanPath(dir.Root + "", 5, 1_000_000), f => f.RuleId == "none");
    }

    [Fact]
    public void ScanPathEnforcesLimits()
    {
        using var dir = new TempDir();
        dir.Write("A.cs", "public class A { }");
        dir.Write("B.cs", "public class B { }");
        Assert.Equal("path_not_found", Assert.Throws<EfrevException>(() => Scanner.ScanPath(Path.Combine(dir.Root, "missing"))).Code);
        Assert.Equal("too_many_files", Assert.Throws<EfrevException>(() => Scanner.ScanPath(dir.Root, 1)).Code);
        Assert.Equal("file_too_large", Assert.Throws<EfrevException>(() => Scanner.ScanPath(dir.Root, 10, 5)).Code);
        Assert.Throws<ArgumentNullException>(() => Scanner.ScanPath(null!));
    }

    [Fact]
    public void ScanPathOnAnEmptyDirectoryIsClean()
    {
        using var dir = new TempDir();
        Assert.Empty(Scanner.ScanPath(dir.Root));
    }

    [Fact]
    public void RuleCatalogIsComplete()
    {
        Assert.Equal("SK074-R01,SK074-R02,SK074-R03,SK074-R04,SK074-R05,SK074-R06,SK074-R07", string.Join(",", Rules.All.Select(r => r.Id)));
        Assert.Equal("error", Rules.Get("SK074-R01").Severity);
        Assert.Throws<ArgumentException>(() => Rules.Get("nope"));
    }

    [Fact]
    public void ExceptionCarriesCodeMessageAndCause()
    {
        var cause = new InvalidOperationException("cause");
        Assert.Equal("efrev_error", new EfrevException().Code);
        Assert.Equal("m", new EfrevException("m").Message);
        Assert.Equal("efrev_error", new EfrevException("m").Code);
        Assert.Equal("c", new EfrevException("c", "m").Code);
        Assert.Same(cause, new EfrevException("m", cause).InnerException);
        Assert.Equal("efrev_error", new EfrevException("m", cause).Code);
    }
}
