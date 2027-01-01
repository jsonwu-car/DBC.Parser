using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Validation;

public enum DbcIssueLevel
{
    Info,
    Warning,
    Error
}

public sealed class DbcValidationIssue
{
    public DbcValidationIssue(DbcIssueLevel level, string message, object? source = null)
    {
        Level = level;
        Message = message;
        Source = source;
    }

    public DbcIssueLevel Level { get; }

    public string Message { get; }

    public object? Source { get; }

    public override string ToString()
    {
        var source = Source?.ToString();
        return string.IsNullOrEmpty(source)
            ? $"{Level}: {Message}"
            : $"{Level}: {source}: {Message}";
    }
}

public sealed class DbcValidator
{
    public IReadOnlyList<DbcValidationIssue> Validate(DbcDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var issues = new List<DbcValidationIssue>();
        var messageIds = new HashSet<uint>();
        var nodeNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var node in document.Nodes)
        {
            if (!nodeNames.Add(node.Name))
                issues.Add(new DbcValidationIssue(DbcIssueLevel.Error, "Duplicate node name.", node));
        }

        foreach (var message in document.Messages)
        {
            if (!messageIds.Add(message.Id))
                issues.Add(new DbcValidationIssue(DbcIssueLevel.Error, "Duplicate message identifier.", message));

            if (message.Dlc < 0 || message.Dlc > 64)
                issues.Add(new DbcValidationIssue(DbcIssueLevel.Error, "DLC is outside the range 0..64.", message));

            if (document.Nodes.Count > 0
                && !string.Equals(message.Sender, "Vector__XXX", StringComparison.Ordinal)
                && document.FindNode(message.Sender) == null)
            {
                issues.Add(new DbcValidationIssue(
                    DbcIssueLevel.Warning,
                    $"Sender '{message.Sender}' is not listed in BU_.",
                    message));
            }

            var signalNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var hasMultiplexor = false;
            var hasMultiplexed = false;

            foreach (var signal in message.Signals)
            {
                if (!signalNames.Add(signal.Name))
                    issues.Add(new DbcValidationIssue(DbcIssueLevel.Error, "Duplicate signal name.", signal));

                if (signal.Length <= 0)
                    issues.Add(new DbcValidationIssue(DbcIssueLevel.Error, "Signal length must be positive.", signal));

                if (signal.StartBit < 0)
                    issues.Add(new DbcValidationIssue(DbcIssueLevel.Error, "Signal start bit must not be negative.", signal));

                if (signal.ByteOrder == DbcByteOrder.LittleEndian
                    && signal.StartBit + signal.Length > message.Dlc * 8)
                {
                    issues.Add(new DbcValidationIssue(
                        DbcIssueLevel.Warning,
                        "Signal exceeds the payload of the message.",
                        signal));
                }

                if (signal.Factor == 0)
                    issues.Add(new DbcValidationIssue(DbcIssueLevel.Warning, "Signal factor is zero.", signal));

                if (signal.Minimum > signal.Maximum)
                    issues.Add(new DbcValidationIssue(DbcIssueLevel.Warning, "Signal minimum is greater than maximum.", signal));

                if (signal.ValueType == DbcValueType.Float && signal.Length != 32)
                {
                    issues.Add(new DbcValidationIssue(
                        DbcIssueLevel.Warning,
                        "A float32 signal should have a length of 32 bits.",
                        signal));
                }

                if (signal.ValueType == DbcValueType.Double && signal.Length != 64)
                {
                    issues.Add(new DbcValidationIssue(
                        DbcIssueLevel.Warning,
                        "A float64 signal should have a length of 64 bits.",
                        signal));
                }

                if (signal.IsMultiplexor)
                    hasMultiplexor = true;
                if (signal.IsMultiplexed)
                    hasMultiplexed = true;

                foreach (var receiver in signal.Receivers)
                {
                    if (document.Nodes.Count > 0
                        && !string.Equals(receiver, "Vector__XXX", StringComparison.Ordinal)
                        && document.FindNode(receiver) == null)
                    {
                        issues.Add(new DbcValidationIssue(
                            DbcIssueLevel.Warning,
                            $"Receiver '{receiver}' is not listed in BU_.",
                            signal));
                    }
                }
            }

            if (hasMultiplexed && !hasMultiplexor)
                issues.Add(new DbcValidationIssue(DbcIssueLevel.Error, "Multiplexed signals have no multiplexor signal.", message));
            else if (hasMultiplexor && !hasMultiplexed)
                issues.Add(new DbcValidationIssue(DbcIssueLevel.Info, "Multiplexor signal is not used by any multiplexed signal.", message));

            foreach (var transmitter in message.Transmitters)
            {
                if (document.Nodes.Count > 0
                    && !string.Equals(transmitter, "Vector__XXX", StringComparison.Ordinal)
                    && document.FindNode(transmitter) == null)
                {
                    issues.Add(new DbcValidationIssue(
                        DbcIssueLevel.Warning,
                        $"Transmitter '{transmitter}' is not listed in BU_.",
                        message));
                }
            }
        }

        foreach (var group in document.SignalGroups)
        {
            var message = document.FindMessage(group.MessageId);
            if (message == null)
            {
                issues.Add(new DbcValidationIssue(
                    DbcIssueLevel.Warning,
                    $"Signal group references unknown message 0x{group.MessageId:X}.",
                    group));
                continue;
            }

            foreach (var signalName in group.Signals)
            {
                if (message.FindSignal(signalName) == null)
                {
                    issues.Add(new DbcValidationIssue(
                        DbcIssueLevel.Warning,
                        $"Signal group references unknown signal '{signalName}'.",
                        group));
                }
            }
        }

        CheckAttributeDefinitions(document.Attributes, document);
        foreach (var node in document.Nodes)
            CheckAttributeDefinitions(node.Attributes, node);
        foreach (var message in document.Messages)
        {
            CheckAttributeDefinitions(message.Attributes, message);
            foreach (var signal in message.Signals)
                CheckAttributeDefinitions(signal.Attributes, signal);
        }
        foreach (var environment in document.EnvironmentVariables)
            CheckAttributeDefinitions(environment.Attributes, environment);

        return issues;

        void CheckAttributeDefinitions(IEnumerable<DbcAttribute> attributes, object source)
        {
            foreach (var attribute in attributes)
            {
                if (document.FindAttributeDefinition(attribute.Name) == null)
                {
                    issues.Add(new DbcValidationIssue(
                        DbcIssueLevel.Info,
                        $"Attribute '{attribute.Name}' has no BA_DEF_ definition.",
                        source));
                }
            }
        }
    }
}
