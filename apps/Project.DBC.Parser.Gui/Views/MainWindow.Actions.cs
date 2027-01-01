using System.Windows;
using System.Windows.Input;
using Project.DBC.Parser.Gui.Data.Enums;
using Project.DBC.Parser.Gui.Data.Validation;
using Project.DBC.Parser.Gui.Models;
using Project.DBC.Parser.Gui.Services;
using Project.DBC.Parser.Gui.ViewModels;
using Project.DBC.Parser.Model;
using Microsoft.Win32;

namespace Project.DBC.Parser.Gui.Views;

public partial class MainWindow
{
    private bool Confirm(string message) => UiDialogs.Confirm(Vm, message);

    private void RunUiAction(Action action)
    {
        Vm.CloseMenus();
        action();
    }

    private void BuildFileMenu()
    {
        var items = new List<MenuItemViewModel>();
        void Add(string label, string shortcut, string icon, Action action, bool enabled = true) =>
            items.Add(new MenuItemViewModel
            {
                Label = label,
                Shortcut = shortcut,
                IconKey = icon,
                IsEnabled = enabled,
                Action = () => RunUiAction(action)
            });
        void Sep() => items.Add(new MenuItemViewModel { IsSeparator = true });

        Add("New Database", "Ctrl+N", "newFile", NewDatabaseAction);
        Add("Open Database...", "Ctrl+O", "open", OpenDatabaseAction);
        Sep();
        Add("Save", "Ctrl+S", "save", SaveDatabaseAction);
        Add("Save As...", "Ctrl+Shift+S", "saveAs", SaveAsDatabaseAction);
        Sep();
        Add("Reload Demo Database", string.Empty, "refresh", ReloadDemoAction);
        Add("Reload Desktop DBC", string.Empty, "open", ReloadDesktopAction);
        Sep();
        Add("Consistency Check...", "F7", "consistency", () => Vm.RunConsistencyCheck());

        Vm.FileMenuItems.Clear();
        foreach (var item in items)
            Vm.FileMenuItems.Add(item);
    }

    private void BuildEditMenu()
    {
        var items = new List<MenuItemViewModel>();
        void Add(string label, string shortcut, string icon, Action action, bool enabled = true) =>
            items.Add(new MenuItemViewModel
            {
                Label = label,
                Shortcut = shortcut,
                IconKey = icon,
                IsEnabled = enabled,
                Action = () => RunUiAction(action)
            });
        void Sep() => items.Add(new MenuItemViewModel { IsSeparator = true });

        Add("Undo", "Ctrl+Z", "undo", () => Vm.Undo(), Vm.CanUndo);
        Add("Redo", "Ctrl+Y", "redo", () => Vm.Redo(), Vm.CanRedo);
        Sep();
        Add("New Message...", string.Empty, "message", () => Vm.AddMessage());
        Add("New Signal...", string.Empty, "signal", () => Vm.OpenAddSignalDialog(Vm.SelectedMessage));
        Add("New Network Node...", string.Empty, "node", () => Vm.AddNode());
        Add("New Environment Variable...", string.Empty, "env", () => Vm.AddEnvironment());
        Add("New Signal Group...", string.Empty, "group", () => Vm.AddSignalGroup());
        Add("New Value Table...", string.Empty, "table", () => Vm.AddValueTable());
        Add("New Attribute Definition...", string.Empty, "attr", () => Vm.AddAttributeDefinition());
        Sep();
        Add("Edit Selected...", string.Empty, "arrowRight", () => Vm.OpenSelected());
        Add("Duplicate Message", string.Empty, "copySmall", () => Vm.DuplicateSelectedMessage(), Vm.SelectedMessage is not null);
        Add("Delete Selected Object", string.Empty, "trash", DeleteSelectedAction);
        Sep();
        Add("Find...", "Ctrl+F", "find", () => Vm.RequestFocusFind());

        Vm.EditMenuItems.Clear();
        foreach (var item in items)
            Vm.EditMenuItems.Add(item);
    }

    private void NewDatabaseAction()
    {
        if (Vm.VisibleMessageCount > 0 && !Confirm("Create a new empty database? Unsaved changes will be lost."))
            return;
        Vm.NewDatabaseCore();
    }

    private void OpenDatabaseAction()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open Database",
            Filter = "DBC Files (*.dbc)|*.dbc|Text Files (*.txt)|*.txt|All Files (*.*)|*.*"
        };
        if (dialog.ShowDialog() == true)
            Vm.OpenPath(dialog.FileName);
    }

    private void SaveDatabaseAction()
    {
        if (!Vm.HasDiskPath)
        {
            SaveAsDatabaseAction();
            return;
        }

        Vm.SaveTo(Vm.FilePath);
    }

    private void SaveAsDatabaseAction()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Save database as",
            Filter = "DBC Files (*.dbc)|*.dbc|All Files (*.*)|*.*",
            DefaultExt = ".dbc",
            FileName = DocumentFileService.EnsureDbcFileName(Vm.FileName)
        };
        if (dialog.ShowDialog() != true)
            return;
        var path = dialog.FileName;
        if (!path.EndsWith(".dbc", StringComparison.OrdinalIgnoreCase))
            path += ".dbc";
        Vm.SaveTo(path);
    }

    private void ReloadDemoAction()
    {
        if (!Confirm("Reload the built-in demo database? Current unsaved changes will be discarded."))
            return;
        Vm.LoadDemoCore();
    }

    private void ReloadDesktopAction()
    {
        if (!Confirm("Reload the bundled desktop DBC? Current unsaved changes will be discarded."))
            return;
        Vm.LoadDesktopDatabaseCore();
    }

    private void DeleteSelectedAction()
    {
        var target = Vm.GetSelectedDeleteTarget();
        if (target is null)
        {
            Vm.ShowToast("Select a message or signal to delete.", ToastKind.Info);
            return;
        }

        if (!Confirm(target.Prompt))
            return;
        if (target.IsSignal && target.Signal is not null)
            Vm.DeleteSignal(target.Message, target.Signal);
        else
            Vm.DeleteMessage(target.Message);
    }

    private void DeleteMessageAction(DbcMessage msg)
    {
        if (!Confirm($"Delete message '{msg.Name}' [{DbcInputValidator.FormatId(msg.Id)}] and its {msg.Signals.Count} signals?"))
            return;
        Vm.DeleteMessage(msg);
    }

    private void DeleteSignalAction(DbcMessage msg, DbcSignal sig)
    {
        if (!Confirm($"Delete signal '{sig.Name}' from message '{msg.Name}'?"))
            return;
        Vm.DeleteSignal(msg, sig);
    }

    private void ShowMessageContextMenu(DbcMessage msg)
    {
        Vm.SelectMessage(msg.Id, keepSignal: true);
        var items = new List<MenuItemViewModel>();
        void Add(string label, string icon, Action action) =>
            items.Add(new MenuItemViewModel
            {
                Label = label,
                IconKey = icon,
                Action = () => RunUiAction(action)
            });
        Add("Edit Message…", "message", () => Vm.OpenMessageDialog(msg, MessageTab.Definition));
        Add("New Signal…", "plus", () => Vm.OpenAddSignalDialog(msg));
        Add("Duplicate Message", "copySmall", () => Vm.DuplicateSelectedMessage());
        items.Add(new MenuItemViewModel { IsSeparator = true });
        Add("Delete Message", "trash", () => DeleteMessageAction(msg));
        ShowContextMenu(items);
    }

    private void ShowSignalContextMenu(DbcMessage msg, DbcSignal sig)
    {
        Vm.SelectSignal(msg, sig);
        ShowContextMenu(new List<MenuItemViewModel>
        {
            new()
            {
                Label = "Edit Signal…",
                IconKey = "signal",
                Action = () => RunUiAction(() => Vm.OpenSignalDialog(msg, sig))
            },
            new()
            {
                Label = "Delete Signal",
                IconKey = "trash",
                Action = () => RunUiAction(() => DeleteSignalAction(msg, sig))
            }
        });
    }

    private void ShowMessageSignalsPageContextMenu(DbcMessage msg)
    {
        ShowContextMenu(new List<MenuItemViewModel>
        {
            new()
            {
                Label = "New Signal…",
                IconKey = "plus",
                Action = () => RunUiAction(() => Vm.OpenAddSignalDialog(msg))
            }
        });
    }

    private void ShowGeneralContextMenu()
    {
        var items = new List<MenuItemViewModel>();
        void Add(string label, string icon, Action action, bool separatorAfter = false)
        {
            items.Add(new MenuItemViewModel
            {
                Label = label,
                IconKey = icon,
                Action = () => RunUiAction(action)
            });
            if (separatorAfter)
                items.Add(new MenuItemViewModel { IsSeparator = true });
        }
        Add("New Message…", "plus", () => Vm.AddMessage());
        Add("New Signal…", "signal", () => Vm.OpenAddSignalDialog(Vm.SelectedMessage));
        Add("New Network Node…", "node", () => Vm.AddNode(), separatorAfter: true);
        Add("Communications Matrix…", "matrix", () => Vm.OpenSingletonDialog(DialogKind.CommMatrix));
        Add("Consistency Check…", "consistency", () => Vm.RunConsistencyCheck());
        ShowContextMenu(items);
    }

    private void ShowContextMenu(IEnumerable<MenuItemViewModel> items)
    {
        Vm.ContextMenuItems.Clear();
        foreach (var item in items)
            Vm.ContextMenuItems.Add(item);
        Vm.IsContextMenuOpen = true;
    }

    private void ExecuteShortcut(KeyEventArgs e)
    {
        var mods = Keyboard.Modifiers;
        if (mods == ModifierKeys.Control && e.Key == Key.N)
        {
            NewDatabaseAction();
            e.Handled = true;
            return;
        }
        if (mods == ModifierKeys.Control && e.Key == Key.O)
        {
            OpenDatabaseAction();
            e.Handled = true;
            return;
        }
        if (mods == ModifierKeys.Control && e.Key == Key.S)
        {
            SaveDatabaseAction();
            e.Handled = true;
            return;
        }
        if (mods == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.S)
        {
            SaveAsDatabaseAction();
            e.Handled = true;
            return;
        }
        if (mods == ModifierKeys.Control && e.Key == Key.Z)
        {
            if (Vm.CanUndo)
                Vm.Undo();
            e.Handled = true;
            return;
        }
        if (mods == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.Z || mods == ModifierKeys.Control && e.Key == Key.Y)
        {
            if (Vm.CanRedo)
                Vm.Redo();
            e.Handled = true;
            return;
        }
        if (mods == ModifierKeys.None && e.Key == Key.F7)
        {
            Vm.RunConsistencyCheck();
            e.Handled = true;
            return;
        }
        if (mods == ModifierKeys.None && e.Key == Key.F1)
        {
            Vm.OpenSingletonDialog(DialogKind.Help);
            e.Handled = true;
        }
    }
}
