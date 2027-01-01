using Project.DBC.Parser.Gui.Data;
using Project.DBC.Parser.Gui.Data.Enums;
using Project.DBC.Parser.Gui.ViewModels.Dialogs;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.ViewModels;

public sealed partial class MainViewModel
{
    private readonly Dictionary<uint, MessageTestViewModel> _testStates = new();
    private DbcDocument? _testDocumentRef;
    private Snapshot? _dragSnapshot;
    private bool _dragWasDirty;

    public MessageTestViewModel GetTestState(DbcMessage msg)
    {
        if (!ReferenceEquals(_testDocumentRef, _document))
        {
            _testStates.Clear();
            _testDocumentRef = _document;
        }

        if (!_testStates.TryGetValue(msg.Id, out var state))
        {
            state = new MessageTestViewModel(this, msg.Id);
            _testStates[msg.Id] = state;
        }

        return state;
    }

    public void ResetTestStates()
    {
        _testStates.Clear();
        _testDocumentRef = null;
    }

    public void BeginSignalDrag()
    {
        _dragSnapshot = MakeSnapshot();
        _dragWasDirty = IsDirty;
    }

    public void EndSignalDrag(bool moved, bool canceled, DbcMessage msg, DbcSignal sig, int originalStart)
    {
        var wasDirty = _dragWasDirty;
        if (canceled)
        {
            sig.StartBit = originalStart;
            IsDirty = wasDirty;
            _dragSnapshot = null;
            NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false, markDirty: false, rebuildTree: true);
            return;
        }

        if (!moved)
        {
            _dragSnapshot = null;
            IsDirty = wasDirty;
            NotifyDocumentMutated(MutationKind.Field, rebuildCenter: false, markDirty: false, rebuildTree: true);
            return;
        }

        if (_dragSnapshot is not null)
        {
            _history.PushExisting(_dragSnapshot);
            _dragSnapshot = null;
        }

        IsDirty = true;
        AddLog("Layout", $"Signal '{sig.Name}' moved to startbit {sig.StartBit} ({sig.Length} bit).");
        var layout = BitLayoutHelper.AnalyzeLayout(msg);
        var conflict = layout.ConflictMap.ContainsKey(sig.Name);
        var outOfRange = layout.OutOfRange.ContainsKey(sig.Name);
        NotifyFieldMutated(rebuildTree: true);
        RaiseUndoStates();
        if (conflict || outOfRange)
            ShowToast($"Layout issue for {sig.Name}: {(conflict ? "signal overlaps another signal" : "signal extends beyond DLC")}", ToastKind.Error);
        else
            ShowToast($"Moved {sig.Name} to startbit {sig.StartBit}", ToastKind.Success);
    }
}
