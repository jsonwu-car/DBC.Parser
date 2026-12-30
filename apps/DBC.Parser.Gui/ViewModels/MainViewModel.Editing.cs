using System.Globalization;
using System.Windows;
using DBC.Parser.Gui.Data;
using DBC.Parser.Gui.Data.Enums;
using DBC.Parser.Gui.Data.Validation;
using DBC.Parser.Model;

namespace DBC.Parser.Gui.ViewModels;

public sealed partial class MainViewModel
{
    private sealed record Snapshot(
        DbcDocument Document,
        uint? SelectedMessageId,
        string? SelectedSignalName,
        AppCategory Category,
        MessageTab MsgTab,
        SignalTab SigTab,
        DetailsTab DetailsTab,
        uint? TreeExpandedMessageId,
        bool RootExpanded,
        bool NodesExpanded,
        bool MessagesExpanded,
        bool EnvExpanded,
        bool GroupsExpanded,
        bool ValueTablesExpanded,
        bool AttrDefsExpanded);

    private readonly Stack<Snapshot> _undoStack = new();
    private readonly Stack<Snapshot> _redoStack = new();
    private string? _lastUndoKey;
    private DateTime _lastUndoTime;

    public bool CanUndo => _undoStack.Count > 0;
    public bool CanRedo => _redoStack.Count > 0;

    private Snapshot MakeSnapshot() => new(
        DbcDocumentCloner.Clone(Document),
        _selectedMessageId,
        _selectedSignalName,
        _category,
        _msgTab,
        _sigTab,
        _detailsTab,
        _treeExpandedMessageId,
        _rootExpanded,
        _nodesExpanded,
        _messagesExpanded,
        _envExpanded,
        _groupsExpanded,
        _valueTablesExpanded,
        _attrDefsExpanded);

    public void PushUndo()
    {
        _undoStack.Push(MakeSnapshot());
        while (_undoStack.Count > 80)
        {
            var list = _undoStack.ToList();
            list.RemoveAt(list.Count - 1);
            _undoStack.Clear();
            for (var i = list.Count - 1; i >= 0; i--)
                _undoStack.Push(list[i]);
        }

        _redoStack.Clear();
        _lastUndoKey = null;
        RaiseUndoStates();
    }

    private void RecordFieldUndo(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            PushUndo();
            return;
        }

        var now = DateTime.UtcNow;
        if (_lastUndoKey == key && (now - _lastUndoTime).TotalMilliseconds < 1000)
        {
            _lastUndoTime = now;
            return;
        }

        _undoStack.Push(MakeSnapshot());
        _redoStack.Clear();
        _lastUndoKey = key;
        _lastUndoTime = now;
        RaiseUndoStates();
    }

    public void ClearUndo()
    {
        _undoStack.Clear();
        _redoStack.Clear();
        _lastUndoKey = null;
        RaiseUndoStates();
    }

    private void RaiseUndoStates()
    {
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        UndoCommand?.RaiseCanExecuteChanged();
        RedoCommand?.RaiseCanExecuteChanged();
    }

    private void ApplySnapshot(Snapshot snap)
    {
        Document = snap.Document;
        _selectedMessageId = snap.SelectedMessageId;
        _selectedSignalName = snap.SelectedSignalName;
        _category = snap.Category;
        _msgTab = snap.MsgTab;
        _sigTab = snap.SigTab;
        _detailsTab = snap.DetailsTab;
        _treeExpandedMessageId = snap.TreeExpandedMessageId;
        _rootExpanded = snap.RootExpanded;
        _nodesExpanded = snap.NodesExpanded;
        _messagesExpanded = snap.MessagesExpanded;
        _envExpanded = snap.EnvExpanded;
        _groupsExpanded = snap.GroupsExpanded;
        _valueTablesExpanded = snap.ValueTablesExpanded;
        _attrDefsExpanded = snap.AttrDefsExpanded;

        OnPropertyChanged(nameof(SelectedMessageId));
        OnPropertyChanged(nameof(SelectedSignalName));
        OnPropertyChanged(nameof(SelectedMessage));
        OnPropertyChanged(nameof(SelectedSignal));
        OnPropertyChanged(nameof(Category));
        OnPropertyChanged(nameof(MsgTab));
        OnPropertyChanged(nameof(MsgTabIndex));
        OnPropertyChanged(nameof(SigTab));
        OnPropertyChanged(nameof(SigTabIndex));
        OnPropertyChanged(nameof(DetailsTab));
        OnPropertyChanged(nameof(TreeExpandedMessageId));
        OnPropertyChanged(nameof(RootExpanded));
        OnPropertyChanged(nameof(NodesExpanded));
        OnPropertyChanged(nameof(MessagesExpanded));
        OnPropertyChanged(nameof(EnvExpanded));
        OnPropertyChanged(nameof(GroupsExpanded));
        OnPropertyChanged(nameof(ValueTablesExpanded));
        OnPropertyChanged(nameof(AttrDefsExpanded));
        NormalizeSelection();
    }

    private void Undo()
    {
        if (_undoStack.Count == 0)
            return;
        var current = MakeSnapshot();
        var snap = _undoStack.Pop();
        _redoStack.Push(current);
        ApplySnapshot(snap);
        IsDirty = true;
        _lastUndoKey = null;
        AddLog("Edit", "Undo: restored previous database state.");
        RefreshIssues();
        RebuildTree();
        RebuildCenterRows();
        RaiseDocumentDerived();
        NotifyDialogs(MutationKind.DocumentReload);
        RaiseUndoStates();
        ShowToast("Undo", ToastKind.Info);
    }

    private void Redo()
    {
        if (_redoStack.Count == 0)
            return;
        var current = MakeSnapshot();
        var snap = _redoStack.Pop();
        _undoStack.Push(current);
        ApplySnapshot(snap);
        IsDirty = true;
        _lastUndoKey = null;
        AddLog("Edit", "Redo: re-applied change.");
        RefreshIssues();
        RebuildTree();
        RebuildCenterRows();
        RaiseDocumentDerived();
        NotifyDialogs(MutationKind.DocumentReload);
        RaiseUndoStates();
        ShowToast("Redo", ToastKind.Info);
    }

    private static void RenameNodeReferences(DbcDocument doc, string oldName, string newName)
    {
        foreach (var message in doc.Messages)
        {
            if (message.Sender == oldName)
                message.Sender = newName;
            for (var i = 0; i < message.Transmitters.Count; i++)
            {
                if (message.Transmitters[i] == oldName)
                    message.Transmitters[i] = newName;
            }

            foreach (var signal in message.Signals)
            {
                if (!signal.Receivers.Contains(oldName))
                    continue;
                var next = signal.Receivers.Select(r => r == oldName ? newName : r).Distinct().ToList();
                signal.Receivers.Clear();
                signal.Receivers.AddRange(next);
            }
        }

        foreach (var env in doc.EnvironmentVariables)
        {
            for (var i = 0; i < env.AccessNodes.Count; i++)
            {
                if (env.AccessNodes[i] == oldName)
                    env.AccessNodes[i] = newName;
            }
        }
    }

    private static void RenameAttributeReferences(DbcDocument doc, string oldName, string newName)
    {
        void RenameIn(DbcAttributeCollection attrs)
        {
            if (!attrs.TryGet(oldName, out var existing))
                return;
            var value = existing.Value;
            var quoted = existing.IsQuoted;
            attrs.Remove(oldName);
            attrs.Add(newName, value, quoted);
        }

        foreach (var message in doc.Messages)
        {
            RenameIn(message.Attributes);
            foreach (var signal in message.Signals)
                RenameIn(signal.Attributes);
        }

        foreach (var node in doc.Nodes)
            RenameIn(node.Attributes);
        foreach (var env in doc.EnvironmentVariables)
            RenameIn(env.Attributes);

        var network = doc.Attributes.ToList();
        foreach (var attr in network)
        {
            if (!string.Equals(attr.Name, oldName, StringComparison.OrdinalIgnoreCase))
                continue;
            var value = attr.Value;
            var quoted = attr.IsQuoted;
            doc.Attributes.Remove(attr.Name);
            doc.Attributes.Add(newName, value, quoted);
        }
    }

    public void RenameNode(DbcNode node, string newName, bool inline = true)
    {
        var value = DbcInputValidator.SanitizeIdentifier(newName);
        if (value.Length == 0 || value == node.Name
            || Document.Nodes.Any(n => !ReferenceEquals(n, node) && n.Name == value))
            return;
        RecordFieldUndo($"node.{node.Name}.name");
        var oldName = node.Name;
        node.Name = value;
        RenameNodeReferences(Document, oldName, value);
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: !inline);
    }

    public void SetNodeComment(DbcNode node, string comment, bool inline = true)
    {
        var next = comment.Length == 0 ? null : comment;
        if (node.Comment == next)
            return;
        RecordFieldUndo("node.comment");
        node.Comment = next;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: !inline);
    }

    public void RemoveNode(DbcNode node)
    {
        if (!ConfirmAction($"Delete network node '{node.Name}'? Sender references become Vector__XXX; receiver and transmitter references are removed."))
            return;
        PushUndo();
        var oldName = node.Name;
        Document.Nodes.Remove(node);
        foreach (var message in Document.Messages)
        {
            if (message.Sender == oldName)
                message.Sender = "Vector__XXX";
            message.Transmitters.RemoveAll(n => n == oldName);
            foreach (var signal in message.Signals)
                signal.Receivers.RemoveAll(r => r == oldName);
        }

        foreach (var env in Document.EnvironmentVariables)
            env.AccessNodes.RemoveAll(n => n == oldName);
        NormalizeSelection();
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Network node '{oldName}' deleted.");
        ShowToast($"Deleted node {oldName}", ToastKind.Info);
    }

    public void RenameEnvironment(DbcEnvironmentVariable env, string newName)
    {
        var value = DbcInputValidator.SanitizeIdentifier(newName);
        if (value.Length == 0 || value == env.Name
            || Document.EnvironmentVariables.Any(e => !ReferenceEquals(e, env) && e.Name == value))
            return;
        RecordFieldUndo("env.name");
        env.Name = value;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void SetEnvironmentType(DbcEnvironmentVariable env, DbcEnvironmentVariableType type)
    {
        if (env.Type == type)
            return;
        RecordFieldUndo("env.type");
        env.Type = type;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void SetEnvironmentMinimum(DbcEnvironmentVariable env, double value)
    {
        if (Math.Abs(env.Minimum - value) < 1e-12)
            return;
        RecordFieldUndo("env.min");
        env.Minimum = value;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void SetEnvironmentMaximum(DbcEnvironmentVariable env, double value)
    {
        if (Math.Abs(env.Maximum - value) < 1e-12)
            return;
        RecordFieldUndo("env.max");
        env.Maximum = value;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void SetEnvironmentUnit(DbcEnvironmentVariable env, string unit)
    {
        if (env.Unit == unit)
            return;
        RecordFieldUndo("env.unit");
        env.Unit = unit;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void SetEnvironmentInitial(DbcEnvironmentVariable env, double value)
    {
        if (Math.Abs(env.InitialValue - value) < 1e-12)
            return;
        RecordFieldUndo("env.initial");
        env.InitialValue = value;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void SetEnvironmentAccess(DbcEnvironmentVariable env, DbcAccessType access)
    {
        if (env.Access == access)
            return;
        RecordFieldUndo("env.access");
        env.Access = access;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void SetEnvironmentNodes(DbcEnvironmentVariable env, IEnumerable<string> nodes)
    {
        var list = nodes.ToList();
        if (list.SequenceEqual(env.AccessNodes))
            return;
        RecordFieldUndo("env.nodes");
        env.AccessNodes.Clear();
        env.AccessNodes.AddRange(list);
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void SetEnvironmentComment(DbcEnvironmentVariable env, string comment)
    {
        var next = comment.Length == 0 ? null : comment;
        if (env.Comment == next)
            return;
        RecordFieldUndo("env.comment");
        env.Comment = next;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void RemoveEnvironment(DbcEnvironmentVariable env)
    {
        if (!ConfirmAction($"Delete environment variable '{env.Name}'?"))
            return;
        PushUndo();
        Document.EnvironmentVariables.Remove(env);
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Environment variable '{env.Name}' deleted.");
        ShowToast($"Deleted environment variable {env.Name}", ToastKind.Info);
    }

    public void RenameSignalGroup(DbcSignalGroup group, string newName)
    {
        var value = DbcInputValidator.SanitizeIdentifier(newName);
        if (value.Length == 0 || value == group.Name
            || Document.SignalGroups.Any(g => !ReferenceEquals(g, group) && g.Name == value))
            return;
        RecordFieldUndo("group.name");
        group.Name = value;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void SetSignalGroupMessage(DbcSignalGroup group, uint messageId)
    {
        if (group.MessageId == messageId)
            return;
        RecordFieldUndo("group.message");
        group.MessageId = messageId;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void SetSignalGroupRepetitions(DbcSignalGroup group, int repetitions)
    {
        var v = DbcInputValidator.ClampInt(repetitions, 0, 9999, group.Repetitions);
        if (v == group.Repetitions)
            return;
        RecordFieldUndo("group.reps");
        group.Repetitions = v;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void SetSignalGroupSignals(DbcSignalGroup group, IEnumerable<string> signals)
    {
        var list = signals.ToList();
        if (list.SequenceEqual(group.Signals))
            return;
        RecordFieldUndo("group.signals");
        group.Signals.Clear();
        group.Signals.AddRange(list);
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void RemoveSignalGroup(DbcSignalGroup group)
    {
        if (!ConfirmAction($"Delete signal group '{group.Name}'?"))
            return;
        PushUndo();
        Document.SignalGroups.Remove(group);
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Signal group '{group.Name}' deleted.");
        ShowToast($"Deleted signal group {group.Name}", ToastKind.Info);
    }

    public void RenameValueTable(DbcValueTable table, string newName, bool inline = true)
    {
        var value = DbcInputValidator.SanitizeIdentifier(newName);
        if (value.Length == 0 || value == table.Name
            || Document.ValueTables.Any(t => !ReferenceEquals(t, table) && t.Name == value))
            return;
        RecordFieldUndo("table.name");
        var oldName = table.Name;
        table.Name = value;
        foreach (var message in Document.Messages)
        {
            foreach (var signal in message.Signals)
            {
                if (DbcModelHelper.ValueTableName(signal) == oldName)
                    signal.Attributes.Set("ValueTable", value, isQuoted: true);
            }
        }

        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: !inline);
    }

    public void SetValueTableValue(DbcValueTable table, long oldKey, long newKey, bool inline = true)
    {
        if (oldKey == newKey || !table.Values.TryGetValue(oldKey, out var label) || table.Values.ContainsKey(newKey))
            return;
        RecordFieldUndo("table.value");
        table.Values.Remove(oldKey);
        table.Values[newKey] = label;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: !inline);
    }

    public void SetValueTableLabel(DbcValueTable table, long key, string label, bool inline = true)
    {
        if (!table.Values.ContainsKey(key) || table.Values[key] == label)
            return;
        RecordFieldUndo("table.label");
        table.Values[key] = label;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: !inline);
    }

    public void AddValueTableRow(DbcValueTable table)
    {
        PushUndo();
        var next = table.Values.Count == 0 ? 0 : table.Values.Keys.Max() + 1;
        table.Values[next] = "NewValue";
        NotifyDocumentMutated(MutationKind.Structure);
    }

    public void RemoveValueTableRow(DbcValueTable table, long key)
    {
        if (!table.Values.ContainsKey(key))
            return;
        PushUndo();
        table.Values.Remove(key);
        NotifyDocumentMutated(MutationKind.Structure);
    }

    public void RemoveValueTable(DbcValueTable table)
    {
        if (!ConfirmAction($"Delete value table '{table.Name}'?"))
            return;
        PushUndo();
        var delName = table.Name;
        Document.ValueTables.Remove(table);
        foreach (var message in Document.Messages)
        {
            foreach (var signal in message.Signals)
            {
                if (DbcModelHelper.ValueTableName(signal) == delName)
                    signal.Attributes.Remove("ValueTable");
            }
        }

        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Value table '{delName}' deleted.");
        ShowToast($"Deleted value table {delName}", ToastKind.Info);
    }

    public void RenameAttributeDefinition(DbcAttributeDefinition definition, string newName, bool inline = true)
    {
        var value = DbcInputValidator.SanitizeIdentifier(newName);
        if (value.Length == 0 || value == definition.Name
            || Document.AttributeDefinitions.Any(d =>
                !ReferenceEquals(d, definition) && string.Equals(d.Name, value, StringComparison.OrdinalIgnoreCase)))
            return;
        RecordFieldUndo("attrdef.name");
        var oldName = definition.Name;
        definition.Name = value;
        RenameAttributeReferences(Document, oldName, value);
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: !inline);
    }

    public void SetAttributeDefinitionObjectType(DbcAttributeDefinition definition, DbcAttributeObjectType objectType, bool inline = true)
    {
        if (definition.ObjectType == objectType)
            return;
        RecordFieldUndo("attrdef.obj");
        definition.ObjectType = objectType;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: !inline);
    }

    public void SetAttributeDefinitionValueType(DbcAttributeDefinition definition, DbcAttributeValueType valueType, bool inline = true)
    {
        if (definition.ValueType == valueType)
            return;
        RecordFieldUndo("attrdef.type");
        definition.ValueType = valueType;
        if (valueType == DbcAttributeValueType.Enum && definition.EnumValues.Count == 0)
            definition.EnumValues.Add("Default");
        if (valueType != DbcAttributeValueType.Enum)
            definition.EnumValues.Clear();
        if (valueType is DbcAttributeValueType.Integer or DbcAttributeValueType.Float or DbcAttributeValueType.Hex)
        {
            definition.Minimum ??= 0;
            definition.Maximum ??= 100;
        }
        else
        {
            definition.Minimum = null;
            definition.Maximum = null;
        }

        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: !inline);
    }

    public void SetAttributeDefinitionMinimum(DbcAttributeDefinition definition, double? value, bool inline = true)
    {
        if (definition.Minimum == value)
            return;
        RecordFieldUndo("attrdef.min");
        definition.Minimum = value;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: !inline);
    }

    public void SetAttributeDefinitionMaximum(DbcAttributeDefinition definition, double? value, bool inline = true)
    {
        if (definition.Maximum == value)
            return;
        RecordFieldUndo("attrdef.max");
        definition.Maximum = value;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: !inline);
    }

    public void SetAttributeDefinitionEnumValues(DbcAttributeDefinition definition, IEnumerable<string> values, bool inline = true)
    {
        var list = values.ToList();
        if (list.SequenceEqual(definition.EnumValues))
            return;
        RecordFieldUndo("attrdef.enum");
        definition.EnumValues.Clear();
        definition.EnumValues.AddRange(list);
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: !inline);
    }

    public void SetAttributeDefinitionDefault(DbcAttributeDefinition definition, string? value, bool inline = true)
    {
        if (definition.DefaultValue == value)
            return;
        RecordFieldUndo("attrdef.def");
        definition.DefaultValue = value;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: !inline);
    }

    public void RemoveAttributeDefinition(DbcAttributeDefinition definition)
    {
        if (!ConfirmAction($"Delete attribute definition '{definition.Name}'? Existing BA_ values are kept in the model but will no longer be described by BA_DEF_."))
            return;
        PushUndo();
        Document.AttributeDefinitions.Remove(definition);
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Attribute definition '{definition.Name}' deleted.");
        ShowToast($"Deleted attribute definition {definition.Name}", ToastKind.Info);
    }

    public bool SetAttribute(DbcAttributeCollection attributes, DbcAttributeDefinition definition, string? rawInput, string scope)
    {
        var raw = (rawInput ?? string.Empty).Trim();
        if (raw.Length == 0)
        {
            if (!attributes.TryGet(definition.Name, out _))
                return false;
            RecordFieldUndo($"attr:{scope}:{definition.Name}");
            attributes.Remove(definition.Name);
            NotifyDocumentMutated(MutationKind.Field);
            return true;
        }

        var normalized = DbcAttributeHelper.NormalizeForStore(definition, raw, out var quoted);
        if (normalized is null)
            return false;
        if (attributes.TryGet(definition.Name, out var existing)
            && existing.Value == normalized && existing.IsQuoted == quoted)
            return false;

        RecordFieldUndo($"attr:{scope}:{definition.Name}");
        attributes.Set(definition.Name, normalized, quoted);
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public void ResetAttribute(DbcAttributeCollection attributes, DbcAttributeDefinition definition, string scope)
    {
        if (!attributes.TryGet(definition.Name, out _))
            return;
        RecordFieldUndo($"attr:{scope}:{definition.Name}");
        attributes.Remove(definition.Name);
        NotifyDocumentMutated(MutationKind.Field);
        ShowToast($"Attribute {definition.Name} reset to default", ToastKind.Info);
    }

    public bool SetMessageName(DbcMessage msg, string? raw, string key = "def.name")
    {
        var value = DbcInputValidator.SanitizeIdentifier(raw);
        if (value.Length == 0 || value == msg.Name)
            return false;
        RecordFieldUndo(key);
        msg.Name = value;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetMessageId(DbcMessage msg, string? raw, string key = "def.id")
    {
        if (!DbcInputValidator.TryParseId(raw, out var id) || id == msg.Id)
            return false;
        if (Document.Messages.Any(m => !ReferenceEquals(m, msg) && m.Id == id))
            return false;
        RecordFieldUndo(key);
        var oldId = msg.Id;
        msg.Id = id;
        foreach (var group in Document.SignalGroups)
        {
            if (group.MessageId == oldId)
                group.MessageId = id;
        }

        if (_selectedMessageId == oldId)
        {
            _selectedMessageId = id;
            OnPropertyChanged(nameof(SelectedMessageId));
            OnPropertyChanged(nameof(SelectedMessage));
            OnPropertyChanged(nameof(SelectedSignal));
        }

        if (_treeExpandedMessageId == oldId)
            TreeExpandedMessageId = id;
        if (_testStates.TryGetValue(oldId, out var testState))
        {
            _testStates.Remove(oldId);
            _testStates[id] = testState;
        }

        UpdateDialogsMessageId(oldId, id);
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetMessageFrameType(DbcMessage msg, string value)
    {
        var wantExtended = value == "extended";
        var current = DbcModelHelper.MessageFrameType(Document, msg);
        if ((wantExtended ? "extended" : "standard") == current)
            return false;
        RecordFieldUndo("def.frameType");
        var vfDef = DbcAttributeHelper.FindDefinition(Document, "VFrameFormat");
        if (vfDef is not null)
        {
            var curLabel = DbcAttributeHelper.GetInfo(Document, msg.Attributes, "VFrameFormat").Value;
            var list = vfDef.EnumValues;
            var isFd = curLabel.Contains("FD", StringComparison.OrdinalIgnoreCase);
            var prefer = wantExtended
                ? list.FirstOrDefault(v => v.StartsWith("Extended", StringComparison.OrdinalIgnoreCase) && isFd && v.Contains("FD", StringComparison.OrdinalIgnoreCase))
                  ?? list.FirstOrDefault(v => v.StartsWith("Extended", StringComparison.OrdinalIgnoreCase))
                : list.FirstOrDefault(v => v.StartsWith("Standard", StringComparison.OrdinalIgnoreCase) && isFd && v.Contains("FD", StringComparison.OrdinalIgnoreCase))
                  ?? list.FirstOrDefault(v => v.StartsWith("Standard", StringComparison.OrdinalIgnoreCase));
            if (prefer is null)
            {
                ShowToast("Cannot change frame type: VFrameFormat enumeration has no matching value.", ToastKind.Error);
                return false;
            }

            var idx = vfDef.EnumValues.IndexOf(prefer);
            if (idx >= 0)
                msg.Attributes.Set("VFrameFormat", idx.ToString(CultureInfo.InvariantCulture));
            else
                msg.Attributes.Set("VFrameFormat", prefer, isQuoted: true);
            NotifyDocumentMutated(MutationKind.Field);
            return true;
        }

        var oldId = msg.Id;
        var baseId = oldId & 0x7FFFFFFFu;
        var newId = wantExtended ? (baseId | 0x80000000u) : (baseId & 0x7FFu);
        if (newId == oldId)
            return false;
        msg.Id = newId;
        foreach (var group in Document.SignalGroups)
        {
            if (group.MessageId == oldId)
                group.MessageId = newId;
        }

        if (_selectedMessageId == oldId)
        {
            _selectedMessageId = newId;
            OnPropertyChanged(nameof(SelectedMessageId));
            OnPropertyChanged(nameof(SelectedMessage));
            OnPropertyChanged(nameof(SelectedSignal));
        }

        if (_treeExpandedMessageId == oldId)
            TreeExpandedMessageId = newId;
        UpdateDialogsMessageId(oldId, newId);
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetMessageDlc(DbcMessage msg, string? raw, string key = "def.dlc")
    {
        var value = DbcInputValidator.ClampInt(raw, 0, 64, msg.Dlc);
        if (value == msg.Dlc)
            return false;
        RecordFieldUndo(key);
        msg.Dlc = value;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public void SetMessageSender(DbcMessage msg, string sender)
    {
        if (msg.Sender == sender)
            return;
        RecordFieldUndo("dt.sender");
        msg.Sender = sender;
        NotifyDocumentMutated(MutationKind.Field);
    }

    public bool SetMessageComment(DbcMessage msg, string comment, string key = "cm.msg")
    {
        var next = comment.Length == 0 ? null : comment;
        if (msg.Comment == next)
            return false;
        RecordFieldUndo(key);
        msg.Comment = next;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetMessageCycleTime(DbcMessage msg, string? raw, string key = "dt.cycle")
    {
        var text = (raw ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            if (!msg.Attributes.TryGet("GenMsgCycleTime", out _))
                return false;
            RecordFieldUndo(key);
            msg.Attributes.Remove("GenMsgCycleTime");
            NotifyDocumentMutated(MutationKind.Field);
            return true;
        }

        if (!DbcInputValidator.TryParseDouble(text, out var number) || number < 0)
            return false;
        var value = DbcInputValidator.FormatNumberFixed(number);
        if (msg.Attributes.TryGet("GenMsgCycleTime", out var existing) && existing.Value == value)
            return false;
        RecordFieldUndo(key);
        msg.Attributes.Set("GenMsgCycleTime", value);
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public void ToggleMessageTransmitter(DbcMessage msg, string node)
    {
        PushUndo();
        if (msg.Transmitters.Contains(node))
            msg.Transmitters.Remove(node);
        else
            msg.Transmitters.Add(node);
        NotifyDocumentMutated(MutationKind.Field);
    }

    public bool SetSignalName(DbcMessage msg, DbcSignal sig, string? raw, string key = "ds.name")
    {
        var value = DbcInputValidator.SanitizeIdentifier(raw);
        if (value.Length == 0 || value == sig.Name)
            return false;
        if (msg.Signals.Any(s => !ReferenceEquals(s, sig) && s.Name == value))
            return false;
        RecordFieldUndo(key);
        var oldName = sig.Name;
        sig.Name = value;
        foreach (var group in Document.SignalGroups)
        {
            if (group.MessageId != msg.Id)
                continue;
            for (var i = 0; i < group.Signals.Count; i++)
            {
                if (group.Signals[i] == oldName)
                    group.Signals[i] = value;
            }
        }

        if (_selectedSignalName == oldName)
        {
            _selectedSignalName = value;
            OnPropertyChanged(nameof(SelectedSignalName));
            OnPropertyChanged(nameof(SelectedSignal));
        }

        UpdateDialogsSignalName(msg.Id, oldName, value);
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetSignalStartBit(DbcMessage msg, DbcSignal sig, int value, string key = "ds.startBit")
    {
        var max = Math.Max(0, msg.Dlc * 8 - 1);
        var next = DbcInputValidator.ClampInt(value, 0, max, sig.StartBit);
        if (next == sig.StartBit)
            return false;
        RecordFieldUndo(key);
        sig.StartBit = next;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetSignalLength(DbcMessage msg, DbcSignal sig, int value, string key = "ds.length")
    {
        var next = DbcInputValidator.ClampInt(value, 1, 64, sig.Length);
        if (next == sig.Length)
            return false;
        RecordFieldUndo(key);
        sig.Length = next;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetSignalMuxValue(DbcMessage msg, DbcSignal sig, int value, string key = "ds.muxValue")
    {
        var next = DbcInputValidator.ClampInt(value, 0, 255, sig.MultiplexValue);
        if (next == sig.MultiplexValue)
            return false;
        RecordFieldUndo(key);
        sig.MultiplexValue = next;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetSignalFactor(DbcMessage msg, DbcSignal sig, double value, string key = "ds.factor")
    {
        if (Math.Abs(sig.Factor - value) < 1e-12)
            return false;
        RecordFieldUndo(key);
        sig.Factor = value;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetSignalOffset(DbcMessage msg, DbcSignal sig, double value, string key = "ds.offset")
    {
        if (Math.Abs(sig.Offset - value) < 1e-12)
            return false;
        RecordFieldUndo(key);
        sig.Offset = value;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetSignalMin(DbcMessage msg, DbcSignal sig, double value, string key = "ds.min")
    {
        if (Math.Abs(sig.Minimum - value) < 1e-12)
            return false;
        RecordFieldUndo(key);
        sig.Minimum = value;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetSignalMax(DbcMessage msg, DbcSignal sig, double value, string key = "ds.max")
    {
        if (Math.Abs(sig.Maximum - value) < 1e-12)
            return false;
        RecordFieldUndo(key);
        sig.Maximum = value;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetSignalUnit(DbcMessage msg, DbcSignal sig, string unit, string key = "ds.unit")
    {
        if (sig.Unit == unit)
            return false;
        RecordFieldUndo(key);
        sig.Unit = unit;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetSignalComment(DbcMessage msg, DbcSignal sig, string comment, string key = "ds.comment")
    {
        var next = comment.Length == 0 ? null : comment;
        if (sig.Comment == next)
            return false;
        RecordFieldUndo(key);
        sig.Comment = next;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetSignalMultiplex(DbcMessage msg, DbcSignal sig, string value, string key = "ds.multiplex")
    {
        var kind = value switch
        {
            "mux" => DbcMultiplexKind.Multiplexor,
            "muxed" => DbcMultiplexKind.Multiplexed,
            "none" => DbcMultiplexKind.None,
            _ => (DbcMultiplexKind?)null
        };
        if (kind is null || kind.Value == sig.MultiplexKind)
            return false;
        RecordFieldUndo(key);
        sig.MultiplexKind = kind.Value;
        if (kind != DbcMultiplexKind.Multiplexed)
            sig.MultiplexValue = 0;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetSignalValueKind(DbcMessage msg, DbcSignal sig, SignalValueKind kind, string key = "ds.valueType")
    {
        var valueType = kind switch
        {
            SignalValueKind.Float => DbcValueType.Float,
            SignalValueKind.Double => DbcValueType.Double,
            _ => DbcValueType.Integer
        };
        var signed = kind == SignalValueKind.Signed;
        if (sig.ValueType == valueType && sig.IsSigned == signed)
            return false;
        RecordFieldUndo(key);
        sig.ValueType = valueType;
        sig.IsSigned = signed;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public bool SetSignalByteOrder(DbcMessage msg, DbcSignal sig, DbcByteOrder order, string key = "ds.byteOrder")
    {
        if (sig.ByteOrder == order)
            return false;
        RecordFieldUndo(key);
        sig.ByteOrder = order;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public void AddValueDescription(DbcMessage msg, DbcSignal sig)
    {
        PushUndo();
        var next = sig.ValueDescriptions.Count == 0 ? 0 : sig.ValueDescriptions.Keys.Max() + 1;
        sig.ValueDescriptions[next] = "NewValue";
        NotifyDocumentMutated(MutationKind.Structure);
    }

    public void RemoveValueDescription(DbcMessage msg, DbcSignal sig, long key)
    {
        if (!sig.ValueDescriptions.ContainsKey(key))
            return;
        PushUndo();
        sig.ValueDescriptions.Remove(key);
        NotifyDocumentMutated(MutationKind.Structure);
    }

    public bool SetValueDescriptionValue(DbcMessage msg, DbcSignal sig, long oldKey, long newKey)
    {
        if (oldKey == newKey)
            return true;
        if (!sig.ValueDescriptions.TryGetValue(oldKey, out var label) || sig.ValueDescriptions.ContainsKey(newKey))
            return false;
        RecordFieldUndo("ds.v.value");
        sig.ValueDescriptions.Remove(oldKey);
        sig.ValueDescriptions[newKey] = label;
        NotifyDocumentMutated(MutationKind.Field);
        return true;
    }

    public void SetValueDescriptionLabel(DbcMessage msg, DbcSignal sig, long key, string label)
    {
        if (!sig.ValueDescriptions.ContainsKey(key) || sig.ValueDescriptions[key] == label)
            return;
        RecordFieldUndo("ds.v.label");
        sig.ValueDescriptions[key] = label;
        NotifyDocumentMutated(MutationKind.Field);
    }

    public void ToggleReceiver(DbcMessage msg, DbcSignal sig, string node)
    {
        if (string.IsNullOrEmpty(node))
            return;
        PushUndo();
        if (sig.Receivers.Contains(node))
            sig.Receivers.Remove(node);
        else
            sig.Receivers.Add(node);
        NotifyDocumentMutated(MutationKind.Field);
    }

    public void CreateValueTableForSignal(DbcMessage msg, DbcSignal sig)
    {
        PushUndo();
        var baseName = (DbcInputValidator.SanitizeIdentifier(sig.Name) is { Length: > 0 } n ? n : "ValueTable");
        if (baseName.Length > 28)
            baseName = baseName.Substring(0, 28);
        var name = DbcInputValidator.UniqueName(Document.ValueTables.Select(t => t.Name), baseName + "_VT");
        var table = new DbcValueTable(name);
        if (sig.ValueDescriptions.Count > 0)
        {
            foreach (var pair in sig.ValueDescriptions)
                table.Values[pair.Key] = pair.Value;
        }
        else
        {
            table.Values[0] = "Off";
            table.Values[1] = "On";
        }

        Document.ValueTables.Add(table);
        sig.Attributes.Set("ValueTable", name, isQuoted: true);
        _selectedSignalName = sig.Name;
        OnPropertyChanged(nameof(SelectedSignalName));
        OnPropertyChanged(nameof(SelectedSignal));
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Created value table '{name}' and linked it to signal '{sig.Name}'.");
        ShowToast($"已创建并关联值表 {name}，可在 ValueDescriptions 页查看或导入", ToastKind.Success);
    }

    public void ImportValueTable(DbcMessage msg, DbcSignal sig)
    {
        var tableName = DbcModelHelper.ValueTableName(sig);
        var table = string.IsNullOrEmpty(tableName) ? null : Document.FindValueTable(tableName);
        if (table is null || table.Values.Count == 0)
            return;
        PushUndo();
        sig.ValueDescriptions.Clear();
        foreach (var pair in table.Values)
            sig.ValueDescriptions[pair.Key] = pair.Value;
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Imported value table '{table.Name}' ({table.Values.Count} entries) into local VAL_ of '{sig.Name}'.");
        ShowToast($"已导入 {table.Name} 到 {sig.Name} 的本地 VAL_", ToastKind.Success);
    }

    public void AutoArrangeSignals(DbcMessage msg)
    {
        if (msg.Signals.Count == 0)
            return;
        PushUndo();
        var failed = BitLayoutHelper.AutoArrange(msg);
        NotifyDocumentMutated(MutationKind.Field);
        AddLog("Layout", failed > 0
                ? $"Auto arrange finished with {failed} unplaced signal(s)."
                : $"Auto arrange packed {msg.Signals.Count} signal(s) in message '{msg.Name}'.",
            failed > 0 ? "warning" : "info");
        if (failed > 0)
            ShowToast($"Auto Arrange: {failed} signal(s) could not be placed due to DLC limits (kept original position).", ToastKind.Error);
        else
            ShowToast($"Auto Arrange packed {msg.Signals.Count} signals", ToastKind.Success);
    }

    public void StepSignalStart(DbcMessage msg, DbcSignal sig, int delta)
    {
        var next = sig.StartBit + delta;
        if (!BitLayoutHelper.BitsInRange(msg, sig, next, sig.Length))
            return;
        PushUndo();
        sig.StartBit = next;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void StepSignalLength(DbcMessage msg, DbcSignal sig, int delta)
    {
        var next = sig.Length + delta;
        if (next < 1 || next > 64 || !BitLayoutHelper.BitsInRange(msg, sig, sig.StartBit, next))
            return;
        PushUndo();
        sig.Length = next;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public void MoveSignalLive(DbcMessage msg, DbcSignal sig, int newStart)
    {
        if (sig.StartBit == newStart)
            return;
        sig.StartBit = newStart;
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false);
    }

    public IReadOnlyList<string> GetLayoutOrder(DbcMessage msg)
    {
        var names = msg.Signals.Select(s => s.Name).ToList();
        if (!LayoutZOrder.TryGetValue(msg.Id, out var saved) || saved is null)
            return names;
        var set = new HashSet<string>(names, StringComparer.Ordinal);
        var ordered = saved.Where(set.Contains).ToList();
        foreach (var name in names)
        {
            if (!ordered.Contains(name))
                ordered.Add(name);
        }

        return ordered;
    }

    public void LayoutToFront(DbcMessage msg, DbcSignal sig)
    {
        var order = GetLayoutOrder(msg).Where(n => n != sig.Name).ToList();
        order.Add(sig.Name);
        LayoutZOrder[msg.Id] = order;
        OnLayoutUiChanged();
    }

    public void LayoutToBack(DbcMessage msg, DbcSignal sig)
    {
        var order = GetLayoutOrder(msg).Where(n => n != sig.Name).ToList();
        order.Insert(0, sig.Name);
        LayoutZOrder[msg.Id] = order;
        OnLayoutUiChanged();
    }

    public void AlignSignalToByte(DbcMessage msg, DbcSignal sig)
    {
        var target = sig.ByteOrder == DbcByteOrder.LittleEndian
            ? sig.StartBit / 8 * 8
            : sig.StartBit / 8 * 8 + 7;
        if (target == sig.StartBit)
        {
            ShowToast("Startbit is already aligned to a byte boundary.", ToastKind.Info);
            return;
        }

        if (!BitLayoutHelper.BitsInRange(msg, sig, target, sig.Length))
        {
            ShowToast("Signal does not fit at the byte boundary.", ToastKind.Error);
            return;
        }

        PushUndo();
        sig.StartBit = target;
        NotifyDocumentMutated(MutationKind.Field);
        AddLog("Layout", $"Signal '{sig.Name}' aligned to startbit {target}.");
        ShowToast($"Aligned {sig.Name} to startbit {target}", ToastKind.Success);
    }

    public void PlaceSignalFree(DbcMessage msg, DbcSignal sig)
    {
        var others = msg.Signals.Where(s => !ReferenceEquals(s, sig)).ToList();
        var start = BitLayoutHelper.FindFreeStart(msg, sig, others, sig.StartBit);
        if (start is null)
        {
            ShowToast("No free position can hold this signal.", ToastKind.Error);
            return;
        }

        if (start.Value == sig.StartBit)
        {
            ShowToast("Selected signal is already at the nearest free position.", ToastKind.Info);
            return;
        }

        PushUndo();
        sig.StartBit = start.Value;
        NotifyDocumentMutated(MutationKind.Field);
        AddLog("Layout", $"Signal '{sig.Name}' moved to free startbit {start}");
        ShowToast($"Moved {sig.Name} to free startbit {start}", ToastKind.Success);
    }

    private bool ConfirmAction(string text)
    {
        if (!ConfirmDelete)
            return true;
        return MessageBox.Show(text, "DbcStudio", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
    }
}
