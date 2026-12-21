# 6. Privacy is configured per field, and notes are off by default

Date: 2026-12-20
Status: Accepted

## Context

What is recorded about a Connection can amount to a pastoral confidence: health, grief, family trouble. The church wants what is recorded, and what counts as private, to be its own choice, and expects that choice to loosen as trust in the tool grows. Care sheets are printed and can be left on a table.

## Decision

- Each recordable field (note, Mood, Reason, Circumstance, each Custom field) has two settings: which Roles may see it, and whether it may appear in print.
- A Reason or Circumstance can be marked Sensitive. Roles without access see a neutral label in its place.
- Free-text notes are off until the Admin turns them on.
- The starting configuration records structured facts only.
- Logins are by invitation, and only for people who use the app. Being a Caregiver does not require a Login.
- Edits to Connections are allowed and a change history is kept, out of sight in daily use.

## Consequences

- Every view, including print and Timelines, must check field visibility. This has to be built into how data is read, not added per page.
- Custom Roles fit the same model: a Role is a set of permissions plus field visibility.
- The default is cautious; a church that wants richer notes must choose to enable them.
- Because the repository is public, examples and test data must never use real people.
