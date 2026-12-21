# 9. Normalized data, IsDeleted, and one audit table

Date: 2026-12-20
Status: Accepted

## Context

Much of this application is configurable by a church: the Kinds and Reasons of Connection, Membership statuses, Circumstances, Teams, Rules, and Custom fields from the Source system. Configurable data tempts a schema toward lists packed into columns. The developer prefers a well-formed normalized database. History must survive configuration changes: a Reason retired this year still appears on last year's Connections.

## Decision

- **Normalized by default.** Lookup tables, join tables, foreign keys.
- **Configurable lists are tables,** each with a church ID: Kind, Reason, Membership status, Circumstance type, Team, Mood anchor.
- **Many-to-many relations are join tables:** a Connection's Visitees; a Rule's accepted Kinds, accepted Reasons, covered Membership statuses and covered Circumstance types.
- **Lists fixed by the design are enums, each mirrored by a seeded lookup table:** Outcome, Continuity, Unit. The enum is what code uses. The table has one row per enum value (ID equal to the enum's number, plus its name), is seeded by migration, and is the target of a foreign key from every column that stores the enum. These tables have no church ID and are never edited at run time.
- **Custom fields are two tables:** a definition (name, data type, visibility, print flag) and a value (Person, definition, value).
- **JSON columns are allowed** where JSON is the logical shape of the data or where performance requires it. Each one states its reason in a comment.
- **Nothing referenced by history is erased.** Configurable items, Persons and Connections carry `IsDeleted`. A deleted item is hidden from pickers and lists and still shown on the records that refer to it.
- **One generic audit table** records changes to Connections, Circumstances, Assignments and Rules: what, which row, who, when, before and after. It is written automatically when EF Core saves.

## Consequences

- Per-field privacy for Custom fields is enforced by a join to the definition, the same way as for built-in fields.
- More tables and more joins than a document-style schema. Accepted.
- The database rejects an enum value that code does not define, and the data is readable without the code beside it.
- Adding or renaming an enum value requires a migration that updates its lookup table. A test compares each enum with its seeded rows so they cannot drift apart.
- The audit table's before and after values are unstructured. Accepted, because history is read by a person, rarely, and never joined on.
- Queries must exclude `IsDeleted` rows except when showing history. This belongs in the EF Core context alongside the church filter, not in each query.
