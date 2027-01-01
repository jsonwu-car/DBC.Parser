using Project.DBC.Parser.Gui.Data.Enums;
using Project.DBC.Parser.Gui.Data.Validation;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Services;

public sealed class FindResultItem
{
    public string Kind { get; init; } = string.Empty;
    public string IconKey { get; init; } = "file";
    public string Name { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public string Detail { get; init; } = string.Empty;
    public uint? MessageId { get; init; }
    public string? SignalName { get; init; }
    public AppCategory? Category { get; init; }
}

public static class FindService
{
    public static List<FindResultItem> Compute(DbcDocument doc, string? rawQuery)
    {
        var query = (rawQuery ?? string.Empty).Trim().ToLowerInvariant();
        if (query.Length == 0)
            return new List<FindResultItem>();
        var results = new List<FindResultItem>();
        void Push(FindResultItem item)
        {
            if (results.Count >= 120)
                return;
            if (DbcModelHelper.MatchesQuery(new[]
                {
                    item.Name, item.Location, item.Detail, item.Kind
                }, query))
                results.Add(item);
        }

        foreach (var msg in DbcModelHelper.VisibleMessages(doc))
        {
            Push(new FindResultItem
            {
                Kind = "Message",
                IconKey = "message",
                Name = msg.Name,
                Location = $"{DbcInputValidator.FormatId(msg.Id)} · {msg.Sender}",
                Detail = string.IsNullOrEmpty(msg.Comment)
                    ? $"{msg.Signals.Count} signals, DLC {msg.Dlc}"
                    : msg.Comment,
                MessageId = msg.Id,
                Category = AppCategory.Messages
            });
            foreach (var sig in msg.Signals)
            {
                Push(new FindResultItem
                {
                    Kind = "Signal",
                    IconKey = "signal",
                    Name = sig.Name,
                    Location = $"{msg.Name}.{sig.Name}",
                    Detail = $"{sig.StartBit}|{sig.Length} · {(string.IsNullOrEmpty(sig.Unit) ? "no unit" : sig.Unit)}" +
                             $"{(string.IsNullOrEmpty(sig.Comment) ? string.Empty : " · " + sig.Comment)}",
                    MessageId = msg.Id,
                    SignalName = sig.Name
                });
            }
        }

        foreach (var node in doc.Nodes)
        {
            Push(new FindResultItem
            {
                Kind = "Node",
                IconKey = "node",
                Name = node.Name,
                Location = $"Network node · Tx {DbcModelHelper.NodeTxCount(doc, node.Name)} / Rx {DbcModelHelper.NodeRxCount(doc, node.Name)}",
                Detail = node.Comment ?? string.Empty,
                Category = AppCategory.Nodes
            });
        }

        foreach (var env in doc.EnvironmentVariables)
        {
            Push(new FindResultItem
            {
                Kind = "Env",
                IconKey = "env",
                Name = env.Name,
                Location = "Environment variable",
                Detail = $"{DbcInputValidator.FormatNumber(env.Minimum)}..{DbcInputValidator.FormatNumber(env.Maximum)} {env.Unit} · {EnvironmentAccessText(env.Access)}",
                Category = AppCategory.Env
            });
        }

        foreach (var group in doc.SignalGroups)
        {
            Push(new FindResultItem
            {
                Kind = "Group",
                IconKey = "group",
                Name = group.Name,
                Location = $"Signal group · {doc.FindMessage(group.MessageId)?.Name ?? DbcInputValidator.FormatId(group.MessageId)}",
                Detail = string.Join(", ", group.Signals),
                Category = AppCategory.Groups
            });
        }

        foreach (var table in doc.ValueTables)
        {
            Push(new FindResultItem
            {
                Kind = "Value Table",
                IconKey = "table",
                Name = table.Name,
                Location = $"Value table · {table.Values.Count} values",
                Detail = string.Join(", ", table.Values.Select(v => $"{v.Key}={v.Value}")),
                Category = AppCategory.ValueTables
            });
        }

        foreach (var def in doc.AttributeDefinitions)
        {
            Push(new FindResultItem
            {
                Kind = "Attribute",
                IconKey = "attr",
                Name = def.Name,
                Location = $"Attribute definition · {DbcAttributeHelper.ObjectTypeToken(def.ObjectType)}",
                Detail = $"{DbcAttributeHelper.ValueTypeToken(def.ValueType)}" +
                         $"{(def.DefaultValue is null ? string.Empty : " · default " + def.DefaultValue)}",
                Category = AppCategory.AttrDefs
            });
        }

        return results;
    }

    public static string EnvironmentAccessText(DbcAccessType access) => access switch
    {
        DbcAccessType.Unrestricted => "Unrestricted",
        DbcAccessType.Read => "Read",
        DbcAccessType.Write => "Write",
        DbcAccessType.ReadWrite => "ReadWrite",
        _ => "Unrestricted"
    };

    public static string EnvironmentAccessCode(DbcAccessType access) => access switch
    {
        DbcAccessType.Unrestricted => "DUMMY_NODE_VECTOR0",
        DbcAccessType.Read => "DUMMY_NODE_VECTOR1",
        DbcAccessType.Write => "DUMMY_NODE_VECTOR2",
        DbcAccessType.ReadWrite => "DUMMY_NODE_VECTOR3",
        _ => "DUMMY_NODE_VECTOR0"
    };

    public static DbcAccessType ParseEnvironmentAccess(string? code) => code switch
    {
        "DUMMY_NODE_VECTOR1" => DbcAccessType.Read,
        "DUMMY_NODE_VECTOR2" => DbcAccessType.Write,
        "DUMMY_NODE_VECTOR3" => DbcAccessType.ReadWrite,
        _ => DbcAccessType.Unrestricted
    };
}
