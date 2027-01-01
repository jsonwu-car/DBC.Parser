using Project.DBC.Parser.Gui.Data.Enums;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Services;

public sealed record Snapshot(
    DbcDocument Document,
    uint? SelectedMessageId,
    string? SelectedSignalName,
    AppCategory Category,
    MessageTab MsgTab,
    SignalTab SigTab,
    DetailsTab DetailsTab,
    uint? TreeExpandedMessageId,
    bool RootExpanded,
    bool NodesExpanded,
    bool MessagesExpanded,
    bool EnvExpanded,
    bool GroupsExpanded,
    bool ValueTablesExpanded,
    bool AttrDefsExpanded);

public sealed class EditHistoryService
{
    private const int MaxDepth = 80;
    private readonly Stack<Snapshot> _undo = new();
    private readonly Stack<Snapshot> _redo = new();
    private string? _lastKey;
    private DateTime _lastTime;

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public void Push(Snapshot snapshot, string? coalesceKey = null)
    {
        _undo.Push(snapshot);
        TrimUndo();
        _redo.Clear();
        _lastKey = coalesceKey;
        _lastTime = DateTime.UtcNow;
    }

    public bool Record(Snapshot snapshot, string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            Push(snapshot);
            return true;
        }

        var now = DateTime.UtcNow;
        if (_lastKey == key && (now - _lastTime).TotalMilliseconds < 1000)
        {
            _lastTime = now;
            return false;
        }

        _undo.Push(snapshot);
        _redo.Clear();
        _lastKey = key;
        _lastTime = now;
        return true;
    }

    public void PushExisting(Snapshot snapshot)
    {
        _undo.Push(snapshot);
        _redo.Clear();
        _lastKey = null;
    }

    public bool TryUndo(Snapshot current, out Snapshot snapshot)
    {
        if (_undo.Count == 0)
        {
            snapshot = default!;
            return false;
        }

        snapshot = _undo.Pop();
        _redo.Push(current);
        _lastKey = null;
        return true;
    }

    public bool TryRedo(Snapshot current, out Snapshot snapshot)
    {
        if (_redo.Count == 0)
        {
            snapshot = default!;
            return false;
        }

        snapshot = _redo.Pop();
        _undo.Push(current);
        _lastKey = null;
        return true;
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
        _lastKey = null;
    }

    private void TrimUndo()
    {
        while (_undo.Count > MaxDepth)
        {
            var list = _undo.ToList();
            list.RemoveAt(list.Count - 1);
            _undo.Clear();
            for (var i = list.Count - 1; i >= 0; i--)
                _undo.Push(list[i]);
        }
    }
}
