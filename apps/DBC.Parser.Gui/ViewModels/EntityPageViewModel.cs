using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Input;
using DBC.Parser.Gui.Infrastructure;

namespace DBC.Parser.Gui.ViewModels;

public abstract class EntityPageViewModel<T> : ViewModelBase, IEntityPage where T : class
{
    private readonly Action<T> _remove;
    private T? _selectedItem;

    protected EntityPageViewModel(
        string title,
        string description,
        ObservableCollection<T> items,
        Action add,
        Action<T> remove)
    {
        Title = title;
        Description = description;
        Items = items;
        _remove = remove;
        AddCommand = new RelayCommand(add);
        RemoveCommand = new RelayCommand(Remove, () => SelectedItem != null);
        Items.CollectionChanged += (_, _) => OnPropertyChanged(nameof(Count));
    }

    public string Title { get; }

    public string Description { get; }

    public ObservableCollection<T> Items { get; }

    public int Count => Items.Count;

    public T? SelectedItem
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

    IEnumerable IEntityPage.Items => Items;

    object? IEntityPage.SelectedItem
    {
        get => SelectedItem;
        set => SelectedItem = value as T;
    }

    private void Remove()
    {
        if (SelectedItem == null)
            return;

        _remove(SelectedItem);
        SelectedItem = null;
    }
}

public sealed class NodePageViewModel : EntityPageViewModel<NodeViewModel>
{
    public NodePageViewModel(
        ObservableCollection<NodeViewModel> items,
        Action add,
        Action<NodeViewModel> remove)
        : base("Network Nodes · 网络节点", "管理网络中的 ECU 节点。", items, add, remove)
    {
    }
}

public sealed class MessagePageViewModel : EntityPageViewModel<MessageViewModel>
{
    public MessagePageViewModel(
        ObservableCollection<MessageViewModel> items,
        Action add,
        Action<MessageViewModel> remove)
        : base("Messages · 报文", "管理 CAN/CAN FD 报文及其信号。", items, add, remove)
    {
    }
}

public sealed class ValueTablePageViewModel : EntityPageViewModel<ValueTableViewModel>
{
    public ValueTablePageViewModel(
        ObservableCollection<ValueTableViewModel> items,
        Action add,
        Action<ValueTableViewModel> remove)
        : base("Value Tables · 值表", "管理可复用的原始值枚举表。", items, add, remove)
    {
    }
}

public sealed class EnvironmentPageViewModel : EntityPageViewModel<EnvironmentVariableViewModel>
{
    public EnvironmentPageViewModel(
        ObservableCollection<EnvironmentVariableViewModel> items,
        Action add,
        Action<EnvironmentVariableViewModel> remove)
        : base("Environment Variables · 环境变量", "管理非总线环境变量。", items, add, remove)
    {
    }
}

public sealed class AttributeDefinitionPageViewModel : EntityPageViewModel<AttributeDefinitionViewModel>
{
    public AttributeDefinitionPageViewModel(
        ObservableCollection<AttributeDefinitionViewModel> items,
        Action add,
        Action<AttributeDefinitionViewModel> remove)
        : base("Attribute Definitions · 属性定义", "管理报文、信号、节点等对象可用的自定义属性。", items, add, remove)
    {
    }
}

public sealed class SignalGroupPageViewModel : EntityPageViewModel<SignalGroupViewModel>
{
    public SignalGroupPageViewModel(
        ObservableCollection<SignalGroupViewModel> items,
        Action add,
        Action<SignalGroupViewModel> remove)
        : base("Signal Groups · 信号组", "管理信号的逻辑分组。", items, add, remove)
    {
    }
}
