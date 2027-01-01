using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Services;

public static class DbcDocumentCloner
{
    public static DbcDocument Clone(DbcDocument source)
    {
        var doc = new DbcDocument
        {
            Version = source.Version,
            Comment = source.Comment,
            BitTiming = source.BitTiming is null
                ? null
                : new DbcBitTiming(source.BitTiming.Baudrate, source.BitTiming.Btr1, source.BitTiming.Btr2)
        };
        doc.NewSymbols.AddRange(source.NewSymbols);
        doc.UnknownStatements.AddRange(source.UnknownStatements);
        CloneAttributes(source.Attributes, doc.Attributes);

        foreach (var node in source.Nodes)
        {
            var copy = new DbcNode(node.Name) { Comment = node.Comment };
            CloneAttributes(node.Attributes, copy.Attributes);
            doc.Nodes.Add(copy);
        }

        foreach (var table in source.ValueTables)
        {
            var copy = new DbcValueTable(table.Name);
            foreach (var pair in table.Values)
                copy.Values[pair.Key] = pair.Value;
            doc.ValueTables.Add(copy);
        }

        foreach (var message in source.Messages)
        {
            var copy = new DbcMessage(message.Id, message.Name, message.Dlc, message.Sender)
            {
                Comment = message.Comment
            };
            copy.Transmitters.AddRange(message.Transmitters);
            CloneAttributes(message.Attributes, copy.Attributes);
            foreach (var signal in message.Signals)
                copy.Signals.Add(CloneSignal(signal));
            doc.Messages.Add(copy);
        }

        foreach (var env in source.EnvironmentVariables)
        {
            var copy = new DbcEnvironmentVariable(env.Name)
            {
                Type = env.Type,
                Minimum = env.Minimum,
                Maximum = env.Maximum,
                Unit = env.Unit,
                InitialValue = env.InitialValue,
                Index = env.Index,
                Access = env.Access,
                Comment = env.Comment
            };
            copy.AccessNodes.AddRange(env.AccessNodes);
            CloneAttributes(env.Attributes, copy.Attributes);
            doc.EnvironmentVariables.Add(copy);
        }

        foreach (var definition in source.AttributeDefinitions)
        {
            var copy = new DbcAttributeDefinition(definition.Name, definition.ObjectType, definition.ValueType)
            {
                IsRelative = definition.IsRelative,
                Minimum = definition.Minimum,
                Maximum = definition.Maximum,
                DefaultValue = definition.DefaultValue
            };
            copy.EnumValues.AddRange(definition.EnumValues);
            doc.AttributeDefinitions.Add(copy);
        }

        foreach (var group in source.SignalGroups)
        {
            var copy = new DbcSignalGroup(group.MessageId, group.Name, group.Repetitions);
            copy.Signals.AddRange(group.Signals);
            doc.SignalGroups.Add(copy);
        }

        return doc;
    }

    public static DbcMessage CloneMessage(DbcMessage message)
    {
        var copy = new DbcMessage(message.Id, message.Name, message.Dlc, message.Sender)
        {
            Comment = message.Comment
        };
        copy.Transmitters.AddRange(message.Transmitters);
        CloneAttributes(message.Attributes, copy.Attributes);
        foreach (var signal in message.Signals)
            copy.Signals.Add(CloneSignal(signal));
        return copy;
    }

    private static DbcSignal CloneSignal(DbcSignal signal)
    {
        var copy = new DbcSignal(signal.Name)
        {
            StartBit = signal.StartBit,
            Length = signal.Length,
            ByteOrder = signal.ByteOrder,
            IsSigned = signal.IsSigned,
            Factor = signal.Factor,
            Offset = signal.Offset,
            Minimum = signal.Minimum,
            Maximum = signal.Maximum,
            Unit = signal.Unit,
            Comment = signal.Comment,
            MultiplexKind = signal.MultiplexKind,
            MultiplexValue = signal.MultiplexValue,
            ValueType = signal.ValueType
        };
        copy.Receivers.AddRange(signal.Receivers);
        foreach (var pair in signal.ValueDescriptions)
            copy.ValueDescriptions[pair.Key] = pair.Value;
        CloneAttributes(signal.Attributes, copy.Attributes);
        return copy;
    }

    private static void CloneAttributes(DbcAttributeCollection source, DbcAttributeCollection target)
    {
        foreach (var attribute in source)
            target.Add(new DbcAttribute(attribute.Name, attribute.Value, attribute.IsQuoted));
    }
}
