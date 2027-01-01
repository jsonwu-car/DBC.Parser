using System.Globalization;
using System.Text.RegularExpressions;
using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

internal sealed class AttributeValueStatementParser : IDbcStatementParser
{
    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var tokens = DbcLexer.Tokenize(statement.Body).ToList();
        while (tokens.Count > 0 && tokens[tokens.Count - 1].Value == ";")
            tokens.RemoveAt(tokens.Count - 1);

        if (tokens.Count < 2)
        {
            context.Error(statement, "BA_ statement has an unexpected format.");
            return;
        }

        var name = tokens[0].Value;
        var target = tokens[1];
        var targetKeyword = target.IsQuoted ? string.Empty : target.Value.ToUpperInvariant();

        switch (targetKeyword)
        {
            case "BU_":
            {
                if (tokens.Count < 4)
                {
                    context.Error(statement, "BA_ BU_ statement has an unexpected format.");
                    return;
                }

                var node = context.Document.FindNode(tokens[2].Value);
                if (node == null)
                {
                    context.Warning(statement, $"BA_ references an unknown node '{tokens[2].Value}'.");
                    return;
                }

                node.Attributes.Add(new DbcAttribute(name, DbcParseHelpers.JoinTokens(tokens, 3, out var quoted), quoted));
                return;
            }

            case "BO_":
            {
                if (tokens.Count < 4
                    || !DbcParseHelpers.TryParseUInt(tokens[2].Value, out var id))
                {
                    context.Error(statement, "BA_ BO_ statement has an unexpected format.");
                    return;
                }

                var message = context.Document.FindMessage(id);
                if (message == null)
                {
                    context.Warning(statement, $"BA_ references an unknown message 0x{id:X}.");
                    return;
                }

                message.Attributes.Add(new DbcAttribute(name, DbcParseHelpers.JoinTokens(tokens, 3, out var quoted), quoted));
                return;
            }

            case "SG_":
            {
                if (tokens.Count < 5
                    || !DbcParseHelpers.TryParseUInt(tokens[2].Value, out var id))
                {
                    context.Error(statement, "BA_ SG_ statement has an unexpected format.");
                    return;
                }

                var signal = context.Document.FindMessage(id)?.FindSignal(tokens[3].Value);
                if (signal == null)
                {
                    context.Warning(statement, "BA_ SG_ references an unknown message or signal.");
                    return;
                }

                signal.Attributes.Add(new DbcAttribute(name, DbcParseHelpers.JoinTokens(tokens, 4, out var quoted), quoted));
                return;
            }

            case "EV_":
            {
                if (tokens.Count < 4)
                {
                    context.Error(statement, "BA_ EV_ statement has an unexpected format.");
                    return;
                }

                var environment = context.Document.FindEnvironmentVariable(tokens[2].Value);
                if (environment == null)
                {
                    context.Warning(statement, "BA_ EV_ references an unknown environment variable.");
                    return;
                }

                environment.Attributes.Add(new DbcAttribute(name, DbcParseHelpers.JoinTokens(tokens, 3, out var quoted), quoted));
                return;
            }

            default:
                context.Document.Attributes.Add(
                    new DbcAttribute(name, DbcParseHelpers.JoinTokens(tokens, 1, out var networkQuoted), networkQuoted));
                return;
        }
    }
}
