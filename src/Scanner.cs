using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Trysac.EfCoreMigrationsReview;

/// <summary>Static, line-based review of EF Core migrations and LINQ queries. Never executes the code.</summary>
public static class Scanner
{
    /// <summary>Default maximum number of files scanned in one run.</summary>
    public const int DefaultMaxFiles = 5000;

    /// <summary>Default maximum size of one file, in bytes.</summary>
    public const long DefaultMaxFileBytes = 2L * 1024 * 1024;

    private const int MaxStatementLines = 12;

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);
    private static readonly Regex UpHeader = Make(@"\bvoid\s+Up\s*\(");
    private static readonly Regex DownHeader = Make(@"\bvoid\s+Down\s*\(");
    private static readonly Regex MigrationMarker = Make(@"\bMigrationBuilder\b");
    private static readonly Regex DropCall = Make(@"\.Drop(?:Table|Column)\s*\(");
    private static readonly Regex BackupWord = Make("backup|archive", RegexOptions.IgnoreCase);
    private static readonly Regex AlterColumn = Make(@"\.AlterColumn\b");
    private static readonly Regex NotNullNew = Make(@"(?<![A-Za-z])nullable:\s*false");
    private static readonly Regex OldNullable = Make(@"oldNullable:\s*true");
    private static readonly Regex MaxLen = Make(@"(?<![A-Za-z])maxLength:\s*(\d{1,9})");
    private static readonly Regex OldMaxLen = Make(@"oldMaxLength:\s*(\d{1,9})");
    private static readonly Regex AddForeignKey = Make(@"\.AddForeignKey\s*\(");
    private static readonly Regex CreateIndex = Make(@"\.CreateIndex\s*\(");
    private static readonly Regex TableArg = Make(@"(?<![A-Za-z])table:\s*\x22(\w+)\x22");
    private static readonly Regex ColumnArg = Make(@"(?<![A-Za-z])columns?:\s*(?:new(?:\s*string)?\s*\[\]\s*\{\s*)?\x22(\w+)\x22");
    private static readonly Regex LineComment = Make(@"//[^\n]*");
    private static readonly Regex BlockComment = Make(@"(?s)/\*.*?\*/");
    private static readonly Regex LoopHeader = Make(@"\b(?:foreach|for|while)\s*\(");
    private static readonly Regex DbCall = Make(@"\b_?(?:[cC]ontext|[dD]b|ctx)\w*\.\w+\.(?:Find|FindAsync|First|FirstOrDefault|FirstOrDefaultAsync|Single|SingleOrDefault|SingleOrDefaultAsync|ToList|ToListAsync|Where|Count|CountAsync|Any|AnyAsync)\b");
    private static readonly Regex DbStart = Make(@"\b_?(?:[cC]ontext|[dD]b|ctx)\w*\.[A-Z]\w*");
    private static readonly Regex ReadMethod = Make(@"\.(?:Where|ToList|ToListAsync|ToArray|ToArrayAsync|OrderBy|FirstOrDefault|FirstOrDefaultAsync|Include|Any|AnyAsync)\s*\(");
    private static readonly Regex SelectCall = Make(@"\.Select\s*\(");
    private static readonly Regex WriteMarker = Make(@"SaveChanges|\.(?:Add|AddRange|AddAsync|Update|UpdateRange|Remove|RemoveRange|ExecuteUpdate|ExecuteDelete)\s*\(");
    private static readonly Regex ClientEval = Make(@"\.(?:ToList|ToArray|AsEnumerable|ToListAsync)\(\)\)?\s*\.Where\s*\(");

    /// <summary>Reviews the text of one source file.</summary>
    /// <param name="file">Display name of the file, used in the findings.</param>
    /// <param name="text">The C# source text.</param>
    /// <returns>The findings, sorted by file, line, rule and message.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="EfrevException">The text exceeds <see cref="DefaultMaxFileBytes"/> or analysis timed out.</exception>
    public static IReadOnlyList<Finding> ScanSource(string file, string text)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length > DefaultMaxFileBytes)
        {
            throw new EfrevException("input_too_large", "source text exceeds the size limit");
        }

        var lines = text.ReplaceLineEndings("\n").Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal))
            {
                lines[i] = string.Empty;
            }
        }

        List<Finding> found = [];
        try
        {
            var upIdx = FindLine(lines, UpHeader);
            if (upIdx >= 0 && MigrationMarker.IsMatch(text))
            {
                ScanMigration(file, lines, upIdx, found);
            }
            else
            {
                ScanQueries(file, lines, found);
            }
        }
        catch (RegexMatchTimeoutException)
        {
            throw new EfrevException("regex_timeout", "analysis timed out");
        }

        return Sort(found);
    }

    /// <summary>Reviews a file or every .cs file below a directory.</summary>
    /// <param name="path">A .cs file or a directory.</param>
    /// <param name="maxFiles">Maximum number of files to scan.</param>
    /// <param name="maxFileBytes">Maximum size of one file in bytes.</param>
    /// <returns>The findings, sorted by file, line, rule and message.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.</exception>
    /// <exception cref="EfrevException">The path is missing or a limit is exceeded.</exception>
    public static IReadOnlyList<Finding> ScanPath(string path, int maxFiles = DefaultMaxFiles, long maxFileBytes = DefaultMaxFileBytes)
    {
        ArgumentNullException.ThrowIfNull(path);
        List<(string Full, string Display)> files = [];
        if (File.Exists(path))
        {
            files.Add((path, Path.GetFileName(path)));
        }
        else if (Directory.Exists(path))
        {
            foreach (var candidate in Directory.EnumerateFiles(path, "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(path, candidate).Replace('\\', '/');
                if (!relative.EndsWith(".cs", StringComparison.Ordinal) || IsExcluded(relative))
                {
                    continue;
                }

                files.Add((candidate, relative));
                if (files.Count > maxFiles)
                {
                    throw new EfrevException("too_many_files", "too many files to scan");
                }
            }
        }
        else
        {
            throw new EfrevException("path_not_found", "path not found");
        }

        files.Sort((a, b) => string.CompareOrdinal(a.Display, b.Display));
        List<Finding> all = [];
        foreach (var (full, display) in files)
        {
            if (new FileInfo(full).Length > maxFileBytes)
            {
                throw new EfrevException("file_too_large", "file exceeds the size limit");
            }

            all.AddRange(ScanSource(display, File.ReadAllText(full)));
        }

        return Sort(all);
    }

    private static Regex Make(string pattern, RegexOptions options = RegexOptions.None) =>
        new(pattern, options | RegexOptions.CultureInvariant, RegexTimeout);

    private static bool IsExcluded(string relative)
    {
        var segments = relative.Split('/');
        for (var i = 0; i < segments.Length - 1; i++)
        {
            if (segments[i] is "bin" or "obj" or ".git")
            {
                return true;
            }
        }

        return false;
    }

    private static List<Finding> Sort(List<Finding> findings) =>
        findings.Distinct()
            .OrderBy(f => f.File, StringComparer.Ordinal)
            .ThenBy(f => f.Line)
            .ThenBy(f => f.RuleId, StringComparer.Ordinal)
            .ThenBy(f => f.Message, StringComparer.Ordinal)
            .ToList();

    private static void Add(List<Finding> found, string rule, string file, int line, string message) =>
        found.Add(new Finding(rule, Rules.Get(rule).Severity, file, line, message));

    private static int FindLine(string[] lines, Regex pattern)
    {
        for (var i = 0; i < lines.Length; i++)
        {
            if (pattern.IsMatch(lines[i]))
            {
                return i;
            }
        }

        return -1;
    }

    private static int LineOf(string text, int index)
    {
        var line = 1;
        for (var i = 0; i < index; i++)
        {
            if (text[i] == '\n')
            {
                line++;
            }
        }

        return line;
    }

    private static int BlockEnd(string[] lines, int start, int lookahead)
    {
        var depth = 0;
        var started = false;
        for (var i = start; i < lines.Length; i++)
        {
            foreach (var c in lines[i])
            {
                if (c == '{')
                {
                    depth++;
                    started = true;
                }
                else if (c == '}')
                {
                    depth--;
                }
            }

            if (started && depth <= 0)
            {
                return i;
            }

            if (!started && i >= start + lookahead)
            {
                return -1;
            }
        }

        return started ? lines.Length - 1 : -1;
    }

    private static (string Text, int End) Statement(string[] lines, int start)
    {
        var sb = new StringBuilder();
        var j = start;
        for (; j < lines.Length && j < start + MaxStatementLines; j++)
        {
            sb.Append(lines[j]).Append('\n');
            if (lines[j].Contains(';'))
            {
                break;
            }
        }

        return (sb.ToString(), Math.Min(j, lines.Length - 1));
    }

    private static int ParseNumber(Match match) =>
        int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);

    private static void ScanMigration(string file, string[] lines, int upIdx, List<Finding> found)
    {
        var upEnd = BlockEnd(lines, upIdx, 3);
        if (upEnd < 0)
        {
            upEnd = upIdx;
        }

        var backup = false;
        for (var i = upIdx; i <= upEnd; i++)
        {
            if (BackupWord.IsMatch(lines[i]))
            {
                backup = true;
            }
        }

        for (var i = upIdx; i <= upEnd; i++)
        {
            var line = lines[i];
            if (!backup && DropCall.IsMatch(line))
            {
                Add(found, "SK074-R01", file, i + 1, "Up drops a table or column with no backup step");
            }

            if (AlterColumn.IsMatch(line))
            {
                CheckAlter(file, lines, i, found);
            }

            if (AddForeignKey.IsMatch(line))
            {
                CheckForeignKey(file, lines, i, (upIdx, upEnd), found);
            }
        }

        CheckDown(file, lines, upIdx, found);
    }

    private static void CheckAlter(string file, string[] lines, int index, List<Finding> found)
    {
        var text = Statement(lines, index).Text;
        if (NotNullNew.IsMatch(text) && OldNullable.IsMatch(text) && !text.Contains("defaultValue", StringComparison.Ordinal))
        {
            Add(found, "SK074-R02", file, index + 1, "AlterColumn makes the column NOT NULL without a default value");
        }

        var newMax = MaxLen.Match(text);
        var oldMax = OldMaxLen.Match(text);
        if (newMax.Success && oldMax.Success && ParseNumber(newMax) < ParseNumber(oldMax))
        {
            Add(found, "SK074-R02", file, index + 1, "AlterColumn reduces the maximum length of the column");
        }
    }

    private static void CheckForeignKey(string file, string[] lines, int index, (int Start, int End) up, List<Finding> found)
    {
        var text = Statement(lines, index).Text;
        var table = TableArg.Match(text);
        var column = ColumnArg.Match(text);
        if (!table.Success || !column.Success)
        {
            return;
        }

        var quotedColumn = "\"" + column.Groups[1].Value + "\"";
        var tablePattern = Make(@"(?<![A-Za-z])table:\s*\x22" + Regex.Escape(table.Groups[1].Value) + @"\x22");
        for (var j = up.Start; j <= up.End; j++)
        {
            if (!CreateIndex.IsMatch(lines[j]))
            {
                continue;
            }

            var indexText = Statement(lines, j).Text;
            if (tablePattern.IsMatch(indexText) && indexText.Contains(quotedColumn, StringComparison.Ordinal))
            {
                return;
            }
        }

        Add(found, "SK074-R07", file, index + 1, "Foreign key added without a CreateIndex on its column");
    }

    private static void CheckDown(string file, string[] lines, int upIdx, List<Finding> found)
    {
        var downIdx = FindLine(lines, DownHeader);
        if (downIdx < 0)
        {
            Add(found, "SK074-R06", file, upIdx + 1, "Migration has no Down method");
            return;
        }

        var end = BlockEnd(lines, downIdx, 3);
        if (end < 0)
        {
            return;
        }

        var body = string.Join('\n', lines[downIdx..(end + 1)]);
        var open = body.IndexOf('{');
        var close = body.LastIndexOf('}');
        var inner = open >= 0 && close > open ? body[(open + 1)..close] : string.Empty;
        inner = LineComment.Replace(BlockComment.Replace(inner, string.Empty), string.Empty);
        if (inner.Trim().Length == 0)
        {
            Add(found, "SK074-R06", file, downIdx + 1, "Down method is empty");
        }
    }

    private static void ScanQueries(string file, string[] lines, List<Finding> found)
    {
        var text = string.Join('\n', lines);
        foreach (Match match in ClientEval.Matches(text))
        {
            Add(found, "SK074-R04", file, LineOf(text, match.Index), "ToList/ToArray/AsEnumerable before Where evaluates the filter on the client");
        }

        ScanLoops(file, lines, found);
        ScanTracking(file, lines, text, found);
    }

    private static void ScanLoops(string file, string[] lines, List<Finding> found)
    {
        HashSet<int> reported = [];
        for (var i = 0; i < lines.Length; i++)
        {
            if (!LoopHeader.IsMatch(lines[i]))
            {
                continue;
            }

            var end = BlockEnd(lines, i, 1);
            var last = end >= 0 ? end : Math.Min(i + 1, lines.Length - 1);
            for (var j = i + 1; j <= last; j++)
            {
                if (DbCall.IsMatch(lines[j]) && reported.Add(j))
                {
                    Add(found, "SK074-R03", file, j + 1, "Database query inside a loop (possible N+1)");
                }
            }
        }
    }

    private static void ScanTracking(string file, string[] lines, string text, List<Finding> found)
    {
        if (WriteMarker.IsMatch(text))
        {
            return;
        }

        var skipUntil = -1;
        for (var i = 0; i < lines.Length; i++)
        {
            if (i <= skipUntil || !DbStart.IsMatch(lines[i]))
            {
                continue;
            }

            var (statement, end) = Statement(lines, i);
            skipUntil = end;
            if (ReadMethod.IsMatch(statement)
                && !statement.Contains("AsNoTracking", StringComparison.Ordinal)
                && !statement.Contains("AsTracking", StringComparison.Ordinal)
                && !SelectCall.IsMatch(statement))
            {
                Add(found, "SK074-R05", file, i + 1, "Read-only query without AsNoTracking");
            }
        }
    }
}
