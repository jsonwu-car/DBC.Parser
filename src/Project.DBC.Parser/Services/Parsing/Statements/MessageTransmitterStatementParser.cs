using System.Globalization;
using System.Text.RegularExpressions;
using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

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
