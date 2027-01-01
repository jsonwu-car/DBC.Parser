using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Windows;
using Project.DBC.Parser.Gui.Services;
using Project.DBC.Parser.Gui.Data;
using Project.DBC.Parser.Gui.Data.Enums;
using Project.DBC.Parser.Gui.Data.Validation;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;
using Project.DBC.Parser.Model;
using Project.DBC.Parser.Parsing;

namespace Project.DBC.Parser.Gui.ViewModels;

public sealed partial class MainViewModel : ViewModelBase
{
    private DbcDocument _document = new();
    private string _fileName = "Untitled.dbc";
    private string _filePath = "Untitled.dbc";
    private bool _hasDiskPath;
    private bool _isDirty;
    private string _findQuery = string.Empty;
    private AppCategory _category = AppCategory.Messages;
    private MessageTab _msgTab = MessageTab.Definition;
    private SignalTab _sigTab = SignalTab.Signal;
    private DetailsTab _detailsTab = DetailsTab.Signal;
    private uint? _selectedMessageId;
    private string? _selectedSignalName;
    private bool _rootExpanded = true;
    private bool _nodesExpanded;
    private bool _messagesExpanded = true;
    private bool _envExpanded;
    private bool _groupsExpanded;
    private bool _valueTablesExpanded;
    private bool _attrDefsExpanded;
    private uint? _treeExpandedMessageId;
    private bool _showDefaults = true;
    private bool _showBitNumbers = true;
    private bool _confirmDelete = true;
    private bool _layoutInvertBits;
    private string _layoutMuxSignal = string.Empty;
    private int? _layoutMuxValue;
    private bool _isFileMenuOpen;
    private bool _isEditMenuOpen;
    private bool _isContextMenuOpen;
    private bool _isFileDragActive;
    private bool _isToastVisible;
    private string _toastMessage = string.Empty;
    private ToastKind _toastKind = ToastKind.Info;
    private bool _syncingSelection;
    private List<IssueItem> _issues = new();
    private IssueSummary _issueSummary = new(0, 0, 0);
    private DbcParseResult? _lastParseResult;

    public MainViewModel()
    {
        Dialogs.CollectionChanged += OnDialogsChanged;
        LoadInitialDocument();
    }

    public event EventHandler? FocusFindRequested;
    public event Action? ToastRequested;

    public DbcDocument Document
    {
        get => _document;
        private set
        {
            if (ReferenceEquals(_document, value))
                return;
            _document = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DocumentVersion));
            OnPropertyChanged(nameof(MenuVersionText));
        }
    }

    public DbcParseResult? LastParseResult
    {
        get => _lastParseResult;
        private set => SetProperty(ref _lastParseResult, value);
    }

    public string FileName
    {
        get => _fileName;
        private set
        {
            if (SetProperty(ref _fileName, value))
            {
                OnPropertyChanged(nameof(WindowTitle));
                OnPropertyChanged(nameof(DocumentChipTooltip));
            }
        }
    }

    public string FilePath
    {
        get => _filePath;
        private set
        {
            if (SetProperty(ref _filePath, value))
            {
                OnPropertyChanged(nameof(WindowTitle));
                OnPropertyChanged(nameof(DocumentChipTooltip));
            }
        }
    }

    public bool HasDiskPath
    {
        get => _hasDiskPath;
        private set => SetProperty(ref _hasDiskPath, value);
    }

    public bool IsDirty
    {
        get => _isDirty;
        private set
        {
            if (!SetProperty(ref _isDirty, value))
                return;
            OnPropertyChanged(nameof(MenuStatusText));
            OnPropertyChanged(nameof(DocumentStateText));
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(IsStatusDirty));
        }
    }

    public string WindowTitle => $"DbcStudio - [{(_hasDiskPath ? _filePath : _filePath)}]";
    public string DocumentVersion => Document.Version;
    public string DocumentChipTooltip => string.IsNullOrEmpty(_filePath) ? _fileName : _filePath;
    public string DocumentStateText => IsDirty ? "● 已修改" : "已同步";
    public bool IsDirtyDot => IsDirty;
    public string MenuStatusText => IsDirty ? "Modified" : "Ready";
    public string MenuVersionText => $"DBC {Document.Version}";
    public string LeftHeaderBadge => $"{VisibleMessageCount} Messages · {TotalSignalCount} Signals";
    public string FooterLeft => $"DBC {Document.Version} · {Document.SignalGroups.Count} groups";
    public string FooterRight => $"{VisibleMessageCount} BO_ / {TotalSignalCount} SG_";
    public string NetworkBitrateText => $"{(Document.BitTiming?.Baudrate is > 0 ? Document.BitTiming.Baudrate : 500000) / 1000} kBit/s";

    public string StatusText => IsDirty
        ? "Ready — modified, press Ctrl+S to save"
        : "Ready — double-click a message or signal to edit";

    public bool IsStatusDirty => IsDirty;

    public string StatusStats =>
        $"{VisibleMessageCount} messages · {TotalSignalCount} signals · {Document.Nodes.Count} nodes · {_issueSummary.Errors}E/{_issueSummary.Warnings}W";

    public int VisibleMessageCount => DbcModelHelper.VisibleMessages(Document).Count();
    public int TotalSignalCount => DbcModelHelper.TotalSignalCount(Document);

    public IReadOnlyList<IssueItem> Issues => _issues;
    public IssueSummary IssueSummary => _issueSummary;
    public int ErrorCount => _issueSummary.Errors;
    public int WarningCount => _issueSummary.Warnings;
    public string IssueCountSummary => $"{_issueSummary.Errors} Error(s) · {_issueSummary.Warnings} Warning(s)";

    public string FindQuery
    {
        get => _findQuery;
        set
        {
            value ??= string.Empty;
            if (!SetProperty(ref _findQuery, value))
                return;
            OnPropertyChanged(nameof(HasFindQuery));
            OnFindQueryChanged();
        }
    }

    public bool HasFindQuery => !string.IsNullOrEmpty(_findQuery);

    public AppCategory Category
    {
        get => _category;
        set
        {
            if (value == AppCategory.MessageSignals && SelectedMessage is null)
                value = AppCategory.Messages;
            if (!SetProperty(ref _category, value))
                return;
            RaiseCenterDerived();
            RebuildTree();
            ScheduleCenterRebuild();
            NotifyDialogs(MutationKind.Selection);
        }
    }

    private readonly UiScheduler _scheduler = new();
    private int _centerRebuildVersion;

    private void ScheduleCenterRebuild()
    {
        var version = ++_centerRebuildVersion;
        _scheduler.Post(() =>
        {
            if (version != _centerRebuildVersion)
                return;
            RebuildCenterRows();
        });
    }

    public MessageTab MsgTab
    {
        get => _msgTab;
        set
        {
            if (!SetProperty(ref _msgTab, value))
                return;
            OnPropertyChanged(nameof(MsgTabIndex));
            NotifyDialogs(MutationKind.Selection);
        }
    }

    public int MsgTabIndex
    {
        get => _msgTab switch
        {
            MessageTab.Definition => 0,
            MessageTab.Signals => 1,
            MessageTab.Receivers => 2,
            MessageTab.Layout => 3,
            MessageTab.Attributes => 4,
            MessageTab.Comment => 5,
            MessageTab.Test => 6,
            _ => 0
        };
        set => MsgTab = value switch
        {
            1 => MessageTab.Signals,
            2 => MessageTab.Receivers,
            3 => MessageTab.Layout,
            4 => MessageTab.Attributes,
            5 => MessageTab.Comment,
            6 => MessageTab.Test,
            _ => MessageTab.Definition
        };
    }

    public SignalTab SigTab
    {
        get => _sigTab;
        set
        {
            if (!SetProperty(ref _sigTab, value))
                return;
            OnPropertyChanged(nameof(SigTabIndex));
            NotifyDialogs(MutationKind.Selection);
        }
    }

    public int SigTabIndex
    {
        get => _sigTab switch
        {
            SignalTab.Signal => 0,
            SignalTab.Message => 1,
            SignalTab.Receivers => 2,
            SignalTab.ValueDescriptions => 3,
            SignalTab.Attributes => 4,
            SignalTab.Comment => 5,
            _ => 0
        };
        set => SigTab = value switch
        {
            1 => SignalTab.Message,
            2 => SignalTab.Receivers,
            3 => SignalTab.ValueDescriptions,
            4 => SignalTab.Attributes,
            5 => SignalTab.Comment,
            _ => SignalTab.Signal
        };
    }

    public DetailsTab DetailsTab
    {
        get => _detailsTab;
        set => SetProperty(ref _detailsTab, value);
    }

    public uint? SelectedMessageId
    {
        get => _selectedMessageId;
        private set
        {
            if (!SetProperty(ref _selectedMessageId, value))
                return;
            OnPropertyChanged(nameof(SelectedMessage));
            OnPropertyChanged(nameof(SelectedSignal));
            OnPropertyChanged(nameof(CanDuplicateMessage));
            RaiseCenterDerived();
        }
    }

    public string? SelectedSignalName
    {
        get => _selectedSignalName;
        private set
        {
            if (!SetProperty(ref _selectedSignalName, value))
                return;
            OnPropertyChanged(nameof(SelectedSignal));
            RaiseCenterDerived();
        }
    }

    public DbcMessage? SelectedMessage =>
        _selectedMessageId is uint id ? Document.FindMessage(id) : null;

    public DbcSignal? SelectedSignal =>
        SelectedMessage?.FindSignal(_selectedSignalName ?? string.Empty);

    public bool CanDuplicateMessage => SelectedMessage is not null;

    public bool RootExpanded { get => _rootExpanded; private set => SetProperty(ref _rootExpanded, value); }
    public bool NodesExpanded { get => _nodesExpanded; private set => SetProperty(ref _nodesExpanded, value); }
    public bool MessagesExpanded { get => _messagesExpanded; private set => SetProperty(ref _messagesExpanded, value); }
    public bool EnvExpanded { get => _envExpanded; private set => SetProperty(ref _envExpanded, value); }
    public bool GroupsExpanded { get => _groupsExpanded; private set => SetProperty(ref _groupsExpanded, value); }
    public bool ValueTablesExpanded { get => _valueTablesExpanded; private set => SetProperty(ref _valueTablesExpanded, value); }
    public bool AttrDefsExpanded { get => _attrDefsExpanded; private set => SetProperty(ref _attrDefsExpanded, value); }

    public uint? TreeExpandedMessageId
    {
        get => _treeExpandedMessageId;
        private set => SetProperty(ref _treeExpandedMessageId, value);
    }

    public bool ShowDefaults
    {
        get => _showDefaults;
        set
        {
            if (!SetProperty(ref _showDefaults, value))
                return;
            OnOptionsChanged();
        }
    }

    public bool ShowBitNumbers
    {
        get => _showBitNumbers;
        set
        {
            if (!SetProperty(ref _showBitNumbers, value))
                return;
            OnOptionsChanged();
        }
    }

    public bool ConfirmDelete
    {
        get => _confirmDelete;
        set
        {
            if (!SetProperty(ref _confirmDelete, value))
                return;
            OnOptionsChanged();
        }
    }

    public bool LayoutInvertBits
    {
        get => _layoutInvertBits;
        set
        {
            if (!SetProperty(ref _layoutInvertBits, value))
                return;
            OnOptionsChanged();
        }
    }

    public string LayoutMuxSignal
    {
        get => _layoutMuxSignal;
        set
        {
            value ??= string.Empty;
            if (!SetProperty(ref _layoutMuxSignal, value))
                return;
            _layoutMuxValue = null;
            OnPropertyChanged(nameof(LayoutMuxValue));
            OnLayoutUiChanged();
        }
    }

    public int? LayoutMuxValue
    {
        get => _layoutMuxValue;
        set
        {
            if (!SetProperty(ref _layoutMuxValue, value))
                return;
            OnLayoutUiChanged();
        }
    }

    public Dictionary<uint, List<string>> LayoutZOrder { get; } = new();

    public ObservableCollection<TreeRowViewModel> TreeRows { get; } = new();
    public ObservableCollection<MessageRowViewModel> MessageRows { get; } = new();
    public ObservableCollection<SignalRowViewModel> SignalRows { get; } = new();
    public ObservableCollection<NodeRowViewModel> NodeRows { get; } = new();
    public ObservableCollection<EnvRowViewModel> EnvRows { get; } = new();
    public ObservableCollection<GroupRowViewModel> GroupRows { get; } = new();
    public ObservableCollection<ValueTableCardViewModel> ValueTableCards { get; } = new();
    public ObservableCollection<AttrDefRowViewModel> AttrDefRows { get; } = new();
    public ObservableCollection<LogEntryViewModel> Log { get; } = new();
    public ObservableCollection<DialogViewModelBase> Dialogs { get; } = new();
    public ObservableCollection<MenuItemViewModel> FileMenuItems { get; } = new();
    public ObservableCollection<MenuItemViewModel> EditMenuItems { get; } = new();
    public ObservableCollection<MenuItemViewModel> ContextMenuItems { get; } = new();

    public string CenterTitle
    {
        get
        {
            if (Category == AppCategory.MessageSignals)
            {
                var msg = SelectedMessage;
                return msg is null ? "Signals" : $"Signals of {msg.Name}";
            }

            return $"Overall View - {CategoryMetaTitle(Category)}";
        }
    }

    public string CenterIconKey => Category switch
    {
        AppCategory.MessageSignals => "signal",
        AppCategory.Messages => "message",
        AppCategory.Signals => "signal",
        AppCategory.Nodes => "node",
        AppCategory.Env => "env",
        AppCategory.Groups => "group",
        AppCategory.ValueTables => "table",
        AppCategory.AttrDefs => "attr",
        _ => "message"
    };

    public string CenterBadge
    {
        get
        {
            if (Category != AppCategory.MessageSignals || SelectedMessage is null)
                return string.Empty;
            var msg = SelectedMessage;
            return $"{DbcInputValidator.FormatId(msg.Id)} · DLC {msg.Dlc}";
        }
    }

    public bool HasCenterBadge => !string.IsNullOrEmpty(CenterBadge);

    public string CenterPanelHint => Category == AppCategory.MessageSignals
        ? "Double-click a signal to edit"
        : "Double-click to edit";

    public bool ShowFrameFormatColumn => DbcAttributeHelper.FindDefinition(Document, "VFrameFormat") is not null;
    public bool ShowBrsColumn => DbcAttributeHelper.FindDefinition(Document, "CANFD_BRS") is not null;

    public bool CenterIsEmpty { get; private set; }
    public string CenterEmptyText { get; private set; } = string.Empty;

    public MessageRowViewModel? SelectedMessageRow
    {
        get
        {
            if (SelectedMessage is null)
                return null;
            return MessageRows.FirstOrDefault(r => ReferenceEquals(r.Message, SelectedMessage))
                   ?? MessageRows.FirstOrDefault(r => r.Message.Id == SelectedMessage.Id);
        }
        set
        {
            if (_syncingSelection || value is null)
                return;
            if (SelectedMessage is { } msg && ReferenceEquals(msg, value.Message))
                return;
            SelectMessage(value.Message.Id, keepSignal: false);
        }
    }

    public SignalRowViewModel? SelectedSignalRow
    {
        get
        {
            if (SelectedMessage is null)
                return null;
            return SignalRows.FirstOrDefault(r =>
                ReferenceEquals(r.Message, SelectedMessage)
                && r.Signal.Name == (_selectedSignalName ?? string.Empty));
        }
        set
        {
            if (_syncingSelection || value is null)
                return;
            if (ReferenceEquals(SelectedSignal, value.Signal) && ReferenceEquals(SelectedMessage, value.Message))
                return;
            SelectSignal(value.Message, value.Signal);
        }
    }

    public bool IsFileMenuOpen
    {
        get => _isFileMenuOpen;
        set
        {
            if (!SetProperty(ref _isFileMenuOpen, value))
                return;
            if (value)
            {
                    IsEditMenuOpen = false;
                IsContextMenuOpen = false;
            }
        }
    }

    public bool IsEditMenuOpen
    {
        get => _isEditMenuOpen;
        set
        {
            if (!SetProperty(ref _isEditMenuOpen, value))
                return;
            if (value)
            {
                    IsFileMenuOpen = false;
                IsContextMenuOpen = false;
            }
        }
    }

    public bool IsContextMenuOpen
    {
        get => _isContextMenuOpen;
        set => SetProperty(ref _isContextMenuOpen, value);
    }

    public bool IsFileDragActive
    {
        get => _isFileDragActive;
        private set => SetProperty(ref _isFileDragActive, value);
    }

    public bool IsToastVisible
    {
        get => _isToastVisible;
        private set => SetProperty(ref _isToastVisible, value);
    }

    public string ToastMessage
    {
        get => _toastMessage;
        private set => SetProperty(ref _toastMessage, value);
    }

    public ToastKind ToastKind
    {
        get => _toastKind;
        private set
        {
            if (!SetProperty(ref _toastKind, value))
                return;
            OnPropertyChanged(nameof(ToastIconKey));
            OnPropertyChanged(nameof(ToastKindName));
            OnPropertyChanged(nameof(ToastBrush));
        }
    }

    public System.Windows.Media.Brush ToastBrush => ToastKind switch
    {
        ToastKind.Success => new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x34, 0xD3, 0x99)),
        ToastKind.Error => new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF8, 0x71, 0x71)),
        _ => new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x60, 0xA5, 0xFA))
    };

    public bool ShowMessagesPage => Category == AppCategory.Messages;
    public bool ShowSignalsPage => Category is AppCategory.Signals or AppCategory.MessageSignals;
    public bool ShowNodesPage => Category == AppCategory.Nodes;
    public bool ShowEnvPage => Category == AppCategory.Env;
    public bool ShowGroupsPage => Category == AppCategory.Groups;
    public bool ShowValueTablesPage => Category == AppCategory.ValueTables;
    public bool ShowAttrDefsPage => Category == AppCategory.AttrDefs;

    public string ToastIconKey => ToastKind switch
    {
        ToastKind.Success => "check",
        ToastKind.Error => "error",
        _ => "info"
    };

    public string ToastKindName => ToastKind switch
    {
        ToastKind.Success => "success",
        ToastKind.Error => "error",
        _ => "info"
    };

    public string DocumentSummaryLine =>
        $"{VisibleMessageCount} messages, {TotalSignalCount} signals, {Document.Nodes.Count} network nodes, " +
        $"{Document.ValueTables.Count} value tables, {Document.EnvironmentVariables.Count} environment variables.";

    private static string CategoryMetaTitle(AppCategory category) => category switch
    {
        AppCategory.Messages => "Messages",
        AppCategory.MessageSignals => "Signals",
        AppCategory.Signals => "Signals",
        AppCategory.Nodes => "Network nodes",
        AppCategory.Env => "Environment variables",
        AppCategory.Groups => "Signal groups",
        AppCategory.ValueTables => "Value tables",
        AppCategory.AttrDefs => "Attribute definitions",
        _ => "Messages"
    };

    public void CloseMenus()
    {
        if (_isFileMenuOpen)
            SetProperty(ref _isFileMenuOpen, false, nameof(IsFileMenuOpen));
        if (_isEditMenuOpen)
            SetProperty(ref _isEditMenuOpen, false, nameof(IsEditMenuOpen));
        if (_isContextMenuOpen)
            SetProperty(ref _isContextMenuOpen, false, nameof(IsContextMenuOpen));
    }

    public void RequestFocusFind()
    {
        CloseMenus();
        FocusFindRequested?.Invoke(this, EventArgs.Empty);
    }

    public void ShowToast(string message, ToastKind kind = ToastKind.Info)
    {
        ToastMessage = message;
        ToastKind = kind;
        IsToastVisible = true;
        ToastRequested?.Invoke();
    }

    public void HideToast() => IsToastVisible = false;

    public void BeginFileDrag() => IsFileDragActive = true;
    public void EndFileDrag() => IsFileDragActive = false;

    public void NotifyDocumentMutated(MutationKind kind = MutationKind.Field, bool rebuildCenter = true, bool markDirty = true, bool notifyDialogs = true, bool rebuildTree = true)
    {
        if (markDirty && !IsDirty)
            IsDirty = true;
        RefreshIssues();
        if (rebuildTree)
            RebuildTree();
        if (rebuildCenter)
            RebuildCenterRows();
        else
            RaiseSelectedRowProperties();
        RaiseDocumentDerived();
        if (notifyDialogs)
            NotifyDialogs(kind);
        RaiseUndoStates();
    }

    public void NotifyFieldMutated(bool rebuildCenter = false, bool rebuildTree = false) =>
        NotifyDocumentMutated(MutationKind.Field, rebuildCenter, markDirty: true, notifyDialogs: true, rebuildTree);

    public void RefreshAfterOptionChange()
    {
        RefreshIssues();
        RebuildTree();
        RebuildCenterRows();
        RaiseDocumentDerived();
        NotifyDialogs(MutationKind.Options);
    }

    private void OnOptionsChanged()
    {
        RefreshAfterOptionChange();
    }

    private void OnLayoutUiChanged()
    {
        NotifyDialogs(MutationKind.Options);
    }

    private void OnFindQueryChanged()
    {
        RebuildCenterRows();
        RaiseCenterDerived();
        RaiseSelectedRowProperties();
        NotifyDialogs(MutationKind.Find);
    }

    private void RefreshIssues()
    {
        _issues = ConsistencyChecker.Run(Document);
        _issueSummary = ConsistencyChecker.Summarize(_issues);
        OnPropertyChanged(nameof(Issues));
        OnPropertyChanged(nameof(IssueSummary));
        OnPropertyChanged(nameof(ErrorCount));
        OnPropertyChanged(nameof(WarningCount));
        OnPropertyChanged(nameof(IssueCountSummary));
        OnPropertyChanged(nameof(StatusStats));
    }

    private void RaiseDocumentDerived()
    {
        OnPropertyChanged(nameof(VisibleMessageCount));
        OnPropertyChanged(nameof(TotalSignalCount));
        OnPropertyChanged(nameof(LeftHeaderBadge));
        OnPropertyChanged(nameof(FooterLeft));
        OnPropertyChanged(nameof(FooterRight));
        OnPropertyChanged(nameof(NetworkBitrateText));
        OnPropertyChanged(nameof(MenuStatusText));
        OnPropertyChanged(nameof(MenuVersionText));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(StatusStats));
        OnPropertyChanged(nameof(IsStatusDirty));
        OnPropertyChanged(nameof(WindowTitle));
        OnPropertyChanged(nameof(DocumentVersion));
        OnPropertyChanged(nameof(CanDuplicateMessage));
        OnPropertyChanged(nameof(ShowFrameFormatColumn));
        OnPropertyChanged(nameof(ShowBrsColumn));
        RaiseCenterDerived();
        RaiseSelectedRowProperties();
    }

    private void RaiseCenterDerived()
    {
        OnPropertyChanged(nameof(CenterTitle));
        OnPropertyChanged(nameof(CenterIconKey));
        OnPropertyChanged(nameof(CenterBadge));
        OnPropertyChanged(nameof(HasCenterBadge));
        OnPropertyChanged(nameof(CenterPanelHint));
        OnPropertyChanged(nameof(CenterIsEmpty));
        OnPropertyChanged(nameof(CenterEmptyText));
        OnPropertyChanged(nameof(ShowMessagesPage));
        OnPropertyChanged(nameof(ShowSignalsPage));
        OnPropertyChanged(nameof(ShowNodesPage));
        OnPropertyChanged(nameof(ShowEnvPage));
        OnPropertyChanged(nameof(ShowGroupsPage));
        OnPropertyChanged(nameof(ShowValueTablesPage));
        OnPropertyChanged(nameof(ShowAttrDefsPage));
    }

    private void RaiseSelectedRowProperties()
    {
        OnPropertyChanged(nameof(SelectedMessageRow));
        OnPropertyChanged(nameof(SelectedSignalRow));
        OnPropertyChanged(nameof(SelectedMessage));
        OnPropertyChanged(nameof(SelectedSignal));
    }

    public void NormalizeSelection()
    {
        var visible = DbcModelHelper.VisibleMessages(Document).ToList();
        var msg = SelectedMessage;
        if (msg is null && visible.Count > 0)
        {
            msg = visible[0];
            _selectedMessageId = msg.Id;
            OnPropertyChanged(nameof(SelectedMessageId));
            OnPropertyChanged(nameof(SelectedMessage));
        }

        if (msg is null)
        {
            _selectedMessageId = null;
            _selectedSignalName = null;
            OnPropertyChanged(nameof(SelectedMessageId));
            OnPropertyChanged(nameof(SelectedSignalName));
            OnPropertyChanged(nameof(SelectedMessage));
            OnPropertyChanged(nameof(SelectedSignal));
            if (_category == AppCategory.MessageSignals)
                _category = AppCategory.Messages;
            if (_detailsTab == DetailsTab.Signal)
                _detailsTab = DetailsTab.Message;
            OnPropertyChanged(nameof(Category));
            return;
        }

        if (!msg.Signals.Any(s => s.Name == _selectedSignalName))
        {
            _selectedSignalName = msg.Signals.FirstOrDefault()?.Name;
            OnPropertyChanged(nameof(SelectedSignalName));
            OnPropertyChanged(nameof(SelectedSignal));
        }

        if (_category == AppCategory.MessageSignals && SelectedMessage is null)
        {
            _category = AppCategory.Messages;
            OnPropertyChanged(nameof(Category));
        }
    }

    private void LoadInitialDocument()
    {
        DbcDocument doc;
        string fileName;
        string filePath;
        var embedded = _fileService.TryLoadEmbeddedDesktop();
        if (embedded is not null)
        {
            doc = embedded.Document;
            LastParseResult = embedded;
            fileName = "SDB326300_P770_PropulsionCANFD_260812.dbc";
            filePath = @"C:\Users\user\Desktop\SDB326300_P770_PropulsionCANFD_260812.dbc";
            HasDiskPath = false;
        }
        else
        {
            doc = _fileService.CreateDemoDocument();
            fileName = "sample.dbc";
            filePath = @"D:\文件\CAN\Project.DBC.Parser\sample.dbc";
            HasDiskPath = false;
        }

        Document = doc;
        FileName = fileName;
        FilePath = filePath;
        IsDirty = false;
        OpenFirstSelectionState();
        ClearUndo();
        ResetLogs("Database loaded");
        NormalizeSelection();
        RefreshIssues();
        RebuildTree();
        RebuildCenterRows();
        RaiseDocumentDerived();
        RaiseUndoStates();
    }

    private void OpenFirstSelectionState()
    {
        var first = DbcModelHelper.VisibleMessages(Document).FirstOrDefault();
        _selectedMessageId = first?.Id;
        _selectedSignalName = first?.Signals.FirstOrDefault()?.Name;
        _treeExpandedMessageId = null;
        _category = AppCategory.Messages;
        _msgTab = MessageTab.Definition;
        _detailsTab = first is not null && first.Signals.Count > 0 ? DetailsTab.Signal : DetailsTab.Message;
        _findQuery = string.Empty;
        OnPropertyChanged(nameof(FindQuery));
        OnPropertyChanged(nameof(HasFindQuery));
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
    }

    public void SelectMessage(uint id, bool keepSignal = false, string? signalName = null)
    {
        var msg = Document.FindMessage(id);
        if (msg is null)
            return;
        var messageChanged = _selectedMessageId != msg.Id;
        _selectedMessageId = msg.Id;
        if (!string.IsNullOrEmpty(signalName) && msg.Signals.Any(s => s.Name == signalName))
            _selectedSignalName = signalName;
        else if (!keepSignal || !msg.Signals.Any(s => s.Name == _selectedSignalName))
            _selectedSignalName = msg.Signals.FirstOrDefault()?.Name;
        _detailsTab = msg.Signals.Count > 0 ? DetailsTab.Signal : DetailsTab.Message;

        OnPropertyChanged(nameof(SelectedMessageId));
        OnPropertyChanged(nameof(SelectedSignalName));
        OnPropertyChanged(nameof(SelectedMessage));
        OnPropertyChanged(nameof(SelectedSignal));
        OnPropertyChanged(nameof(DetailsTab));
        OnPropertyChanged(nameof(CanDuplicateMessage));
        RebuildTree();
        RaiseCenterDerived();
        RaiseSelectedRowProperties();
        if (messageChanged && Category == AppCategory.MessageSignals)
            ScheduleCenterRebuild();
        NotifyDialogs(MutationKind.Selection);
    }

    public void SelectSignal(DbcMessage msg, DbcSignal sig)
    {
        if (msg is null || sig is null)
            return;
        var same = ReferenceEquals(SelectedMessage, msg) && ReferenceEquals(SelectedSignal, sig);
        if (same)
            return;
        var messageChanged = !ReferenceEquals(SelectedMessage, msg);
        _selectedMessageId = msg.Id;
        _selectedSignalName = sig.Name;
        _detailsTab = DetailsTab.Signal;
        OnPropertyChanged(nameof(SelectedMessageId));
        OnPropertyChanged(nameof(SelectedSignalName));
        OnPropertyChanged(nameof(SelectedMessage));
        OnPropertyChanged(nameof(SelectedSignal));
        OnPropertyChanged(nameof(DetailsTab));
        OnPropertyChanged(nameof(CanDuplicateMessage));
        RebuildTree();
        RaiseCenterDerived();
        RaiseSelectedRowProperties();
        if (messageChanged && Category == AppCategory.MessageSignals)
            ScheduleCenterRebuild();
        NotifyDialogs(MutationKind.Selection);
    }

    private static void ClearRows<T>(ObservableCollection<T> rows)
    {
        foreach (var row in rows)
        {
            if (row is IDisposable disposable)
                disposable.Dispose();
        }

        rows.Clear();
    }

    private void RebuildCenterRows()
    {
        _centerRebuildVersion++;
        _syncingSelection = true;
        try
        {
            var q = _findQuery;
            ClearRows(MessageRows);
            ClearRows(SignalRows);
            ClearRows(NodeRows);
            ClearRows(EnvRows);
            ClearRows(GroupRows);
            ClearRows(ValueTableCards);
            ClearRows(AttrDefRows);

            CenterIsEmpty = false;
            CenterEmptyText = string.Empty;

            switch (Category)
            {
                case AppCategory.Messages:
                {
                    foreach (var msg in DbcModelHelper.VisibleMessages(Document).Where(m => DbcModelHelper.MatchesMessageQuery(m, q)))
                        MessageRows.Add(new MessageRowViewModel(this, msg));
                    if (MessageRows.Count == 0)
                    {
                        CenterIsEmpty = true;
                        CenterEmptyText = "No messages match the current filter. Use Edit ▸ New Message... to create one.";
                    }
                    break;
                }
                case AppCategory.MessageSignals:
                {
                    var msg = SelectedMessage;
                    if (msg is not null)
                    {
                        var groups = BuildSignalGroupLookup(Document);
                        foreach (var sig in msg.Signals.Where(s => DbcModelHelper.MatchesSignalQuery(msg, s, q)))
                            SignalRows.Add(new SignalRowViewModel(this, msg, sig, SignalGroupNames(groups, msg, sig)));
                        if (SignalRows.Count == 0)
                        {
                            CenterIsEmpty = true;
                            CenterEmptyText = msg.Signals.Count > 0
                                ? "No signals match the current filter."
                                : "No signals in this message. Right-click here to create one.";
                        }
                    }
                    break;
                }
                case AppCategory.Signals:
                {
                    var groups = BuildSignalGroupLookup(Document);
                    foreach (var msg in DbcModelHelper.VisibleMessages(Document))
                    {
                        foreach (var sig in msg.Signals.Where(s => DbcModelHelper.MatchesSignalQuery(msg, s, q)))
                            SignalRows.Add(new SignalRowViewModel(this, msg, sig, SignalGroupNames(groups, msg, sig)));
                    }
                    if (SignalRows.Count == 0)
                    {
                        CenterIsEmpty = true;
                        CenterEmptyText = string.IsNullOrWhiteSpace(q)
                            ? "No signals defined in this database."
                            : "No signals match the current filter.";
                    }
                    break;
                }
                case AppCategory.Nodes:
                {
                    foreach (var node in Document.Nodes.Where(n => DbcModelHelper.MatchesQuery(new[] { n.Name, n.Comment }, q)))
                        NodeRows.Add(new NodeRowViewModel(this, node, Document.Nodes.IndexOf(node)));
                    if (NodeRows.Count == 0)
                    {
                        CenterIsEmpty = true;
                        CenterEmptyText = "No network nodes match the current filter.";
                    }
                    break;
                }
                case AppCategory.Env:
                {
                    foreach (var env in Document.EnvironmentVariables.Where(e => DbcModelHelper.MatchesQuery(new[]
                             {
                                 e.Name, e.Comment, e.Unit, FindService.EnvironmentAccessCode(e.Access),
                                 FindService.EnvironmentAccessText(e.Access)
                             }, q)))
                    {
                        EnvRows.Add(new EnvRowViewModel(this, env));
                    }

                    if (EnvRows.Count == 0)
                    {
                        CenterIsEmpty = true;
                        CenterEmptyText = "No environment variables match the current filter. Use “New Environment Variable” to add one.";
                    }
                    break;
                }
                case AppCategory.Groups:
                {
                    foreach (var group in Document.SignalGroups.Where(g =>
                                 DbcModelHelper.MatchesQuery(new[] { g.Name }.Concat(g.Signals), q)))
                        GroupRows.Add(new GroupRowViewModel(this, group));
                    if (GroupRows.Count == 0)
                    {
                        CenterIsEmpty = true;
                        CenterEmptyText = "No signal groups match the current filter. Use “New Signal Group” to add one.";
                    }
                    break;
                }
                case AppCategory.ValueTables:
                {
                    foreach (var table in Document.ValueTables.Where(t =>
                                 DbcModelHelper.MatchesQuery(
                                     new[] { t.Name }
                                         .Concat(t.Values.Select(v => v.Value))
                                         .Concat(t.Values.Select(v => v.Key.ToString(CultureInfo.InvariantCulture))),
                                     q)))
                        ValueTableCards.Add(new ValueTableCardViewModel(this, table));
                    if (ValueTableCards.Count == 0)
                    {
                        CenterIsEmpty = true;
                        CenterEmptyText = "No value tables match the current filter. Use “New Value Table” to define one.";
                    }
                    break;
                }
                case AppCategory.AttrDefs:
                {
                    foreach (var def in Document.AttributeDefinitions.Where(d =>
                                 DbcModelHelper.MatchesQuery(new[]
                                 {
                                     d.Name, DbcAttributeHelper.ObjectTypeToken(d.ObjectType),
                                     DbcAttributeHelper.ValueTypeToken(d.ValueType)
                                 }.Concat(d.EnumValues), q)))
                        AttrDefRows.Add(new AttrDefRowViewModel(this, def));
                    if (AttrDefRows.Count == 0)
                    {
                        CenterIsEmpty = true;
                        CenterEmptyText = "No attribute definitions match the current filter.";
                    }
                    break;
                }
            }
        }
        finally
        {
            _syncingSelection = false;
        }

        RaiseCenterDerived();
        RaiseSelectedRowProperties();
    }

    private void RebuildTree()
    {
        TreeRows.Clear();
        var doc = Document;
        var rootCaret = new TreeRowViewModel
        {
            Label = "Network",
            CountText = NetworkBitrateText,
            IconKey = "network",
            IconBrush = UiBrushes.CategoryTint("red"),
            Indent = new Thickness(4, 0, 0, 0),
            HasCaret = true,
            IsExpanded = RootExpanded,
            Kind = TreeRowKind.NetworkRoot,
            Category = AppCategory.Messages,
            SectionKey = "root",
            Tooltip = "Network"
        };
        TreeRows.Add(rootCaret);
        if (!RootExpanded)
            return;

        AddCategoryTreeRow(AppCategory.Nodes, "Network nodes", "node", "amber", doc.Nodes.Count, NodesExpanded);
        if (NodesExpanded)
        {
            foreach (var node in doc.Nodes)
            {
                var tx = DbcModelHelper.NodeTxCount(doc, node.Name);
                TreeRows.Add(new TreeRowViewModel
                {
                    Label = node.Name,
                    Meta = tx > 0 ? $"Tx {tx}" : string.Empty,
                    IconKey = "node",
                    IconBrush = UiBrushes.IconGray,
                    Indent = new Thickness(46, 0, 0, 0),
                    Kind = TreeRowKind.SectionLeaf,
                    Category = AppCategory.Nodes,
                    Tooltip = $"{node.Name}{(tx > 0 ? $" - Tx {tx}" : string.Empty)}"
                });
            }
        }

        AddCategoryTreeRow(AppCategory.Messages, "Messages", "message", "blue", VisibleMessageCount, MessagesExpanded);
        if (MessagesExpanded)
        {
            var messages = DbcModelHelper.VisibleMessages(doc).ToList();
            if (messages.Count == 0)
            {
                TreeRows.Add(new TreeRowViewModel
                {
                    Label = "(no messages)",
                    Indent = new Thickness(34, 0, 0, 0),
                    Kind = TreeRowKind.SectionLeaf,
                    Category = AppCategory.Messages,
                    Tooltip = "(no messages)"
                });
            }
            else
            {
                foreach (var msg in messages)
                {
                    var expanded = TreeExpandedMessageId == msg.Id;
                    var active = Category == AppCategory.MessageSignals && SelectedMessage is not null && SelectedMessage.Id == msg.Id;
                    TreeRows.Add(new TreeRowViewModel
                    {
                        Label = msg.Name,
                        Meta = $"[{DbcInputValidator.FormatId(msg.Id)}]",
                        IconKey = "message",
                        IconBrush = active ? UiBrushes.AccentBlue : UiBrushes.IconBlue,
                        Indent = new Thickness(34, 0, 0, 0),
                        HasCaret = msg.Signals.Count > 0,
                        IsExpanded = expanded,
                        Kind = TreeRowKind.Message,
                        Category = AppCategory.MessageSignals,
                        MessageId = msg.Id,
                        IsActive = active,
                        Tooltip = $"{msg.Name} [{DbcInputValidator.FormatId(msg.Id)}] - {msg.Sender}"
                    });
                    if (!expanded)
                        continue;
                    foreach (var sig in msg.Signals)
                    {
                        var sigActive = (Category == AppCategory.MessageSignals || Category == AppCategory.Signals)
                                        && SelectedMessage is not null && SelectedMessage.Id == msg.Id
                                        && SelectedSignalName == sig.Name;
                        TreeRows.Add(new TreeRowViewModel
                        {
                            Label = sig.Name,
                            Meta = $"{sig.StartBit}|{sig.Length}",
                            IconKey = "signal",
                            IconBrush = SuggestionSignalBrush(doc, sig),
                            SignalBrush = SignalColorPalette.BrushOf(doc, sig),
                            Indent = new Thickness(55, 0, 0, 0),
                            Kind = TreeRowKind.Signal,
                            Category = AppCategory.MessageSignals,
                            MessageId = msg.Id,
                            SignalName = sig.Name,
                            IsActive = sigActive,
                            Tooltip = $"{sig.Name} - {sig.StartBit}|{sig.Length}"
                        });
                    }
                }
            }
        }

        AddCategoryTreeRow(AppCategory.Signals, "Signals", "signal", "green", TotalSignalCount, false, expandable: false);

        AddCategoryTreeRow(AppCategory.Env, "Environment variables", "env", "purple", doc.EnvironmentVariables.Count, EnvExpanded);
        if (EnvExpanded)
        {
            foreach (var env in doc.EnvironmentVariables)
            {
                TreeRows.Add(new TreeRowViewModel
                {
                    Label = env.Name,
                    Meta = env.Unit,
                    IconKey = "env",
                    IconBrush = UiBrushes.IconGray,
                    Indent = new Thickness(46, 0, 0, 0),
                    Kind = TreeRowKind.SectionLeaf,
                    Category = AppCategory.Env,
                    Tooltip = $"{env.Name}{(string.IsNullOrEmpty(env.Unit) ? string.Empty : " - " + env.Unit)}"
                });
            }
        }

        AddCategoryTreeRow(AppCategory.Groups, "Signal groups", "group", "blue", doc.SignalGroups.Count, GroupsExpanded);
        if (GroupsExpanded)
        {
            foreach (var group in doc.SignalGroups)
            {
                TreeRows.Add(new TreeRowViewModel
                {
                    Label = group.Name,
                    Meta = $"{group.Signals.Count} sig",
                    IconKey = "group",
                    IconBrush = UiBrushes.IconGray,
                    Indent = new Thickness(46, 0, 0, 0),
                    Kind = TreeRowKind.SectionLeaf,
                    Category = AppCategory.Groups,
                    Tooltip = $"{group.Name} - {group.Signals.Count} sig"
                });
            }
        }

        AddCategoryTreeRow(AppCategory.ValueTables, "Value tables", "table", "green", doc.ValueTables.Count, ValueTablesExpanded);
        if (ValueTablesExpanded)
        {
            foreach (var table in doc.ValueTables)
            {
                TreeRows.Add(new TreeRowViewModel
                {
                    Label = table.Name,
                    Meta = $"{table.Values.Count} val",
                    IconKey = "table",
                    IconBrush = UiBrushes.IconGray,
                    Indent = new Thickness(46, 0, 0, 0),
                    Kind = TreeRowKind.SectionLeaf,
                    Category = AppCategory.ValueTables,
                    Tooltip = $"{table.Name} - {table.Values.Count} val"
                });
            }
        }

        AddCategoryTreeRow(AppCategory.AttrDefs, "Attribute definitions", "attr", "amber", doc.AttributeDefinitions.Count, AttrDefsExpanded);
        if (AttrDefsExpanded)
        {
            foreach (var def in doc.AttributeDefinitions)
            {
                var obj = DbcAttributeHelper.ObjectTypeToken(def.ObjectType);
                TreeRows.Add(new TreeRowViewModel
                {
                    Label = def.Name,
                    Meta = obj,
                    IconKey = "attr",
                    IconBrush = UiBrushes.IconGray,
                    Indent = new Thickness(46, 0, 0, 0),
                    Kind = TreeRowKind.SectionLeaf,
                    Category = AppCategory.AttrDefs,
                    Tooltip = $"{def.Name} - {obj}"
                });
            }
        }
    }

    private static System.Windows.Media.Brush SuggestionSignalBrush(DbcDocument doc, DbcSignal sig) =>
        SignalColorPalette.BrushOf(doc, sig);

    private void AddCategoryTreeRow(AppCategory category, string title, string icon, string tint, int count, bool expanded, bool expandable = true)
    {
        var sectionKey = category switch
        {
            AppCategory.Nodes => "nodes",
            AppCategory.Messages => "messages",
            AppCategory.Env => "env",
            AppCategory.Groups => "groups",
            AppCategory.ValueTables => "valueTables",
            AppCategory.AttrDefs => "attrDefs",
            _ => null
        };
        TreeRows.Add(new TreeRowViewModel
        {
            Label = title,
            CountText = count.ToString(CultureInfo.InvariantCulture),
            IconKey = icon,
            IconBrush = UiBrushes.CategoryTint(tint),
            Indent = new Thickness(18, 0, 0, 0),
            HasCaret = expandable,
            IsExpanded = expanded,
            Kind = TreeRowKind.Category,
            Category = category,
            IsActive = Category == category,
            SectionKey = sectionKey,
            Tooltip = title
        });
    }

    public void ToggleTreeSection(string? key)
    {
        switch (key)
        {
            case "root": RootExpanded = !RootExpanded; break;
            case "nodes": NodesExpanded = !NodesExpanded; break;
            case "messages": MessagesExpanded = !MessagesExpanded; break;
            case "env": EnvExpanded = !EnvExpanded; break;
            case "groups": GroupsExpanded = !GroupsExpanded; break;
            case "valueTables": ValueTablesExpanded = !ValueTablesExpanded; break;
            case "attrDefs": AttrDefsExpanded = !AttrDefsExpanded; break;
            default: return;
        }

        RebuildTree();
        OnPropertyChanged(nameof(TreeRows));
    }

    public void ToggleTreeMessage(uint id)
    {
        TreeExpandedMessageId = TreeExpandedMessageId == id ? null : id;
        RebuildTree();
    }

    public void ActivateTreeRow(TreeRowViewModel row, bool doubleClick)
    {
        if (RetryDoubleClick(row, doubleClick))
            return;
    }

    private bool RetryDoubleClick(TreeRowViewModel row, bool doubleClick)
    {
        switch (row.Kind)
        {
            case TreeRowKind.NetworkRoot:
            case TreeRowKind.Category:
            case TreeRowKind.SectionLeaf:
                if (!doubleClick)
                    Category = row.Kind == TreeRowKind.NetworkRoot ? AppCategory.Messages : row.Category;
                return true;
            case TreeRowKind.Message:
            {
                var msg = Document.FindMessage(row.MessageId);
                if (msg is null)
                    return true;
                if (doubleClick)
                {
                    SelectMessage(msg.Id, keepSignal: true);
                    Category = AppCategory.MessageSignals;
                    MsgTab = MessageTab.Definition;
                    OpenMessageDialog(msg);
                }
                else
                {
                    SelectMessage(msg.Id, keepSignal: false);
                    Category = AppCategory.MessageSignals;
                }
                return true;
            }
            case TreeRowKind.Signal:
            {
                var msg = Document.FindMessage(row.MessageId);
                var sig = msg?.FindSignal(row.SignalName ?? string.Empty);
                if (msg is null || sig is null)
                    return true;
                if (doubleClick)
                {
                    SelectSignal(msg, sig);
                    Category = AppCategory.MessageSignals;
                    SigTab = SignalTab.Signal;
                    OpenSignalDialog(msg, sig);
                }
                else
                {
                    SelectSignal(msg, sig);
                    Category = AppCategory.MessageSignals;
                }
                return true;
            }
        }

        return false;
    }

    private static Dictionary<uint, Dictionary<string, List<string>>> BuildSignalGroupLookup(DbcDocument doc)
    {
        var lookup = new Dictionary<uint, Dictionary<string, List<string>>>();
        foreach (var group in doc.SignalGroups)
        {
            if (!lookup.TryGetValue(group.MessageId, out var bySig))
                lookup[group.MessageId] = bySig = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var name in group.Signals)
            {
                if (!bySig.TryGetValue(name, out var list))
                    bySig[name] = list = new List<string>();
                list.Add(group.Name);
            }
        }

        return lookup;
    }

    private static IReadOnlyList<string> SignalGroupNames(
        Dictionary<uint, Dictionary<string, List<string>>> lookup,
        DbcMessage msg,
        DbcSignal sig)
    {
        if (lookup.TryGetValue(msg.Id, out var bySig) && bySig.TryGetValue(sig.Name, out var names))
            return names;
        return Array.Empty<string>();
    }

    private void ResetLogs(string actionLabel)
    {
        Log.Clear();
        AddLog("System", $"{actionLabel}: {FileName} (DBC {Document.Version})");
        AddLog("Database", DocumentSummaryLine);
        var summary = ConsistencyChecker.Summarize(Issues);
        var level = summary.Errors > 0 ? "error" : summary.Warnings > 0 ? "warning" : "info";
        AddLog("Check", $"Consistency check: {summary.Errors} error(s), {summary.Warnings} warning(s).", level);
    }

    public void AddLog(string source, string text, string level = "info")
    {
        Log.Add(new LogEntryViewModel
        {
            Time = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            Source = source,
            Text = text,
            Level = level
        });
        while (Log.Count > 300)
            Log.RemoveAt(0);
    }
}
