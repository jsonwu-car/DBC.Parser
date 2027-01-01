using Project.DBC.Parser.Gui.Data.Validation;
using Project.DBC.Parser.Gui.Data.Validation;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Services;

public static class DbcModelHelper
{
    public const string IndependentMessageName = "VECTOR__INDEPENDENT_SIG_MSG";

    public static IEnumerable<DbcMessage> VisibleMessages(DbcDocument doc) =>
        doc.Messages.Where(m => !string.Equals(m.Name, IndependentMessageName, StringComparison.Ordinal));

    public static int TotalSignalCount(DbcDocument doc) =>
        VisibleMessages(doc).Sum(m => m.Signals.Count);

    public static string MessageFrameType(DbcDocument doc, DbcMessage message)
    {
        var definition = DbcAttributeHelper.FindDefinition(doc, "VFrameFormat");
        if (definition is not null)
        {
            var label = DbcAttributeHelper.GetInfo(doc, message.Attributes, "VFrameFormat").Value;
            if (label.StartsWith("Extended", StringComparison.OrdinalIgnoreCase))
                return "extended";
            if (label.StartsWith("Standard", StringComparison.OrdinalIgnoreCase))
                return "standard";
        }

        return DbcInputValidator.IsExtendedId(message.Id) ? "extended" : "standard";
    }

    public static int NodeTxCount(DbcDocument doc, string name) =>
        VisibleMessages(doc).Count(m =>
            string.Equals(m.Sender, name, StringComparison.Ordinal) || m.Transmitters.Contains(name));

    public static int NodeRxCount(DbcDocument doc, string name)
    {
        var count = 0;
        foreach (var message in VisibleMessages(doc))
        {
            foreach (var signal in message.Signals)
            {
                if (signal.Receivers.Contains(name))
                    count++;
            }
        }

        return count;
    }

    public static IEnumerable<string> ReceiverNodesFor(DbcDocument doc, DbcSignal signal)
    {
        var names = doc.Nodes.Select(n => n.Name).ToList();
        foreach (var receiver in signal.Receivers)
        {
            if (!names.Contains(receiver))
                names.Add(receiver);
        }

        return names;
    }

    public static string ValueTableName(DbcSignal signal)
    {
        if (!signal.Attributes.TryGet("ValueTable", out var attr))
            return string.Empty;
        return attr.Value ?? string.Empty;
    }

    public static bool MatchesQuery(IEnumerable<string?> parts, string? query)
    {
        var q = (query ?? string.Empty).Trim().ToLowerInvariant();
        if (q.Length == 0)
            return true;
        var haystack = string.Join(" ", parts.Where(p => !string.IsNullOrEmpty(p))).ToLowerInvariant();
        foreach (var token in q.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!haystack.Contains(token, StringComparison.Ordinal))
                return false;
        }

        return true;
    }

    public static bool MatchesMessageQuery(DbcMessage msg, string? query)
    {
        var parts = new List<string?>
        {
            msg.Name,
            DbcInputValidator.FormatId(msg.Id),
            msg.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            msg.Sender,
            msg.Comment
        };
        parts.AddRange(msg.Signals.Select(s => s.Name));
        return MatchesQuery(parts, query);
    }

    public static bool MatchesSignalQuery(DbcMessage msg, DbcSignal sig, string? query)
    {
        return MatchesQuery(new[]
        {
            sig.Name,
            msg.Name,
            DbcInputValidator.FormatId(msg.Id),
            sig.Unit,
            sig.Comment,
            string.Join(" ", sig.Receivers),
            sig.StartBit.ToString(System.Globalization.CultureInfo.InvariantCulture),
            sig.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)
        }, query);
    }
}
