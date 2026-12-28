using System.Collections.ObjectModel;
using DBC.Parser.Model;

namespace DBC.Parser.Gui.ViewModels;

public sealed class DocumentViewModel : ViewModelBase
{
    private readonly DbcDocument _model;
    private int _baudrate = 500000;
    private int _btr1;
    private int _btr2;

    public DocumentViewModel(DbcDocument model)
    {
        _model = model;

        if (model.BitTiming != null)
        {
            _baudrate = model.BitTiming.Baudrate;
            _btr1 = model.BitTiming.Btr1;
            _btr2 = model.BitTiming.Btr2;
        }

        NewSymbols = new StringListViewModel("命名空间符号 (NS_)", model.NewSymbols);
        NetworkAttributes = new AttributeListViewModel("网络属性 (BA_)", model.Attributes);

        Nodes = new ObservableCollection<NodeViewModel>(
            model.Nodes.Select(node => new NodeViewModel(node)));
        Messages = new ObservableCollection<MessageViewModel>(
            model.Messages.Select(message => new MessageViewModel(message, this)));
        AllSignals = new ObservableCollection<SignalViewModel>();
        ValueTables = new ObservableCollection<ValueTableViewModel>(
            model.ValueTables.Select(table => new ValueTableViewModel(table)));
        EnvironmentVariables = new ObservableCollection<EnvironmentVariableViewModel>(
            model.EnvironmentVariables.Select(environment => new EnvironmentVariableViewModel(environment)));
        AttributeDefinitions = new ObservableCollection<AttributeDefinitionViewModel>(
            model.AttributeDefinitions.Select(definition => new AttributeDefinitionViewModel(definition)));
        SignalGroups = new ObservableCollection<SignalGroupViewModel>(
            model.SignalGroups.Select(group => new SignalGroupViewModel(group)));

        NodePage = new NodePageViewModel(Nodes, AddNode, RemoveNode);
        MessagePage = new MessagePageViewModel(Messages, AddMessage, RemoveMessage);
        ValueTablePage = new ValueTablePageViewModel(ValueTables, AddValueTable, RemoveValueTable);
        EnvironmentPage = new EnvironmentPageViewModel(
            EnvironmentVariables,
            AddEnvironmentVariable,
            RemoveEnvironmentVariable);
        AttributeDefinitionPage = new AttributeDefinitionPageViewModel(
            AttributeDefinitions,
            AddAttributeDefinition,
            RemoveAttributeDefinition);
        SignalGroupPage = new SignalGroupPageViewModel(SignalGroups, AddSignalGroup, RemoveSignalGroup);
        RebuildAllSignals();
    }

    public DbcDocument Model => _model;

    public event EventHandler? StructureChanged;

    public string Title => "DBC 文档";

    public int NodeCount => Nodes.Count;

    public int MessageCount => Messages.Count;

    public int SignalCount => Messages.Sum(message => message.Signals.Count);

    public int ValueTableCount => ValueTables.Count;

    public int EnvironmentCount => EnvironmentVariables.Count;

    public int AttributeDefinitionCount => AttributeDefinitions.Count;

    public int SignalGroupCount => SignalGroups.Count;

    public string FileSummary =>
        $"{MessageCount} 报文 · {SignalCount} 信号 · {NodeCount} 节点";

    public string Version
    {
        get => _model.Version;
        set
        {
            if (_model.Version == value)
                return;
            _model.Version = value;
            OnPropertyChanged();
        }
    }

    public string Comment
    {
        get => _model.Comment ?? string.Empty;
        set
        {
            var comment = value.Length == 0 ? null : value;
            if (_model.Comment == comment)
                return;
            _model.Comment = comment;
            OnPropertyChanged();
        }
    }

    public bool HasBitTiming
    {
        get => _model.BitTiming != null;
        set
        {
            if (value == HasBitTiming)
                return;

            if (value)
                _model.BitTiming = new DbcBitTiming(_baudrate, _btr1, _btr2);
            else
                _model.BitTiming = null;

            OnPropertyChanged();
            OnPropertyChanged(nameof(Baudrate));
            OnPropertyChanged(nameof(Btr1));
            OnPropertyChanged(nameof(Btr2));
        }
    }

    public int Baudrate
    {
        get => _model.BitTiming?.Baudrate ?? _baudrate;
        set
        {
            _baudrate = value;
            if (_model.BitTiming != null)
                _model.BitTiming.Baudrate = value;
            OnPropertyChanged();
        }
    }

    public int Btr1
    {
        get => _model.BitTiming?.Btr1 ?? _btr1;
        set
        {
            _btr1 = value;
            if (_model.BitTiming != null)
                _model.BitTiming.Btr1 = value;
            OnPropertyChanged();
        }
    }

    public int Btr2
    {
        get => _model.BitTiming?.Btr2 ?? _btr2;
        set
        {
            _btr2 = value;
            if (_model.BitTiming != null)
                _model.BitTiming.Btr2 = value;
            OnPropertyChanged();
        }
    }

    public string UnknownStatementsText
    {
        get => string.Join(Environment.NewLine, _model.UnknownStatements);
        set
        {
            var lines = value
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
                .Select(line => line.Trim())
                .Where(line => line.Length > 0)
                .ToList();

            _model.UnknownStatements.Clear();
            _model.UnknownStatements.AddRange(lines);
            OnPropertyChanged();
        }
    }

    public StringListViewModel NewSymbols { get; }

    public AttributeListViewModel NetworkAttributes { get; }

    public ObservableCollection<NodeViewModel> Nodes { get; }

    public ObservableCollection<MessageViewModel> Messages { get; }

    public ObservableCollection<SignalViewModel> AllSignals { get; }

    public int AllSignalCount => AllSignals.Count;

    public ObservableCollection<ValueTableViewModel> ValueTables { get; }

    public ObservableCollection<EnvironmentVariableViewModel> EnvironmentVariables { get; }

    public ObservableCollection<AttributeDefinitionViewModel> AttributeDefinitions { get; }

    public ObservableCollection<SignalGroupViewModel> SignalGroups { get; }

    public NodePageViewModel NodePage { get; }

    public MessagePageViewModel MessagePage { get; }

    public ValueTablePageViewModel ValueTablePage { get; }

    public EnvironmentPageViewModel EnvironmentPage { get; }

    public AttributeDefinitionPageViewModel AttributeDefinitionPage { get; }

    public SignalGroupPageViewModel SignalGroupPage { get; }

    public void NotifyStructureChanged()
    {
        RebuildAllSignals();
        OnPropertyChanged(nameof(AllSignalCount));
        OnPropertyChanged(nameof(NodeCount));
        OnPropertyChanged(nameof(MessageCount));
        OnPropertyChanged(nameof(SignalCount));
        OnPropertyChanged(nameof(ValueTableCount));
        OnPropertyChanged(nameof(EnvironmentCount));
        OnPropertyChanged(nameof(AttributeDefinitionCount));
        OnPropertyChanged(nameof(SignalGroupCount));
        OnPropertyChanged(nameof(FileSummary));
        StructureChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RebuildAllSignals()
    {
        AllSignals.Clear();
        foreach (var message in Messages)
        {
            foreach (var signal in message.Signals)
            {
                signal.OwnerMessage = message;
                signal.RefreshDerivedProperties();
                AllSignals.Add(signal);
            }
        }
    }

    private void AddNode()
    {
        var name = UniqueName("Node", candidate => _model.FindNode(candidate) != null);
        var node = new DbcNode(name);
        _model.Nodes.Add(node);
        Nodes.Add(new NodeViewModel(node));
        NotifyStructureChanged();
    }

    private void RemoveNode(NodeViewModel node)
    {
        _model.Nodes.Remove(node.Model);
        Nodes.Remove(node);
        NotifyStructureChanged();
    }

    private void AddMessage()
    {
        var id = NextMessageId();
        var name = UniqueName("Message", candidate =>
            _model.Messages.Any(message => string.Equals(message.Name, candidate, StringComparison.Ordinal)));
        var sender = Nodes.FirstOrDefault()?.Name ?? "Vector__XXX";
        var message = new DbcMessage(id, name, 8, sender);
        _model.Messages.Add(message);
        Messages.Add(new MessageViewModel(message, this));
        NotifyStructureChanged();
    }

    private void RemoveMessage(MessageViewModel message)
    {
        _model.Messages.Remove(message.Model);
        Messages.Remove(message);
        NotifyStructureChanged();
    }

    private void AddValueTable()
    {
        var name = UniqueName("ValueTable", candidate => _model.FindValueTable(candidate) != null);
        var table = new DbcValueTable(name);
        _model.ValueTables.Add(table);
        ValueTables.Add(new ValueTableViewModel(table));
        NotifyStructureChanged();
    }

    private void RemoveValueTable(ValueTableViewModel table)
    {
        _model.ValueTables.Remove(table.Model);
        ValueTables.Remove(table);
        NotifyStructureChanged();
    }

    private void AddEnvironmentVariable()
    {
        var name = UniqueName("Environment", candidate =>
            _model.FindEnvironmentVariable(candidate) != null);
        var environment = new DbcEnvironmentVariable(name)
        {
            Type = DbcEnvironmentVariableType.Integer,
            Minimum = 0,
            Maximum = 100,
            InitialValue = 0,
            Index = 0,
            Access = DbcAccessType.Unrestricted
        };

        _model.EnvironmentVariables.Add(environment);
        EnvironmentVariables.Add(new EnvironmentVariableViewModel(environment));
        NotifyStructureChanged();
    }

    private void RemoveEnvironmentVariable(EnvironmentVariableViewModel environment)
    {
        _model.EnvironmentVariables.Remove(environment.Model);
        EnvironmentVariables.Remove(environment);
        NotifyStructureChanged();
    }

    private void AddAttributeDefinition()
    {
        var name = UniqueName("Attribute", candidate =>
            _model.FindAttributeDefinition(candidate) != null);
        var definition = new DbcAttributeDefinition(
            name,
            DbcAttributeObjectType.Network,
            DbcAttributeValueType.String);

        _model.AttributeDefinitions.Add(definition);
        AttributeDefinitions.Add(new AttributeDefinitionViewModel(definition));
        NotifyStructureChanged();
    }

    private void RemoveAttributeDefinition(AttributeDefinitionViewModel definition)
    {
        _model.AttributeDefinitions.Remove(definition.Model);
        AttributeDefinitions.Remove(definition);
        NotifyStructureChanged();
    }

    private void AddSignalGroup()
    {
        var name = UniqueName("SignalGroup", candidate =>
            _model.SignalGroups.Any(group => string.Equals(group.Name, candidate, StringComparison.Ordinal)));
        var messageId = Messages.FirstOrDefault()?.Id ?? 0x100;
        var group = new DbcSignalGroup(messageId, name, 1);
        _model.SignalGroups.Add(group);
        SignalGroups.Add(new SignalGroupViewModel(group));
        NotifyStructureChanged();
    }

    private void RemoveSignalGroup(SignalGroupViewModel group)
    {
        _model.SignalGroups.Remove(group.Model);
        SignalGroups.Remove(group);
        NotifyStructureChanged();
    }

    private uint NextMessageId()
    {
        for (uint id = 0x100; id < 0x800; id++)
        {
            if (_model.FindMessage(id) == null)
                return id;
        }

        return (uint)(0x800 + _model.Messages.Count);
    }

    private static string UniqueName(string prefix, Func<string, bool> exists)
    {
        var index = 1;
        string name;
        do
        {
            name = $"{prefix}{index++}";
        }
        while (exists(name));

        return name;
    }
}
