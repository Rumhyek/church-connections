# 1. Track Persons, grouped into Households

Date: 2026-12-20
Status: Accepted

## Context

Churches usually think of pastoral visits by household: an elder visits "the family". But care is sometimes owed to one individual: a widow living with her daughter's family, a teenager who needs a separate conversation, one spouse in hospital.

## Decision

The Person is the thing tracked. Every Person belongs to one Household. One Connection may cover several Persons. A Rule declares whether its Unit is Person or Household; a Household Rule is satisfied by a Connection with any of its Persons, or a subset the Rule names. Standing assignments are made per Household, with per-Person exceptions.

## Consequences

- "No one missed" is answerable for every individual.
- Care lists can show one row per Household where the Rule is a Household Rule, so the simple case stays simple.
- Import must bring in household grouping from the Source system.
- Rule evaluation has two shapes (Person and Household), which is more work than Household-only tracking.
