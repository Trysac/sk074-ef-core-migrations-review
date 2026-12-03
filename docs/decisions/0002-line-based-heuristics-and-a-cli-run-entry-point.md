# Line-based heuristics and a Cli.Run entry point

Status: accepted (generated, pending human review)

## Context

The tool reviews EF Core migrations and LINQ queries offline without running dotnet or a database, and the library project cannot gain an executable project in this repository.

## Decision

Analyse source text line by line with timeout-guarded regular expressions and brace matching (no Roslyn dependency), emit deterministic sorted json or markdown, and expose the efrev commands as the static Cli.Run(args, output, error) with exit codes 0, 1 and 2. Files, file sizes and regex time are capped and fail with EfrevException carrying a stable code.

## Consequences

There are no dependencies and the output is byte-stable. The rules are heuristics: strings containing braces, non-standard variable names and indexes defined in other migrations can cause misses or false positives, which docs/rules.md documents. A thin console project can wrap Cli.Run to give a real efrev executable.
