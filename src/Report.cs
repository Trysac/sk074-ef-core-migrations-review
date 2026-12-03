using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Trysac.EfCoreMigrationsReview;

/// <summary>Deterministic json and markdown renderers.</summary>
public static class Report
{
    /// <summary>Renders findings as indented JSON ending with a line feed.</summary>
    /// <param name="findings">The findings, already sorted.</param>
    /// <returns>The JSON text.</returns>
    public static string FindingsToJson(IReadOnlyList<Finding> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);
        return WriteJson(w =>
        {
            w.WriteStartObject();
            w.WriteNumber("count", findings.Count);
            w.WriteStartArray("findings");
            foreach (var f in findings)
            {
                w.WriteStartObject();
                w.WriteString("rule", f.RuleId);
                w.WriteString("severity", f.Severity);
                w.WriteString("file", f.File);
                w.WriteNumber("line", f.Line);
                w.WriteString("message", f.Message);
                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteEndObject();
        });
    }

    /// <summary>Renders findings as a markdown report.</summary>
    /// <param name="findings">The findings, already sorted.</param>
    /// <returns>The markdown text.</returns>
    public static string FindingsToMarkdown(IReadOnlyList<Finding> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);
        var sb = new StringBuilder();
        sb.Append("# EF Core review\n\n");
        if (findings.Count == 0)
        {
            sb.Append("No findings.\n");
            return sb.ToString();
        }

        sb.Append("Found ").Append(findings.Count.ToString(CultureInfo.InvariantCulture)).Append(" finding(s).\n\n");
        sb.Append("| Rule | Severity | Location | Message |\n|---|---|---|---|\n");
        foreach (var f in findings)
        {
            sb.Append("| ").Append(f.RuleId).Append(" | ").Append(f.Severity).Append(" | ")
                .Append(Cell(f.File)).Append(':').Append(f.Line.ToString(CultureInfo.InvariantCulture))
                .Append(" | ").Append(Cell(f.Message)).Append(" |\n");
        }

        return sb.ToString();
    }

    /// <summary>Renders the rule catalog as JSON.</summary>
    /// <param name="rules">The rules.</param>
    /// <returns>The JSON text.</returns>
    public static string RulesToJson(IReadOnlyList<RuleInfo> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return WriteJson(w =>
        {
            w.WriteStartObject();
            w.WriteStartArray("rules");
            foreach (var r in rules)
            {
                w.WriteStartObject();
                w.WriteString("id", r.Id);
                w.WriteString("severity", r.Severity);
                w.WriteString("title", r.Title);
                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteEndObject();
        });
    }

    /// <summary>Renders the rule catalog as markdown.</summary>
    /// <param name="rules">The rules.</param>
    /// <returns>The markdown text.</returns>
    public static string RulesToMarkdown(IReadOnlyList<RuleInfo> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var sb = new StringBuilder();
        sb.Append("# Rules\n\n| Id | Severity | Title |\n|---|---|---|\n");
        foreach (var r in rules)
        {
            sb.Append("| ").Append(r.Id).Append(" | ").Append(r.Severity).Append(" | ").Append(Cell(r.Title)).Append(" |\n");
        }

        return sb.ToString();
    }

    private static string Cell(string value) => value.Replace("|", "\\|", StringComparison.Ordinal);

    private static string WriteJson(Action<Utf8JsonWriter> write)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, NewLine = "\n" }))
        {
            write(writer);
        }

        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }
}
