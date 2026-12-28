namespace DBC.Parser.Model;

public sealed class DbcSignal
{
    public DbcSignal(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Signal name must not be empty.", nameof(name));
        Name = name;
    }

    public string Name { get; set; }

    public int StartBit { get; set; }

    public int Length { get; set; }

    public DbcByteOrder ByteOrder { get; set; } = DbcByteOrder.LittleEndian;

    public bool IsSigned { get; set; }

    public double Factor { get; set; } = 1.0;

    public double Offset { get; set; }

    public double Minimum { get; set; }

    public double Maximum { get; set; }

    public string Unit { get; set; } = string.Empty;

    public string? Comment { get; set; }

    public DbcMultiplexKind MultiplexKind { get; set; }

    public int MultiplexValue { get; set; }

    public DbcValueType ValueType { get; set; } = DbcValueType.Integer;

    public List<string> Receivers { get; } = new();

    public SortedDictionary<long, string> ValueDescriptions { get; } = new();

    public DbcAttributeCollection Attributes { get; } = new();

    public bool IsMultiplexor => MultiplexKind == DbcMultiplexKind.Multiplexor;

    public bool IsMultiplexed => MultiplexKind == DbcMultiplexKind.Multiplexed;

    public double ToPhysical(double rawValue) => rawValue * Factor + Offset;

    public double ToRaw(double physicalValue) => (physicalValue - Offset) / Factor;

    public override string ToString() => $"{Name}({StartBit}|{Length})";
}
