using System.Collections.ObjectModel;
using System.Windows.Input;
using DBC.Parser.Gui.Infrastructure;
using DBC.Parser.Model;

namespace DBC.Parser.Gui.ViewModels;

public sealed class MessageViewModel : ViewModelBase
{
    private readonly DbcMessage _model;
    private readonly DocumentViewModel _owner;
    private SignalViewModel? _selectedSignal;

    public MessageViewModel(DbcMessage model, DocumentViewModel owner)
    {
        _model = model;
        _owner = owner;
        Signals = new ObservableCollection<SignalViewModel>();
        for (var index = 0; index < model.Signals.Count; index++)
        {
            Signals.Add(new SignalViewModel(model.Signals[index])
            {
                OwnerMessage = this,
                AccentBrush = SignalPalette.BrushAt(index)
            });
        }

        Transmitters = new StringListViewModel("多发送节点 (BO_TX_BU_)", model.Transmitters);
        Attributes = new AttributeListViewModel("报文属性 (BA_)", model.Attributes);
        AddSignalCommand = new RelayCommand(AddSignal);
        RemoveSignalCommand = new RelayCommand(RemoveSignal, () => SelectedSignal != null);
        SelectSignalCommand = new RelayCommand<SignalViewModel>(signal => SelectedSignal = signal);
        Signals.CollectionChanged += (_, _) => OnPropertyChanged(nameof(SignalCount));
    }

    public DbcMessage Model => _model;

    public DocumentViewModel Document => _owner;

    public string DisplayName => $"报文: {Name} [0x{Id:X}]";

    public string Subtitle => $"{Name} · {Dlc} 字节 · {SignalCount} 个信号";

    public int SignalCount => Signals.Count;

    public uint Id
    {
        get => _model.Id;
        set
        {
            if (_model.Id == value)
                return;
            _model.Id = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IdHex));
            OnPropertyChanged(nameof(IdDecimal));
            OnPropertyChanged(nameof(DisplayName));
            OnPropertyChanged(nameof(Subtitle));
        }
    }

    public string IdHex => $"0x{_model.Id:X8}";

    public string IdDecimal => _model.Id.ToString();

    public string Name
    {
        get => _model.Name;
        set
        {
            if (_model.Name == value)
                return;
            _model.Name = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DisplayName));
            OnPropertyChanged(nameof(Subtitle));
        }
    }

    public int Dlc
    {
        get => _model.Dlc;
        set
        {
            if (_model.Dlc == value)
                return;
            _model.Dlc = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Subtitle));
        }
    }

    public string Sender
    {
        get => _model.Sender;
        set
        {
            if (_model.Sender == value)
                return;
            _model.Sender = value;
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

    public ObservableCollection<SignalViewModel> Signals { get; }

    public SignalViewModel? SelectedSignal
    {
        get => _selectedSignal;
        set
        {
            var previous = _selectedSignal;
            if (!Set(ref _selectedSignal, value))
                return;

            if (previous != null)
                previous.IsSelected = false;
            if (value != null)
                value.IsSelected = true;

            ((RelayCommand)RemoveSignalCommand).RaiseCanExecuteChanged();
        }
    }

    public StringListViewModel Transmitters { get; }

    public AttributeListViewModel Attributes { get; }

    public ICommand AddSignalCommand { get; }

    public ICommand RemoveSignalCommand { get; }

    public ICommand SelectSignalCommand { get; }

    private void AddSignal()
    {
        var index = 1;
        string name;
        do
        {
            name = $"Signal{index++}";
        }
        while (_model.FindSignal(name) != null);

        var signal = new DbcSignal(name)
        {
            StartBit = 0,
            Length = 8
        };

        _model.AddSignal(signal);
        var viewModel = new SignalViewModel(signal)
        {
            OwnerMessage = this,
            AccentBrush = SignalPalette.BrushAt(Signals.Count)
        };
        Signals.Add(viewModel);
        SelectedSignal = viewModel;
        _owner.NotifyStructureChanged();
    }

    private void RemoveSignal()
    {
        if (SelectedSignal == null)
            return;

        _model.Signals.Remove(SelectedSignal.Model);
        Signals.Remove(SelectedSignal);
        SelectedSignal = null;
        _owner.NotifyStructureChanged();
    }
}
