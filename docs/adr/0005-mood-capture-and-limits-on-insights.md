# 5. Mood is captured as two faces; Insights is limited by design

Date: 2026-12-20
Status: Accepted

## Context

The church wants to tune its Rules from evidence instead of assumption. The motivating question is whether a Person is better served by the same Caregiver, by two consistent Caregivers, or by someone different each time. Mood recorded at each Connection is the proposed evidence.

Three risks were identified. The data is subjective. One congregation produces small numbers. And any measure attached to a Connection can turn into a measure of the Caregiver, which would discourage volunteers and distort what they record.

## Decision

**Capture**

- Mood is the Caregiver's impression of the Visitee on five faces, each with a fixed Anchor phrase.
- Two readings: Arrival face and Departure face. Both always optional.
- Offered only for Kinds with real interaction.
- The record notes whether the Caregiver entered it personally.

**Use**

- Two derived signals: Arrival trend (how the Person is doing) and Lift (Departure minus Arrival).
- Insights compares groups per Rule, by Continuity pattern and by Interval, and shows the count behind each comparison.
- Below a minimum count Insights shows "not enough yet".
- Insights never changes a Rule. An Admin reads it and decides.
- Insights never ranks, scores, or compares individual Caregivers, and no other part of the app does either.
- A Person's stated Preference outranks any inferred pattern.

## Consequences

- Logging stays fast, because Mood can always be skipped.
- Five faces rather than three: slower and less consistent between Caregivers, but Lift on three points would almost always be zero.
- Useful comparisons will take a year or more of history to appear.
- Requests for Caregiver-level reporting must be declined or brought back to this record.
