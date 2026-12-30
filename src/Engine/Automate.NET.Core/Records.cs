namespace Automate.NET.Core;

/// <summary>A record field. <paramref name="RecordType"/> names the declared record when the field holds another record.</summary>
public sealed record AutomateRecordField(string Name, Type Type, string? RecordType = null);

public sealed class AutomateRecordSchema
{
    private readonly IReadOnlyDictionary<string, AutomateRecordField> _fields;

    public AutomateRecordSchema(string name, IEnumerable<AutomateRecordField> fields)
    {
        Name = name;
        AutomateRecordField[] values = fields.ToArray();
        if (values.Length == 0)
            throw new ArgumentException("A record requires at least one field.", nameof(fields));
        _fields = values.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);
        Fields = values;
    }

    public string Name
    {
        get;
    }
    public IReadOnlyList<AutomateRecordField> Fields
    {
        get;
    }
    public bool TryGetField(string name, out AutomateRecordField field) => _fields.TryGetValue(name, out field!);
}

/// <summary>An immutable, schema-backed value produced by an Automate.NET record declaration.</summary>
public sealed class AutomateRecord
{
    private readonly IReadOnlyDictionary<string, object?> _values;

    public AutomateRecord(AutomateRecordSchema schema, IReadOnlyDictionary<string, object?> values)
    {
        Schema = schema;
        _values = new Dictionary<string, object?>(values, StringComparer.OrdinalIgnoreCase);
    }

    public AutomateRecordSchema Schema
    {
        get;
    }
    public object? Get(string field) => _values.TryGetValue(field, out object? value) ? value : throw new KeyNotFoundException($"Record {Schema.Name} has no field '{field}'.");
    public IReadOnlyDictionary<string, object?> Values => _values;
    public override string ToString() => $"{Schema.Name}{{{string.Join(", ", Schema.Fields.Select(field => $"{field.Name}={_values.GetValueOrDefault(field.Name)}"))}}}";
}
