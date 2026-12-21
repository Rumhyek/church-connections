# Church Connections

A website that helps a congregation's leaders make sure every person receives the care the church intends: elder visits, care committee visits, pastoral visits, calls to shut-ins, and so on.

It is not an app for the whole congregation. A few people keep it up to date and bring it to meetings, where it answers one question: **who needs a connection, and who is going?**

## Status

Discovery. The concept is written down; there is no code yet. The next step is a clickable prototype of the whole site to test with the congregation's leaders. Work is ordered by a backlog in GitHub Issues, driven by what the church asks for.

It is being built for one congregation first, and shaped so that other churches can be added later.

## How it works

1. **People come from the church's directory.** The member list is imported from the church management system (ShelbyNext Membership today). That system stays the master for names, addresses and phone numbers.
2. **Leaders describe the care they intend as rules.** Each rule is one sentence, for example: "Home-bound people receive a visit from a small set of We Care Committee members every month."
3. **Connections are logged in seconds.** Who was visited, who went, and when. Everything else is filled in for you and can be changed.
4. **Each team gets a Care list.** It shows who is due, who is overdue, and who is going, on screen or printed for the meeting.
5. **Timelines show the history.** One row per person, a mark for each connection, and visible gaps where there has been silence.
6. **Insights help tune the rules over time**, for example whether people do better with a familiar caregiver or a rotating one.

## Core values

Every feature should serve at least one of these, and none should work against any of them.

1. **Visually intuitive.** Pictures and color before words, with generous whitespace.
2. **Easy.** Daily use needs no training and no settings. The standard is a grandmother who has never used a computer.
3. **Invisible.** The people doing the visiting are never required to use it. A few coordinators carry it.
4. **No one missed.** Every person is current, visibly due, or visibly not covered by any rule.
5. **Care, not surveillance.** It supports people's judgment. It does not grade caregivers, decide for leaders, or collect more than is needed.

## Documentation

| Document | What it covers |
| --- | --- |
| [GLOSSARY.md](GLOSSARY.md) | The agreed words: Person, Caregiver, Visitee, Connection, Rule, Care list, and the rest. |
| [docs/concept.md](docs/concept.md) | The whole concept, system by system. |
| [docs/workflows.md](docs/workflows.md) | The site map, then each page and its sections, with desktop and phone notes. Written for prototyping. |
| [docs/design.md](docs/design.md) | The theme: color, type, spacing and shape, with the values in [docs/design/theme.css](docs/design/theme.css). |
| [docs/architecture.md](docs/architecture.md) | The technology, the five projects, and how data is handled. |
| [docs/coding-standards.md](docs/coding-standards.md) | Naming, documentation comments, and data conventions for all code. |
| [docs/adr/](docs/adr/) | Short records of decisions that would be hard to reverse. |
| [docs/agents/](docs/agents/) | Conventions for AI agents working in this repo. |

## Privacy

This repository is public. Never put real member details in code, docs, issues, examples or test data.
