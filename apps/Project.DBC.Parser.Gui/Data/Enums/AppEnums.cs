namespace Project.DBC.Parser.Gui.Data.Enums;

public enum AppCategory
{
    Messages,
    MessageSignals,
    Signals,
    Nodes,
    Env,
    Groups,
    ValueTables,
    AttrDefs
}

public enum MessageTab
{
    Definition,
    Signals,
    Receivers,
    Layout,
    Test,
    Attributes,
    Comment
}

public enum SignalTab
{
    Signal,
    Message,
    Receivers,
    ValueDescriptions,
    Attributes,
    Comment
}

public enum DetailsTab
{
    Signal,
    Message
}

public enum DialogKind
{
    Message,
    Signal,
    AddSignal,
    CommMatrix,
    Consistency,
    Output,
    FindResults,
    Settings,
    About,
    Help
}

public enum ToastKind
{
    Info,
    Success,
    Error
}

public enum SeverityKind
{
    Error,
    Warning,
    Info
}

public enum MutationKind
{
    Field,
    Structure,
    Selection,
    Options,
    DocumentReload,
    Find
}

public enum TreeRowKind
{
    NetworkRoot,
    Category,
    SectionLeaf,
    Message,
    Signal
}

public enum SignalValueKind
{
    Unsigned,
    Signed,
    Float,
    Double
}

public enum AttributeEditorKind
{
    Text,
    Number,
    Enum
}
