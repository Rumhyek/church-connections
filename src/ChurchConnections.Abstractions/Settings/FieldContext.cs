namespace ChurchConnections.Abstractions.Settings;

/// <summary>Where data is going, which decides whether a field's print flag applies.</summary>
public enum FieldContext
{
    /// <summary>A page on screen. Only who may see a field decides.</summary>
    Screen = 1,

    /// <summary>A Care sheet on paper. A field must also be marked for print, whoever prints it, an Admin included.</summary>
    Print = 2,
}
