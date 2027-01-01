using Project.Comm;

namespace Project.DBC.Parser.Models;

public sealed class DbcBitTiming : ModelBase
{
    private int _baudrate;
    private int _btr1;
    private int _btr2;

    /// <summary>
    /// 创建位时序参数。 / Creates bit-timing parameters.
    /// </summary>
    /// <param name="baudrate">波特率（bit/s）。 / Baud rate in bit/s.</param>
    /// <param name="btr1">BTR1 参数。 / BTR1 timing value.</param>
    /// <param name="btr2">BTR2 参数。 / BTR2 timing value.</param>
    public DbcBitTiming(int baudrate, int btr1 = 0, int btr2 = 0)
    {
        _baudrate = baudrate;
        _btr1 = btr1;
        _btr2 = btr2;
    }

    /// <summary>
    /// 波特率（bit/s）。 / Gets or sets the baud rate in bit/s.
    /// </summary>
    public int Baudrate
    {
        get => _baudrate;
        set => SetProperty(ref _baudrate, value);
    }

    /// <summary>
    /// BTR1 时序参数。 / Gets or sets the BTR1 timing value.
    /// </summary>
    public int Btr1
    {
        get => _btr1;
        set => SetProperty(ref _btr1, value);
    }

    /// <summary>
    /// BTR2 时序参数。 / Gets or sets the BTR2 timing value.
    /// </summary>
    public int Btr2
    {
        get => _btr2;
        set => SetProperty(ref _btr2, value);
    }
}
