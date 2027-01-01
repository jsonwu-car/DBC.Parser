using System.Globalization;
using Project.DBC.Parser.Comm;
using Project.DBC.Parser.Models;

namespace Project.DBC.Parser.Services;

public sealed class DbcDocumentBuilder
{
    private readonly DbcDocument _document;

    public DbcDocumentBuilder(string version = "1.0")
    {
        _document = new DbcDocument { Version = version };
    }

    public DbcDocument Document => _document;

    public DbcDocumentBuilder WithComment(string? comment)
    {
        _document.Comment = comment;
        return this;
    }

    public DbcDocumentBuilder WithBitTiming(int baudrate, int btr1 = 0, int btr2 = 0)
    {
        _document.BitTiming = new DbcBitTiming(baudrate, btr1, btr2);
        return this;
    }

    public DbcDocumentBuilder AddNode(string name, string? comment = null)
    {
        var node = _document.FindNode(name);
        if (node == null)
        {
            node = new DbcNode(name);
            _document.Nodes.Add(node);
        }

        if (comment != null)
            node.Comment = comment;

        return this;
    }

    public DbcDocumentBuilder AddMessage(
        uint id,
        string name,
        int dlc,
        string sender,
        Action<DbcMessageBuilder>? configure = null)
    {
        var message = new DbcMessage(id, name, dlc, sender);
        _document.Messages.Add(message);
        configure?.Invoke(new DbcMessageBuilder(this, message));
        return this;
    }

    public DbcDocumentBuilder AddValueTable(string name, params (long Value, string Description)[] values)
    {
        var table = new DbcValueTable(name);
        foreach (var (value, description) in values)
            table.Values[value] = description;

        var existing = _document.FindValueTable(name);
        if (existing != null)
            _document.ValueTables.Remove(existing);

        _document.ValueTables.Add(table);
        return this;
    }

    public DbcDocumentBuilder AddSignalGroup(
        uint messageId,
        string name,
        int repetitions = 0,
        params string[] signalNames)
    {
        var group = new DbcSignalGroup(messageId, name, repetitions);
        group.Signals.AddRange(signalNames);
        _document.SignalGroups.Add(group);
        return this;
    }

    public DbcDocumentBuilder AddEnvironmentVariable(
        string name,
        DbcEnvironmentVariableType type,
        double minimum,
        double maximum,
        string unit = "",
        double initialValue = 0,
        int index = 0,
        DbcAccessType access = DbcAccessType.Unrestricted,
        params string[] accessNodes)
    {
        var environment = new DbcEnvironmentVariable(name)
        {
            Type = type,
            Minimum = minimum,
            Maximum = maximum,
            Unit = unit,
            InitialValue = initialValue,
            Index = index,
            Access = access
        };
        environment.AccessNodes.AddRange(accessNodes);

        var existing = _document.FindEnvironmentVariable(name);
        if (existing != null)
            _document.EnvironmentVariables.Remove(existing);

        _document.EnvironmentVariables.Add(environment);
        return this;
    }

    public DbcDocumentBuilder DefineAttribute(
        string name,
        DbcAttributeObjectType objectType,
        DbcAttributeValueType valueType,
        double? minimum = null,
        double? maximum = null,
        IEnumerable<string>? enumValues = null,
        string? defaultValue = null)
    {
        var existing = _document.FindAttributeDefinition(name);
        if (existing != null)
            _document.AttributeDefinitions.Remove(existing);

        var definition = new DbcAttributeDefinition(name, objectType, valueType)
        {
            Minimum = minimum,
            Maximum = maximum,
            DefaultValue = defaultValue
        };

        if (enumValues != null)
            definition.EnumValues.AddRange(enumValues);

        _document.AttributeDefinitions.Add(definition);
        return this;
    }

    public DbcDocumentBuilder SetAttribute(string name, object value)
    {
        EnsureAttributeDefinition(name, DbcAttributeObjectType.Network, value);
        _document.Attributes.Set(name, ToAttributeValue(value), value is string);
        return this;
    }

    public DbcDocument Build() => _document;

    internal DbcAttributeDefinition EnsureAttributeDefinition(
        string name,
        DbcAttributeObjectType objectType,
        object value)
    {
        var existing = _document.FindAttributeDefinition(name);
        if (existing != null)
            return existing;

        var valueType = value switch
        {
            string => DbcAttributeValueType.String,
            float or double or decimal => DbcAttributeValueType.Float,
            _ => DbcAttributeValueType.Integer
        };
        var definition = new DbcAttributeDefinition(name, objectType, valueType);
        _document.AttributeDefinitions.Add(definition);
        return definition;
    }

    internal static string ToAttributeValue(object value) => value switch
    {
        string text => text,
        bool flag => flag ? "1" : "0",
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture) ?? string.Empty,
        _ => value.ToString() ?? string.Empty
    };
}
