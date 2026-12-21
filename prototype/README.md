# Navigation prototype (throwaway)

This is a **throwaway** clickable prototype. It answers one question: *what should the site's navigation look like?* It is not the product, it is not built to the coding standards, and it will be deleted once the question is answered. Nothing is saved; all data is invented and every name is fictional.

## Run it

```
dotnet run --project prototype/ChurchConnections.Prototype
```

Then open <http://localhost:5210>.

## Navigation variants

Every route accepts `?variant=` (case-insensitive). The default is A.

| Key | Name |
| --- | --- |
| A | Sidebar and bottom bar |
| B | Home as hub |
| C | Teams across the top |
| D | Three verbs |

The chosen variant survives navigation and reload: links do not carry the parameter, and the app adds it back to the address. In Development a black pill at the bottom (top-right under 700px wide) cycles the variants; the left and right arrow keys do the same when no text field is focused.

## Where things are

- `ChurchConnections.Prototype/Components/Pages/`: the eight pages. They render only their own content.
- `ChurchConnections.Prototype/Components/Shells/`: one navigation shell per variant, registered in `ShellRegistry.cs`.
- `ChurchConnections.Prototype/Components/Navigation/NavItem.cs`: the navigation areas, in site-map order.
- `ChurchConnections.Prototype/Data/PrototypeData.cs`: the invented data.
- `ChurchConnections.Prototype/wwwroot/theme.css`: a copy of `docs/design/theme.css`.
