# Rules

Every rule is a line-based heuristic over source text, not a compiler analysis; comment-only lines
are ignored.

## SK074-R01

**What:** `DropTable` or `DropColumn` inside `Up`. **Why:** the data is lost on deploy. **Fix:** copy the
data first (a `Sql` step that mentions a backup or archive table) or use expand/contract: stop
writing the column, release, then drop it in a later migration. **Caveat:** any line in `Up` containing
"backup" or "archive" silences the rule.

## SK074-R02

**What:** `AlterColumn` that sets `nullable: false` (with `oldNullable: true`) and no `defaultValue`, or whose
`maxLength` is lower than `oldMaxLength`. **Why:** existing NULLs or long values make the migration
fail or truncate data. **Fix:** backfill first, add a default, or widen in a separate step.
**Caveat:** needs the scaffolded `old*` arguments.

## SK074-R03

**What:** a call such as `context.Orders.Find(id)` inside `foreach`, `for` or `while`. **Why:** one
round trip per iteration (N+1). **Fix:** load once with `Where(x => ids.Contains(x.Id))`, `Include`
or a projection. **Caveat:** only direct calls on a variable named like `context`, `db` or `ctx`.

## SK074-R04

**What:** `ToList()`, `ToArray()` or `AsEnumerable()` followed by `.Where(`. **Why:** the filter runs in
memory after loading every row. **Fix:** put `Where` before the materialising call.
**Caveat:** it cannot tell a DbSet from an in-memory list.

## SK074-R05

**What:** a read query (`Where`, `ToList`, `Include`, ...) on a context-like variable without
`AsNoTracking` and without a projection. **Why:** change tracking costs memory and time on read-only
paths. **Fix:** add `AsNoTracking()`. **Caveat:** files that write (`SaveChanges`, `Add(`, `Remove(`, ...)
are skipped because tracking may be wanted.

## SK074-R06

**What:** a migration with no `Down` method or an empty `Down` body. **Why:** the change cannot be
rolled back. **Fix:** write the inverse operations or throw `NotSupportedException` on purpose.
**Caveat:** expression-bodied `Down` is accepted.

## SK074-R07

**What:** `AddForeignKey` with no `CreateIndex` on the same table and column in `Up`. **Why:** joins and
cascades on the foreign key scan the table. **Fix:** add `CreateIndex` for the column.
**Caveat:** only the first column of a composite key is checked, and indexes created in other
migrations are not seen.
