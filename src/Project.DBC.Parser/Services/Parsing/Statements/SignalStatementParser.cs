using System.Globalization;
using System.Text.RegularExpressions;
using Project.DBC.Parser.Comm;
using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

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
