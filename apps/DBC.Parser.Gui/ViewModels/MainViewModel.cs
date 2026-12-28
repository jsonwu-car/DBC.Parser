using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using DBC.Parser.Gui.Infrastructure;
using DBC.Parser.Model;
using DBC.Parser.Parsing;
using DBC.Parser.Validation;
using Microsoft.Win32;

namespace DBC.Parser.Gui.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private static readonly Brush HealthyBrush = CreateBrush("#16A34A");
    private static readonly Brush WarningStateBrush = CreateBrush("#D97706");
    private static readonly Brush ErrorStateBrush = CreateBrush("#DC2626");

    private DocumentViewModel? _document;
    private object? _selectedPayload;
    private string? _currentFilePath;
    private string _statusText = "就绪";
    private string _searchText = string.Empty;
    private string _messageFilter = string.Empty;
    private string _signalFilter = string.Empty;
    private IEntityPage? _currentContext;
    private DocumentContextViewModel? _documentContext;
    private AllSignalsContextViewModel? _allSignalsContext;
    private int _outputTabIndex;
    private IReadOnlyList<DbcDiagnostic> _diagnostics = Array.Empty<DbcDiagnostic>();

    public MainViewModel()
    {
        OpenCommand = new RelayCommand(Open);
        SaveCommand = new RelayCommand(Save);
        SaveAsCommand = new RelayCommand(SaveAs);
        NewCommand = new RelayCommand(NewDocument);
        RefreshCommand = new RelayCommand(RefreshNavigation);
        ShowDiagnosticsCommand = new RelayCommand(ShowDiagnostics);
        ClearSearchCommand = new RelayCommand(() => SearchText = string.Empty);
        ClearMessageFilterCommand = new RelayCommand(() => MessageFilter = string.Empty);
        ClearSignalFilterCommand = new RelayCommand(() => SignalFilter = string.Empty);
        OpenSignalCommand = new RelayCommand<SignalViewModel>(OpenSignal);
        AboutCommand = new RelayCommand(ShowAbout);
        ExitCommand = new RelayCommand(() => Application.Current.Shutdown());

        NewDocument();
    }

    public DocumentViewModel? Document
    {
        get => _document;
        private set
        {
            if (Set(ref _document, value))
            {
                OnPropertyChanged(nameof(WindowTitle));
                OnPropertyChanged(nameof(DocumentTitle));
                OnPropertyChanged(nameof(DocumentSubtitle));
                RaiseStatistics();
            }
        }
    }

    public ObservableCollection<TreeItemViewModel> Navigation { get; } = new();

    public ObservableCollection<string> OutputLog { get; } = new();

    public object? SelectedPayload
    {
        get => _selectedPayload;
        private set => Set(ref _selectedPayload, value);
    }

    public string? CurrentFilePath
    {
        get => _currentFilePath;
        private set
        {
            if (Set(ref _currentFilePath, value))
            {
                OnPropertyChanged(nameof(WindowTitle));
                OnPropertyChanged(nameof(DocumentTitle));
                OnPropertyChanged(nameof(DocumentSubtitle));
                OnPropertyChanged(nameof(FilePathDisplay));
            }
        }
    }

    public string WindowTitle => string.IsNullOrEmpty(CurrentFilePath)
        ? "DBC Studio — 未命名"
        : $"DBC Studio — {Path.GetFileName(CurrentFilePath)}";

    public string DocumentTitle => string.IsNullOrEmpty(CurrentFilePath)
        ? "未命名 DBC"
        : Path.GetFileNameWithoutExtension(CurrentFilePath);

    public string FilePathDisplay => string.IsNullOrEmpty(CurrentFilePath)
        ? "尚未关联磁盘文件"
        : CurrentFilePath;

    public string DocumentSubtitle => Document?.FileSummary ?? "无活动文档";

    public string StatusText
    {
        get => _statusText;
        private set => Set(ref _statusText, value);
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (!Set(ref _searchText, value))
                return;

            foreach (var item in Navigation)
                item.ApplyFilter(value);
        }
    }

    public IEntityPage? CurrentContext => _currentContext;

    public object? CurrentItem => _currentContext switch
    {
        MessageSignalContextViewModel messageContext =>
            messageContext.SelectedItem is { } selected ? selected : messageContext.Message,
        _ => _currentContext?.SelectedItem
    };

    public string CurrentItemTitle => CurrentItem switch
    {
        MessageViewModel message => $"报文 · {message.Name}",
        SignalViewModel signal => $"信号 · {signal.Name}",
        NodeViewModel node => $"节点 · {node.Name}",
        ValueTableViewModel table => $"值表 · {table.Name}",
        EnvironmentVariableViewModel environment => $"环境变量 · {environment.Name}",
        AttributeDefinitionViewModel definition => $"属性定义 · {definition.Name}",
        SignalGroupViewModel group => $"信号组 · {group.Name}",
        AttributeViewModel attribute => $"网络属性 · {attribute.Name}",
        DocumentViewModel => "数据库设置",
        _ => "属性"
    };

    public string CurrentItemSubtitle => CurrentItem switch
    {
        MessageViewModel message => $"{message.IdHex} · DLC {message.Dlc} · 发送节点 {message.Sender}",
        SignalViewModel signal => $"{signal.MessageName} {signal.MessageIdHex} · {signal.LayoutSummary}",
        NodeViewModel node => node.Comment,
        ValueTableViewModel table => $"{table.Values.Count} 个枚举条目",
        EnvironmentVariableViewModel environment => $"{environment.Minimum} … {environment.Maximum} {environment.Unit}",
        AttributeDefinitionViewModel definition => $"{definition.ObjectType} · {definition.ValueType}",
        SignalGroupViewModel group => $"报文 {group.MessageId} · 重复 {group.Repetitions}",
        AttributeViewModel attribute => attribute.Value,
        DocumentViewModel document => $"版本 {document.Version} · {document.FileSummary}",
        _ => string.Empty
    };

    public string ContextTitle => _currentContext?.Title ?? string.Empty;

    public string ContextDescription => _currentContext?.Description ?? string.Empty;

    public ICommand? ContextAddCommand => _currentContext?.AddCommand;

    public ICommand? ContextRemoveCommand => _currentContext?.RemoveCommand;

    public bool ShowContextCommands =>
        _currentContext?.AddCommand != null || _currentContext?.RemoveCommand != null;

    public bool ShowContextFilter =>
        _currentContext is MessagePageViewModel or AllSignalsContextViewModel;

    public string ContextFilter
    {
        get => _currentContext switch
        {
            MessagePageViewModel => MessageFilter,
            AllSignalsContextViewModel => SignalFilter,
            _ => string.Empty
        };
        set
        {
            if (_currentContext is MessagePageViewModel)
                MessageFilter = value;
            else if (_currentContext is AllSignalsContextViewModel)
                SignalFilter = value;
        }
    }

    public string ContextCountText
    {
        get
        {
            var context = _currentContext;
            if (context == null)
                return string.Empty;

            return context switch
            {
                MessagePageViewModel =>
                    $"{GetViewCount(Document?.Messages)} / {Document?.MessageCount ?? 0} 条报文",
                MessageSignalContextViewModel messageContext =>
                    $"{messageContext.Items.Count} 个信号",
                AllSignalsContextViewModel =>
                    $"{GetViewCount(Document?.AllSignals)} / {Document?.AllSignalCount ?? 0} 个信号",
                DocumentContextViewModel =>
                    $"{Document?.NodeCount ?? 0} 节点 · {Document?.MessageCount ?? 0} 报文 · {Document?.SignalCount ?? 0} 信号",
                _ => $"{context.Items.Cast<object>().Count()} 项"
            };
        }
    }

    public int OutputTabIndex
    {
        get => _outputTabIndex;
        set => Set(ref _outputTabIndex, value);
    }

    public string MessageFilter
    {
        get => _messageFilter;
        set
        {
            if (!Set(ref _messageFilter, value))
                return;

            RefreshMessageView();
            OnPropertyChanged(nameof(MessageFilterSummary));
            OnPropertyChanged(nameof(ContextFilter));
            OnPropertyChanged(nameof(ContextCountText));
        }
    }

    public string SignalFilter
    {
        get => _signalFilter;
        set
        {
            if (!Set(ref _signalFilter, value))
                return;

            RefreshSignalView();
            OnPropertyChanged(nameof(SignalFilterSummary));
            OnPropertyChanged(nameof(ContextFilter));
            OnPropertyChanged(nameof(ContextCountText));
        }
    }

    public string MessageFilterSummary =>
        $"{GetViewCount(Document?.Messages)} / {Document?.MessageCount ?? 0} 条报文";

    public string SignalFilterSummary =>
        $"{GetViewCount(Document?.AllSignals)} / {Document?.AllSignalCount ?? 0} 个信号";

    public IReadOnlyList<DbcDiagnostic> Diagnostics => _diagnostics;

    public int NodeCount => Document?.NodeCount ?? 0;

    public int MessageCount => Document?.MessageCount ?? 0;

    public int SignalCount => Document?.SignalCount ?? 0;

    public int ValueTableCount => Document?.ValueTableCount ?? 0;

    public int EnvironmentCount => Document?.EnvironmentCount ?? 0;

    public int AttributeDefinitionCount => Document?.AttributeDefinitionCount ?? 0;

    public int SignalGroupCount => Document?.SignalGroupCount ?? 0;

    public string DiagnosticsSummary
    {
        get
        {
            if (_diagnostics.Count == 0)
                return "解析正常";

            var errors = _diagnostics.Count(item => item.Level == DbcDiagnosticLevel.Error);
            var warnings = _diagnostics.Count(item => item.Level == DbcDiagnosticLevel.Warning);
            return $"{errors} 错误 · {warnings} 警告";
        }
    }

    public Brush DiagnosticsBrush
    {
        get
        {
            if (_diagnostics.Any(item => item.Level == DbcDiagnosticLevel.Error))
                return ErrorStateBrush;
            if (_diagnostics.Any(item => item.Level == DbcDiagnosticLevel.Warning))
                return WarningStateBrush;
            return HealthyBrush;
        }
    }

    public ICommand OpenCommand { get; }

    public ICommand SaveCommand { get; }

    public ICommand SaveAsCommand { get; }

    public ICommand NewCommand { get; }

    public ICommand RefreshCommand { get; }

    public ICommand ShowDiagnosticsCommand { get; }

    public ICommand ClearSearchCommand { get; }

    public ICommand ClearMessageFilterCommand { get; }

    public ICommand ClearSignalFilterCommand { get; }

    public ICommand OpenSignalCommand { get; }

    public ICommand AboutCommand { get; }

    public ICommand ExitCommand { get; }

    public void Select(TreeItemViewModel item)
    {
        SelectedPayload = item.Payload;
        if (Document == null)
            return;

        switch (item.Payload)
        {
            case DocumentViewModel:
                _documentContext ??= new DocumentContextViewModel(Document);
                SetContext(_documentContext);
                break;
            case MessagePageViewModel:
                SetContext(Document.MessagePage);
                break;
            case MessageViewModel message:
                SetContext(CreateMessageContext(message));
                break;
            case SignalViewModel signal:
                var signalsContext = _allSignalsContext ??= new AllSignalsContextViewModel(Document.AllSignals);
                SetContext(signalsContext);
                signalsContext.SelectedItem = signal;
                break;
            case AllSignalsContextViewModel signals:
                SetContext(signals);
                break;
            case NodePageViewModel:
                SetContext(Document.NodePage);
                break;
            case NodeViewModel node:
                SetContext(Document.NodePage);
                Document.NodePage.SelectedItem = node;
                break;
            case ValueTablePageViewModel:
                SetContext(Document.ValueTablePage);
                break;
            case ValueTableViewModel table:
                SetContext(Document.ValueTablePage);
                Document.ValueTablePage.SelectedItem = table;
                break;
            case EnvironmentPageViewModel:
                SetContext(Document.EnvironmentPage);
                break;
            case EnvironmentVariableViewModel environment:
                SetContext(Document.EnvironmentPage);
                Document.EnvironmentPage.SelectedItem = environment;
                break;
            case AttributeDefinitionPageViewModel:
                SetContext(Document.AttributeDefinitionPage);
                break;
            case AttributeListViewModel attributes:
                SetContext(attributes);
                break;
            case AttributeDefinitionViewModel definition:
                SetContext(Document.AttributeDefinitionPage);
                Document.AttributeDefinitionPage.SelectedItem = definition;
                break;
            case SignalGroupPageViewModel:
                SetContext(Document.SignalGroupPage);
                break;
            case SignalGroupViewModel group:
                SetContext(Document.SignalGroupPage);
                Document.SignalGroupPage.SelectedItem = group;
                break;
            default:
                SetContext(Document.MessagePage);
                break;
        }
    }

    private void OpenSignal(SignalViewModel? signal)
    {
        if (signal == null || Document == null)
            return;

        var owner = Document.Messages.FirstOrDefault(message => message.Signals.Contains(signal));
        if (owner == null)
            return;

        var context = CreateMessageContext(owner);
        SetContext(context);
        context.SelectedItem = signal;
    }

    private static MessageSignalContextViewModel CreateMessageContext(MessageViewModel message)
    {
        MessageSignalContextViewModel? context = null;
        context = new MessageSignalContextViewModel(
            message,
            () =>
            {
                message.AddSignalCommand.Execute(null);
                if (context != null)
                    context.SelectedItem = message.SelectedSignal;
            },
            selected =>
            {
                message.SelectedSignal = selected;
                message.RemoveSignalCommand.Execute(null);
            });
        return context;
    }

    private void SetContext(IEntityPage? context)
    {
        if (ReferenceEquals(_currentContext, context))
        {
            OnPropertyChanged(nameof(CurrentItem));
            OnPropertyChanged(nameof(ContextCountText));
            return;
        }

        if (_currentContext != null)
            _currentContext.PropertyChanged -= OnContextPropertyChanged;

        _currentContext = context;

        if (context != null)
        {
            context.PropertyChanged += OnContextPropertyChanged;
            if (context.SelectedItem == null && context is not MessageSignalContextViewModel)
            {
                var first = context.Items.Cast<object?>().FirstOrDefault();
                if (first != null)
                    context.SelectedItem = first;
            }
        }

        OnPropertyChanged(nameof(CurrentContext));
        OnPropertyChanged(nameof(CurrentItem));
        OnPropertyChanged(nameof(CurrentItemTitle));
        OnPropertyChanged(nameof(CurrentItemSubtitle));
        OnPropertyChanged(nameof(ContextTitle));
        OnPropertyChanged(nameof(ContextDescription));
        OnPropertyChanged(nameof(ContextAddCommand));
        OnPropertyChanged(nameof(ContextRemoveCommand));
        OnPropertyChanged(nameof(ShowContextCommands));
        OnPropertyChanged(nameof(ShowContextFilter));
        OnPropertyChanged(nameof(ContextFilter));
        OnPropertyChanged(nameof(ContextCountText));
    }

    private void OnContextPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(IEntityPage.SelectedItem):
                OnPropertyChanged(nameof(CurrentItem));
                OnPropertyChanged(nameof(CurrentItemTitle));
                OnPropertyChanged(nameof(CurrentItemSubtitle));
                break;
            case "Count":
                OnPropertyChanged(nameof(ContextCountText));
                break;
        }
    }

    private void NewDocument()
    {
        var document = new DbcDocument { Version = "1.0" };
        _diagnostics = Array.Empty<DbcDiagnostic>();
        SetDocument(document, null);
        AddOutput("新建数据库");
    }

    private void Open()
    {
        var dialog = new OpenFileDialog
        {
            Title = "打开 DBC 文件",
            Filter = "DBC 文件 (*.dbc)|*.dbc|所有文件 (*.*)|*.*"
        };

        if (dialog.ShowDialog() == true)
            OpenPath(dialog.FileName);
    }

    public void OpenPath(string path)
    {
        try
        {
            var result = DbcFile.Load(path);
            _diagnostics = result.Diagnostics;
            SearchText = string.Empty;
            SetDocument(result.Document, path);

            AddOutput($"已打开: {path}");
            AddOutput($"解析完成: {result.Document.Messages.Count} 报文 · {result.Document.SignalCount} 信号 · {result.Diagnostics.Count} 条诊断");
            if (result.Diagnostics.Count > 0)
                OutputTabIndex = 1;

            if (result.HasErrors)
            {
                MessageBox.Show(
                    BuildDiagnosticsText(),
                    "导入完成，但存在解析错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            else if (result.HasWarnings)
            {
                MessageBox.Show(
                    BuildDiagnosticsText(),
                    "导入完成，但存在解析警告",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }
        catch (Exception exception)
        {
            AddOutput($"打开失败: {exception.Message}");
            MessageBox.Show(exception.Message, "打开失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Save()
    {
        if (string.IsNullOrEmpty(CurrentFilePath))
        {
            SaveAs();
            return;
        }

        SaveTo(CurrentFilePath);
    }

    private void SaveAs()
    {
        var dialog = new SaveFileDialog
        {
            Title = "另存为 DBC 文件",
            Filter = "DBC 文件 (*.dbc)|*.dbc|所有文件 (*.*)|*.*",
            DefaultExt = ".dbc",
            FileName = string.IsNullOrEmpty(CurrentFilePath)
                ? "database.dbc"
                : Path.GetFileName(CurrentFilePath)
        };

        if (dialog.ShowDialog() != true)
            return;

        SaveTo(dialog.FileName);
    }

    private void SaveTo(string path)
    {
        if (Document == null)
            return;

        var issues = new DbcValidator().Validate(Document.Model);
        var errors = issues.Where(issue => issue.Level == DbcIssueLevel.Error).ToList();
        if (errors.Count > 0)
        {
            var text = string.Join(Environment.NewLine, errors.Select(issue => issue.ToString()));
            var answer = MessageBox.Show(
                $"校验发现 {errors.Count} 个错误：{Environment.NewLine}{Environment.NewLine}{text}" +
                $"{Environment.NewLine}{Environment.NewLine}仍要保存吗？",
                "校验失败",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (answer != MessageBoxResult.Yes)
                return;
        }

        try
        {
            DbcFile.Save(Document.Model, path);
            CurrentFilePath = path;
            StatusText = $"已保存: {path}";
            AddOutput($"已保存: {path}");
        }
        catch (Exception exception)
        {
            AddOutput($"保存失败: {exception.Message}");
            MessageBox.Show(exception.Message, "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SetDocument(DbcDocument document, string? path)
    {
        if (Document != null)
            Document.StructureChanged -= OnStructureChanged;

        Document = new DocumentViewModel(document);
        Document.StructureChanged += OnStructureChanged;
        CurrentFilePath = path;
        _documentContext = null;
        _allSignalsContext = null;

        OnPropertyChanged(nameof(DiagnosticsSummary));
        OnPropertyChanged(nameof(DiagnosticsBrush));
        OnPropertyChanged(nameof(Diagnostics));
        RefreshNavigation();
        ConfigureViews();

        Document.MessagePage.SelectedItem = Document.Messages.FirstOrDefault();
        SetContext(Document.MessagePage);
        SelectedPayload = Document;
        UpdateStatus();
    }

    private void OnStructureChanged(object? sender, EventArgs e)
    {
        RefreshNavigation();
        ConfigureViews();
        OnPropertyChanged(nameof(ContextCountText));
    }

    private void RefreshNavigation()
    {
        if (Document == null)
            return;

        var previousPayload = SelectedPayload;
        Navigation.Clear();
        Navigation.Add(new TreeItemViewModel("Network · 网络", Document, true));

        AddCategory(
            "Network nodes · 网络节点",
            Document.NodePage,
            Document.Nodes.Select(node => new TreeItemViewModel(node.DisplayName, node)),
            expanded: true);

        var messageCategory = new TreeItemViewModel("Messages · 报文", Document.MessagePage, true);
        foreach (var message in Document.Messages)
            messageCategory.Children.Add(new TreeItemViewModel(message.DisplayName, message));

        Navigation.Add(messageCategory);

        var allSignalsContext = _allSignalsContext ??= new AllSignalsContextViewModel(Document.AllSignals);
        var signalCategory = new TreeItemViewModel("Signals · 信号", allSignalsContext, isExpanded: false);
        foreach (var signal in Document.AllSignals)
            signalCategory.Children.Add(new TreeItemViewModel(signal.DisplayName, signal));

        Navigation.Add(signalCategory);

        AddCategory(
            "Value Tables · 值表",
            Document.ValueTablePage,
            Document.ValueTables.Select(table => new TreeItemViewModel(table.DisplayName, table)));

        AddCategory(
            "Environment Variables · 环境变量",
            Document.EnvironmentPage,
            Document.EnvironmentVariables.Select(environment =>
                new TreeItemViewModel(environment.DisplayName, environment)));

        AddCategory(
            "Attribute Definitions · 属性定义",
            Document.AttributeDefinitionPage,
            Document.AttributeDefinitions.Select(definition =>
                new TreeItemViewModel(definition.DisplayName, definition)));

        Navigation.Add(new TreeItemViewModel("Network Attributes · 网络属性", Document.NetworkAttributes));

        AddCategory(
            "Signal Groups · 信号组",
            Document.SignalGroupPage,
            Document.SignalGroups.Select(group => new TreeItemViewModel(group.DisplayName, group)));

        var match = FindNode(Navigation, previousPayload);
        if (match != null)
        {
            match.IsSelected = true;
            SelectedPayload = previousPayload;
        }
        else
        {
            SelectedPayload = Document;
            SetContext(Document.MessagePage);
        }

        foreach (var item in Navigation)
            item.ApplyFilter(SearchText);

        RaiseStatistics();
        UpdateStatus();
    }

    private void AddCategory(string title, object page, IEnumerable<TreeItemViewModel> children, bool expanded = false)
    {
        var category = new TreeItemViewModel(title, page, expanded);
        foreach (var child in children)
            category.Children.Add(child);
        Navigation.Add(category);
    }

    private static TreeItemViewModel? FindNode(IEnumerable<TreeItemViewModel> nodes, object? payload)
    {
        if (payload == null)
            return null;

        foreach (var node in nodes)
        {
            if (ReferenceEquals(node.Payload, payload))
                return node;

            var match = FindNode(node.Children, payload);
            if (match != null)
                return match;
        }

        return null;
    }

    private void ConfigureViews()
    {
        if (Document == null)
            return;

        var messageView = CollectionViewSource.GetDefaultView(Document.Messages);
        messageView.Filter = item => item is MessageViewModel message && MatchesMessage(message);
        messageView.Refresh();

        var signalView = CollectionViewSource.GetDefaultView(Document.AllSignals);
        signalView.Filter = item => item is SignalViewModel signal && MatchesSignal(signal);
        signalView.Refresh();

        OnPropertyChanged(nameof(MessageFilterSummary));
        OnPropertyChanged(nameof(SignalFilterSummary));
        OnPropertyChanged(nameof(ContextCountText));
    }

    private void RefreshMessageView()
    {
        if (Document == null)
            return;

        var view = CollectionViewSource.GetDefaultView(Document.Messages);
        view.Filter = item => item is MessageViewModel message && MatchesMessage(message);
        view.Refresh();
    }

    private void RefreshSignalView()
    {
        if (Document == null)
            return;

        var view = CollectionViewSource.GetDefaultView(Document.AllSignals);
        view.Filter = item => item is SignalViewModel signal && MatchesSignal(signal);
        view.Refresh();
    }

    private bool MatchesMessage(MessageViewModel message)
    {
        if (string.IsNullOrWhiteSpace(MessageFilter))
            return true;

        var filter = MessageFilter.Trim();
        return Contains(message.Name, filter)
               || Contains(message.IdHex, filter)
               || Contains(message.IdDecimal, filter)
               || Contains(message.Sender, filter)
               || Contains(message.Comment, filter);
    }

    private bool MatchesSignal(SignalViewModel signal)
    {
        if (string.IsNullOrWhiteSpace(SignalFilter))
            return true;

        var filter = SignalFilter.Trim();
        return Contains(signal.Name, filter)
               || Contains(signal.MessageName, filter)
               || Contains(signal.MessageIdHex, filter)
               || Contains(signal.Unit, filter)
               || Contains(signal.Comment, filter);
    }

    private static bool Contains(string? value, string filter) =>
        !string.IsNullOrEmpty(value) && value.Contains(filter, StringComparison.OrdinalIgnoreCase);

    private static int GetViewCount(System.Collections.IEnumerable? source)
    {
        if (source == null)
            return 0;

        var view = CollectionViewSource.GetDefaultView(source);
        return view.Cast<object>().Count();
    }

    private void UpdateStatus()
    {
        if (Document == null)
        {
            StatusText = "无文档";
            return;
        }

        StatusText =
            $"节点 {Document.NodeCount} · 报文 {Document.MessageCount} · 信号 {Document.SignalCount} · " +
            $"值表 {Document.ValueTableCount} · 环境变量 {Document.EnvironmentCount} · " +
            $"属性定义 {Document.AttributeDefinitionCount} · 信号组 {Document.SignalGroupCount}";
    }

    private void RaiseStatistics()
    {
        OnPropertyChanged(nameof(NodeCount));
        OnPropertyChanged(nameof(MessageCount));
        OnPropertyChanged(nameof(SignalCount));
        OnPropertyChanged(nameof(ValueTableCount));
        OnPropertyChanged(nameof(EnvironmentCount));
        OnPropertyChanged(nameof(AttributeDefinitionCount));
        OnPropertyChanged(nameof(SignalGroupCount));
        OnPropertyChanged(nameof(DocumentSubtitle));
    }

    private void ShowDiagnostics()
    {
        OutputTabIndex = 1;
        if (_diagnostics.Count == 0)
            AddOutput("没有解析诊断信息。");
    }

    private void ShowAbout()
    {
        MessageBox.Show(
            "DBC Studio\nCAN 数据库（DBC）浏览与编辑工具\n\n" +
            "支持节点、报文、信号、值表、环境变量、属性定义与信号组，" +
            "并提供信号位布局可视化。",
            "关于 DBC Studio",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void AddOutput(string message)
    {
        OutputLog.Add($"[{DateTime.Now:HH:mm:ss}] {message}");
        while (OutputLog.Count > 500)
            OutputLog.RemoveAt(0);
    }

    private string BuildDiagnosticsText()
    {
        const int maxLines = 60;
        var lines = _diagnostics.Take(maxLines).Select(item => item.ToString()).ToList();
        if (_diagnostics.Count > maxLines)
            lines.Add($"... 共 {_diagnostics.Count} 条，仅显示前 {maxLines} 条。");
        return string.Join(Environment.NewLine, lines);
    }

    private static Brush CreateBrush(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }
}
