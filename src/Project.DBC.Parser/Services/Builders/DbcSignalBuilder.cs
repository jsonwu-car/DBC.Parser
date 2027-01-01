using Project.DBC.Parser.Comm;
using Project.DBC.Parser.Models;

namespace Project.DBC.Parser.Services;

public sealed class DbcSignalBuilder
{
    private readonly DbcDocumentBuilder _owner;
    private readonly DbcSignal _signal;

    internal DbcSignalBuilder(DbcDocumentBuilder owner, DbcSignal signal)
    {
        _owner = owner;
        _signal = signal;
    }

    public DbcSignal Signal => _signal;

    public DbcSignalBuilder WithUnit(string unit)
    {
        _signal.Unit = unit;
        return this;
    }

    public DbcSignalBuilder WithFactorOffset(double factor, double offset = 0)
    {
        _signal.Factor = factor;
        _signal.Offset = offset;
        return this;
    }

    public DbcSignalBuilder WithRange(double minimum, double maximum)
    {
        _signal.Minimum = minimum;
        _signal.Maximum = maximum;
        return this;
    }

    public DbcSignalBuilder WithByteOrder(DbcByteOrder byteOrder)
    {
        _signal.ByteOrder = byteOrder;
        return this;
    }

    public DbcSignalBuilder AsSigned(bool signed = true)
    {
        _signal.IsSigned = signed;
        return this;
    }

    public DbcSignalBuilder AsMultiplexor()
    {
        _signal.MultiplexKind = DbcMultiplexKind.Multiplexor;
        return this;
    }

    public DbcSignalBuilder AsMultiplexed(int multiplexValue)
    {
        _signal.MultiplexKind = DbcMultiplexKind.Multiplexed;
        _signal.MultiplexValue = multiplexValue;
        return this;
    }

    public DbcSignalBuilder AddReceiver(string node)
    {
        if (!_signal.Receivers.Contains(node))
            _signal.Receivers.Add(node);
        return this;
    }

    public DbcSignalBuilder AddReceivers(params string[] nodes)
    {
        foreach (var node in nodes)
            AddReceiver(node);
        return this;
    }

    public DbcSignalBuilder AddValue(long value, string description)
    {
        _signal.ValueDescriptions[value] = description;
        return this;
    }

    public DbcSignalBuilder WithComment(string? comment)
    {
        _signal.Comment = comment;
        return this;
    }

    public DbcSignalBuilder WithValueType(DbcValueType valueType)
    {
        _signal.ValueType = valueType;
        return this;
    }

    public DbcSignalBuilder WithAttribute(string name, object value)
    {
        _owner.EnsureAttributeDefinition(name, DbcAttributeObjectType.Signal, value);
        _signal.Attributes.Set(name, DbcDocumentBuilder.ToAttributeValue(value), value is string);
        return this;
    }
}
