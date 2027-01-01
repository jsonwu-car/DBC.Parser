using Project.Comm;

namespace Project.DBC.Parser.Gui.ViewModels;

public abstract class ViewModelBase : ModelBase
{
    protected void RaiseAllProperties()
    {
        foreach (var property in GetType().GetProperties())
        {
            if (property.CanRead && property.GetIndexParameters().Length == 0)
                OnPropertyChanged(property.Name);
        }
    }
}
