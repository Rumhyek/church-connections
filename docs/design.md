# Design

The look of Church Connections: color, type, spacing and shape. The values live in [design/theme.css](design/theme.css) as CSS variables; this document explains them. Page layout and navigation are not covered here; they are worked out in the prototype from [workflows.md](workflows.md).

The theme is **Logo indigo**. A sample of it, with invented names, is in [design/theme-board.html](design/theme-board.html).

## Baseline

These hold for every page and are not open to trade-offs. Many users are older, the Care list is projected in a lit room, and Care sheets are printed in black and white.

1. Running text is 18 px or larger. Only captions and chips may be 16 px. Nothing is smaller.
2. Text contrast is at least 4.5 to 1. Every pairing below is well above that.
3. Anything tappable is at least 48 px tall and wide.
4. Color is never the only signal. Every state has a shape and a word as well.
5. Light theme and a print stylesheet only. No dark mode.
6. Every icon has a word beside it.
7. Keyboard focus is always visible.

## Feel

Bold and friendly: solid areas of color, confident headings, rounded corners. Not playful to the point of noise; the Care list may hold forty rows and must stay calm to scan.

## Color

### Brand

| Token | Value | Use |
| --- | --- | --- |
| `--color-primary` | `#3f2c7a` indigo | Page headers, primary buttons, selected items |
| `--color-on-primary` | `#ffffff` | Text on primary |
| `--color-highlight` | `#f2c14e` gold | Secondary buttons, badges, emphasis |
| `--color-on-highlight` | `#2a1d55` | Text on highlight |

Indigo and gold come from the first congregation's logo. The logo's crimson is deliberately not used: it sits too close to the Overdue color and reads as an alarm beside a person's name.

Primary and highlight, with a logo, are the only things a church changes.

### Neutrals

| Token | Value | Use |
| --- | --- | --- |
| `--color-ground` | `#f3f0fa` | Page background, rows inside a card |
| `--color-surface` | `#ffffff` | Cards and panels |
| `--color-ink` | `#1e1638` | Body text |
| `--color-muted` | `#574e73` | Secondary text |
| `--color-line` | `#d9d2ec` | Borders and dividers |

### States

Fixed for every church, so the Care list means the same thing everywhere.

| State | Shape | Text and shape | Chip background |
| --- | --- | --- | --- |
| Current | Filled circle | `#0a5f52` teal | `#d5f0e9` |
| Due soon | Half-filled circle | `#7a4300` amber | `#ffe3ae` |
| Overdue | Open ring | `#6b2450` plum | `#f4dceb` |

- Overdue is plum, not red. Red beside a name reads as blame, and red and green are the pair most often confused.
- The shape is drawn in the same dark color as the word, so it stays visible on the tinted chip and in black-and-white print.
- State colors are used only for state. They are never decoration.

### Measured contrast

| Pairing | Ratio |
| --- | --- |
| Ink on ground / on surface | 15.2 / 17.1 |
| Muted on ground / on surface | 6.8 / 7.7 |
| White on primary | 11.3 |
| On-highlight on highlight | 8.9 |
| Current, Due soon, Overdue on their chip | 6.3 / 6.4 / 8.2 |
| Current, Due soon, Overdue on ground | 6.7 / 7.1 / 9.4 |

## Type

One family for everything: **Atkinson Hyperlegible**, served from the application itself, not from a third party. It was designed for readers with low vision and keeps easily confused characters apart (I, l and 1; O and 0). Fallback: Segoe UI, then Arial.

| Token | Size | Weight | Use |
| --- | --- | --- | --- |
| `--font-size-h1` | 44 px | Bold | Page title |
| `--font-size-h2` | 28 px | Bold | Section heading |
| `--font-size-h3` | 22 px | Bold | A Person's or Household's name in a row |
| `--font-size-body` | 18 px | Normal | Everything else |
| `--font-size-small` | 16 px | Normal or bold | Captions and chips only |

- Two weights only: normal and bold.
- Sizes are set in `rem` so a user's browser text-size setting is respected.
- Line height 1.5 for body text, 1.15 for headings.
- Numbers that line up in columns use tabular figures.

## Spacing

A compact rhythm. Every gap, margin and padding is one of six steps:

| Token | Value | Typical use |
| --- | --- | --- |
| `--space-1` | 4 px | Between an icon and its word |
| `--space-2` | 8 px | Between lines within one item |
| `--space-3` | 12 px | Between rows in a list |
| `--space-4` | 16 px | Padding inside a row; page gutter on a phone |
| `--space-5` | 24 px | Padding inside a card; between cards |
| `--space-6` | 32 px | Between page sections |

## Shape

| Token | Value | Use |
| --- | --- | --- |
| `--radius-row` | 8 px | Rows and fields |
| `--radius-card` | 12 px | Cards and panels |
| `--radius-button` | 12 px | Buttons |
| `--radius-pill` | fully round | State chips, badges, the mood faces |

- Cards have a 1 px line border and no shadow. This keeps the page light on a projector and clean in print.
- Hierarchy comes from the indigo header areas and from spacing, not from layers of shadow.

## Mood faces

- Five faces drawn as simple line SVGs in ink, in the same stroke weight as the icons. Not emoji, which look different on every device.
- Each face is a round button at least 48 px across (56 px on the log screen).
- The selected face is filled with the highlight gold and ringed in primary.
- The selected face's Anchor word is shown as text beside the row label.

## Timeline marks

A Connection on a Timeline is a round badge, 25 px across, with a white picture of its Kind.

| Kind | Picture | Token | Value |
| --- | --- | --- | --- |
| Visit | House | `--color-kind-visit` | `#3f2c7a` (the primary) |
| Call | Phone | `--color-kind-call` | `#1565a8` |
| Card | Envelope | `--color-kind-card` | `#a3381f` |
| Message | Speech bubble | `--color-kind-message` | `#56660f` |

- A Kind's mark is a picture and a color, each chosen from a small fixed set that is kept as the `KindPicture` and `KindColor` enums in the Abstractions project. The pictures are House, Phone, Envelope and Speech bubble; the colors are Indigo, Blue, Rust and Olive, drawn with the four tokens above. A picture or color added to the set is added here and to the theme first.
- Kind is carried by the picture; the color is a second cue. The Kind colors are kept apart from the state colors so that a Call never reads as "Current".
- Every badge has a white edge, so badges that overlap stay separate.
- Completed is filled. Attempted is hollow: white inside, with the edge and picture in the Kind's color. Declined is hollow with a slash.
- All of a row's badges sit on one line. They never stack, and they carry no initials.
- No band or fill marks the time since the last Connection; the empty stretch of the line shows it. Gold bands on a Timeline mean a Circumstance and nothing else.
- In print the badges are black.

## Print

- Black text on white; background fills are dropped.
- State is carried by the shape and the word alone.
- The Care sheet is a page designed for paper, sized in points and inches, not a screen with a print style.
- Nothing on paper is smaller than 9 pt (a column heading or the legend). Baseline 1 (no text under 16 px) is a rule for screens; on paper the sheet is held in the hand and this is its minimum, in points like the rest of the sheet.
- Fields not marked for print are omitted (see [ADR 0006](adr/0006-privacy-is-configured-per-field.md)).

## Rules for using the theme

- Components use the variables in [design/theme.css](design/theme.css) and never a literal color, font size or spacing value.
- A new value is added to the theme file and to this document first, then used.
- Plain CSS with Blazor CSS isolation, as set out in [coding-standards.md](coding-standards.md).
- The application serves `design/theme.css` from `src/ChurchConnections.Web/wwwroot/theme.css`. Edit the file in `design/`, then copy it over the served one; a test fails when the two differ.
- Breakpoints are the prototype's: phone up to 699 px, middle up to 999 px, and 900 px and wider for the Log dialog. They are stated in `Breakpoints.cs` in the Web.Client project, and a test fails when a stylesheet switches at a width that is not listed there.
