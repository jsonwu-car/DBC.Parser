using DBC.Parser.Model;

namespace DBC.Parser.Gui.ViewModels;

public sealed class ValueTableViewModel : ViewModelBase
{
    private readonly DbcValueTable _model;

    public ValueTableViewModel(DbcValueTable model)
    {
        _model = model;
        Values = new LongTextMapViewModel("值表项 (VAL_TABLE_)", model.Values);
    }

    public DbcValueTable Model => _model;

    public string DisplayName => $"值表: {Name}";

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

    public LongTextMapViewModel Values { get; }
}
