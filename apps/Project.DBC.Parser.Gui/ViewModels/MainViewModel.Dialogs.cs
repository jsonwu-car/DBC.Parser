using System.Collections.Specialized;
using Project.DBC.Parser.Gui.Data;
using Project.DBC.Parser.Gui.Data.Enums;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.ViewModels;

public sealed partial class MainViewModel
{
    public bool HasDialogs => Dialogs.Count > 0;

    private void OnDialogsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasDialogs));
    }

    private void PushDialog(DialogViewModelBase dialog)
    {
        CloseMenus();
        Dialogs.Add(dialog);
    }

    public void CloseDialog(DialogViewModelBase? dialog)
    {
        if (dialog is null)
            return;
        Dialogs.Remove(dialog);
        dialog.Dispose();
    }

    public void CloseTopDialog()
    {
        if (Dialogs.Count == 0)
            return;
        var dialog = Dialogs[^1];
        Dialogs.RemoveAt(Dialogs.Count - 1);
        dialog.Dispose();
    }

    public void CloseAllDialogs()
    {
        var copy = Dialogs.ToList();
        Dialogs.Clear();
        foreach (var dialog in copy)
            dialog.Dispose();
    }

    public void OpenMessageDialog(DbcMessage msg, MessageTab? tab = null)
    {
        if (msg is null)
            return;
        if (Dialogs.OfType<MessageDialogViewModel>().Any(d => d.IsTargetValid && ReferenceEquals(d.Message, msg)))
        {
            SelectMessage(msg.Id, keepSignal: true);
            if (tab is not null)
                MsgTab = tab.Value;
            return;
        }

        SelectMessage(msg.Id, keepSignal: true);
        if (tab is not null)
            MsgTab = tab.Value;
        PushDialog(new MessageDialogViewModel(this, msg.Id));
    }

    public void OpenSignalDialog(DbcMessage msg, DbcSignal sig)
    {
        if (msg is null || sig is null)
            return;
        if (Dialogs.OfType<SignalDialogViewModel>().Any(d => d.IsTargetValid && d.Message is not null
                                                              && ReferenceEquals(d.Message, msg)
                                                              && ReferenceEquals(d.Signal, sig)))
        {
            SelectSignal(msg, sig);
            SigTab = SignalTab.Signal;
            return;
        }

        SelectSignal(msg, sig);
        SigTab = SignalTab.Signal;
        PushDialog(new SignalDialogViewModel(this, msg.Id, sig.Name));
    }

    public void OpenAddSignalDialog(DbcMessage? msg)
    {
        if (msg is null)
        {
            ShowToast("Create or select a message before adding a signal.", ToastKind.Error);
            return;
        }

        foreach (var existing in Dialogs.OfType<AddSignalDialogViewModel>().ToList())
            CloseDialog(existing);
        PushDialog(new AddSignalDialogViewModel(this, msg.Id));
    }

    public void OpenSingletonDialog(DialogKind kind)
    {
        var existing = Dialogs.FirstOrDefault(d => d.Kind == kind);
        if (existing is not null)
            CloseDialog(existing);
        DialogViewModelBase dialog = kind switch
        {
            DialogKind.CommMatrix => new CommMatrixDialogViewModel(this),
            DialogKind.Consistency => new ConsistencyDialogViewModel(this),
            DialogKind.Output => new OutputLogDialogViewModel(this),
            DialogKind.FindResults => new FindResultsDialogViewModel(this),
            DialogKind.Settings => new SettingsDialogViewModel(this),
            DialogKind.About => new AboutDialogViewModel(this),
            DialogKind.Help => new HelpDialogViewModel(this),
            _ => new HelpDialogViewModel(this)
        };
        PushDialog(dialog);
    }

    private void NotifyDialogs(MutationKind kind)
    {
        var dialogs = Dialogs.ToList();
        foreach (var dialog in dialogs)
        {
            if (kind == MutationKind.DocumentReload || kind == MutationKind.Structure || kind == MutationKind.Field
                || kind == MutationKind.Options || kind == MutationKind.Selection || kind == MutationKind.Find)
            {
                if (!dialog.IsTargetValid)
                {
                    CloseDialog(dialog);
                    continue;
                }

                dialog.OnDocumentMutated(kind);
            }
        }
    }

    private void UpdateDialogsMessageId(uint oldId, uint newId)
    {
        foreach (var dialog in Dialogs.ToList())
            dialog.OnMessageIdChanged(oldId, newId);
    }

    private void UpdateDialogsSignalName(uint messageId, string oldName, string newName)
    {
        foreach (var dialog in Dialogs.ToList())
            dialog.OnSignalRenamed(messageId, oldName, newName);
    }
}
