using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace DBC.Parser.Gui.ViewModels;

public sealed class MessageSignalContextViewModel : EntityPageViewModel<SignalViewModel>
{
    public MessageSignalContextViewModel(
        MessageViewModel message,
        Action add,
        Action<SignalViewModel> remove)
        : base(
            $"报文 {message.Name} 的信号",
            $"ID {message.IdHex} · DLC {message.Dlc} 字节 · {message.SignalCount} 个信号 · 选择一行查看信号详情",
            message.Signals,
            add,
            remove)
    {
        Message = message;
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SelectedItem))
                Message.SelectedSignal = SelectedItem;
        };
    }

    public MessageViewModel Message { get; }
}

public sealed class AllSignalsContextViewModel : ViewModelBase, IEntityPage
{
    private SignalViewModel? _selectedItem;

    public AllSignalsContextViewModel(ObservableCollection<SignalViewModel> signals)
    {
        Items = signals;
    }

    public string Title => "全部信号";

    public string Description => "DBC 文件中的所有信号定义";

    public ObservableCollection<SignalViewModel> Items { get; }

    public int Count => Items.Count;

    public SignalViewModel? SelectedItem
    {
        get => _selectedItem;
        set => Set(ref _selectedItem, value);
    }

    IEnumerable IEntityPage.Items => Items;

    object? IEntityPage.SelectedItem
    {
        get => SelectedItem;
        set => SelectedItem = value as SignalViewModel;
    }

    public ICommand? AddCommand => null;

    public ICommand? RemoveCommand => null;
}

public sealed class DocumentContextViewModel : ViewModelBase, IEntityPage
{
    public DocumentContextViewModel(DocumentViewModel document)
    {
        Document = document;
    }

    public DocumentViewModel Document { get; }

    public string Title => "数据库概览";

    public string Description => "全局设置、网络属性、命名空间与未识别语句";

    public IEnumerable Items => Array.Empty<object>();

    public object? SelectedItem
    {
        get => Document;
        set { }
    }

    public ICommand? AddCommand => null;

    public ICommand? RemoveCommand => null;
}
