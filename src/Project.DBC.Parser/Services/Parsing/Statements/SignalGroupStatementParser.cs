using System.Globalization;
using System.Text.RegularExpressions;
using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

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
