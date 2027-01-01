using System.Windows;
using System.Windows.Controls;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;

namespace Project.DBC.Parser.Gui.Data.Selectors;

public sealed class DialogTemplateSelector : DataTemplateSelector
{
    public DataTemplate? MessageTemplate { get; set; }
    public DataTemplate? SignalTemplate { get; set; }
    public DataTemplate? AddSignalTemplate { get; set; }
    public DataTemplate? CommMatrixTemplate { get; set; }
    public DataTemplate? ConsistencyTemplate { get; set; }
    public DataTemplate? OutputTemplate { get; set; }
    public DataTemplate? FindResultsTemplate { get; set; }
    public DataTemplate? SettingsTemplate { get; set; }
    public DataTemplate? AboutTemplate { get; set; }
    public DataTemplate? HelpTemplate { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        return item switch
        {
            MessageDialogViewModel => MessageTemplate,
            SignalDialogViewModel => SignalTemplate,
            AddSignalDialogViewModel => AddSignalTemplate,
            CommMatrixDialogViewModel => CommMatrixTemplate,
            ConsistencyDialogViewModel => ConsistencyTemplate,
            OutputLogDialogViewModel => OutputTemplate,
            FindResultsDialogViewModel => FindResultsTemplate,
            SettingsDialogViewModel => SettingsTemplate,
            AboutDialogViewModel => AboutTemplate,
            HelpDialogViewModel => HelpTemplate,
            _ => base.SelectTemplate(item, container)
        };
    }
}

public sealed class AttributeEditorSelector : DataTemplateSelector
{
    public DataTemplate? TextTemplate { get; set; }
    public DataTemplate? EnumTemplate { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        if (item is AttributeRowViewModel row && row.IsEnum)
            return EnumTemplate;
        return TextTemplate;
    }
}
