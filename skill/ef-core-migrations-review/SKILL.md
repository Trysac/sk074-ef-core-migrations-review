---
name: ef-core-migrations-review
description: "Review EF Core migrations and LINQ queries in source files: destructive operations, N+1 patterns, client-side evaluation, missing indexes and AsNoTracking. Static, offline. Use when adding an EF Core migration or a LINQ query is slow."
metadata:
  version: "1.0.0"
---

# EF Core migrations review (lite)

## When to use

- A migration was added or generated (files under `Migrations/`).
- A query is slow, the logs show N+1, or a DbContext or repository is under review.

## When NOT to use

- Migrations in Flyway, Liquibase, goose or sqlx: use zero-downtime-migrations.
- A plan from a real database: use postgres-explain-review or mysql-explain-tuning with the exported EXPLAIN.
- General .NET code review: use dotnet-modern.
- Porting from EF6 on .NET Framework: use dotnet-framework-to-net8-migration.
- Confirming client-side evaluation at runtime: the scan is static; check EF Core logs for confirmation.

## Agent flow

1. Locate `Migrations/*.cs` and the query code.
2. Run `sh scripts/scan.sh PATH`. It covers three rules: R01 (drop without backup), R04 (`ToList` before `Where`), R06 (missing or empty `Down`).
3. Classify each finding: destructive, performance or correctness.
4. Propose a two-step expand/contract migration for destructive changes.
5. Suggest `Include`, a projection or `AsNoTracking` for query findings.
6. Check that the suggested diff compiles conceptually.
7. Write a short Markdown report.

## Scripts

`scripts/scan.sh PATH` prints `file:line: RULE message` and exits 0 (clean), 1 (findings) or 2 (usage). It uses only find, sort and awk and needs no build.

## Checklist

See `references/checklist.md`. The script is a heuristic: read every finding in context.
Use it on your own code only.
