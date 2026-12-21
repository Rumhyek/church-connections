# 11. Fine tuning values are church settings; Coverage is counted monthly

Date: 2026-12-21
Status: Accepted

## Context

Several numbers shape what the app shows and were never written down: how early Due soon begins, how large a small set is, how early a Circumstance shows as up for review, the minimum behind an Insights comparison, what counts as late, and how Continuity is judged from history. The prototype had them as constants or invented data. They are judgments a congregation may reasonably want to change.

Separately, Insights shows Coverage over past months, but states are computed on read and never stored ([ADR 0008](0008-church-scoping-and-states-computed-on-read.md)), and neither past Membership statuses nor past Rule wordings can be replayed.

## Decision

**Fine tuning**

- These values are church-wide settings, edited by an Admin in one Settings section, each with a default:
  - Due soon begins when a quarter of the Interval remains, never less than 2 days and never more than 30.
  - A small set is at most 3 Caregivers.
  - A Circumstance shows as up for review 7 days before its review date.
  - Insights shows a comparison only from 20 Connections with Mood.
  - Insights counts a Connection as a little late when it is up to half an Interval late, and very late beyond that.
  - Insights judges Continuity over a Person's last 3 completed Connections under the Rule: one Caregiver is same Caregiver, two or three with someone repeating is small set, all different is rotating.
- They are church-wide, not per Rule, so there is one place to look.
- The rules module takes them as arguments. It stays pure and reads no settings itself.
- The wording thresholds in the Insights sentences are phrasing, not policy, and stay in code.

**Coverage**

- Once a month the app saves one count per Rule: how many it covers, how many of those are Current, and how many Persons are Uncovered church-wide.
- Insights draws Coverage from these counts. It starts empty when the app goes live and fills in month by month.

**Related definitions settled at the same time**

- For someone never visited, the Interval is counted from the day the Rule began covering them.
- An Assignment lasts until its Connection is completed or someone changes it. There is no period that expires it.
- A Need closes only when a Connection is logged from it, or when it is closed by hand.
- A Standing assignment pairs a Caregiver with a Household on a Team, not under a Rule.

## Consequences

- Changing a Fine tuning value changes every list at once, with nothing to recalculate, because states are still computed on read.
- The monthly counts are the one place a computed state is stored. They are a history for Insights only and are never read to decide whether someone is due.
- A missed month leaves a gap in the chart; it is drawn as a gap and not filled in.
- "The day the Rule began covering them" has to be knowable: the data model records when a Rule took effect, when a Circumstance began and when a Membership status was set.
