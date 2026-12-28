using DBC.Parser.Model;

namespace DBC.Parser.Gui.ViewModels;

public sealed class NodeViewModel : ViewModelBase
{
    private readonly DbcNode _model;

    public NodeViewModel(DbcNode model)
    {
        _model = model;
        Attributes = new AttributeListViewModel("节点属性 (BA_)", model.Attributes);
    }

    public DbcNode Model => _model;

    public string DisplayName => $"节点: {Name}";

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

    public AttributeListViewModel Attributes { get; }
}
