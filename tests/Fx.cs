namespace Trysac.EfCoreMigrationsReview.Tests;

/// <summary>Inert sample sources used by the tests; never executed. A single quote stands for a double quote.</summary>
internal static class Fx
{
    public const string Add = "        migrationBuilder.AddColumn<int>(name: 'Age', table: 'Users', nullable: true);";
    public const string Drop = "        migrationBuilder.DropColumn(name: 'Age', table: 'Users');";
    public const string Fk = "        migrationBuilder.AddForeignKey(\n            name: 'FK_Orders_Users_UserId',\n            table: 'Orders',\n            column: 'UserId',\n            principalTable: 'Users',\n            principalColumn: 'Id');";
    public const string Index = "        migrationBuilder.CreateIndex(\n            name: 'IX_Orders_UserId',\n            table: 'Orders',\n            column: 'UserId');";
    public const string AlterNotNull = "        migrationBuilder.AlterColumn<string>(\n            name: 'Email',\n            table: 'Users',\n            nullable: false,\n            oldClrType: typeof(string),\n            oldNullable: true);";

    public static string Q(string text) => text.Replace('\'', '"');

    /// <summary>Builds a migration; the first Up line is line 7, the Down header (when present) is line 10.</summary>
    public static string Mig(string up, string? down) =>
        Q("using Microsoft.EntityFrameworkCore.Migrations;\nnamespace Demo;\npublic partial class M1 : Migration\n{\n    protected override void Up(MigrationBuilder migrationBuilder)\n    {\n"
            + up + "\n    }\n"
            + (down is null ? string.Empty : "\n    protected override void Down(MigrationBuilder migrationBuilder)\n    {\n" + down + "\n    }\n")
            + "}\n");

    /// <summary>Wraps statements in a class; the first body line is line 5.</summary>
    public static string Cls(string body) =>
        Q("public class Repo\n{\n    public void Run()\n    {\n" + body + "\n    }\n}\n");
}

/// <summary>A temporary directory removed on dispose.</summary>
internal sealed class TempDir : IDisposable
{
    public TempDir()
    {
        Root = Path.Combine(Path.GetTempPath(), "efrev-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public void Write(string relative, string content)
    {
        var full = Path.Combine(Root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    public void Dispose() => Directory.Delete(Root, true);
}
