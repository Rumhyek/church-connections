using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.People;

/// <summary>One Person's value for one <see cref="CustomFieldDefinition"/>. There is one per Person and definition.</summary>
public class CustomFieldValue : IChurchScoped
{
    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Person the value belongs to.</summary>
    public int PersonId { get; set; }

    /// <summary>The Person the value belongs to.</summary>
    public Person? Person { get; set; }

    /// <summary>The field the value is for.</summary>
    public int CustomFieldDefinitionId { get; set; }

    /// <summary>The field the value is for.</summary>
    public CustomFieldDefinition? CustomFieldDefinition { get; set; }

    /// <summary>The value, written as text whatever the field's data type.</summary>
    public required string Value { get; set; }
}
