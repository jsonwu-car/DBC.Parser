using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Media;
using DBC.Parser.Gui.Comm;
using DBC.Parser.Gui.Data;
using DBC.Parser.Gui.Data.Enums;
using DBC.Parser.Gui.Data.Validation;
using DBC.Parser.Model;

namespace DBC.Parser.Gui.ViewModels.Dialogs;

public sealed class CommNodeHeaderViewModel
{
    public string IndexText { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string RoleText { get; init; } = string.Empty;
}

public sealed class CommRelationCellViewModel
{
    public string Text { get; init; } = "—";
    public string Tooltip { get; init; } = string.Empty;
    public bool IsTx { get; init; }
    public bool IsRx { get; init; }
    public bool IsNone { get; init; }
}

public sealed class CommRowViewModel
{
    public bool IsSeparator { get; init; }
    public bool IsSignalRow => !IsSeparator;
    public uint? MessageId { get; init; }
    public string? SignalName { get; init; }
    public bool IsSelected { get; init; }
    public string SignalNameText { get; init; } = string.Empty;
    public Brush ColorBrush { get; init; } = UiBrushes.Blue;
    public string MessageName { get; init; } = string.Empty;
    public string LayoutText { get; init; } = string.Empty;
    public string SeparatorName { get; init; } = string.Empty;
    public string SeparatorMeta { get; init; } = string.Empty;
    public IReadOnlyList<CommRelationCellViewModel> Cells { get; init; } = Array.Empty<CommRelationCellViewModel>();
}

public sealed class CommMatrixDialogViewModel : DialogViewModelBase
{
    public CommMatrixDialogViewModel(MainViewModel main) : base(main)
    {
        Rebuild();
    }

    public override DialogKind Kind => DialogKind.CommMatrix;
    public override string Title => $"Communications Matrix - {Main.FileName}";
    public override string Subtitle => "Signals × Network Nodes";
    public override string IconKey => "matrix";
    public override double Width => 1160;
    public override double Height => 690;

    public ObservableCollection<CommNodeHeaderViewModel> NodeHeaders { get; } = new();
    public ObservableCollection<CommRowViewModel> Rows { get; } = new();
    public string MessageCountText => DbcModelHelper.VisibleMessages(Main.Document).Count().ToString(CultureInfo.InvariantCulture);
    public string SignalRowsText { get; private set; } = "0";
    public string NodeCountText => Main.Document.Nodes.Count.ToString(CultureInfo.InvariantCulture);
    public string TxRelationsText { get; private set; } = "0";
    public string RxRelationsText { get; private set; } = "0";
    public string FilterText => string.IsNullOrWhiteSpace(Main.FindQuery) ? "DBC communications matrix" : $"Filter: “{Main.FindQuery}”";
    public bool HasRows => Rows.Count > 0;
    public bool IsEmpty => Rows.Count == 0;

    public override void OnDocumentMutated(MutationKind kind)
    {
        Rebuild();
    }

    private void Rebuild()
    {
        var doc = Main.Document;
        var nodes = doc.Nodes;
        var q = Main.FindQuery.Trim().ToLowerInvariant();
        NodeHeaders.Clear();
        for (var i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            NodeHeaders.Add(new CommNodeHeaderViewModel
            {
                IndexText = i.ToString(CultureInfo.InvariantCulture),
                Name = n.Name,
                RoleText = $"Tx: {DbcModelHelper.NodeTxCount(doc, n.Name)} · Rx: {DbcModelHelper.NodeRxCount(doc, n.Name)}"
            });
        }

        Rows.Clear();
        var signalRows = 0;
        var txRelations = 0;
        var rxRelations = 0;
        bool NodeIsTx(DbcMessage msg, string node) => msg.Sender == node || msg.Transmitters.Contains(node);

        foreach (var msg in DbcModelHelper.VisibleMessages(doc))
        {
            var allNodeNames = nodes.Select(n => n.Name).ToList();
            var matching = msg.Signals.Where(sig => MatchesMatrix(msg, sig, q, allNodeNames)).ToList();
            if (matching.Count == 0)
                continue;
            var frame = DbcModelHelper.MessageFrameType(doc, msg) == "extended" ? "Extended" : "Standard";
            Rows.Add(new CommRowViewModel
            {
                IsSeparator = true,
                MessageId = msg.Id,
                SeparatorName = msg.Name,
                SeparatorMeta = $"[{DbcInputValidator.FormatId(msg.Id)}] · {frame} · DLC {msg.Dlc} · Sender {msg.Sender} · {matching.Count} signals"
            });

            foreach (var sig in matching)
            {
                signalRows++;
                var cells = new List<CommRelationCellViewModel>();
                foreach (var node in nodes)
                {
                    var isTx = NodeIsTx(msg, node.Name);
                    var isRx = sig.Receivers.Contains(node.Name);
                    if (isTx)
                    {
                        txRelations++;
                        cells.Add(new CommRelationCellViewModel
                        {
                            Text = msg.Name,
                            Tooltip = $"{node.Name} transmits {msg.Name}",
                            IsTx = true
                        });
                    }
                    else if (isRx)
                    {
                        rxRelations++;
                        cells.Add(new CommRelationCellViewModel
                        {
                            Text = msg.Name,
                            Tooltip = $"{node.Name} receives {sig.Name}",
                            IsRx = true
                        });
                    }
                    else
                    {
                        cells.Add(new CommRelationCellViewModel { Text = "—", IsNone = true });
                    }
                }

                var selected = Main.SelectedMessage is not null
                               && Main.SelectedMessage.Id == msg.Id
                               && Main.SelectedSignalName == sig.Name;
                Rows.Add(new CommRowViewModel
                {
                    MessageId = msg.Id,
                    SignalName = sig.Name,
                    IsSelected = selected,
                    SignalNameText = sig.Name,
                    ColorBrush = SignalColorPalette.BrushOf(doc, sig),
                    MessageName = msg.Name,
                    LayoutText = $"{sig.StartBit}|{sig.Length}",
                    Cells = cells
                });
            }
        }

        SignalRowsText = signalRows.ToString(CultureInfo.InvariantCulture);
        TxRelationsText = txRelations.ToString(CultureInfo.InvariantCulture);
        RxRelationsText = rxRelations.ToString(CultureInfo.InvariantCulture);
        OnPropertyChanged(nameof(NodeHeaders));
        OnPropertyChanged(nameof(Rows));
        OnPropertyChanged(nameof(SignalRowsText));
        OnPropertyChanged(nameof(TxRelationsText));
        OnPropertyChanged(nameof(RxRelationsText));
        OnPropertyChanged(nameof(FilterText));
        OnPropertyChanged(nameof(MessageCountText));
        OnPropertyChanged(nameof(NodeCountText));
        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(IsEmpty));
    }

    private static bool MatchesMatrix(DbcMessage msg, DbcSignal sig, string query, IReadOnlyList<string> nodeNames)
    {
        if (query.Length == 0)
            return true;
        var parts = new List<string?>
        {
            msg.Name, sig.Name, DbcInputValidator.FormatId(msg.Id), msg.Sender, msg.Comment
        };
        parts.AddRange(nodeNames);
        return DbcModelHelper.MatchesQuery(parts, query);
    }

    public void SelectRow(CommRowViewModel row)
    {
        if (row.IsSeparator || row.MessageId is null || string.IsNullOrEmpty(row.SignalName))
            return;
        var msg = Main.Document.FindMessage(row.MessageId.Value);
        var sig = msg?.FindSignal(row.SignalName);
        if (msg is not null && sig is not null)
            Main.SelectSignal(msg, sig);
    }

    public void OpenRow(CommRowViewModel row)
    {
        if (row.IsSeparator || row.MessageId is null || string.IsNullOrEmpty(row.SignalName))
            return;
        var msg = Main.Document.FindMessage(row.MessageId.Value);
        var sig = msg?.FindSignal(row.SignalName);
        if (msg is not null && sig is not null)
            Main.OpenSignalDialog(msg, sig);
    }
}

public sealed class IssueRowViewModel
{
    public IssueItem Issue { get; init; } = null!;
    public SeverityKind Severity => Issue.Severity;
    public bool IsError => Issue.Severity == SeverityKind.Error;
    public bool IsWarning => Issue.Severity == SeverityKind.Warning;
    public string SeverityText => IsError ? "Error" : "Warning";
    public string SeverityIconKey => IsError ? "error" : "warning";
    public Brush SeverityForeground => UiBrushes.SeverityForeground(Severity);
    public Brush SeverityBackground => UiBrushes.SeverityBackground(Severity);
    public Brush SeverityBorder => UiBrushes.SeverityBorder(Severity);
    public string Code => Issue.Code;
    public string ObjectText => Issue.Object;
    public string MessageText => Issue.Message;
    public string ObjectTooltip => Issue.Object;
    public string MessageTooltip => Issue.Message;
}

public sealed class ConsistencyDialogViewModel : DialogViewModelBase
{
    public ConsistencyDialogViewModel(MainViewModel main) : base(main)
    {
        Rebuild();
    }

    public override DialogKind Kind => DialogKind.Consistency;
    public override string Title => "Consistency Check";
    public override string Subtitle => Main.FileName;
    public override string IconKey => "consistency";
    public override double Width => 940;
    public override double Height => 550;

    public ObservableCollection<IssueRowViewModel> Rows { get; } = new();
    public int Errors => Rows.Count(r => r.IsError);
    public int Warnings => Rows.Count(r => r.IsWarning);
    public string ErrorBadgeText => $"{Errors} Error(s)";
    public string WarningBadgeText => $"{Warnings} Warning(s)";
    public bool HasErrors => Errors > 0;
    public bool HasWarnings => Warnings > 0;
    public bool HasIssues => Rows.Count > 0;
    public bool IsClean => Rows.Count == 0;
    public string HintText => HasIssues ? "Double-click an issue to open the affected object" : "Database is clean";
    public string CleanText => $"All {Main.VisibleMessageCount} messages and {Main.TotalSignalCount} signals are consistent. The check runs automatically on every change.";
    public Brush ErrorBadgeBackground => HasErrors ? UiBrushes.RedBg : UiBrushes.GreenBg;
    public Brush ErrorBadgeBorder => HasErrors ? UiBrushes.RedBorder : UiBrushes.GreenBorder;
    public Brush ErrorBadgeForeground => HasErrors ? UiBrushes.Red : UiBrushes.Green;
    public Brush WarningBadgeBackground => HasWarnings ? UiBrushes.AmberBg : UiBrushes.GrayChipBg;
    public Brush WarningBadgeBorder => HasWarnings ? UiBrushes.AmberBorder : UiBrushes.GrayChipBorder;
    public Brush WarningBadgeForeground => HasWarnings ? UiBrushes.Amber : UiBrushes.Muted;

    public override void OnDocumentMutated(MutationKind kind) => Rebuild();

    private void Rebuild()
    {
        Rows.Clear();
        foreach (var issue in Main.Issues)
            Rows.Add(new IssueRowViewModel { Issue = issue });
        OnPropertyChanged(nameof(Rows));
        OnPropertyChanged(nameof(Errors));
        OnPropertyChanged(nameof(Warnings));
        OnPropertyChanged(nameof(ErrorBadgeText));
        OnPropertyChanged(nameof(WarningBadgeText));
        OnPropertyChanged(nameof(HasErrors));
        OnPropertyChanged(nameof(HasWarnings));
        OnPropertyChanged(nameof(HasIssues));
        OnPropertyChanged(nameof(IsClean));
        OnPropertyChanged(nameof(HintText));
        OnPropertyChanged(nameof(CleanText));
        OnPropertyChanged(nameof(Subtitle));
        OnPropertyChanged(nameof(ErrorBadgeBackground));
        OnPropertyChanged(nameof(ErrorBadgeBorder));
        OnPropertyChanged(nameof(ErrorBadgeForeground));
        OnPropertyChanged(nameof(WarningBadgeBackground));
        OnPropertyChanged(nameof(WarningBadgeBorder));
        OnPropertyChanged(nameof(WarningBadgeForeground));
    }

    public void GotoIssue(IssueRowViewModel row)
    {
        var issue = row.Issue;
        if (issue.MessageId is uint msgId)
        {
            Main.CloseAllDialogs();
            Main.SelectMessage(msgId, signalName: issue.SignalName);
            var msg = Main.Document.FindMessage(msgId);
            if (msg is null)
                return;
            var tab = issue.Code switch
            {
                "BIT_OVERLAP" or "SIGNAL_OUT_OF_RANGE" or "EMPTY_SIGNAL" or "DUP_SIGNAL" => MessageTab.Layout,
                "NO_RECEIVER" => MessageTab.Receivers,
                _ => MessageTab.Definition
            };
            Main.OpenMessageDialog(msg, tab);
            return;
        }

        if (!string.IsNullOrEmpty(issue.Category))
        {
            Main.CloseAllDialogs();
            Main.Category = issue.Category == "groups" ? AppCategory.Groups : AppCategory.Messages;
            return;
        }

        if (!string.IsNullOrEmpty(issue.NodeName))
        {
            Main.CloseAllDialogs();
            Main.Category = AppCategory.Nodes;
        }
    }
}

public sealed class OutputLogDialogViewModel : DialogViewModelBase
{
    public OutputLogDialogViewModel(MainViewModel main) : base(main)
    {
    }

    public override DialogKind Kind => DialogKind.Output;
    public override string Title => "Output Log";
    public override string Subtitle => "Session activity";
    public override string IconKey => "file";
    public override double Width => 900;
    public override double Height => 480;
    public ObservableCollection<LogEntryViewModel> Entries => Main.Log;
    public override void OnDocumentMutated(MutationKind kind) => OnPropertyChanged(nameof(Entries));
}

public sealed class FindResultsDialogViewModel : DialogViewModelBase
{
    public FindResultsDialogViewModel(MainViewModel main) : base(main)
    {
        Rebuild();
    }

    public override DialogKind Kind => DialogKind.FindResults;
    public override string Title => "Find Results";
    public override string Subtitle
    {
        get
        {
            var q = Main.FindQuery.Trim();
            return q.Length == 0 ? "No search term" : $"“{q}”";
        }
    }
    public override string IconKey => "find";
    public override double Width => 880;
    public override double Height => 540;

    public ObservableCollection<FindResultItem> Results { get; } = new();
    public bool HasRows => Results.Count > 0;
    public bool IsEmpty => Results.Count == 0;
    public string SummaryText
    {
        get
        {
            var q = Main.FindQuery.Trim();
            return q.Length == 0 ? "Find across the complete database" : $"Find “{q}” — {Results.Count} match(es)";
        }
    }
    public string HintText => Results.Count > 0 ? "Click a result to open the object" : string.Empty;
    public string EmptyText
    {
        get
        {
            var q = Main.FindQuery.Trim();
            return q.Length == 0
                ? "Type a search term into the Find box (Ctrl+F) and press Enter to search messages, signals, nodes, environment variables, groups, value tables and attribute definitions."
                : $"No matches for “{q}”. Try a message name, signal name, node, ID (0x100), unit or comment.";
        }
    }

    public override void OnDocumentMutated(MutationKind kind) => Rebuild();

    private void Rebuild()
    {
        Results.Clear();
        foreach (var item in FindService.Compute(Main.Document, Main.FindQuery))
            Results.Add(item);
        OnPropertyChanged(nameof(Results));
        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(SummaryText));
        OnPropertyChanged(nameof(HintText));
        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(Subtitle));
    }

    public void GotoResult(FindResultItem item)
    {
        Main.CloseDialog(this);
        if (item.Kind == "Message" && item.MessageId is uint msgId)
        {
            var msg = Main.Document.FindMessage(msgId);
            if (msg is null)
                return;
            Main.SelectMessage(msgId, keepSignal: true);
            Main.OpenMessageDialog(msg, MessageTab.Definition);
        }
        else if (item.Kind == "Signal" && item.MessageId is uint sigMsgId)
        {
            var msg = Main.Document.FindMessage(sigMsgId);
            var sig = msg?.FindSignal(item.SignalName ?? string.Empty);
            if (msg is null || sig is null)
                return;
            Main.SelectSignal(msg, sig);
            Main.OpenSignalDialog(msg, sig);
        }
        else if (item.Category is AppCategory cat)
        {
            Main.Category = cat;
        }
    }
}

public sealed class SettingsDialogViewModel : DialogViewModelBase
{
    public SettingsDialogViewModel(MainViewModel main) : base(main)
    {
    }

    public override DialogKind Kind => DialogKind.Settings;
    public override string Title => "Options - Settings";
    public override string IconKey => "settings";
    public override double Width => 450;
    public override double Height => 340;

    public bool ShowDefaults
    {
        get => Main.ShowDefaults;
        set
        {
            if (Main.ShowDefaults == value)
                return;
            Main.ShowDefaults = value;
            OnPropertyChanged();
        }
    }

    public bool ShowBitNumbers
    {
        get => Main.ShowBitNumbers;
        set
        {
            if (Main.ShowBitNumbers == value)
                return;
            Main.ShowBitNumbers = value;
            OnPropertyChanged();
        }
    }

    public bool ConfirmDelete
    {
        get => Main.ConfirmDelete;
        set
        {
            if (Main.ConfirmDelete == value)
                return;
            Main.ConfirmDelete = value;
            OnPropertyChanged();
        }
    }

    public override void OnDocumentMutated(MutationKind kind)
    {
        if (kind == MutationKind.Options)
        {
            OnPropertyChanged(nameof(ShowDefaults));
            OnPropertyChanged(nameof(ShowBitNumbers));
            OnPropertyChanged(nameof(ConfirmDelete));
        }
    }
}

public sealed class AboutDialogViewModel : DialogViewModelBase
{
    public AboutDialogViewModel(MainViewModel main) : base(main)
    {
    }

    public override DialogKind Kind => DialogKind.About;
    public override string Title => "About DbcStudio";
    public override string IconKey => "about";
    public override double Width => 470;
    public override double Height => 430;

    public string DatabaseName => Main.FileName;
    public string VersionText => $"{Main.Document.Version} · {Main.Document.BitTiming?.Baudrate ?? 0} bit/s";
    public string ContentsText => $"{Main.VisibleMessageCount} messages, {Main.TotalSignalCount} signals, {Main.Document.Nodes.Count} nodes";
    public string NoteText =>
        "A focused WPF-style workspace inspired by Vector CANdb++ Editor: browse in the Overall View, double-click a message, signal or layout to edit it in a dedicated dialog window, and open the Communications Matrix, Consistency Check or Output Log on demand.";

    public override void OnDocumentMutated(MutationKind kind)
    {
        OnPropertyChanged(nameof(DatabaseName));
        OnPropertyChanged(nameof(VersionText));
        OnPropertyChanged(nameof(ContentsText));
    }
}

public sealed class HelpDialogViewModel : DialogViewModelBase
{
    public HelpDialogViewModel(MainViewModel main) : base(main)
    {
    }

    public override DialogKind Kind => DialogKind.Help;
    public override string Title => "DbcStudio Help";
    public override string IconKey => "help";
    public override double Width => 560;
    public override double Height => 480;
}
