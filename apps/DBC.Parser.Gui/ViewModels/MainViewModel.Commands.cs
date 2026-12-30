using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Input;
using DBC.Parser.Gui.Comm;
using DBC.Parser.Gui.Data;
using DBC.Parser.Gui.Data.Enums;
using DBC.Parser.Gui.Data.Validation;
using DBC.Parser.Gui.ViewModels.Dialogs;
using DBC.Parser.Model;
using DBC.Parser.Parsing;
using DBC.Parser.Writing;
using Microsoft.Win32;

namespace DBC.Parser.Gui.ViewModels;

public sealed partial class MainViewModel
{
    public RelayCommand? UndoCommand { get; private set; }
    public RelayCommand? RedoCommand { get; private set; }
    public ICommand NewCommand { get; private set; } = null!;
    public ICommand OpenCommand { get; private set; } = null!;
    public ICommand SaveCommand { get; private set; } = null!;
    public ICommand SaveAsCommand { get; private set; } = null!;
    public ICommand LoadDemoCommand { get; private set; } = null!;
    public ICommand LoadDesktopCommand { get; private set; } = null!;
    public ICommand RunConsistencyCommand { get; private set; } = null!;
    public ICommand AddMessageCommand { get; private set; } = null!;
    public ICommand AddSignalCommand { get; private set; } = null!;
    public ICommand AddNodeCommand { get; private set; } = null!;
    public ICommand AddEnvironmentCommand { get; private set; } = null!;
    public ICommand AddSignalGroupCommand { get; private set; } = null!;
    public ICommand AddValueTableCommand { get; private set; } = null!;
    public ICommand AddAttributeDefinitionCommand { get; private set; } = null!;
    public ICommand EditSelectedCommand { get; private set; } = null!;
    public ICommand DuplicateMessageCommand { get; private set; } = null!;
    public ICommand DeleteSelectedObjectCommand { get; private set; } = null!;
    public ICommand FocusFindCommand { get; private set; } = null!;
    public ICommand OpenFindResultsCommand { get; private set; } = null!;
    public ICommand CloseTopDialogCommand { get; private set; } = null!;
    public ICommand CloseDialogCommand { get; private set; } = null!;
    public ICommand ShowOptionsCommand { get; private set; } = null!;
    public ICommand ShowAboutCommand { get; private set; } = null!;
    public ICommand ShowHelpCommand { get; private set; } = null!;
    public ICommand ShowCommMatrixCommand { get; private set; } = null!;
    public ICommand ShowConsistencyCommand { get; private set; } = null!;
    public ICommand ShowOutputCommand { get; private set; } = null!;
    public ICommand ShowFindResultsCommand { get; private set; } = null!;
    public ICommand ToggleTreeSectionCommand { get; private set; } = null!;
    public ICommand ToggleTreeMessageCommand { get; private set; } = null!;

    private void InitializeCommands()
    {
        UndoCommand = new RelayCommand(Undo, () => CanUndo);
        RedoCommand = new RelayCommand(Redo, () => CanRedo);
        NewCommand = new RelayCommand(NewDatabase);
        OpenCommand = new RelayCommand(OpenFromDialog);
        SaveCommand = new RelayCommand(Save);
        SaveAsCommand = new RelayCommand(SaveAs);
        LoadDemoCommand = new RelayCommand(LoadDemo);
        LoadDesktopCommand = new RelayCommand(LoadDesktopDatabase);
        RunConsistencyCommand = new RelayCommand(RunConsistencyCheck);
        AddMessageCommand = new RelayCommand(AddMessage);
        AddSignalCommand = new RelayCommand(() => OpenAddSignalDialog(SelectedMessage));
        AddNodeCommand = new RelayCommand(AddNode);
        AddEnvironmentCommand = new RelayCommand(AddEnvironment);
        AddSignalGroupCommand = new RelayCommand(AddSignalGroup);
        AddValueTableCommand = new RelayCommand(AddValueTable);
        AddAttributeDefinitionCommand = new RelayCommand(AddAttributeDefinition);
        EditSelectedCommand = new RelayCommand(OpenSelected);
        DuplicateMessageCommand = new RelayCommand(DuplicateSelectedMessage, () => SelectedMessage is not null);
        DeleteSelectedObjectCommand = new RelayCommand(DeleteSelectedContext);
        FocusFindCommand = new RelayCommand(RequestFocusFind);
        OpenFindResultsCommand = new RelayCommand(() => OpenSingletonDialog(DialogKind.FindResults));
        CloseTopDialogCommand = new RelayCommand(CloseTopDialog);
        CloseDialogCommand = new RelayCommand<DialogViewModelBase>(CloseDialog);
        ShowOptionsCommand = new RelayCommand(() => OpenSingletonDialog(DialogKind.Settings));
        ShowAboutCommand = new RelayCommand(() => OpenSingletonDialog(DialogKind.About));
        ShowHelpCommand = new RelayCommand(() => OpenSingletonDialog(DialogKind.Help));
        ShowCommMatrixCommand = new RelayCommand(() => OpenSingletonDialog(DialogKind.CommMatrix));
        ShowConsistencyCommand = new RelayCommand(RunConsistencyCheck);
        ShowOutputCommand = new RelayCommand(() => OpenSingletonDialog(DialogKind.Output));
        ShowFindResultsCommand = new RelayCommand(() => OpenSingletonDialog(DialogKind.FindResults));
        ToggleTreeSectionCommand = new RelayCommand<string>(ToggleTreeSection);
        ToggleTreeMessageCommand = new RelayCommand<uint>(id => ToggleTreeMessage(id));
    }

    private void BuildFileMenuItems()
    {
        FileMenuItems.Clear();
        void Add(string label, string shortcut, string icon, Action action, bool enabled = true) =>
            FileMenuItems.Add(new MenuItemViewModel
            {
                Label = label,
                Shortcut = shortcut,
                IconKey = icon,
                IsEnabled = enabled,
                Action = () => RunMenuAction(action)
            });
        void Sep() => FileMenuItems.Add(new MenuItemViewModel { IsSeparator = true });

        Add("New Database", "Ctrl+N", "newFile", NewDatabase);
        Add("Open Database...", "Ctrl+O", "open", OpenFromDialog);
        Sep();
        Add("Save", "Ctrl+S", "save", Save);
        Add("Save As...", "Ctrl+Shift+S", "saveAs", SaveAs);
        Sep();
        Add("Reload Demo Database", string.Empty, "refresh", LoadDemo);
        Add("Reload Desktop DBC", string.Empty, "open", LoadDesktopDatabase);
        Sep();
        Add("Consistency Check...", "F7", "consistency", RunConsistencyCheck);
    }

    private void BuildEditMenuItems()
    {
        EditMenuItems.Clear();
        void Add(string label, string shortcut, string icon, Action action, bool enabled = true) =>
            EditMenuItems.Add(new MenuItemViewModel
            {
                Label = label,
                Shortcut = shortcut,
                IconKey = icon,
                IsEnabled = enabled,
                Action = () => RunMenuAction(action)
            });
        void Sep() => EditMenuItems.Add(new MenuItemViewModel { IsSeparator = true });

        Add("Undo", "Ctrl+Z", "undo", Undo, CanUndo);
        Add("Redo", "Ctrl+Y", "redo", Redo, CanRedo);
        Sep();
        Add("New Message...", string.Empty, "message", AddMessage);
        Add("New Signal...", string.Empty, "signal", () => OpenAddSignalDialog(SelectedMessage));
        Add("New Network Node...", string.Empty, "node", AddNode);
        Add("New Environment Variable...", string.Empty, "env", AddEnvironment);
        Add("New Signal Group...", string.Empty, "group", AddSignalGroup);
        Add("New Value Table...", string.Empty, "table", AddValueTable);
        Add("New Attribute Definition...", string.Empty, "attr", AddAttributeDefinition);
        Sep();
        Add("Edit Selected...", string.Empty, "arrowRight", OpenSelected);
        Add("Duplicate Message", string.Empty, "copySmall", DuplicateSelectedMessage, SelectedMessage is not null);
        Add("Delete Selected Object", string.Empty, "trash", DeleteSelectedContext);
        Sep();
        Add("Find...", "Ctrl+F", "find", RequestFocusFind);
    }

    public void ShowContextMenuForMessage(DbcMessage msg)
    {
        if (msg is null)
            return;
        SelectMessage(msg.Id, keepSignal: true);
        var items = new List<MenuItemViewModel>();
        void Add(string label, string icon, Action action)
        {
            items.Add(new MenuItemViewModel
            {
                Label = label,
                IconKey = icon,
                Action = () => RunMenuAction(action)
            });
        }
        Add("Edit Message…", "message", () => OpenMessageDialog(msg, MessageTab.Definition));
        Add("New Signal…", "plus", () => OpenAddSignalDialog(msg));
        Add("Duplicate Message", "copySmall", DuplicateSelectedMessage);
        items.Add(new MenuItemViewModel { IsSeparator = true });
        Add("Delete Message", "trash", () => DeleteMessage(msg));
        ContextMenuItems.Clear();
        foreach (var item in items)
            ContextMenuItems.Add(item);
        IsContextMenuOpen = true;
    }

    public void ShowContextMenuForSignal(DbcMessage msg, DbcSignal sig)
    {
        if (msg is null || sig is null)
            return;
        SelectSignal(msg, sig);
        var items = new List<MenuItemViewModel>
        {
            new()
            {
                Label = "Edit Signal…",
                IconKey = "signal",
                Action = () => RunMenuAction(() => OpenSignalDialog(msg, sig))
            },
            new()
            {
                Label = "Delete Signal",
                IconKey = "trash",
                Action = () => RunMenuAction(() => DeleteSignal(msg, sig))
            }
        };
        ContextMenuItems.Clear();
        foreach (var item in items)
            ContextMenuItems.Add(item);
        IsContextMenuOpen = true;
    }

    public void ShowContextMenuForMessageSignalsPage(DbcMessage msg)
    {
        if (msg is null)
            return;
        ContextMenuItems.Clear();
        ContextMenuItems.Add(new MenuItemViewModel
        {
            Label = "New Signal…",
            IconKey = "plus",
            Action = () => RunMenuAction(() => OpenAddSignalDialog(msg))
        });
        IsContextMenuOpen = true;
    }

    public void ShowGeneralContextMenu()
    {
        var items = new List<MenuItemViewModel>();
        void Add(string label, string icon, Action action, bool separatorAfter = false)
        {
            items.Add(new MenuItemViewModel
            {
                Label = label,
                IconKey = icon,
                Action = () => RunMenuAction(action)
            });
            if (separatorAfter)
                items.Add(new MenuItemViewModel { IsSeparator = true });
        }
        Add("New Message…", "plus", AddMessage);
        Add("New Signal…", "signal", () => OpenAddSignalDialog(SelectedMessage));
        Add("New Network Node…", "node", AddNode, separatorAfter: true);
        Add("Communications Matrix…", "matrix", () => OpenSingletonDialog(DialogKind.CommMatrix));
        Add("Consistency Check…", "consistency", RunConsistencyCheck);
        ContextMenuItems.Clear();
        foreach (var item in items)
            ContextMenuItems.Add(item);
        IsContextMenuOpen = true;
    }

    private void OpenFromDialog()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open Database",
            Filter = "DBC Files (*.dbc)|*.dbc|Text Files (*.txt)|*.txt|All Files (*.*)|*.*"
        };
        if (dialog.ShowDialog() == true)
            OpenPath(dialog.FileName);
    }

    public void ImportFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            ShowToast("Open failed: file not found", ToastKind.Error);
            return;
        }

        var info = new FileInfo(path);
        if (info.Length > 12 * 1024 * 1024)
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
            var result = DbcFile.Load(path);
            EnsureStandardDefinitions(result.Document);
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

    private void NewDatabase()
    {
        if (VisibleMessageCount > 0 && MessageBox.Show(
                "Create a new empty database? Unsaved changes will be lost.",
                "DbcStudio", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        var doc = new DbcDocument
        {
            Version = "1.0",
            BitTiming = new DbcBitTiming(500000, 1, 2)
        };
        DemoDocumentFactory.AddDefaultDefinitions(doc);
        doc.Attributes.Add("BusType", "CAN", isQuoted: true);
        Document = doc;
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

    private void LoadDemo()
    {
        if (MessageBox.Show(
                "Reload the built-in demo database? Current unsaved changes will be discarded.",
                "DbcStudio", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        Document = DemoDocumentFactory.CreateDemo();
        LastParseResult = null;
        FileName = "sample.dbc";
        FilePath = @"D:\文件\CAN\DBC.Parser\sample.dbc";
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

    private void LoadDesktopDatabase()
    {
        var embedded = DatabaseFileLoader.TryLoadEmbeddedDesktop();
        if (embedded is null)
        {
            ShowToast("No bundled desktop DBC is available.", ToastKind.Error);
            return;
        }

        if (MessageBox.Show(
                "Reload the bundled desktop DBC? Current unsaved changes will be discarded.",
                "DbcStudio", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        try
        {
            var doc = embedded.Document;
            EnsureStandardDefinitions(doc);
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

    private static string EnsureDbcFileName(string name)
    {
        var baseName = string.IsNullOrWhiteSpace(name) ? "database.dbc" : name;
        foreach (var ch in Path.GetInvalidFileNameChars())
            baseName = baseName.Replace(ch, '_');
        return baseName.EndsWith(".dbc", StringComparison.OrdinalIgnoreCase) ? baseName : baseName + ".dbc";
    }

    private void Save()
    {
        if (!HasDiskPath)
        {
            SaveAs();
            return;
        }

        SaveTo(FilePath);
    }

    private void SaveAs()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Save database as",
            Filter = "DBC Files (*.dbc)|*.dbc|All Files (*.*)|*.*",
            DefaultExt = ".dbc",
            FileName = EnsureDbcFileName(FileName)
        };
        if (dialog.ShowDialog() != true)
            return;
        var path = dialog.FileName;
        if (!path.EndsWith(".dbc", StringComparison.OrdinalIgnoreCase))
            path += ".dbc";
        SaveTo(path);
    }

    private void SaveTo(string path)
    {
        try
        {
            var options = new DbcWriterOptions();
            var text = new DbcFileWriter(options).Write(Document);
            File.WriteAllText(path, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            FileName = Path.GetFileName(path);
            FilePath = path;
            HasDiskPath = true;
            IsDirty = false;
            var normalized = text.Replace("\r\n", "\n");
            var lineCount = normalized.TrimEnd('\n').Split('\n').Length;
            AddLog("File", $"Database saved: {FileName} ({lineCount} lines, {text.Length} chars).");
            RaiseDocumentDerived();
            ShowToast($"Saved {FileName} — {VisibleMessageCount} messages / {TotalSignalCount} signals", ToastKind.Success);
        }
        catch (Exception ex)
        {
            ShowToast("Save failed: " + ex.Message, ToastKind.Error);
        }
    }

    private void RunConsistencyCheck()
    {
        RefreshIssues();
        AddLog("Check", $"Consistency check completed: {_issueSummary.Errors} error(s), {_issueSummary.Warnings} warning(s).",
            _issueSummary.Errors > 0 ? "error" : _issueSummary.Warnings > 0 ? "warning" : "info");
        OpenSingletonDialog(DialogKind.Consistency);
    }

    private void AddMessage()
    {
        PushUndo();
        var id = NextMessageId();
        var name = DbcInputValidator.UniqueName(Document.Messages.Select(m => m.Name), "NewMessage");
        var sender = Document.Nodes.FirstOrDefault()?.Name ?? "Vector__XXX";
        var msg = new DbcMessage(id, name, 8, sender);
        msg.Transmitters.Add(sender);
        msg.Attributes.Add("GenMsgCycleTime", "100");
        Document.Messages.Add(msg);
        _selectedMessageId = id;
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
        AddLog("Edit", $"Message '{name}' created ({DbcInputValidator.FormatId(id)}, DLC 8, sender {sender}).");
        ShowToast($"New message {name} [{DbcInputValidator.FormatId(id)}]", ToastKind.Success);
    }

    private uint NextMessageId()
    {
        var used = Document.Messages.Select(m => m.Id).ToHashSet();
        for (uint candidate = 0x100; candidate <= 0x7F0; candidate += 0x10)
        {
            if (!used.Contains(candidate))
                return candidate;
        }

        uint next = 0x800;
        while (used.Contains(next))
            next++;
        return next;
    }

    private void DuplicateSelectedMessage()
    {
        var msg = SelectedMessage;
        if (msg is null)
            return;
        PushUndo();
        var id = NextMessageId();
        var copy = DbcDocumentCloner.CloneMessage(msg);
        copy.Id = id;
        copy.Name = DbcInputValidator.UniqueName(Document.Messages.Select(m => m.Name), msg.Name + "_Copy");
        var index = Document.Messages.FindIndex(m => ReferenceEquals(m, msg));
        Document.Messages.Insert(index + 1, copy);
        _selectedMessageId = id;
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
        AddLog("Edit", $"Message '{msg.Name}' duplicated as '{copy.Name}' [{DbcInputValidator.FormatId(id)}].");
        ShowToast($"Duplicated as {copy.Name} [{DbcInputValidator.FormatId(id)}]", ToastKind.Success);
    }

    public void DeleteMessage(DbcMessage msg)
    {
        if (msg is null)
            return;
        if (!ConfirmAction($"Delete message '{msg.Name}' [{DbcInputValidator.FormatId(msg.Id)}] and its {msg.Signals.Count} signals?"))
            return;
        PushUndo();
        var oldId = msg.Id;
        var visibleBefore = DbcModelHelper.VisibleMessages(Document).ToList();
        var visIndex = visibleBefore.FindIndex(m => ReferenceEquals(m, msg));
        if (visIndex < 0)
            visIndex = 0;
        Document.Messages.Remove(msg);
        Document.SignalGroups.RemoveAll(g => g.MessageId == oldId);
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
        if (!ConfirmAction($"Delete signal '{sig.Name}' from message '{msg.Name}'?"))
            return;
        PushUndo();
        var oldName = sig.Name;
        var index = msg.Signals.IndexOf(sig);
        msg.Signals.Remove(sig);
        foreach (var group in Document.SignalGroups)
        {
            if (group.MessageId == msg.Id)
                group.Signals.RemoveAll(n => n == oldName);
        }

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

    private void AddNode()
    {
        PushUndo();
        var name = DbcInputValidator.UniqueName(Document.Nodes.Select(n => n.Name), "NewNode");
        Document.Nodes.Add(new DbcNode(name));
        Category = AppCategory.Nodes;
        IsDirty = true;
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Network node '{name}' created.");
        ShowToast($"Network node {name} created", ToastKind.Success);
    }

    private void AddEnvironment()
    {
        PushUndo();
        var name = DbcInputValidator.UniqueName(Document.EnvironmentVariables.Select(e => e.Name), "NewEnvVar");
        var env = new DbcEnvironmentVariable(name)
        {
            Type = DbcEnvironmentVariableType.Integer,
            Minimum = 0,
            Maximum = 100,
            Unit = string.Empty,
            InitialValue = 0,
            Index = Document.EnvironmentVariables.Count,
            Access = DbcAccessType.ReadWrite
        };
        Document.EnvironmentVariables.Add(env);
        Category = AppCategory.Env;
        IsDirty = true;
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Environment variable '{name}' created.");
        ShowToast($"Environment variable {name} created", ToastKind.Success);
    }

    private void AddSignalGroup()
    {
        PushUndo();
        var name = DbcInputValidator.UniqueName(Document.SignalGroups.Select(g => g.Name), "NewGroup");
        var msgId = SelectedMessage?.Id ?? DbcModelHelper.VisibleMessages(Document).FirstOrDefault()?.Id ?? 0;
        var group = new DbcSignalGroup(msgId, name, 1);
        Document.SignalGroups.Add(group);
        Category = AppCategory.Groups;
        IsDirty = true;
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Signal group '{name}' created.");
        ShowToast($"Signal group {name} created", ToastKind.Success);
    }

    private void AddValueTable()
    {
        PushUndo();
        var name = DbcInputValidator.UniqueName(Document.ValueTables.Select(t => t.Name), "NewValueTable");
        var table = new DbcValueTable(name);
        table.Values[0] = "Off";
        table.Values[1] = "On";
        Document.ValueTables.Add(table);
        Category = AppCategory.ValueTables;
        IsDirty = true;
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Value table '{name}' created.");
        ShowToast($"Value table {name} created", ToastKind.Success);
    }

    private void AddAttributeDefinition()
    {
        PushUndo();
        var name = DbcInputValidator.UniqueName(Document.AttributeDefinitions.Select(d => d.Name), "NewAttribute");
        var def = new DbcAttributeDefinition(name, DbcAttributeObjectType.Signal, DbcAttributeValueType.String);
        Document.AttributeDefinitions.Add(def);
        Category = AppCategory.AttrDefs;
        IsDirty = true;
        NotifyDocumentMutated(MutationKind.Structure);
        AddLog("Edit", $"Attribute definition '{name}' created.");
        ShowToast($"Attribute definition {name} created", ToastKind.Success);
    }

    private void OpenSelected()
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

    private void DeleteSelectedContext()
    {
        var top = Dialogs.LastOrDefault();
        var signalContext = Category is AppCategory.Signals or AppCategory.MessageSignals
                            || top?.Kind == DialogKind.Signal
                            || (top?.Kind == DialogKind.Message && MsgTab is MessageTab.Signals or MessageTab.Layout);
        if (signalContext && SelectedMessage is not null && SelectedSignal is not null)
        {
            DeleteSignal(SelectedMessage, SelectedSignal);
            return;
        }

        if (SelectedMessage is not null && (Category == AppCategory.Messages || top is not null || Category == AppCategory.MessageSignals))
        {
            DeleteMessage(SelectedMessage);
            return;
        }

        ShowToast("Select a message or signal to delete.", ToastKind.Info);
    }
}
