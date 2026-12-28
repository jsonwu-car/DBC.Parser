using DBC.Parser.Model;

namespace DBC.Parser.Gui.ViewModels;

public sealed class SignalGroupViewModel : ViewModelBase
{
    private readonly DbcSignalGroup _model;

    public SignalGroupViewModel(DbcSignalGroup model)
    {
        _model = model;
        Signals = new StringListViewModel("组成员信号", model.Signals);
    }

    public DbcSignalGroup Model => _model;

    public string DisplayName => $"信号组: {Name}";

    public string MessageIdHex => $"0x{_model.MessageId:X}";

    public string SignalSummary =>
        Signals.Items.Count == 0 ? "—" : string.Join(", ", Signals.Items);

    public uint MessageId
    {
        get => _model.MessageId;
        set
        {
            if (_model.MessageId == value)
                return;
            _model.MessageId = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(MessageIdHex));
        }
    }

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
        }
    }

    public int Repetitions
    {
        get => _model.Repetitions;
        set
        {
            if (_model.Repetitions == value)
                return;
            _model.Repetitions = value;
            OnPropertyChanged();
        }
    }

    public StringListViewModel Signals { get; }
}
