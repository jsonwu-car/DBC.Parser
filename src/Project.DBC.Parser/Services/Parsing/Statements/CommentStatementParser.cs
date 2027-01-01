using System.Globalization;
using System.Text.RegularExpressions;
using Project.DBC.Parser.Models;
using Project.DBC.Parser.Interface;

namespace Project.DBC.Parser.Services;

internal sealed class CommentStatementParser : IDbcStatementParser
{
    private const string TextPattern = @"(?<text>(?:[^""\\]|\\.)*)";

    private static readonly Regex SignalCommentPattern = new(
        @"^SG_\s+(?<id>\d+)\s+(?<signal>\S+)\s+""" + TextPattern + @"""\s*;\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex MessageCommentPattern = new(
        @"^BO_\s+(?<id>\d+)\s+""" + TextPattern + @"""\s*;\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex NodeCommentPattern = new(
        @"^BU_\s+(?<node>\S+)\s+""" + TextPattern + @"""\s*;\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex EnvironmentCommentPattern = new(
        @"^EV_\s+(?<name>\S+)\s+""" + TextPattern + @"""\s*;\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex GlobalCommentPattern = new(
        @"^""" + TextPattern + @"""\s*;\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public void Parse(DbcStatement statement, DbcParseContext context)
    {
        var body = statement.Body;

        var match = SignalCommentPattern.Match(body);
        if (match.Success)
        {
            if (!uint.TryParse(match.Groups["id"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
            {
                context.Error(statement, "CM_ SG_ statement contains an invalid CAN identifier.");
                return;
            }

            var signal = context.Document.FindMessage(id)?.FindSignal(match.Groups["signal"].Value);
            if (signal == null)
            {
                context.Warning(statement, "CM_ SG_ references an unknown message or signal.");
                return;
            }

            signal.Comment = DbcText.Unescape(match.Groups["text"].Value);
            return;
        }

        match = MessageCommentPattern.Match(body);
        if (match.Success)
        {
            if (!uint.TryParse(match.Groups["id"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
            {
                context.Error(statement, "CM_ BO_ statement contains an invalid CAN identifier.");
                return;
            }

            var message = context.Document.FindMessage(id);
            if (message == null)
            {
                context.Warning(statement, "CM_ BO_ references an unknown message.");
                return;
            }

            message.Comment = DbcText.Unescape(match.Groups["text"].Value);
            return;
        }

        match = NodeCommentPattern.Match(body);
        if (match.Success)
        {
            var node = context.Document.FindNode(match.Groups["node"].Value);
            if (node == null)
            {
                context.Warning(statement, "CM_ BU_ references an unknown node.");
                return;
            }

            node.Comment = DbcText.Unescape(match.Groups["text"].Value);
            return;
        }

        match = EnvironmentCommentPattern.Match(body);
        if (match.Success)
        {
            var environment = context.Document.FindEnvironmentVariable(match.Groups["name"].Value);
            if (environment == null)
            {
                context.Warning(statement, "CM_ EV_ references an unknown environment variable.");
                return;
            }

            environment.Comment = DbcText.Unescape(match.Groups["text"].Value);
            return;
        }

        match = GlobalCommentPattern.Match(body);
        if (match.Success)
        {
            context.Document.Comment = DbcText.Unescape(match.Groups["text"].Value);
            return;
        }

        context.Error(statement, "CM_ statement has an unexpected format.");
    }
}
