namespace Project.Comm;

public sealed class SignalValueCodec : ISignalValueCodec
{
    private readonly ISignalCodec _codec;

    public SignalValueCodec()
    {
        _codec = new SignalCodec();
    }

    public SignalValueCodec(ISignalCodec codec)
    {
        _codec = codec;
    }

    public static double RawToPhysical(double raw, double factor, double offset) => raw * factor + offset;

    public static double PhysicalToRaw(double physical, double factor, double offset) => (physical - offset) / factor;

    private ulong GetRaw(bool isLittleEndian, uint startBit, uint size, byte[] srcData)
    {
        ushort endianess = isLittleEndian ? (ushort)0 : (ushort)1;
        ushort lsb = isLittleEndian ? (ushort)startBit : (ushort)_codec.GetLsbNumber((int)startBit, (int)size);
        return _codec.Com_UnpackSignal(endianess, lsb, (ushort)size, srcData);
    }

    public double ToPhysical(CodecModel codecModel, byte[] srcData)
    {
        ulong raw = GetRaw(codecModel.IsLittleEndian, codecModel.StartBit, codecModel.Size, srcData);
        if (codecModel.IsSigned && codecModel.ValueType is not (SignalValueType.FLOAT32_IEEE or SignalValueType.FLOAT64_IEEE))
        {
            var signedRaw = SignExtend(raw, codecModel.Size);
            return RawToPhysical(signedRaw, codecModel.Factor, codecModel.Offset);
        }

        byte[] bytes = BitConverter.GetBytes(raw);
        if (codecModel.ValueType == SignalValueType.FLOAT32_IEEE)
        {
            float temp = BitConverter.ToSingle(bytes, 0);
            return RawToPhysical(temp, codecModel.Factor, codecModel.Offset);
        }
        if (codecModel.ValueType == SignalValueType.FLOAT64_IEEE)
        {
            double temp = BitConverter.ToDouble(bytes, 0);
            return RawToPhysical(temp, codecModel.Factor, codecModel.Offset);
        }
        if (codecModel.ValueType == SignalValueType.SBYTE)
        {
            sbyte svalue = (sbyte)bytes[0];
            return RawToPhysical(svalue, codecModel.Factor, codecModel.Offset);
        }
        if (codecModel.ValueType == SignalValueType.SWORD)
        {
            short int16 = BitConverter.ToInt16(bytes, 0);
            return RawToPhysical(int16, codecModel.Factor, codecModel.Offset);
        }
        if (codecModel.ValueType == SignalValueType.SLONG)
        {
            int int32 = BitConverter.ToInt32(bytes, 0);
            return RawToPhysical(int32, codecModel.Factor, codecModel.Offset);
        }
        if (codecModel.ValueType == SignalValueType.A_INT64)
        {
            long int64 = BitConverter.ToInt64(bytes, 0);
            return RawToPhysical(int64, codecModel.Factor, codecModel.Offset);
        }
        if (codecModel.ValueType == SignalValueType.UBYTE)
        {
            return RawToPhysical(bytes[0], codecModel.Factor, codecModel.Offset);
        }
        if (codecModel.ValueType == SignalValueType.UWORD)
        {
            ushort uint16 = BitConverter.ToUInt16(bytes, 0);
            return RawToPhysical(uint16, codecModel.Factor, codecModel.Offset);
        }
        if (codecModel.ValueType == SignalValueType.ULONG)
        {
            uint uint32 = BitConverter.ToUInt32(bytes, 0);
            return RawToPhysical(uint32, codecModel.Factor, codecModel.Offset);
        }
        if (codecModel.ValueType == SignalValueType.UINT64)
        {
            ulong uint64 = BitConverter.ToUInt64(bytes, 0);
            return RawToPhysical(uint64, codecModel.Factor, codecModel.Offset);
        }

        return RawToPhysical(raw, codecModel.Factor, codecModel.Offset);
    }

    public ulong ToRaw(CodecModel codecModel, byte[] srcData)
    {
        return GetRaw(codecModel.IsLittleEndian, codecModel.StartBit, codecModel.Size, srcData);
    }

    public byte[] PackSignals(CodecModel codecModel, double physical, byte[] srcPack)
    {
        ulong newRaw = 0;
        if (codecModel.ValueType == SignalValueType.FLOAT32_IEEE)
        {
            float originalFloat = (float)PhysicalToRaw(physical, codecModel.Factor, codecModel.Offset);
            byte[] bytes = BitConverter.GetBytes(originalFloat);
            if (BitConverter.IsLittleEndian)
            {
                newRaw = (ulong)(bytes[3] << 24 | bytes[2] << 16 | bytes[1] << 8 | bytes[0]);
            }
            else
            {
                newRaw = (ulong)(bytes[0] << 24 | bytes[1] << 16 | bytes[2] << 8 | bytes[3]);
            }
        }
        else if (codecModel.ValueType == SignalValueType.FLOAT64_IEEE)
        {
            double originalDouble = PhysicalToRaw(physical, codecModel.Factor, codecModel.Offset);
            byte[] bytes = BitConverter.GetBytes(originalDouble);
            if (BitConverter.IsLittleEndian)
            {
                newRaw = (ulong)bytes[7] << 56 | (ulong)bytes[6] << 48 | (ulong)bytes[5] << 40 | (ulong)bytes[4] << 32
                       | (ulong)bytes[3] << 24 | (ulong)bytes[2] << 16 | (ulong)bytes[1] << 8 | bytes[0];
            }
            else
            {
                newRaw = (ulong)bytes[0] << 56 | (ulong)bytes[1] << 48 | (ulong)bytes[2] << 40 | (ulong)bytes[3] << 32
                       | (ulong)bytes[4] << 24 | (ulong)bytes[5] << 16 | (ulong)bytes[6] << 8 | bytes[7];
            }
        }
        else if (codecModel.ValueType == SignalValueType.A_INT64 || codecModel.ValueType == SignalValueType.UINT64)
        {
            long raw = (long)Math.Round(PhysicalToRaw(physical, codecModel.Factor, codecModel.Offset), 0);
            newRaw = (ulong)raw;
        }
        else
        {
            uint raw = unchecked((uint)Math.Round(PhysicalToRaw(physical, codecModel.Factor, codecModel.Offset), 0));
            newRaw = raw;
        }

        ushort lsb = codecModel.IsLittleEndian ? (ushort)codecModel.StartBit : (ushort)_codec.GetLsbNumber((int)codecModel.StartBit, (int)codecModel.Size);
        ushort endianess = codecModel.IsLittleEndian ? (ushort)0 : (ushort)1;
        return _codec.Com_PackSignal(endianess, lsb, (ushort)codecModel.Size, newRaw, srcPack);
    }

    private static long SignExtend(ulong raw, uint size)
    {
        if (size == 0)
            return 0;
        if (size >= 64)
            return unchecked((long)raw);
        var signBit = 1UL << (int)(size - 1);
        if ((raw & signBit) == 0)
            return (long)raw;
        var mask = (1UL << (int)size) - 1;
        return unchecked((long)(raw | ~mask));
    }
}
