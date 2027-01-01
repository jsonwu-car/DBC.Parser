using System.Text.RegularExpressions;
using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

internal sealed class BitTimingStatementParser : IDbcStatementParser
{
    private static readonly Regex Pattern = new(
        @"^:\s*(?:(?<baudrate>\d+)\s*:\s*(?<btr1>\d+)\s*,\s*(?<btr2>\d+))?\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var match = Pattern.Match(statement.Body);
        if (!match.Success)
        {
            context.Warning(statement, "BS_ statement has an unexpected format.");
            return;
        }

        if (!match.Groups["baudrate"].Success)
            return;

        if (!int.TryParse(match.Groups["baudrate"].Value, out var baudrate))
        {
            context.Error(statement, "BS_ statement contains an invalid baudrate.");
            return;
        }

        int.TryParse(match.Groups["btr1"].Value, out var btr1);
        int.TryParse(match.Groups["btr2"].Value, out var btr2);
        context.Document.BitTiming = new DbcBitTiming(baudrate, btr1, btr2);
    }
}
