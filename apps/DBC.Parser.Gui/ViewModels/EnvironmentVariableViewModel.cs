using DBC.Parser.Model;

namespace DBC.Parser.Gui.ViewModels;

public sealed class EnvironmentVariableViewModel : ViewModelBase
{
    private readonly DbcEnvironmentVariable _model;

    public EnvironmentVariableViewModel(DbcEnvironmentVariable model)
    {
        _model = model;
        AccessNodes = new StringListViewModel("访问节点", model.AccessNodes);
        Attributes = new AttributeListViewModel("环境变量属性 (BA_)", model.Attributes);
    }

    public DbcEnvironmentVariable Model => _model;

    public string DisplayName => $"环境变量: {Name}";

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

    public DbcEnvironmentVariableType Type
    {
        get => _model.Type;
        set
        {
            if (_model.Type == value)
                return;
            _model.Type = value;
            OnPropertyChanged();
        }
    }

    public double Minimum
    {
        get => _model.Minimum;
        set
        {
            if (_model.Minimum.Equals(value))
                return;
            _model.Minimum = value;
            OnPropertyChanged();
        }
    }

    public double Maximum
    {
        get => _model.Maximum;
        set
        {
            if (_model.Maximum.Equals(value))
                return;
            _model.Maximum = value;
            OnPropertyChanged();
        }
    }

    public string Unit
    {
        get => _model.Unit;
        set
        {
            if (_model.Unit == value)
                return;
            _model.Unit = value;
            OnPropertyChanged();
        }
    }

    public double InitialValue
    {
        get => _model.InitialValue;
        set
        {
            if (_model.InitialValue.Equals(value))
                return;
            _model.InitialValue = value;
            OnPropertyChanged();
        }
    }

    public int Index
    {
        get => _model.Index;
        set
        {
            if (_model.Index == value)
                return;
            _model.Index = value;
            OnPropertyChanged();
        }
    }

    public DbcAccessType Access
    {
        get => _model.Access;
        set
        {
            if (_model.Access == value)
                return;
            _model.Access = value;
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

    public StringListViewModel AccessNodes { get; }

    public AttributeListViewModel Attributes { get; }
}
