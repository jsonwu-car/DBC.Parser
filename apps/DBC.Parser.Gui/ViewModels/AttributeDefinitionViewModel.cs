using DBC.Parser.Model;

namespace DBC.Parser.Gui.ViewModels;

public sealed class AttributeDefinitionViewModel : ViewModelBase
{
    private readonly DbcAttributeDefinition _model;

    public AttributeDefinitionViewModel(DbcAttributeDefinition model)
    {
        _model = model;
        EnumValues = new StringListViewModel("枚举候选值", model.EnumValues);
    }

    public DbcAttributeDefinition Model => _model;

    public string DisplayName => $"属性定义: {Name}";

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

    public DbcAttributeObjectType ObjectType
    {
        get => _model.ObjectType;
        set
        {
            if (_model.ObjectType == value)
                return;
            _model.ObjectType = value;
            OnPropertyChanged();
        }
    }

    public DbcAttributeValueType ValueType
    {
        get => _model.ValueType;
        set
        {
            if (_model.ValueType == value)
                return;
            _model.ValueType = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShowEnumValues));
        }
    }

    public bool ShowEnumValues => _model.ValueType == DbcAttributeValueType.Enum;

    public bool IsRelative
    {
        get => _model.IsRelative;
        set
        {
            if (_model.IsRelative == value)
                return;
            _model.IsRelative = value;
            OnPropertyChanged();
        }
    }

    public double? Minimum
    {
        get => _model.Minimum;
        set
        {
            if (_model.Minimum == value)
                return;
            _model.Minimum = value;
            OnPropertyChanged();
        }
    }

    public double? Maximum
    {
        get => _model.Maximum;
        set
        {
            if (_model.Maximum == value)
                return;
            _model.Maximum = value;
            OnPropertyChanged();
        }
    }

    public string DefaultValue
    {
        get => _model.DefaultValue ?? string.Empty;
        set
        {
            var defaultValue = value.Length == 0 ? null : value;
            if (_model.DefaultValue == defaultValue)
                return;
            _model.DefaultValue = defaultValue;
            OnPropertyChanged();
        }
    }

    public StringListViewModel EnumValues { get; }
}
