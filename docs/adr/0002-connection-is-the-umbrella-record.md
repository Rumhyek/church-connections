# 2. Connection is the umbrella record; Visit is one Kind

Date: 2026-12-20
Status: Accepted

## Context

The app began as "visitation tracking". But a shut-in who receives a weekly phone call is being cared for, and whether that counts should be the church's choice, not the app's. The church also tracks several distinct efforts (elders, a care committee, the pastor) that differ in how and why contact is made.

## Decision

The record is a **Connection**: any deliberate pastoral contact. Each Connection has one **Kind** (how: visit, call, card) and one **Reason** (why). Both lists are configurable. "Visit" means only the in-person Kind. Each Connection has an Outcome (completed, attempted, declined), and only completed counts toward a Rule.

Whether a given Kind or Reason satisfies a Rule is stated by the Rule.

## Consequences

- What "cared for" means is decided in configuration, per Rule.
- Effort that did not result in contact is visible without counting as care.
- The words "visit" and "visitation" must be used carefully in the interface and the code.
- One Reason per Connection keeps logging fast; a Connection made for two reasons is logged under one.
