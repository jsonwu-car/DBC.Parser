using System.Collections.ObjectModel;
using System.Windows.Input;
using DBC.Parser.Gui.Infrastructure;

namespace DBC.Parser.Gui.ViewModels;

public sealed class StringListViewModel : ViewModelBase
{
    private readonly IList<string> _model;
    private string _newItem = string.Empty;
    private string? _selectedItem;

    public StringListViewModel(string title, IList<string> model)
    {
        Title = title;
        _model = model;
        Items = new ObservableCollection<string>(model);
        AddCommand = new RelayCommand(Add);
        RemoveCommand = new RelayCommand(Remove, () => SelectedItem != null);
        RemoveItemCommand = new RelayCommand<string>(RemoveItem);
        Items.CollectionChanged += (_, _) => OnPropertyChanged(nameof(Count));
    }

    public string Title { get; }

    public ObservableCollection<string> Items { get; }

    public int Count => Items.Count;

    public string NewItem
    {
        get => _newItem;
        set => Set(ref _newItem, value);
    }

    public string? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (Set(ref _selectedItem, value))
                ((RelayCommand)RemoveCommand).RaiseCanExecuteChanged();
        }
    }

    public ICommand AddCommand { get; }

    public ICommand RemoveCommand { get; }

    public ICommand RemoveItemCommand { get; }

    private void Add()
    {
        var value = NewItem.Trim();
        if (value.Length == 0 || Items.Contains(value))
            return;

        Items.Add(value);
        _model.Add(value);
        NewItem = string.Empty;
    }

    private void Remove()
    {
        if (SelectedItem == null)
            return;

        RemoveItem(SelectedItem);
    }

    private void RemoveItem(string? item)
    {
        if (string.IsNullOrEmpty(item))
            return;

        _model.Remove(item);
        Items.Remove(item);
        if (SelectedItem == item)
            SelectedItem = null;
    }
}
