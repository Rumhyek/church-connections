using ChurchConnections.Prototype.Components.Shells;

namespace ChurchConnections.Prototype.Components.Prototype;

// Remembers the chosen navigation variant for this circuit, so plain hrefs keep it.
public class PrototypeVariantState
{
    public string Variant { get; set; } = ShellRegistry.Default;
}
