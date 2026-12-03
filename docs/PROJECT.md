# Project record

## Objective

Review EF Core migrations and LINQ queries in source files: destructive operations, N+1 patterns, client-side evaluation, missing indexes and AsNoTracking. Static, offline

## Scope

- In scope: the public API documented in [README.md](../README.md), documented and tested.
- Out of scope: anything that needs dependencies or I/O without an accepted ADR.

## Timeline

| Date | Event |
|---|---|
| 2026 | Repository created from the factory utility template. |

## Effort metrics

Measured values only; a value that has not been measured stays "pending measurement".

| Metric | Value |
|---|---|
| Tokens (input / output) | 695859 / 328195 |
| Hours (human) | pending measurement |
| Cost (USD) | 1.9885 |

## Factory run sk074 (measured from API usage)

| Date (UTC) | Phase | Model | Batch | Input | Output | Cache write | Cache read | Cost (USD) |
|---|---|---|---|---|---|---|---|---|
| 2026-12-03 | generation | claude-sonnet-5-5 | yes | 4573 | 128000 | 0 | 6009 | 0.6449 |
| 2026-12-03 | generation | claude-sonnet-5-5 | yes | 4573 | 93456 | 0 | 6009 | 0.4722 |
| 2026-12-03 | fix-1 | claude-sonnet-5-5 | no | 6 | 448 | 8299 | 45325 | 0.0298 |
| 2026-12-03 | fix-2 | claude-sonnet-5-5 | no | 8 | 1327 | 13923 | 68531 | 0.0549 |
| 2026-12-03 | generation | claude-sonnet-5-5 | yes | 4733 | 87927 | 0 | 6009 | 0.4447 |
| 2026-12-03 | fix-1 | claude-sonnet-5-5 | yes | 14 | 2495 | 32269 | 128281 | 0.0834 |
| 2026-12-03 | audit | claude-sonnet-5-5 | yes | 8 | 1342 | 33394 | 63616 | 0.0767 |
| 2026-12-03 | fix-2 | claude-sonnet-5-5 | yes | 18 | 3511 | 39659 | 197227 | 0.1068 |
| 2026-12-03 | fix-3 | claude-sonnet-5-5 | yes | 14 | 1250 | 29406 | 122669 | 0.0712 |
| 2026-12-03 | docs | claude-haiku-5-5 | yes | 38236 | 8439 | 0 | 0 | 0.0040 |

Total: $1.9885. Prices: Anthropic list prices. Providers serve the current version of each model id, so the date tells which version answered; versions, launch stages and price sources per line are in the factory's model register (docs/MODELS.md).
