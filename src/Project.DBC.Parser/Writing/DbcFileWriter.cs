using System.Text;
using Project.DBC.Parser.Model;
using Project.DBC.Parser.Parsing;

namespace Project.DBC.Parser.Writing;

public sealed class DbcFileWriter
{
    private static readonly string[] DefaultNewSymbols =
    {
        "NS_DESC_",
        "CM_",
        "BA_DEF_",
        "BA_",
        "VAL_",
        "CAT_DEF_",
        "CAT_",
        "FILTER",
        "BA_DEF_DEF_",
        "EV_DATA_",
        "ENVVAR_DATA_",
        "SGTYPE_",
        "SGTYPE_VAL_",
        "BA_DEF_SGTYPE_",
        "BA_SGTYPE_",
        "SIG_TYPE_REF_",
        "VAL_TABLE_",
        "SIG_GROUP_",
        "SIG_VALTYPE_",
        "SIGTYPE_VALTYPE_",
        "BO_TX_BU_",
        "BA_DEF_REL_",
        "BA_REL_",
        "BA_DEF_DEF_REL_",
        "BU_SG_REL_",
        "BU_EV_REL_",
        "BU_BO_REL_",
        "SG_MUL_VAL_"
    };

    private readonly DbcWriterOptions _options;

    public DbcFileWriter(DbcWriterOptions? options = null)
    {
        _options = options ?? new DbcWriterOptions();
    }

    public string Write(DbcDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var builder = new StringBuilder();
        WriteVersion(builder, document);
        WriteNamespace(builder, document);
        WriteBitTiming(builder, document);
        WriteNodes(builder, document);
        WriteValueTables(builder, document);
        WriteMessages(builder, document);
        WriteEnvironmentVariables(builder, document);
        WriteComments(builder, document);
        WriteAttributeDefinitions(builder, document);
        WriteAttributeValues(builder, document);
        WriteValueDescriptions(builder, document);
        WriteSignalValueTypes(builder, document);
        WriteSignalGroups(builder, document);
        WriteMessageTransmitters(builder, document);
        WriteUnknownStatements(builder, document);

        var result = builder.ToString();
        if (!_options.WriteTrailingNewLine)
            result = result.TrimEnd('\r', '\n');
        return result;
    }

    public void Write(DbcDocument document, TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.Write(Write(document));
    }

    private void Line(StringBuilder builder, string text = "")
    {
        builder.Append(text);
        builder.Append(_options.NewLine);
    }

    private void WriteVersion(StringBuilder builder, DbcDocument document)
    {
        Line(builder, $"VERSION \"{DbcText.Escape(document.Version)}\"");
        Line(builder);
    }

    private void WriteNamespace(StringBuilder builder, DbcDocument document)
    {
        Line(builder, "NS_ :");
        IEnumerable<string> symbols = document.NewSymbols.Count > 0 ? document.NewSymbols : DefaultNewSymbols;
        if (_options.WriteNamespaceBlock)
        {
            foreach (var symbol in symbols)
                Line(builder, _options.Indent + symbol);
        }

        Line(builder);
    }

    private void WriteBitTiming(StringBuilder builder, DbcDocument document)
    {
        if (document.BitTiming == null)
        {
            Line(builder, "BS_:");
        }
        else
        {
            Line(
                builder,
                $"BS_: {document.BitTiming.Baudrate} : {document.BitTiming.Btr1},{document.BitTiming.Btr2}");
        }

        Line(builder);
    }

    private void WriteNodes(StringBuilder builder, DbcDocument document)
    {
        var names = document.Nodes.Select(n => n.Name).ToList();
        Line(builder, names.Count == 0 ? "BU_:" : "BU_: " + string.Join(" ", names));
    }

    private void WriteValueTables(StringBuilder builder, DbcDocument document)
    {
        if (document.ValueTables.Count == 0)
            return;

        Line(builder);
        foreach (var table in document.ValueTables)
        {
            var values = string.Join(
                " ",
                table.Values.Select(v => $"{v.Key} \"{DbcText.Escape(v.Value)}\""));
            Line(builder, values.Length == 0
                ? $"VAL_TABLE_ {table.Name} ;"
                : $"VAL_TABLE_ {table.Name} {values} ;");
        }
    }

    private void WriteMessages(StringBuilder builder, DbcDocument document)
    {
        foreach (var message in document.Messages)
        {
            Line(builder);
            Line(builder, $"BO_ {message.Id} {message.Name}: {message.Dlc} {message.Sender}");
            foreach (var signal in message.Signals)
                Line(builder, FormatSignal(signal));
        }
    }

    private void WriteEnvironmentVariables(StringBuilder builder, DbcDocument document)
    {
        if (document.EnvironmentVariables.Count == 0)
            return;

        Line(builder);
        foreach (var environment in document.EnvironmentVariables)
        {
            var access = $"DUMMY_NODE_VECTOR{(int)environment.Access}";
            var entry = new StringBuilder();
            entry.Append($"EV_ {environment.Name}: {(int)environment.Type} ");
            entry.Append($"[{DbcFormat.Number(environment.Minimum)}|{DbcFormat.Number(environment.Maximum)}] ");
            entry.Append($"\"{DbcText.Escape(environment.Unit)}\" ");
            entry.Append($"{DbcFormat.Number(environment.InitialValue)} {environment.Index} {access}");
            if (environment.AccessNodes.Count > 0)
                entry.Append(' ').Append(string.Join(",", environment.AccessNodes));
            entry.Append(';');
            Line(builder, entry.ToString());
        }
    }

    private void WriteComments(StringBuilder builder, DbcDocument document)
    {
        var hasComments = !string.IsNullOrEmpty(document.Comment)
            || document.Nodes.Any(n => !string.IsNullOrEmpty(n.Comment))
            || document.Messages.Any(m => !string.IsNullOrEmpty(m.Comment)
                || m.Signals.Any(s => !string.IsNullOrEmpty(s.Comment)))
            || document.EnvironmentVariables.Any(e => !string.IsNullOrEmpty(e.Comment));

        if (!hasComments)
            return;

        Line(builder);
        if (!string.IsNullOrEmpty(document.Comment))
            Line(builder, $"CM_ \"{DbcText.Escape(document.Comment)}\";");

        foreach (var node in document.Nodes)
        {
            if (!string.IsNullOrEmpty(node.Comment))
                Line(builder, $"CM_ BU_ {node.Name} \"{DbcText.Escape(node.Comment)}\";");
        }

        foreach (var message in document.Messages)
        {
            if (!string.IsNullOrEmpty(message.Comment))
                Line(builder, $"CM_ BO_ {message.Id} \"{DbcText.Escape(message.Comment)}\";");
            foreach (var signal in message.Signals)
            {
                if (!string.IsNullOrEmpty(signal.Comment))
                    Line(builder, $"CM_ SG_ {message.Id} {signal.Name} \"{DbcText.Escape(signal.Comment)}\";");
            }
        }

        foreach (var environment in document.EnvironmentVariables)
        {
            if (!string.IsNullOrEmpty(environment.Comment))
                Line(builder, $"CM_ EV_ {environment.Name} \"{DbcText.Escape(environment.Comment)}\";");
        }
    }

    private void WriteAttributeDefinitions(StringBuilder builder, DbcDocument document)
    {
        if (document.AttributeDefinitions.Count == 0)
            return;

        Line(builder);
        foreach (var definition in document.AttributeDefinitions)
            Line(builder, FormatAttributeDefinition(definition));

        foreach (var definition in document.AttributeDefinitions)
        {
            if (definition.DefaultValue == null)
                continue;

            var keyword = definition.IsRelative ? "BA_DEF_DEF_REL_" : "BA_DEF_DEF_";
            var value = definition.ValueType is DbcAttributeValueType.String or DbcAttributeValueType.Enum
                ? $"\"{DbcText.Escape(definition.DefaultValue)}\""
                : definition.DefaultValue;
            Line(builder, $"{keyword} \"{DbcText.Escape(definition.Name)}\" {value};");
        }
    }

    private void WriteAttributeValues(StringBuilder builder, DbcDocument document)
    {
        foreach (var attribute in document.Attributes)
            Line(builder, FormatAttributeValue(document, attribute, null));

        foreach (var node in document.Nodes)
        {
            foreach (var attribute in node.Attributes)
                Line(builder, FormatAttributeValue(document, attribute, $"BU_ {node.Name}"));
        }

        foreach (var message in document.Messages)
        {
            foreach (var attribute in message.Attributes)
                Line(builder, FormatAttributeValue(document, attribute, $"BO_ {message.Id}"));

            foreach (var signal in message.Signals)
            {
                foreach (var attribute in signal.Attributes)
                    Line(builder, FormatAttributeValue(document, attribute, $"SG_ {message.Id} {signal.Name}"));
            }
        }

        foreach (var environment in document.EnvironmentVariables)
        {
            foreach (var attribute in environment.Attributes)
                Line(builder, FormatAttributeValue(document, attribute, $"EV_ {environment.Name}"));
        }
    }

    private void WriteValueDescriptions(StringBuilder builder, DbcDocument document)
    {
        foreach (var message in document.Messages)
        {
            foreach (var signal in message.Signals)
            {
                if (signal.ValueDescriptions.Count == 0)
                    continue;

                var values = string.Join(
                    " ",
                    signal.ValueDescriptions.Select(v => $"{v.Key} \"{DbcText.Escape(v.Value)}\""));
                Line(builder, $"VAL_ {message.Id} {signal.Name} {values} ;");
            }
        }
    }

    private void WriteSignalValueTypes(StringBuilder builder, DbcDocument document)
    {
        foreach (var message in document.Messages)
        {
            foreach (var signal in message.Signals)
            {
                switch (signal.ValueType)
                {
                    case DbcValueType.Float:
                        Line(builder, $"SIG_VALTYPE_ {message.Id} {signal.Name} : 1;");
                        break;
                    case DbcValueType.Double:
                        Line(builder, $"SIG_VALTYPE_ {message.Id} {signal.Name} : 2;");
                        break;
                }
            }
        }
    }

    private void WriteSignalGroups(StringBuilder builder, DbcDocument document)
    {
        if (document.SignalGroups.Count == 0)
            return;

        Line(builder);
        foreach (var group in document.SignalGroups)
        {
            Line(
                builder,
                $"SIG_GROUP_ {group.MessageId} {group.Name} {group.Repetitions} : " +
                $"{string.Join(" ", group.Signals)} ;");
        }
    }

    private void WriteMessageTransmitters(StringBuilder builder, DbcDocument document)
    {
        var messages = document.Messages
            .Where(m => m.Transmitters.Count > 0)
            .ToList();
        if (messages.Count == 0)
            return;

        Line(builder);
        foreach (var message in messages)
        {
            Line(
                builder,
                $"BO_TX_BU_ {message.Id} : {string.Join(",", message.Transmitters)};");
        }
    }

    private void WriteUnknownStatements(StringBuilder builder, DbcDocument document)
    {
        if (document.UnknownStatements.Count == 0)
            return;

        Line(builder);
        foreach (var statement in document.UnknownStatements)
            Line(builder, statement);
    }

    private static string FormatSignal(DbcSignal signal)
    {
        var multiplex = signal.IsMultiplexor
            ? " M"
            : signal.IsMultiplexed
                ? $" m{signal.MultiplexValue}"
                : string.Empty;
        var order = signal.ByteOrder == DbcByteOrder.LittleEndian ? "1" : "0";
        var sign = signal.IsSigned ? "-" : "+";

        var builder = new StringBuilder();
        builder.Append($" SG_ {signal.Name}{multiplex} : ");
        builder.Append($"{signal.StartBit}|{signal.Length}@{order}{sign} ");
        builder.Append($"({DbcFormat.Number(signal.Factor)},{DbcFormat.Number(signal.Offset)}) ");
        builder.Append($"[{DbcFormat.Number(signal.Minimum)}|{DbcFormat.Number(signal.Maximum)}] ");
        builder.Append($"\"{DbcText.Escape(signal.Unit)}\"");
        if (signal.Receivers.Count > 0)
            builder.Append(' ').Append(string.Join(",", signal.Receivers));
        return builder.ToString();
    }

    private static string FormatAttributeDefinition(DbcAttributeDefinition definition)
    {
        var keyword = definition.IsRelative ? "BA_DEF_REL_" : "BA_DEF_";
        var objectToken = GetObjectToken(definition.ObjectType);
        var valueType = GetValueTypeToken(definition.ValueType);
        var head = string.IsNullOrEmpty(objectToken)
            ? $"{keyword} \"{DbcText.Escape(definition.Name)}\" {valueType}"
            : $"{keyword} {objectToken} \"{DbcText.Escape(definition.Name)}\" {valueType}";

        var arguments = string.Empty;
        switch (definition.ValueType)
        {
            case DbcAttributeValueType.Integer:
            case DbcAttributeValueType.Hex:
            case DbcAttributeValueType.Float:
                if (definition.Minimum.HasValue && definition.Maximum.HasValue)
                {
                    arguments = $"{DbcFormat.Number(definition.Minimum.Value)} " +
                                $"{DbcFormat.Number(definition.Maximum.Value)}";
                }

                break;
            case DbcAttributeValueType.Enum:
                arguments = string.Join(
                    ",",
                    definition.EnumValues.Select(v => $"\"{DbcText.Escape(v)}\""));
                break;
        }

        return arguments.Length == 0 ? $"{head};" : $"{head} {arguments};";
    }

    private static string FormatAttributeValue(
        DbcDocument document,
        DbcAttribute attribute,
        string? target)
    {
        var definition = document.FindAttributeDefinition(attribute.Name);
        var quote = definition?.ValueType == DbcAttributeValueType.String
            || (definition == null && attribute.IsQuoted)
            || (definition?.ValueType == DbcAttributeValueType.Enum && attribute.IsQuoted);
        var value = quote ? $"\"{DbcText.Escape(attribute.Value)}\"" : attribute.Value;
        var prefix = string.IsNullOrEmpty(target) ? string.Empty : target + " ";
        return $"BA_ \"{DbcText.Escape(attribute.Name)}\" {prefix}{value};";
    }

    private static string GetObjectToken(DbcAttributeObjectType objectType) => objectType switch
    {
        DbcAttributeObjectType.Network => string.Empty,
        DbcAttributeObjectType.Node => "BU_",
        DbcAttributeObjectType.Message => "BO_",
        DbcAttributeObjectType.Signal => "SG_",
        DbcAttributeObjectType.EnvironmentVariable => "EV_",
        DbcAttributeObjectType.NodeToMessage => "BU_BO_REL_",
        DbcAttributeObjectType.NodeToSignal => "BU_SG_REL_",
        DbcAttributeObjectType.NodeToEnvironmentVariable => "BU_EV_REL_",
        _ => string.Empty
    };

    private static string GetValueTypeToken(DbcAttributeValueType valueType) => valueType switch
    {
        DbcAttributeValueType.Integer => "INT",
        DbcAttributeValueType.Hex => "HEX",
        DbcAttributeValueType.Float => "FLOAT",
        DbcAttributeValueType.String => "STRING",
        DbcAttributeValueType.Enum => "ENUM",
        _ => "STRING"
    };
}
