using System.Globalization;
using System.Text.RegularExpressions;
using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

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
