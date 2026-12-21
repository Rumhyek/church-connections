# 3. Rules are one sentence, with Continuity, and the app only suggests

Date: 2026-12-20
Status: Accepted

## Context

The church wants a very customizable way to say who should be visited, when, and by whom. It also wants the app to be easy enough for someone who has never used a computer. A general-purpose rules engine with conditions and actions would satisfy the first and break the second. Separately, the church wants to control whether a Person sees the same Caregiver each time or different ones.

## Decision

Every Rule has one fixed shape:

> [These Persons or Households] should receive [this Kind] from [Continuity] in [this Team] every [Interval].

- Whom it covers is selected by Membership status and Circumstance.
- Continuity is one of: same Caregiver, small set, rotate, any.
- Each Rule is tracked independently. A Connection counts toward every Rule that accepts it.
- A Person with an active Membership status covered by no Rule is reported as Uncovered.
- Event-driven care is expressed as a Circumstance plus a Rule. A one-off Need exists as a fallback.
- The app produces Suggestions for who should go. A person confirms or overrides every one. The app never assigns on its own.

## Consequences

- Rules can be displayed and edited as sentences.
- Anything that does not fit the sentence cannot be expressed. This is accepted; extend the sentence deliberately rather than adding a general logic builder.
- Changing a Person's Circumstance is the lever that changes their care, so setting Circumstances must be easy and reviewed.
- Leaders stay responsible for decisions; the app cannot be blamed or credited for an Assignment.
