namespace Trysac.EfCoreMigrationsReview;

/// <summary>One review finding.</summary>
/// <param name="RuleId">Rule id such as SK074-R01.</param>
/// <param name="Severity">error, warning or info.</param>
/// <param name="File">Path of the file, relative to the scanned root, with forward slashes.</param>
/// <param name="Line">One-based line number.</param>
/// <param name="Message">Short description of the finding.</param>
public sealed record Finding(string RuleId, string Severity, string File, int Line, string Message);

/// <summary>Description of one rule.</summary>
/// <param name="Id">Rule id.</param>
/// <param name="Severity">Severity of its findings.</param>
/// <param name="Title">Short title.</param>
public sealed record RuleInfo(string Id, string Severity, string Title);

/// <summary>Catalog of the rules.</summary>
public static class Rules
{
    /// <summary>Gets every rule, in id order.</summary>
    public static IReadOnlyList<RuleInfo> All { get; } =
    [
        new("SK074-R01", "error", "DropTable or DropColumn in Up without a backup"),
        new("SK074-R02", "error", "AlterColumn shrinks a length or becomes NOT NULL without a default"),
        new("SK074-R03", "warning", "Database query inside a loop (possible N+1)"),
        new("SK074-R04", "warning", "ToList before Where (client-side evaluation)"),
        new("SK074-R05", "info", "Read-only query without AsNoTracking"),
        new("SK074-R06", "warning", "Migration without a Down body"),
        new("SK074-R07", "warning", "Foreign key added without CreateIndex"),
    ];

    /// <summary>Gets one rule by id.</summary>
    /// <param name="id">The rule id.</param>
    /// <returns>The rule.</returns>
    /// <exception cref="ArgumentException">The id is unknown.</exception>
    public static RuleInfo Get(string id)
    {
        foreach (var rule in All)
        {
            if (rule.Id == id)
            {
                return rule;
            }
        }

        throw new ArgumentException("unknown rule id", nameof(id));
    }
}
