using System.Windows;
using DBC.Parser.Gui.Data.Enums;

namespace DBC.Parser.Gui.ViewModels.Dialogs;

public abstract class DialogViewModelBase : ViewModelBase, IDisposable
{
    protected DialogViewModelBase(MainViewModel main)
    {
        Main = main;
    }

    public MainViewModel Main { get; }

    public abstract DialogKind Kind { get; }
    public abstract string Title { get; }
    public virtual string Subtitle => string.Empty;
    public abstract string IconKey { get; }
    public abstract double Width { get; }
    public virtual double Height => 0;
    public virtual bool IsTargetValid => true;
    public bool HasSubtitle => !string.IsNullOrEmpty(Subtitle);
    public bool HasHeight => Height > 0;
    public int StackIndex { get; private set; }
    public Thickness OffsetMargin => new(StackIndex * 12, StackIndex * 9, -StackIndex * 12, -StackIndex * 9);

    internal void SetStackIndex(int index)
    {
        if (StackIndex == index)
            return;
        StackIndex = index;
        OnPropertyChanged(nameof(OffsetMargin));
    }

    public virtual void OnDocumentMutated(MutationKind kind) { }
    public virtual void OnMessageIdChanged(uint oldId, uint newId) { }
    public virtual void OnSignalRenamed(uint messageId, string oldName, string newName) { }
    public virtual void Dispose() { }
}
