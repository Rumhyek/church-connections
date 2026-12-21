# 10. Coordinator is a position on a Team, not a Role

Date: 2026-12-21
Status: Accepted

## Context

The concept began with three Roles: Admin, Coordinator and Viewer. Writing the specs showed "Coordinator" meant two things: a Role held by a Login across the whole church, and the one Caregiver who runs a particular Team (for the Elders, the head Elder). The pages only ever needed the second. Nothing said whether someone with the Coordinator Role could make Assignments on a Team they do not run.

## Decision

- Coordinator is a position on a Team, held by exactly one of that Team's Caregivers. A Person may coordinate more than one Team.
- For that Team only, the Coordinator makes Assignments, sets Standing assignments, raises and closes Needs, logs Connections on its Caregivers' behalf, and corrects its Connections.
- The built-in Roles are Admin and Viewer. Custom Roles remain.
- Circumstances and Preferences belong to a Person, not a Team: any Team's Coordinator or an Admin may set them. Membership status is set by Import or by an Admin.
- A Caregiver with a Login can log and correct their own Connections, whatever their Role.
- A Connection records the Team it was made for, so "that Team's Connections" is well defined.
- Field privacy has a Team Coordinator column beside the Roles: what a Coordinator sees for Persons on the Teams they coordinate.
- Custom Roles stay in the first build. They may be given three permissions: see Care lists, see Timelines, see Insights. Changing Settings is the Admin's alone, because a Role that can change Settings can make itself anything. The prototype's restriction to a Caregiver's own Standing assignments is dropped: Caregivers on a Standing Team may read each other's lists.

## Consequences

- What a user may do depends on three things, all checked inside `Domain`: their Role, the Teams they coordinate, and whether they are the Caregiver on the Connection.
- An Admin changes who coordinates a Team in Settings, under Teams, not under Logins and Roles.
- A Coordinator with no Login is possible and does nothing in the app; the position needs a Login to be used.
- This supersedes the Role list in the concept as first written, and the Coordinator entry in the glossary's Access section.
