# Trysac.EfCoreMigrationsReview

Review EF Core migrations and LINQ queries in C# source files: destructive operations, N+1 patterns,
client-side evaluation, missing indexes and AsNoTracking. Static and offline: it never runs
`dotnet`, never touches a database, never reads environment variables and uses no network.

## Install

```
dotnet add package Trysac.EfCoreMigrationsReview
```

Or run from a checkout: `dotnet run --project cli -- scan PATH`. The free skill under
`skill/ef-core-migrations-review/` needs no build at all.

## Usage

```
dotnet run --project cli -- scan src --format md
```

Commands: `efrev scan PATH [--format json|md]` and `efrev rules [--format json|md]`.
Output for a migration whose `Up` drops a column:

```
# EF Core review

Found 1 finding(s).

| Rule | Severity | Location | Message |
|---|---|---|---|
| SK074-R01 | error | Migrations/20240101_Drop.cs:7 | Up drops a table or column with no backup step |
```

Rules: R01 drop without backup, R02 NOT NULL or shorter column, R03 query in a loop, R04 `ToList`
before `Where`, R05 read without `AsNoTracking`, R06 missing or empty `Down`, R07 foreign key
without index. See `docs/rules.md` and `docs/usage.md`. The rules are line-based heuristics.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | no findings |
| 1 | at least one finding |
| 2 | usage error (bad command, flag, format or path) |
