using System.Globalization;
using System.Text.RegularExpressions;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Parsing.Statements;

internal sealed class MessageStatementParser : IDbcStatementParser
{
    private static readonly Regex Pattern = new(
        @"^(?<id>\d+)\s+(?<name>[^\s:]+)\s*:\s*(?<dlc>\d+)\s+(?<sender>\S+)\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var match = Pattern.Match(statement.Body);
        if (!match.Success)
        {
            context.Error(statement, "BO_ statement has an unexpected format.");
            return;
        }

        if (!uint.TryParse(match.Groups["id"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
        {
            context.Error(statement, "BO_ statement contains an invalid CAN identifier.");
            return;
        }

        if (!int.TryParse(match.Groups["dlc"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var dlc)
            || dlc < 0
            || dlc > 64)
        {
            context.Error(statement, "BO_ statement contains an invalid DLC.");
            return;
        }

        var name = match.Groups["name"].Value;
        var sender = match.Groups["sender"].Value;
        var message = new DbcMessage(id, name, dlc, sender);
        context.Document.Messages.Add(message);
        context.CurrentMessage = message;
    }
}

internal sealed class SignalStatementParser : IDbcStatementParser
{
    private static readonly Regex Pattern = new(
        @"^(?<name>\S+?)(?:\s+(?<mux>M|m(?<muxvalue>\d+)M?))?\s*:\s*" +
        @"(?<start>\d+)\s*\|\s*(?<length>\d+)\s*@\s*(?<order>[01])\s*(?<sign>[+-])\s*" +
        @"\(\s*(?<factor>[^,]+?)\s*,\s*(?<offset>[^)]+?)\s*\)\s*" +
        @"\[\s*(?<min>[^|]+?)\s*\|\s*(?<max>[^\]]+?)\s*\]\s*" +
        @"""(?<unit>(?:[^""\\]|\\.)*)""\s*(?<receivers>.*)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var message = context.CurrentMessage;
        if (message == null)
        {
            context.Error(statement, "SG_ statement appears before any BO_ statement.");
            return;
        }

        var match = Pattern.Match(statement.Body);
        if (!match.Success)
        {
            context.Error(statement, "SG_ statement has an unexpected format.");
            return;
        }

        if (!int.TryParse(match.Groups["start"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var startBit)
            || !int.TryParse(match.Groups["length"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var length)
            || startBit < 0
            || length <= 0)
        {
            context.Error(statement, "SG_ statement contains an invalid start bit or length.");
            return;
        }

        var signal = new DbcSignal(match.Groups["name"].Value)
        {
            StartBit = startBit,
            Length = length,
            ByteOrder = match.Groups["order"].Value == "1"
                ? DbcByteOrder.LittleEndian
                : DbcByteOrder.BigEndian,
            IsSigned = match.Groups["sign"].Value == "-",
            Factor = DbcParseHelpers.ParseDouble(match.Groups["factor"].Value, statement, context, "factor"),
            Offset = DbcParseHelpers.ParseDouble(match.Groups["offset"].Value, statement, context, "offset"),
            Minimum = DbcParseHelpers.ParseDouble(match.Groups["min"].Value, statement, context, "minimum"),
            Maximum = DbcParseHelpers.ParseDouble(match.Groups["max"].Value, statement, context, "maximum"),
            Unit = DbcText.Unescape(match.Groups["unit"].Value)
        };

        var mux = match.Groups["mux"].Value;
        if (mux == "M")
        {
            signal.MultiplexKind = DbcMultiplexKind.Multiplexor;
        }
        else if (mux.Length > 0)
        {
            signal.MultiplexKind = DbcMultiplexKind.Multiplexed;
            int.TryParse(
                match.Groups["muxvalue"].Value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var multiplexValue);
            signal.MultiplexValue = multiplexValue;
        }

        signal.Receivers.AddRange(DbcParseHelpers.SplitNames(match.Groups["receivers"].Value));

        if (message.FindSignal(signal.Name) != null)
            context.Warning(statement, $"Signal '{signal.Name}' is defined more than once in message '{message.Name}'.");

        message.AddSignal(signal);
    }
}

internal sealed class SignalValueTypeStatementParser : IDbcStatementParser
{
    private static readonly Regex Pattern = new(
        @"^(?<id>\d+)\s+(?<signal>\S+)\s*:\s*(?<type>[012])\s*;?\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var match = Pattern.Match(statement.Body);
        if (!match.Success)
        {
            context.Error(statement, "SIG_VALTYPE_ statement has an unexpected format.");
            return;
        }

        if (!uint.TryParse(match.Groups["id"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
        {
            context.Error(statement, "SIG_VALTYPE_ statement contains an invalid CAN identifier.");
            return;
        }

        var message = context.Document.FindMessage(id);
        var signal = message?.FindSignal(match.Groups["signal"].Value);
        if (signal == null)
        {
            context.Warning(statement, "SIG_VALTYPE_ references an unknown message or signal.");
            return;
        }

        signal.ValueType = match.Groups["type"].Value switch
        {
            "1" => DbcValueType.Float,
            "2" => DbcValueType.Double,
            _ => DbcValueType.Integer
        };
    }
}

internal sealed class SignalGroupStatementParser : IDbcStatementParser
{
    private static readonly Regex Pattern = new(
        @"^(?<id>\d+)\s+(?<name>\S+)\s+(?<repetitions>\d+)\s*:\s*(?<signals>[^;]*);?\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var match = Pattern.Match(statement.Body);
        if (!match.Success)
        {
            context.Error(statement, "SIG_GROUP_ statement has an unexpected format.");
            return;
        }

        if (!uint.TryParse(match.Groups["id"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var messageId))
        {
            context.Error(statement, "SIG_GROUP_ statement contains an invalid CAN identifier.");
            return;
        }

        int.TryParse(
            match.Groups["repetitions"].Value,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out var repetitions);

        var group = new DbcSignalGroup(messageId, match.Groups["name"].Value, repetitions);
        group.Signals.AddRange(DbcParseHelpers.SplitNames(match.Groups["signals"].Value));
        context.Document.SignalGroups.Add(group);
    }
}

internal sealed class MessageTransmitterStatementParser : IDbcStatementParser
{
    private static readonly Regex Pattern = new(
        @"^(?<id>\d+)\s*:\s*(?<nodes>[^;]*);?\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var match = Pattern.Match(statement.Body);
        if (!match.Success
            || !uint.TryParse(
                match.Groups["id"].Value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var messageId))
        {
            context.Error(statement, "BO_TX_BU_ statement has an unexpected format.");
            return;
        }

        var message = context.Document.FindMessage(messageId);
        if (message == null)
        {
            context.Warning(statement, $"BO_TX_BU_ references an unknown message 0x{messageId:X}.");
            return;
        }

        message.Transmitters.Clear();
        message.Transmitters.AddRange(DbcParseHelpers.SplitNames(match.Groups["nodes"].Value));
    }
}
