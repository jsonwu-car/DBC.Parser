using Project.Comm;

namespace Project.DBC.Parser.Model;

public sealed class DbcBitTiming : ModelBase
{
    private int _baudrate;
    private int _btr1;
    private int _btr2;

    public DbcBitTiming(int baudrate, int btr1 = 0, int btr2 = 0)
    {
        _baudrate = baudrate;
        _btr1 = btr1;
        _btr2 = btr2;
    }

    public int Baudrate
    {
        get => _baudrate;
        set => SetProperty(ref _baudrate, value);
    }

    public int Btr1
    {
        get => _btr1;
        set => SetProperty(ref _btr1, value);
    }

    public int Btr2
    {
        get => _btr2;
        set => SetProperty(ref _btr2, value);
    }
}
