using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

internal sealed class ValueDescriptionStatementParser : IDbcStatementParser
{
    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var tokens = DbcLexer.Tokenize(statement.Body).ToList();
        while (tokens.Count > 0 && tokens[tokens.Count - 1].Value == ";")
            tokens.RemoveAt(tokens.Count - 1);

        if (tokens.Count < 2
            || !DbcParseHelpers.TryParseUInt(tokens[0].Value, out var messageId))
        {
            context.Error(statement, "VAL_ statement has an unexpected format.");
            return;
        }

        var signal = context.Document.FindMessage(messageId)?.FindSignal(tokens[1].Value);
        if (signal == null)
        {
            context.Warning(statement, "VAL_ references an unknown message or signal.");
            return;
        }

        for (var index = 2; index + 1 < tokens.Count; index += 2)
        {
            if (!DbcParseHelpers.TryParseLong(tokens[index].Value, out var value))
            {
                context.Warning(statement, $"VAL_ contains an invalid numeric value '{tokens[index].Value}'.");
                break;
            }

            signal.ValueDescriptions[value] = tokens[index + 1].Value;
        }
    }
}
