namespace Project.Comm;

public sealed class SignalCodec : ISignalCodec
{
    private static readonly int[] FrameBit = new int[64]
    {
        7, 15, 23, 31, 39, 47, 55, 63, 71, 79,
        87, 95, 103, 111, 119, 127, 135, 143, 151, 159,
        167, 175, 183, 191, 199, 207, 215, 223, 231, 239,
        247, 255, 263, 271, 279, 287, 295, 303, 311, 319,
        327, 335, 343, 351, 359, 367, 375, 383, 391, 399,
        407, 415, 423, 431, 439, 447, 455, 463, 471, 479,
        487, 495, 503, 511
    };

    private static readonly uint[] Com_BitMaskTable = new uint[33]
    {
        0u, 1u, 3u, 7u, 15u, 31u, 63u, 127u, 255u, 511u,
        1023u, 2047u, 4095u, 8191u, 16383u, 32767u, 65535u, 131071u, 262143u, 524287u,
        1048575u, 2097151u, 4194303u, 8388607u, 16777215u, 33554431u, 67108863u, 134217727u, 268435455u, 536870911u,
        1073741823u, 2147483647u, 4294967295u
    };

    public byte[] Com_PackSignal(ushort Endianess, ushort Bit_Pos, ushort BitSize, ulong Src_Buf, byte[] Dest_Buf)
    {
        ulong num = 0u;
        if (BitSize != 64)
        {
            Src_Buf &= (ulong)(~(-1L << BitSize));
        }

        ushort num2 = (ushort)(Bit_Pos >> 3);
        ushort num3 = (ushort)(Bit_Pos - num2 * 8);
        num = Src_Buf << num3;
        ushort num5;
        ulong num4;
        if (num2 * 8 + 8 - Bit_Pos <= BitSize)
        {
            num4 = (ulong)(~(255 << num3));
            num5 = (ushort)(num2 * 8 + 8 - Bit_Pos);
        }
        else
        {
            num4 = ~((ulong)Com_BitMaskTable[BitSize] << num3);
            num5 = BitSize;
        }

        Dest_Buf[num2] = (byte)((Dest_Buf[num2] & num4) | num);
        while (num5 < BitSize)
        {
            ushort num6 = (ushort)(BitSize - num5);
            num2 = (ushort)(Endianess != 0 ? num2 - 1 : num2 + 1);
            num = Src_Buf >> num5;
            if (num6 >= 8)
            {
                Dest_Buf[num2] = (byte)num;
                num5 += 8;
                continue;
            }

            num4 = (byte)(255 << num6);
            Dest_Buf[num2] = (byte)(Dest_Buf[num2] & num4);
            Dest_Buf[num2] |= (byte)num;
            num5 += num6;
        }

        return Dest_Buf;
    }

    public ulong Com_UnpackSignal(int Endianess, int Bit_Pos, ushort Bit_Size, byte[] Src_Buf)
    {
        ulong num = 0u;
        ushort num2 = (ushort)(Bit_Pos >> 3);
        ushort num3;
        if (num2 * 8 + 8 - Bit_Pos <= Bit_Size)
        {
            num3 = (ushort)(num2 * 8 + 8 - Bit_Pos);
            num = (ulong)Src_Buf[num2] >> (Bit_Pos - num2 * 8);
        }
        else
        {
            num = (ulong)Src_Buf[num2] >> (Bit_Pos - num2 * 8);
            num &= (ulong)(~(255 << Bit_Size));
            num3 = Bit_Size;
        }

        while (num3 < Bit_Size)
        {
            ushort num4 = (ushort)(Bit_Size - num3);
            num2 = (ushort)(Endianess == 1 ? num2 - 1 : num2 + 1);
            if (num4 >= 8)
            {
                num = ((ulong)Src_Buf[num2] << num3) | num;
                num3 += 8;
            }
            else
            {
                num = ((ulong)((ulong)Src_Buf[num2] & (ulong)(255 >> (8 - num4))) << num3) | num;
                num3 += num4;
            }
        }

        return num;
    }

    public int GetLsbNumber(int bitStart, int bitSize)
    {
        if (bitSize > bitStart % 8 + 1)
        {
            int num = bitStart / 8;
            int num2 = bitStart % 8 + 1;
            int num3 = bitSize - num2;
            if (num3 % 8 != 0)
            {
                int num4 = num3 / 8 + 1;
                int num5 = num3 % 8;
                return FrameBit[num + num4] + 1 - num5;
            }

            int num6 = num3 / 8;
            return FrameBit[num + num6] - 7;
        }

        return bitStart - bitSize + 1;
    }
}
