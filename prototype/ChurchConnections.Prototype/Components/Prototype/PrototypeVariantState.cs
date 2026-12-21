namespace ChurchConnections.Prototype.Components.Prototype;

// Remembers the chosen variant per page for this circuit, so plain hrefs keep it.
public class PrototypeVariantState
{
    private readonly Dictionary<string, string> chosen = new(StringComparer.OrdinalIgnoreCase);

    // The variant to show for this URI: the one in ?variant= (remembered), else the remembered one, else the default.
    // Null when the page has no variants.
    public PageVariant? Current(string uri)
    {
        var path = PageVariants.Slot(uri);
        var variants = PageVariants.For(path);
        if (variants.Count == 0) return null;

        if (PageVariants.InQuery(uri) is { } fromUrl)
        {
            chosen[path] = fromUrl.Key;
            return fromUrl;
        }
        return chosen.TryGetValue(path, out var key) ? variants.First(v => v.Key == key) : PageVariants.Default(path) ?? variants[0];
    }
}
