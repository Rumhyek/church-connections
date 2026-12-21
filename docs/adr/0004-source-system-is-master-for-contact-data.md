# 4. The Source system is master for contact data; Import is a matched CSV upload

Date: 2026-12-20
Status: Accepted

## Context

The first congregation keeps its directory in ShelbyNext Membership, and the church office maintains it there. Research in December 2026 found no public people API and no scheduled export for ShelbyNext Membership; a manual CSV export of the people list is available. Other Shelby products differ (Arena has a licensed REST API), and other churches will use other systems.

## Decision

- The Source system is the master for names, addresses, phone numbers and household grouping. This app does not edit them and does not write back.
- This app is the master for Connections, Circumstances, Preferences, Teams and Assignments.
- Import is a CSV upload with a remembered column mapping. Persons are matched on the Source system's own person ID. Unmapped columns may become Custom fields.
- Every Import shows a preview of changes before applying.
- A Person absent from a new export is flagged for review and kept with their history. Nothing is deleted automatically.
- The app reminds a Coordinator when the last Import is stale.

## Consequences

- Contact details here can be out of date by up to the time since the last Import.
- A second church with a different system needs only a new column mapping.
- Import depends on the export containing a stable person ID. This must be verified against a real export.
- There is no automatic sync. Decided in December 2026: there will be no API import from ShelbyNext Membership, so Import stays a manual upload. This replaces the earlier position that a scheduled sync was wanted and waiting on Shelby support.
