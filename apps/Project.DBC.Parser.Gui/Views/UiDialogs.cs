using System.Windows;
using Project.DBC.Parser.Gui.ViewModels;

namespace Project.DBC.Parser.Gui.Views;

public static class UiDialogs
{
    public static bool Confirm(MainViewModel vm, string message)
    {
        if (!vm.ConfirmDelete)
            return true;
        return MessageBox.Show(message, "DbcStudio", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
    }
}
