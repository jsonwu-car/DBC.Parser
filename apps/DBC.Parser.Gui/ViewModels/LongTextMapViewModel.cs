using System.Collections.ObjectModel;
using System.Windows.Input;
using DBC.Parser.Gui.Infrastructure;

namespace DBC.Parser.Gui.ViewModels;

public sealed class LongTextItemViewModel : ViewModelBase
{
    private readonly Action _changed;
    private long _value;
    private string _text;

    public LongTextItemViewModel(long value, string text, Action changed)
    {
        _value = value;
        _text = text;
        _changed = changed;
    }

    public long Value
    {
        get => _value;
        set
        {
            if (Set(ref _value, value))
                _changed();
        }
    }

    public string Text
    {
        get => _text;
        set
        {
            if (Set(ref _text, value))
                _changed();
        }
    }
}

public sealed class LongTextMapViewModel : ViewModelBase
{
    private readonly SortedDictionary<long, string> _model;
    private LongTextItemViewModel? _selectedItem;
    private long _newValue;
    private string _newText = string.Empty;

    public LongTextMapViewModel(string title, SortedDictionary<long, string> model)
    {
        Title = title;
        _model = model;
        Items = new ObservableCollection<LongTextItemViewModel>(
            model.Select(entry => new LongTextItemViewModel(entry.Key, entry.Value, RebuildModel)));
        AddCommand = new RelayCommand(Add);
        RemoveCommand = new RelayCommand(Remove, () => SelectedItem != null);
        Items.CollectionChanged += (_, _) => OnPropertyChanged(nameof(Count));
    }

    public string Title { get; }

    public ObservableCollection<LongTextItemViewModel> Items { get; }

    public int Count => Items.Count;

    public LongTextItemViewModel? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (Set(ref _selectedItem, value))
                ((RelayCommand)RemoveCommand).RaiseCanExecuteChanged();
        }
    }

    public long NewValue
    {
        get => _newValue;
        set => Set(ref _newValue, value);
    }

    public string NewText
    {
        get => _newText;
        set => Set(ref _newText, value);
    }

    public ICommand AddCommand { get; }

    public ICommand RemoveCommand { get; }

    private void Add()
    {
        if (Items.Any(item => item.Value == NewValue))
            return;

        var item = new LongTextItemViewModel(NewValue, NewText, RebuildModel);
        Items.Add(item);
        _model[NewValue] = NewText;
        NewText = string.Empty;
        NewValue++;
    }

    private void Remove()
    {
        if (SelectedItem == null)
            return;

        _model.Remove(SelectedItem.Value);
        Items.Remove(SelectedItem);
        SelectedItem = null;
    }

    private void RebuildModel()
    {
        _model.Clear();
        foreach (var item in Items)
            _model[item.Value] = item.Text;
    }
}
