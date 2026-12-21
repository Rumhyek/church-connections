# Coding standards

The conventions for all C# in this repository. They apply to people and to AI agents alike, and code review checks against them. The structure they sit in is described in [architecture.md](architecture.md).

## Names

- Use the words in [GLOSSARY.md](../GLOSSARY.md) exactly: `Person`, `Caregiver`, `Visitee`, `Connection`, `CareList`. Do not use a synonym the glossary says to avoid.
- Prefer a long name that says what the thing does over a short one that needs explaining.

### Services and Processors

| Suffix | Meaning | Declared in | Implemented in |
| --- | --- | --- | --- |
| `I[Verb][Noun]Service` | Called from outside `Domain` | `Abstractions` | `Domain` |
| `I[Verb][Noun]Processor` | Used only inside `Domain` | `Domain` | `Domain` |

- One interface does one thing, and its name says what: `IGetCaregiverConnectionsByMonthProcessor`, `ILogConnectionService`, `IGetCareListService`.
- The verb and the noun are the usual shape, not a strict requirement. Where one of them adds nothing, leave it out.
- The implementation drops the `I`: `GetCaregiverConnectionsByMonthProcessor`.

## Documentation comments

- Every public type and member has an XML documentation comment: classes, records, interfaces, enums and their values, methods, properties, constructors.
- Say what it is for and anything a caller must know. Do not restate the name.
- Document parameters and return values where their meaning is not obvious from the name and type.

## Inline comments

- Comment code that does something out of the ordinary or that is complicated. Say why it is done that way.
- Do not comment what the code plainly says.

## Linking related code

When two pieces of code depend on each other in a way that is not obvious from a reference, link them with `<see cref="..."/>` in the documentation comment of each. Examples:

- an `I...Service` and the HTTP endpoint that exposes it;
- an enum and the seeded lookup table that mirrors it;
- a record in `Abstractions` and the entity it is mapped from;
- a component and the Processor whose ordering it relies on.

## Data

- Keep the schema normalized: lookup tables, join tables, foreign keys.
- A JSON column needs a reason, stated in a comment on the property: it is the logical shape of the data, or performance requires it.
- Lists a church configures are tables.
- Fixed lists are enums, and every enum stored in the database has a seeded lookup table with one row per value. Columns storing the enum have a foreign key to it. Link the enum and its table configuration with `<see cref="..."/>`.
- The soft-delete flag is named `IsDeleted`. Do not use `IsActive`, `Inactive` or `Archived` for the same idea.
- Every table holding a church's data has a church ID covered by the global query filter.

## Styling

- Plain CSS: a `.razor.css` file beside each component, and shared CSS variables for color, spacing and type.
- No Tailwind and no utility-class framework.

## Privacy

Never use a real person's details in code, comments, tests, seed data or fixtures.
