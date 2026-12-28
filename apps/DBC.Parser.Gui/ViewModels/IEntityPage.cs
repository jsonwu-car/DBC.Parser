using System.Collections;
using System.ComponentModel;
using System.Windows.Input;

namespace DBC.Parser.Gui.ViewModels;

public interface IEntityPage : INotifyPropertyChanged
{
    string Title { get; }

    string Description { get; }

    IEnumerable Items { get; }

    object? SelectedItem { get; set; }

    ICommand? AddCommand { get; }

    ICommand? RemoveCommand { get; }
}
