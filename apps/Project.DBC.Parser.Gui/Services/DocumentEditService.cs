using Project.DBC.Parser.Gui.Data.Validation;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Services;

public sealed class DocumentEditService
{
    public DbcMessage AddMessage(DbcDocument document)
    {
        var id = NextMessageId(document);
        var name = DbcInputValidator.UniqueName(document.Messages.Select(m => m.Name), "NewMessage");
        var sender = document.Nodes.FirstOrDefault()?.Name ?? "Vector__XXX";
        var message = new DbcMessage(id, name, 8, sender);
        message.Transmitters.Add(sender);
        message.Attributes.Add("GenMsgCycleTime", "100");
        document.Messages.Add(message);
        return message;
    }

    public DbcMessage DuplicateMessage(DbcDocument document, DbcMessage source)
    {
        var id = NextMessageId(document);
        var copy = DbcDocumentCloner.CloneMessage(source);
        copy.Id = id;
        copy.Name = DbcInputValidator.UniqueName(document.Messages.Select(m => m.Name), source.Name + "_Copy");
        var index = document.Messages.FindIndex(m => ReferenceEquals(m, source));
        document.Messages.Insert(index + 1, copy);
        return copy;
    }

    public void RemoveMessage(DbcDocument document, DbcMessage message)
    {
        document.Messages.Remove(message);
        document.SignalGroups.RemoveAll(g => g.MessageId == message.Id);
    }

    public void RemoveSignal(DbcDocument document, DbcMessage message, DbcSignal signal)
    {
        message.Signals.Remove(signal);
        foreach (var group in document.SignalGroups)
        {
            if (group.MessageId == message.Id)
                group.Signals.RemoveAll(n => n == signal.Name);
        }
    }

    public DbcNode AddNode(DbcDocument document)
    {
        var name = DbcInputValidator.UniqueName(document.Nodes.Select(n => n.Name), "NewNode");
        var node = new DbcNode(name);
        document.Nodes.Add(node);
        return node;
    }

    public DbcEnvironmentVariable AddEnvironmentVariable(DbcDocument document)
    {
        var name = DbcInputValidator.UniqueName(document.EnvironmentVariables.Select(e => e.Name), "NewEnvVar");
        var env = new DbcEnvironmentVariable(name)
        {
            Type = DbcEnvironmentVariableType.Integer,
            Minimum = 0,
            Maximum = 100,
            Unit = string.Empty,
            InitialValue = 0,
            Index = document.EnvironmentVariables.Count,
            Access = DbcAccessType.ReadWrite
        };
        document.EnvironmentVariables.Add(env);
        return env;
    }

    public DbcSignalGroup AddSignalGroup(DbcDocument document, uint messageId)
    {
        var name = DbcInputValidator.UniqueName(document.SignalGroups.Select(g => g.Name), "NewGroup");
        var group = new DbcSignalGroup(messageId, name, 1);
        document.SignalGroups.Add(group);
        return group;
    }

    public DbcValueTable AddValueTable(DbcDocument document)
    {
        var name = DbcInputValidator.UniqueName(document.ValueTables.Select(t => t.Name), "NewValueTable");
        var table = new DbcValueTable(name);
        table.Values[0] = "Off";
        table.Values[1] = "On";
        document.ValueTables.Add(table);
        return table;
    }

    public DbcAttributeDefinition AddAttributeDefinition(DbcDocument document)
    {
        var name = DbcInputValidator.UniqueName(document.AttributeDefinitions.Select(d => d.Name), "NewAttribute");
        var definition = new DbcAttributeDefinition(name, DbcAttributeObjectType.Signal, DbcAttributeValueType.String);
        document.AttributeDefinitions.Add(definition);
        return definition;
    }

    public static uint NextMessageId(DbcDocument document)
    {
        var used = document.Messages.Select(m => m.Id).ToHashSet();
        for (uint candidate = 0x100; candidate <= 0x7F0; candidate += 0x10)
        {
            if (!used.Contains(candidate))
                return candidate;
        }

        uint next = 0x800;
        while (used.Contains(next))
            next++;
        return next;
    }
}
