namespace Project.DBC.Parser.Gui.Services;

public sealed class UiScheduler
{
    private readonly SynchronizationContext? _context;

    public UiScheduler(SynchronizationContext? context = null)
    {
        _context = context ?? SynchronizationContext.Current;
    }

    public void Post(Action action)
    {
        if (_context is null)
            action();
        else
            _context.Post(_ => action(), null);
    }
}
