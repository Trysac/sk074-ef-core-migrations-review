# Review checklist (lite)

## Migrations

- [ ] SK074-R01: no `DropTable` or `DropColumn` in `Up` unless the data was copied first.
- [ ] SK074-R06: every migration has a real `Down` (inverse operations, or a deliberate throw).
- [ ] Changes to NOT NULL have a default or a backfill step.
- [ ] Column length is never reduced in the same step as the data change.
- [ ] Every added foreign key has an index.

## Queries

- [ ] SK074-R04: `Where` comes before `ToList`, `ToArray` and `AsEnumerable`.
- [ ] No query inside a loop; load once with `Include` or `Where(x => ids.Contains(x.Id))`.
- [ ] Read-only paths use `AsNoTracking`.

## Safe drop (expand/contract)

1. Release A: stop reading and writing the column.
2. Release B: drop the column in a migration after the data is archived.
