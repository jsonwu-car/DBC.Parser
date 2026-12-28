using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Input;
using DBC.Parser.Gui.Infrastructure;
using DBC.Parser.Model;

namespace DBC.Parser.Gui.ViewModels;

public sealed class AttributeViewModel : ViewModelBase
{
    private readonly Action<AttributeViewModel, string> _rename;
    private DbcAttribute _model;

    public AttributeViewModel(DbcAttribute model, Action<AttributeViewModel, string> rename)
    {
        _model = model;
        _rename = rename;
    }

    public string Name
    {
        get => _model.Name;
        set
        {
            if (_model.Name == value)
                return;
            _rename(this, value);
        }
    }

    public string Value
    {
        get => _model.Value;
        set
        {
            if (_model.Value == value)
                return;
            _model.Value = value;
            OnPropertyChanged();
        }
    }

    public bool IsQuoted
    {
        get => _model.IsQuoted;
        set
        {
            if (_model.IsQuoted == value)
                return;
            _model.IsQuoted = value;
            OnPropertyChanged();
        }
    }

    internal void ReplaceModel(DbcAttribute model)
    {
        _model = model;
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(IsQuoted));
    }

    internal void RefreshName() => OnPropertyChanged(nameof(Name));
}

public sealed class AttributeListViewModel : ViewModelBase, IEntityPage
{
    private readonly DbcAttributeCollection _model;
    private string _newName = "NewAttribute";
    private string _newValue = string.Empty;
    private bool _newIsQuoted;
    private AttributeViewModel? _selectedItem;

    public AttributeListViewModel(string title, DbcAttributeCollection model)
    {
        Title = title;
        _model = model;
        Items = new ObservableCollection<AttributeViewModel>(
            model.Select(attribute => new AttributeViewModel(attribute, Rename)));
        AddCommand = new RelayCommand(Add);
        RemoveCommand = new RelayCommand(Remove, () => SelectedItem != null);
        Items.CollectionChanged += (_, _) => OnPropertyChanged(nameof(Count));
    }

    public string Title { get; }

    public string Description => "网络级属性 (BA_)";

    public ObservableCollection<AttributeViewModel> Items { get; }

    public int Count => Items.Count;

    IEnumerable IEntityPage.Items => Items;

    object? IEntityPage.SelectedItem
    {
        get => SelectedItem;
        set => SelectedItem = value as AttributeViewModel;
    }

    public AttributeViewModel? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (Set(ref _selectedItem, value))
                ((RelayCommand)RemoveCommand).RaiseCanExecuteChanged();
        }
    }

    public string NewName
    {
        get => _newName;
        set => Set(ref _newName, value);
    }

    public string NewValue
    {
        get => _newValue;
        set => Set(ref _newValue, value);
    }

    public bool NewIsQuoted
    {
        get => _newIsQuoted;
        set => Set(ref _newIsQuoted, value);
    }

    public ICommand AddCommand { get; }

    public ICommand RemoveCommand { get; }

    private void Add()
    {
        var name = MakeUniqueName(NewName.Trim(), null);
        if (name.Length == 0)
            return;

        var attribute = new DbcAttribute(name, NewValue, NewIsQuoted);
        _model.Add(attribute);
        Items.Add(new AttributeViewModel(attribute, Rename));
        NewValue = string.Empty;
    }

    private void Remove()
    {
        if (SelectedItem == null)
            return;

        _model.Remove(SelectedItem.Name);
        Items.Remove(SelectedItem);
        SelectedItem = null;
    }

    private void Rename(AttributeViewModel item, string requestedName)
    {
        var name = MakeUniqueName(requestedName.Trim(), item);
        if (name.Length == 0 || name == item.Name)
        {
            item.RefreshName();
            return;
        }

        var oldName = item.Name;
        var replacement = new DbcAttribute(name, item.Value, item.IsQuoted);
        _model.Remove(oldName);
        _model.Add(replacement);
        item.ReplaceModel(replacement);
    }

    private string MakeUniqueName(string requested, AttributeViewModel? current)
    {
        if (requested.Length == 0)
            return current?.Name ?? string.Empty;

        var candidate = requested;
        var index = 1;
        while (_model.TryGet(candidate, out _) &&
               (current == null || !string.Equals(candidate, current.Name, StringComparison.OrdinalIgnoreCase)))
        {
            candidate = $"{requested}_{index++}";
        }

        return candidate;
    }
}
