namespace Project.Comm;

public interface ISignalCodec
{
    int GetLsbNumber(int bitStart, int bitSize);
    byte[] Com_PackSignal(ushort endianess, ushort bit_Pos, ushort bitSize, ulong src_Buf, byte[] dest_Buf);
    ulong Com_UnpackSignal(int endianess, int bit_Pos, ushort bit_Size, byte[] src_Buf);
}
