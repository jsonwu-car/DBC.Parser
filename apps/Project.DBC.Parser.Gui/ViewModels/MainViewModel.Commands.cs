using System.IO;
using Project.DBC.Parser.Gui.Data.Enums;
using Project.DBC.Parser.Gui.Data.Validation;
using Project.DBC.Parser.Gui.Services;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.ViewModels;

public sealed record DeleteTarget(bool IsSignal, DbcMessage Message, DbcSignal? Signal, string Prompt);

public sealed partial class MainViewModel
{
    private readonly DocumentFileService _fileService = new();
    private readonly DocumentEditService _editService = new();

    public void ImportFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            ShowToast("Open failed: file not found", ToastKind.Error);
            return;
        }

        var info = new FileInfo(path);
        if (info.Length > DocumentFileService.MaxImportBytes)
        {
            ShowToast("File is too large (over 12 MB).", ToastKind.Error);
            return;
        }

        OpenPath(path);
    }

    public void OpenPath(string path)
    {
        try
        {
            var result = _fileService.LoadDocument(path);
            Document = result.Document;
            LastParseResult = result;
            FileName = Path.GetFileName(path);
            FilePath = path;
            HasDiskPath = true;
            IsDirty = false;
            OpenFirstSelectionState();
            CloseAllDialogs();
            ClearUndo();
            RefreshIssues();
            RebuildTree();
            RebuildCenterRows();
            RaiseDocumentDerived();
            ResetLogs("Database opened");
            ShowToast($"Opened {FileName} — {VisibleMessageCount} messages / {TotalSignalCount} signals / {Document.Nodes.Count} nodes", ToastKind.Success);
        }
        catch (Exception ex)
        {
            ShowToast("Open failed: " + ex.Message, ToastKind.Error);
        }
    }

    public void NewDatabaseCore()
    {
        Document = _fileService.CreateEmptyDocument();
        LastParseResult = null;
        FileName = "Untitled.dbc";
        FilePath = "Untitled.dbc";
        HasDiskPath = false;
        IsDirty = false;
        OpenFirstSelectionState();
        CloseAllDialogs();
        ClearUndo();
        RefreshIssues();
        RebuildTree();
        RebuildCenterRows();
        RaiseDocumentDerived();
        ResetLogs("New database created");
        ShowToast("New empty database created", ToastKind.Info);
    }

    public void LoadDemoCore()
    {
        Document = _fileService.CreateDemoDocument();
        LastParseResult = null;
        FileName = "sample.dbc";
        FilePath = @"D:\文件\CAN\Project.DBC.Parser\sample.dbc";
        HasDiskPath = false;
        IsDirty = false;
        OpenFirstSelectionState();
        _selectedMessageId = Document.FindMessage(256)?.Id ?? _selectedMessageId;
        _selectedSignalName = "EngineSpeed";
        _category = AppCategory.Messages;
        _msgTab = MessageTab.Definition;
        _detailsTab = DetailsTab.Signal;
        _treeExpandedMessageId = null;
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
        NormalizeSelection();
        CloseAllDialogs();
        ClearUndo();
        RefreshIssues();
        RebuildTree();
        RebuildCenterRows();
        RaiseDocumentDerived();
        ResetLogs("Demo database loaded");
        ShowToast("Demo database reloaded", ToastKind.Info);
    }

    public void LoadDesktopDatabaseCore()
    {
        var embedded = _fileService.TryLoadEmbeddedDesktop();
        if (embedded is null)
        {
            ShowToast("No bundled desktop DBC is available.", ToastKind.Error);
            return;
        }

        try
        {
            var doc = embedded.Document;
            Document = doc;
            LastParseResult = embedded;
            FileName = "SDB326300_P770_PropulsionCANFD_260812.dbc";
            FilePath = @"C:\Users\user\Desktop\SDB326300_P770_PropulsionCANFD_260812.dbc";
            HasDiskPath = false;
            IsDirty = false;
            OpenFirstSelectionState();
            NormalizeSelection();
            CloseAllDialogs();
            ClearUndo();
            RefreshIssues();
            RebuildTree();
            RebuildCenterRows();
            RaiseDocumentDerived();
            ResetLogs("Desktop DBC loaded");
            ShowToast($"Desktop DBC loaded — {VisibleMessageCount} messages / {TotalSignalCount} signals", ToastKind.Success);
        }
        catch (Exception ex)
        {
            ShowToast("Could not load bundled desktop DBC: " + ex.Message, ToastKind.Error);
        }
    }

    public void SaveTo(string path)
    {
        try
        {
            var saved = _fileService.SaveDocument(Document, path);
            FileName = Path.GetFileName(path);
            FilePath = path;
            HasDiskPath = true;
            IsDirty = false;
            AddLog("File", $"Database saved: {FileName} ({saved.LineCount} lines, {saved.Text.Length} chars).");
            RaiseDocumentDerived();
            ShowToast($"Saved {FileName} — {VisibleMessageCount} messages / {TotalSignalCount} signals", ToastKind.Success);
        }
        catch (Exception ex)
        {
            ShowToast("Save failed: " + ex.Message, ToastKind.Error);
        }
    }

    public void RunConsistencyCheck()
    {
        RefreshIssues();
        AddLog("Check", $"Consistency check completed: {_issueSummary.Errors} error(s), {_issueSummary.Warnings} warning(s).",
            _issueSummary.Errors > 0 ? "error" : _issueSummary.Warnings > 0 ? "warning" : "info");
        OpenSingletonDialog(DialogKind.Consistency);
    }

    public void AddMessage()
    {
        PushUndo();
        var msg = _editService.AddMessage(Document);
        _selectedMessageId = msg.Id;
        _selectedSignalName = null;
        _treeExpandedMessageId = null;
        _category = AppCategory.Messages;
        _msgTab = MessageTab.Definition;
        _detailsTab = DetailsTab.Message;
        OnPropertyChanged(nameof(SelectedMessageId));
        OnPropertyChanged(nameof(SelectedSignalName));
        OnPropertyChanged(nameof(SelectedMessage));
        OnPropertyChanged(nameof(SelectedSignal));
        OnPropertyChanged(nameof(TreeExpandedMessageId));
        OnPropertyChanged(nameof(Category));
        OnPropertyChanged(nameof(MsgTab));
        OnPropertyChanged(nameof(MsgTabIndex));
        OnPropertyChanged(nameof(DetailsTab));
        IsDirty = true;
        RefreshIssues();
        RebuildTree();
        RebuildCenterRows();
        RaiseDocumentDerived();
        OpenMessageDialog(msg, MessageTab.Definition);
        AddLog("Edit", $"Message '{msg.Name}' created ({DbcInputValidator.FormatId(msg.Id)}, DLC 8, sender {msg.Sender}).");
        ShowToast($"New message {msg.Name} [{DbcInputValidator.FormatId(msg.Id)}]", ToastKind.Success);
    }

    public void DuplicateSelectedMessage()
    {
        var msg = SelectedMessage;
        if (msg is null)
            return;
        PushUndo();
        var copy = _editService.DuplicateMessage(Document, msg);
        _selectedMessageId = copy.Id;
        _treeExpandedMessageId = null;
        _selectedSignalName = copy.Signals.FirstOrDefault()?.Name;
        _category = AppCategory.Messages;
        _msgTab = MessageTab.Definition;
        _detailsTab = copy.Signals.Count > 0 ? DetailsTab.Signal : DetailsTab.Message;
        OnPropertyChanged(nameof(SelectedMessageId));
        OnPropertyChanged(nameof(SelectedSignalName));
        OnPropertyChanged(nameof(SelectedMessage));
        OnPropertyChanged(nameof(SelectedSignal));
        OnPropertyChanged(nameof(Category));
        OnPropertyChanged(nameof(MsgTab));
        OnPropertyChanged(nameof(MsgTabIndex));
        OnPropertyChanged(nameof(DetailsTab));
        IsDirty = true;
        RefreshIssues();
        RebuildTree();
        RebuildCenterRows();
        RaiseDocumentDerived();
        OpenMessageDialog(copy, MessageTab.Definition);
        AddLog("Edit", $"Message '{msg.Name}' duplicated as '{copy.Name}' [{DbcInputValidator.FormatId(copy.Id)}].");
        ShowToast($"Duplicated as {copy.Name} [{DbcInputValidator.FormatId(copy.Id)}]", ToastKind.Success);
    }

    public void DeleteMessage(DbcMessage msg)
    {
        if (msg is null)
            return;
        PushUndo();
        var oldId = msg.Id;
        var visibleBefore = DbcModelHelper.VisibleMessages(Document).ToList();
        var visIndex = visibleBefore.FindIndex(m => ReferenceEquals(m, msg));
        if (visIndex < 0)
            visIndex = 0;
        _editService.RemoveMessage(Document, msg);
        foreach (var dialog in Dialogs.ToList())
        {
            if (dialog is MessageDialogViewModel md && ReferenceEquals(md.Message, msg))
                CloseDialog(dialog);
            else if (dialog is SignalDialogViewModel sd && sd.Message is not null && ReferenceEquals(sd.Message, msg))
                CloseDialog(dialog);
            else if (dialog is AddSignalDialogViewModel ad && ReferenceEquals(ad.Message, msg))
                CloseDialog(dialog);
        }

        _testStates.Remove(oldId);
        var visibleAfter = DbcModelHelper.VisibleMessages(Document).ToList();
        var next = visibleAfter.Count > 0 ? visibleAfter[Math.Min(visIndex, visibleAfter.Count - 1)] : null;
        if (next is not null)
        {
            _selectedMessageId = next.Id;
            _selectedSignalName = next.Signals.FirstOrDefault()?.Name;
            _detailsTab = next.Signals.Count > 0 ? DetailsTab.Signal : DetailsTab.Message;
            if (_category != AppCategory.MessageSignals)
                _category = AppCategory.Messages;
        }
        else
        {
            _selectedMessageId = null;
            _selectedSignalName = null;
            _treeExpandedMessageId = null;
            _category = AppCategory.Messages;
            _detailsTab = DetailsTab.Message;
        }

        OnPropertyChanged(nameof(SelectedMessageId));
        OnPropertyChanged(nameof(SelectedSignalName));
        OnPropertyChanged(nameof(SelectedMessage));
        OnPropertyChanged(nameof(SelectedSignal));
        OnPropertyChanged(nameof(TreeExpandedMessageId));
        OnPropertyChanged(nameof(Category));
        OnPropertyChanged(nameof(DetailsTab));
        IsDirty = true;
        RefreshIssues();
        RebuildTree();
        RebuildCenterRows();
        RaiseDocumentDerived();
        NotifyDialogs(MutationKind.Structure);
        AddLog("Edit", $"Message '{msg.Name}' [{DbcInputValidator.FormatId(oldId)}] deleted.");
        ShowToast($"Deleted message {msg.Name}", ToastKind.Info);
    }

    public void DeleteSignal(DbcMessage msg, DbcSignal sig)
    {
        if (msg is null || sig is null)
            return;
        PushUndo();
        var oldName = sig.Name;
        var index = msg.Signals.IndexOf(sig);
        _editService.RemoveSignal(Document, msg, sig);
        foreach (var dialog in Dialogs.ToList())
        {
            if (dialog is SignalDialogViewModel sd && sd.Message is not null
                && ReferenceEquals(sd.Message, msg) && sd.Signal is not null && ReferenceEquals(sd.Signal, sig))
                CloseDialog(dialog);
        }

        var next = msg.Signals.Count > 0 ? msg.Signals[Math.Min(index, msg.Signals.Count - 1)] : null;
        if (next is not null)
        {
            _selectedMessageId = msg.Id;
            _selectedSignalName = next.Name;
            _detailsTab = DetailsTab.Signal;
        }
        else
        {
            _selectedSignalName = null;
            _detailsTab = DetailsTab.Message;
        }

        OnPropertyChanged(nameof(SelectedMessageId));
        OnPropertyChanged(nameof(SelectedSignalName));
        OnPropertyChanged(nameof(SelectedMessage));
        OnPropertyChanged(nameof(SelectedSignal));
        OnPropertyChanged(nameof(DetailsTab));
        IsDirty = true;
        RefreshIssues();
        RebuildTree();
        RebuildCenterRows();
        RaiseDocumentDerived();
        NotifyDialogs(MutationKind.Structure);
        AddLog("Edit", $"Signal '{oldName}' deleted from message '{msg.Name}'.");
        ShowToast($"Deleted signal {oldName}", ToastKind.Info);
    }

    public void AddNode()
    {
        PushUndo();
        var node = _editService.AddNode(Document);
        Category = AppCategory.Nodes;
        IsDirty = true;
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Network node '{node.Name}' created.");
        ShowToast($"Network node {node.Name} created", ToastKind.Success);
    }

    public void AddEnvironment()
    {
        PushUndo();
        var env = _editService.AddEnvironmentVariable(Document);
        Category = AppCategory.Env;
        IsDirty = true;
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Environment variable '{env.Name}' created.");
        ShowToast($"Environment variable {env.Name} created", ToastKind.Success);
    }

    public void AddSignalGroup()
    {
        PushUndo();
        var msgId = SelectedMessage?.Id ?? DbcModelHelper.VisibleMessages(Document).FirstOrDefault()?.Id ?? 0;
        var group = _editService.AddSignalGroup(Document, msgId);
        Category = AppCategory.Groups;
        IsDirty = true;
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Signal group '{group.Name}' created.");
        ShowToast($"Signal group {group.Name} created", ToastKind.Success);
    }

    public void AddValueTable()
    {
        PushUndo();
        var table = _editService.AddValueTable(Document);
        Category = AppCategory.ValueTables;
        IsDirty = true;
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Value table '{table.Name}' created.");
        ShowToast($"Value table {table.Name} created", ToastKind.Success);
    }

    public void AddAttributeDefinition()
    {
        PushUndo();
        var def = _editService.AddAttributeDefinition(Document);
        Category = AppCategory.AttrDefs;
        IsDirty = true;
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Attribute definition '{def.Name}' created.");
        ShowToast($"Attribute definition {def.Name} created", ToastKind.Success);
    }

    public void OpenSelected()
    {
        if (Category == AppCategory.Signals)
        {
            if (SelectedMessage is not null && SelectedSignal is not null)
                OpenSignalDialog(SelectedMessage, SelectedSignal);
            else
                ShowToast("No signal selected.", ToastKind.Info);
            return;
        }

        if (Category is AppCategory.Messages or AppCategory.MessageSignals)
        {
            if (SelectedMessage is not null)
                OpenMessageDialog(SelectedMessage, MessageTab.Definition);
            else
                ShowToast("No message selected.", ToastKind.Info);
            return;
        }

        ShowToast("Select a message or signal to edit.", ToastKind.Info);
    }

    public DeleteTarget? GetSelectedDeleteTarget()
    {
        var top = Dialogs.LastOrDefault();
        var signalContext = Category is AppCategory.Signals or AppCategory.MessageSignals
                            || top?.Kind == DialogKind.Signal
                            || (top?.Kind == DialogKind.Message && MsgTab is MessageTab.Signals or MessageTab.Layout);
        if (signalContext && SelectedMessage is not null && SelectedSignal is not null)
        {
            var msg = SelectedMessage;
            var sig = SelectedSignal;
            return new DeleteTarget(true, msg, sig, $"Delete signal '{sig.Name}' from message '{msg.Name}'?");
        }

        if (SelectedMessage is not null && (Category == AppCategory.Messages || top is not null || Category == AppCategory.MessageSignals))
        {
            var msg = SelectedMessage;
            return new DeleteTarget(false, msg, null,
                $"Delete message '{msg.Name}' [{DbcInputValidator.FormatId(msg.Id)}] and its {msg.Signals.Count} signals?");
        }

        return null;
    }
}
