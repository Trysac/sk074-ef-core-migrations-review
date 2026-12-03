# Usage

## Commands

- `efrev scan PATH [--format json|md]` scans a `.cs` file or every `.cs` file below a directory
  (folders named `bin`, `obj` and `.git` are skipped). The default format is `md`.
- `efrev rules [--format json|md]` prints the rule catalog.
- `efrev --help` prints the usage.

In this package the command is the static method `Cli.Run(args, output, error)`; it returns the exit code.

## Flags

- `--format json|md` or `--format=json|md`.

## Exit codes

- `0` no findings.
- `1` findings.
- `2` usage error, missing path, or a limit exceeded (at most 5000 files, 2 MiB per file).

## Output

Findings are sorted by file, line, rule and message; paths are relative to the scanned root with `/`.
JSON has `count` and `findings` (`rule`, `severity`, `file`, `line`, `message`). Two runs on the
same input give identical bytes.

## Scope

The tool reads source text only. It does not run migrations, compare with a real database, analyse
Dapper or NHibernate code, or measure performance.
