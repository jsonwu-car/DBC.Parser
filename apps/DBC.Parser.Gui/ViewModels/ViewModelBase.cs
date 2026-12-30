using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DBC.Parser.Gui.ViewModels;

public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void RaiseAllProperties()
    {
        foreach (var property in GetType().GetProperties())
        {
            if (property.CanRead && property.GetIndexParameters().Length == 0)
                OnPropertyChanged(property.Name);
        }
    }
}
