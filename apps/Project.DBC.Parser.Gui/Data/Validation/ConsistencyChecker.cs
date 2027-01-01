using Project.DBC.Parser.Gui.Data.Enums;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Data.Validation;

public sealed class IssueItem
{
    public SeverityKind Severity { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Object { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public uint? MessageId { get; init; }
    public string? SignalName { get; init; }
    public string? NodeName { get; init; }
    public string? Category { get; init; }
}

public sealed record IssueSummary(int Total, int Errors, int Warnings);

public static class ConsistencyChecker
{
    public static List<IssueItem> Run(DbcDocument doc)
    {
        var issues = new List<IssueItem>();
        var seenIds = new Dictionary<uint, string>();

        foreach (var msg in DbcModelHelper.VisibleMessages(doc))
        {
            if (seenIds.TryGetValue(msg.Id, out var existingName))
            {
                issues.Add(new IssueItem
                {
                    Severity = SeverityKind.Error,
                    Code = "DUP_MSG_ID",
                    Object = $"Message '{msg.Name}'",
                    Message = $"Duplicate message ID {DbcInputValidator.FormatId(msg.Id)} (already used by '{existingName}').",
                    MessageId = msg.Id
                });
            }
            else
            {
                seenIds[msg.Id] = msg.Name;
            }

            var layout = BitLayoutHelper.AnalyzeLayout(msg);
            foreach (var pair in layout.ConflictPairs)
            {
                issues.Add(new IssueItem
                {
                    Severity = SeverityKind.Error,
                    Code = "BIT_OVERLAP",
                    Object = $"{msg.Name}.{pair.A}",
                    Message = $"Signal '{pair.A}' overlaps with '{pair.B}' at {BitLayoutHelper.FormatBitRanges(pair.Bits)}.",
                    MessageId = msg.Id,
                    SignalName = pair.A
                });
            }

            foreach (var (name, bits) in layout.OutOfRange)
            {
                issues.Add(new IssueItem
                {
                    Severity = SeverityKind.Error,
                    Code = "SIGNAL_OUT_OF_RANGE",
                    Object = $"{msg.Name}.{name}",
                    Message = $"Signal '{name}' uses {bits.Count} bit(s) outside the {msg.Dlc}-byte DLC ({msg.Dlc * 8} bits).",
                    MessageId = msg.Id,
                    SignalName = name
                });
            }

            var seenSignals = new HashSet<string>(StringComparer.Ordinal);
            foreach (var sig in msg.Signals)
            {
                if (!seenSignals.Add(sig.Name))
                {
                    issues.Add(new IssueItem
                    {
                        Severity = SeverityKind.Error,
                        Code = "DUP_SIGNAL",
                        Object = $"{msg.Name}.{sig.Name}",
                        Message = $"Duplicate signal name '{sig.Name}' in message '{msg.Name}'.",
                        MessageId = msg.Id,
                        SignalName = sig.Name
                    });
                }

                if (sig.Receivers.Count == 0)
                {
                    issues.Add(new IssueItem
                    {
                        Severity = SeverityKind.Warning,
                        Code = "NO_RECEIVER",
                        Object = $"{msg.Name}.{sig.Name}",
                        Message = $"Signal '{sig.Name}' has no receiver node (Vector__XXX).",
                        MessageId = msg.Id,
                        SignalName = sig.Name
                    });
                }

                if (sig.Length <= 0)
                {
                    issues.Add(new IssueItem
                    {
                        Severity = SeverityKind.Error,
                        Code = "EMPTY_SIGNAL",
                        Object = $"{msg.Name}.{sig.Name}",
                        Message = $"Signal '{sig.Name}' has length 0.",
                        MessageId = msg.Id,
                        SignalName = sig.Name
                    });
                }
            }

            var hasMuxed = msg.Signals.Any(s => s.IsMultiplexed);
            var hasMuxor = msg.Signals.Any(s => s.IsMultiplexor);
            if (hasMuxed && !hasMuxor)
            {
                issues.Add(new IssueItem
                {
                    Severity = SeverityKind.Warning,
                    Code = "NO_MUXOR",
                    Object = msg.Name,
                    Message = $"Message '{msg.Name}' contains multiplexed signals but no multiplexor.",
                    MessageId = msg.Id
                });
            }

            var hasTx = msg.Transmitters.Count > 0
                        || (!string.IsNullOrEmpty(msg.Sender) && msg.Sender != "Vector__XXX");
            if (!hasTx)
            {
                issues.Add(new IssueItem
                {
                    Severity = SeverityKind.Warning,
                    Code = "NO_TRANSMITTER",
                    Object = msg.Name,
                    Message = $"Message '{msg.Name}' has no transmitting node (BO_TX_BU_).",
                    MessageId = msg.Id
                });
            }
        }

        foreach (var node in doc.Nodes)
        {
            if (DbcModelHelper.NodeTxCount(doc, node.Name) == 0)
            {
                issues.Add(new IssueItem
                {
                    Severity = SeverityKind.Warning,
                    Code = "NODE_NO_TX",
                    Object = $"Node '{node.Name}'",
                    Message = $"Network node '{node.Name}' does not transmit any message.",
                    NodeName = node.Name
                });
            }
        }

        foreach (var group in doc.SignalGroups)
        {
            var msg = doc.FindMessage(group.MessageId);
            if (msg is null)
            {
                issues.Add(new IssueItem
                {
                    Severity = SeverityKind.Warning,
                    Code = "GROUP_MSG_MISSING",
                    Object = $"Signal group '{group.Name}'",
                    Message = $"Signal group '{group.Name}' references a missing message {DbcInputValidator.FormatId(group.MessageId)}.",
                    Category = "groups"
                });
                continue;
            }

            foreach (var name in group.Signals)
            {
                if (!msg.Signals.Any(s => s.Name == name))
                {
                    issues.Add(new IssueItem
                    {
                        Severity = SeverityKind.Warning,
                        Code = "GROUP_SIG_MISSING",
                        Object = $"Signal group '{group.Name}'",
                        Message = $"Signal '{name}' of group '{group.Name}' does not exist in message '{msg.Name}'.",
                        Category = "groups"
                    });
                }
            }
        }

        return issues;
    }

    public static IssueSummary Summarize(IEnumerable<IssueItem> issues)
    {
        var list = issues.ToList();
        return new IssueSummary(
            list.Count,
            list.Count(i => i.Severity == SeverityKind.Error),
            list.Count(i => i.Severity == SeverityKind.Warning));
    }
}
