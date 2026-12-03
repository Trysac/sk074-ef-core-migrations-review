namespace Trysac.EfCoreMigrationsReview;

/// <summary>Command line front end: <c>efrev scan PATH [--format json|md]</c> and <c>efrev rules</c>.</summary>
public static class Cli
{
    /// <summary>Exit code when nothing was found.</summary>
    public const int ExitOk = 0;

    /// <summary>Exit code when there are findings.</summary>
    public const int ExitFindings = 1;

    /// <summary>Exit code on a usage error.</summary>
    public const int ExitUsage = 2;

    private const string UsageText = "usage: efrev scan PATH [--format json|md]\n       efrev rules [--format json|md]\n";

    /// <summary>Runs the command line. Reads no environment variables and uses no network.</summary>
    /// <param name="args">The arguments after the program name.</param>
    /// <param name="output">Receives the report.</param>
    /// <param name="error">Receives usage and error messages.</param>
    /// <returns>The exit code: 0 no findings, 1 findings, 2 usage error.</returns>
    public static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        if (args.Count == 0)
        {
            return Usage(error, "missing command");
        }

        var command = args[0];
        if (command is "-h" or "--help")
        {
            output.Write(UsageText);
            return ExitOk;
        }

        if (command is not ("scan" or "rules"))
        {
            return Usage(error, "unknown command");
        }

        string? path = null;
        var format = "md";
        var i = 1;
        while (i < args.Count)
        {
            var arg = args[i];
            if (arg == "--format")
            {
                if (i + 1 >= args.Count)
                {
                    return Usage(error, "--format needs a value");
                }

                format = args[i + 1];
                i += 2;
                continue;
            }

            if (arg.StartsWith("--format=", StringComparison.Ordinal))
            {
                format = arg["--format=".Length..];
                i++;
                continue;
            }

            if (arg.StartsWith('-'))
            {
                return Usage(error, "unknown option");
            }

            if (path is not null)
            {
                return Usage(error, "unexpected argument");
            }

            path = arg;
            i++;
        }

        if (format is not ("json" or "md"))
        {
            return Usage(error, "format must be json or md");
        }

        if (command == "rules")
        {
            if (path is not null)
            {
                return Usage(error, "rules takes no path");
            }

            output.Write(format == "json" ? Report.RulesToJson(Rules.All) : Report.RulesToMarkdown(Rules.All));
            return ExitOk;
        }

        if (path is null)
        {
            return Usage(error, "scan needs a path");
        }

        IReadOnlyList<Finding> findings;
        try
        {
            findings = Scanner.ScanPath(path);
        }
        catch (EfrevException ex)
        {
            error.Write("efrev: " + ex.Message + "\n");
            return ExitUsage;
        }

        output.Write(format == "json" ? Report.FindingsToJson(findings) : Report.FindingsToMarkdown(findings));
        return findings.Count == 0 ? ExitOk : ExitFindings;
    }

    private static int Usage(TextWriter error, string message)
    {
        error.Write("efrev: " + message + "\n" + UsageText);
        return ExitUsage;
    }
}
