using Project.DBC.Parser.Comm;
using Project.DBC.Parser.Models;

namespace Project.DBC.Parser.Services;

public sealed class DbcMessageBuilder
{
    private readonly DbcDocumentBuilder _owner;
    private readonly DbcMessage _message;

    internal DbcMessageBuilder(DbcDocumentBuilder owner, DbcMessage message)
    {
        _owner = owner;
        _message = message;
    }

    public DbcMessage Message => _message;

    public DbcDocumentBuilder Owner => _owner;

    public DbcMessageBuilder WithComment(string? comment)
    {
        _message.Comment = comment;
        return this;
    }

    public DbcMessageBuilder WithCycleTime(int milliseconds) =>
        WithAttribute("GenMsgCycleTime", milliseconds);

    public DbcMessageBuilder WithTransmitter(string node)
    {
        if (_message.Transmitters.Count == 0 && !string.IsNullOrEmpty(_message.Sender))
            _message.Transmitters.Add(_message.Sender);

        if (!_message.Transmitters.Contains(node))
            _message.Transmitters.Add(node);
        return this;
    }

    public DbcMessageBuilder WithAttribute(string name, object value)
    {
        _owner.EnsureAttributeDefinition(name, DbcAttributeObjectType.Message, value);
        _message.Attributes.Set(name, DbcDocumentBuilder.ToAttributeValue(value), value is string);
        return this;
    }

    public DbcMessageBuilder AddSignal(
        string name,
        int startBit,
        int length,
        Action<DbcSignalBuilder>? configure = null)
    {
        var signal = new DbcSignal(name)
        {
            StartBit = startBit,
            Length = length
        };

        _message.AddSignal(signal);
        configure?.Invoke(new DbcSignalBuilder(_owner, signal));
        return this;
    }
}
