namespace DBC.Parser.Model;

public sealed class DbcBitTiming
{
    public DbcBitTiming(int baudrate, int btr1 = 0, int btr2 = 0)
    {
        Baudrate = baudrate;
        Btr1 = btr1;
        Btr2 = btr2;
    }

    public int Baudrate { get; set; }

    public int Btr1 { get; set; }

    public int Btr2 { get; set; }
}
