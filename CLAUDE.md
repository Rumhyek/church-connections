## Agent skills

### Issue tracker

Issues and specs live in GitHub Issues for `Rumhyek/church-connections`, via the `gh` CLI. The repo is public, so never put real member details in an issue. See `docs/agents/issue-tracker.md`.

### Triage labels

The five default labels: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

### Architecture and coding standards

Read `docs/architecture.md` before adding or moving code, and follow `docs/coding-standards.md` in all C#: `I[Verb][Noun]Service` and `I[Verb][Noun]Processor` naming, XML documentation on every public type and member, `<see cref=""/>` links between related code, normalized data, `IsDeleted`, no Tailwind.
