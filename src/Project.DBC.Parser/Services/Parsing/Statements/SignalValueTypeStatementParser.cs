using System.Globalization;
using System.Text.RegularExpressions;
using Project.DBC.Parser.Comm;
using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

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
