namespace Project.Comm;

public class CodecModel
{
    public uint StartBit { get; set; }
    public uint Size { get; set; }
    public SignalValueType ValueType { get; set; }
    public double Factor { get; set; }
    public double Offset { get; set; }
    public ByteOrder ByteOrder { get; set; }

    public bool IsSigned { get; set; }

    public bool IsLittleEndian => ByteOrder == ByteOrder.Inter;
}
