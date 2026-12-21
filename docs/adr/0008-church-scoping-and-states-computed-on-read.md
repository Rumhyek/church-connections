# 8. Church scoping by query filter; states computed on read

Date: 2026-12-20
Status: Accepted

## Context

The application serves one congregation now and should be able to serve others later without a redesign. Separately, whether a Person is Current, Due soon or Overdue depends on Rules that an Admin can change at any time, and on Connections that can be corrected after the fact.

## Decision

**Church scoping**

- Every table holding a church's data carries a church ID.
- The EF Core context applies a global query filter on it.
- All churches share one database. Nothing else is built for multiple churches yet.

**States**

- Current, Due soon, Overdue, Lateness and Uncovered are computed when asked for, from the Rules and the completed Connections. They are not stored.
- The computation is a rules module in `Domain` made of pure functions over loaded data, with no database or UI code.

## Consequences

- A change to a Rule, a Circumstance or a Connection is reflected immediately, with nothing to recalculate or repair.
- At the expected size (hundreds of Persons, a few Rules) computing on read is fast. If a church is ever large enough for this to be slow, caching is added in front of the module without changing it.
- The rules module is easy to test thoroughly, and is where most tests belong.
- Any query that bypasses the global filter is a cross-church data leak. Bypassing it requires a comment explaining why, and a test.
