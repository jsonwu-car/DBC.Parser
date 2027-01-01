using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Project.Comm;
using Project.DBC.Parser.Gui.Data.Validation;
using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Services;

public sealed class DecodedSignal
{
    public BigInteger RawU { get; init; }
    public BigInteger? RawBig { get; init; }
    public double RawNumber { get; init; }
    public double Phys { get; init; }
    public string RawText { get; init; } = string.Empty;
    public string PhysText { get; init; } = string.Empty;
    public bool InRange { get; init; }
}

public static class MessageFrameCodec
{
    private static readonly Regex RawIntegerRegex = new(
        @"^([+-]?)(0[xX][0-9a-fA-F]+|\d+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly SignalCodec BitCodec = new();
    private static readonly SignalValueCodec ValueCodec = new(BitCodec);

    public static string HexByteText(byte value) =>
        value.ToString("X2", CultureInfo.InvariantCulture);

    public static string FormatTestNumber(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            return value.ToString(CultureInfo.InvariantCulture);
        if (value == 0)
            return "0";
        return value.ToString("G12", CultureInfo.InvariantCulture);
    }

    public static void WriteRawBits(DbcSignal signal, BigInteger rawU, byte[] bytes)
    {
        var bits = BitLayoutHelper.SignalBits(signal);
        var length = bits.Count;
        if (length == 0)
            return;

        var totalBits = bytes.Length * 8;
        var allInRange = signal.StartBit >= 0 && bits.All(p => p >= 0 && p < totalBits);
        if (allInRange)
        {
            var raw = MaskToUlong(rawU, length);
            var intel = signal.ByteOrder != DbcByteOrder.BigEndian;
            var lsb = intel ? signal.StartBit : BitCodec.GetLsbNumber(signal.StartBit, length);
            BitCodec.Com_PackSignal(intel ? (ushort)0 : (ushort)1, (ushort)lsb, (ushort)length, raw, bytes);
            return;
        }

        var intelFallback = signal.ByteOrder != DbcByteOrder.BigEndian;
        for (var i = 0; i < length; i++)
        {
            var p = bits[i];
            if (p < 0 || p >= totalBits)
                continue;
            var shift = intelFallback ? i : length - 1 - i;
            var bitSet = !((rawU >> shift) & BigInteger.One).IsZero;
            var mask = (byte)(1 << (p & 7));
            if (bitSet)
                bytes[p >> 3] |= mask;
            else
                bytes[p >> 3] &= (byte)~mask;
        }
    }

    public static bool PackRawInteger(DbcSignal signal, BigInteger value, byte[] bytes)
    {
        var length = BitLayoutHelper.SignalBits(signal).Count;
        if (length == 0)
            return false;
        var mod = BigInteger.One << length;
        var minValue = BigInteger.Zero;
        var maxValue = mod - BigInteger.One;
        if (signal.IsSigned)
        {
            minValue = -(BigInteger.One << (length - 1));
            maxValue = (BigInteger.One << (length - 1)) - BigInteger.One;
        }

        var v = value;
        if (v < minValue)
            v = minValue;
        if (v > maxValue)
            v = maxValue;
        var rawU = v < 0 ? v + mod : v;
        WriteRawBits(signal, rawU, bytes);
        return true;
    }

    public static bool PackRawNumber(DbcSignal signal, double rawValue, byte[] bytes)
    {
        if (double.IsNaN(rawValue) || double.IsInfinity(rawValue))
            return false;
        if (signal.ValueType is DbcValueType.Float or DbcValueType.Double)
        {
            var model = ToCodecModel(signal, unscaled: true);
            ValueCodec.PackSignals(model, rawValue, bytes);
            return true;
        }

        var rounded = Math.Floor(rawValue + 0.5);
        return PackRawInteger(signal, new BigInteger(rounded), bytes);
    }

    public static bool PackPhysical(DbcSignal signal, double physical, byte[] bytes)
    {
        var factor = signal.Factor;
        var offset = signal.Offset;
        if (double.IsNaN(physical) || double.IsInfinity(physical) || double.IsNaN(factor)
            || double.IsInfinity(factor) || factor == 0)
            return false;

        var bits = BitLayoutHelper.SignalBits(signal);
        var totalBits = bytes.Length * 8;
        if (bits.Count == 0 || signal.StartBit < 0 || bits.Any(p => p < 0 || p >= totalBits))
            return PackRawNumber(signal, SignalValueCodec.PhysicalToRaw(physical, factor, offset), bytes);

        ValueCodec.PackSignals(ToCodecModel(signal), physical, bytes);
        return true;
    }

    public static DecodedSignal Decode(DbcSignal signal, byte[] bytes)
    {
        var bits = BitLayoutHelper.SignalBits(signal);
        var length = bits.Count;
        var intel = signal.ByteOrder != DbcByteOrder.BigEndian;
        var totalBits = bytes.Length * 8;
        var inRange = length > 0 && signal.StartBit >= 0 && bits.All(p => p >= 0 && p < totalBits);
        if (inRange)
        {
            var model = ToCodecModel(signal);
            var rawU = ValueCodec.ToRaw(model, bytes);
            var rawValue = ValueCodec.ToPhysical(ToCodecModel(signal, unscaled: true), bytes);
            var physical = ValueCodec.ToPhysical(model, bytes);
            if (signal.ValueType is DbcValueType.Float or DbcValueType.Double)
            {
                return new DecodedSignal
                {
                    RawU = rawU,
                    RawBig = null,
                    RawNumber = rawValue,
                    RawText = FormatTestNumber(rawValue),
                    Phys = physical,
                    PhysText = FormatTestNumber(physical),
                    InRange = true
                };
            }

            var rawBig = new BigInteger(rawU);
            if (signal.IsSigned && length > 0 && ((rawU >> (length - 1)) & 1UL) != 0)
                rawBig -= BigInteger.One << length;
            return new DecodedSignal
            {
                RawU = rawU,
                RawBig = rawBig,
                RawNumber = (double)rawBig,
                RawText = rawBig.ToString(CultureInfo.InvariantCulture),
                Phys = physical,
                PhysText = FormatTestNumber(physical),
                InRange = true
            };
        }

        return DecodeFallback(signal, bytes, bits, length, intel, totalBits);
    }

    private static DecodedSignal DecodeFallback(DbcSignal signal, byte[] bytes, List<int> bits, int length,
        bool intel, int totalBits)
    {
        var rawU = BigInteger.Zero;
        for (var i = 0; i < length; i++)
        {
            var p = bits[i];
            if (p < 0 || p >= totalBits)
                continue;
            if (((bytes[p >> 3] >> (p & 7)) & 1) == 1)
                rawU |= BigInteger.One << (intel ? i : length - 1 - i);
        }

        var factor = signal.Factor;
        var offset = signal.Offset;
        if (signal.ValueType is DbcValueType.Float or DbcValueType.Double)
        {
            double rawNumber;
            if (signal.ValueType == DbcValueType.Float)
            {
                var raw32 = (uint)(rawU & 0xFFFFFFFFu);
                rawNumber = BitConverter.Int32BitsToSingle(unchecked((int)raw32));
            }
            else
            {
                var mask = (BigInteger.One << 64) - BigInteger.One;
                var raw64 = (ulong)(rawU & mask);
                rawNumber = BitConverter.Int64BitsToDouble(unchecked((long)raw64));
            }

            var phys = SignalValueCodec.RawToPhysical(rawNumber, factor, offset);
            return new DecodedSignal
            {
                RawU = rawU,
                RawBig = null,
                RawNumber = rawNumber,
                RawText = FormatTestNumber(rawNumber),
                Phys = phys,
                PhysText = FormatTestNumber(phys),
                InRange = false
            };
        }

        var rawBig = rawU;
        if (signal.IsSigned && length > 0 && !((rawU >> (length - 1)) & BigInteger.One).IsZero)
            rawBig = rawU - (BigInteger.One << length);
        var rawNum = (double)rawBig;
        var physical = SignalValueCodec.RawToPhysical(rawNum, factor, offset);
        return new DecodedSignal
        {
            RawU = rawU,
            RawBig = rawBig,
            RawNumber = rawNum,
            RawText = rawBig.ToString(CultureInfo.InvariantCulture),
            Phys = physical,
            PhysText = FormatTestNumber(physical),
            InRange = false
        };
    }

    public static BigInteger? ParseRawBigInt(string? text)
    {
        var s = (text ?? string.Empty).Trim();
        var match = RawIntegerRegex.Match(s);
        if (!match.Success)
            return null;
        try
        {
            BigInteger magnitude;
            if (match.Groups[2].Value.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                if (!BigInteger.TryParse(
                        match.Groups[2].Value.AsSpan(2),
                        NumberStyles.HexNumber,
                        CultureInfo.InvariantCulture,
                        out magnitude))
                    return null;
            }
            else if (!BigInteger.TryParse(match.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out magnitude))
            {
                return null;
            }

            return match.Groups[1].Value == "-" ? -magnitude : magnitude;
        }
        catch
        {
            return null;
        }
    }

    public static string RawHexText(DbcSignal signal, DecodedSignal decoded)
    {
        var length = Math.Max(1, signal.Length);
        var mask = (BigInteger.One << length) - BigInteger.One;
        var digits = Math.Max(2, (int)Math.Ceiling(length / 4.0));
        return "0x" + (decoded.RawU & mask).ToString("X", CultureInfo.InvariantCulture).PadLeft(digits, '0');
    }

    public static string FormatRangeText(DbcSignal signal, double min, double max, string unit)
    {
        var unitText = string.IsNullOrEmpty(unit) ? string.Empty : " " + unit;
        return $"[{DbcInputValidator.FormatNumber(min)} | {DbcInputValidator.FormatNumber(max)}]{unitText}";
    }

    private static CodecModel ToCodecModel(DbcSignal signal, bool unscaled = false)
    {
        var length = Math.Clamp(signal.Length, 0, 64);
        var valueType = signal.ValueType switch
        {
            DbcValueType.Float => SignalValueType.FLOAT32_IEEE,
            DbcValueType.Double => SignalValueType.FLOAT64_IEEE,
            _ => length <= 8 ? SignalValueType.UBYTE
                : length <= 16 ? SignalValueType.UWORD
                : length <= 32 ? SignalValueType.ULONG
                : SignalValueType.UINT64
        };
        return new CodecModel
        {
            StartBit = (uint)Math.Max(0, signal.StartBit),
            Size = (uint)length,
            ValueType = valueType,
            Factor = unscaled ? 1.0 : signal.Factor,
            Offset = unscaled ? 0.0 : signal.Offset,
            ByteOrder = signal.ByteOrder == DbcByteOrder.BigEndian ? ByteOrder.Motorola_MSB : ByteOrder.Inter,
            IsSigned = signal.IsSigned
        };
    }

    private static ulong MaskToUlong(BigInteger value, int bits)
    {
        if (bits <= 0)
            return 0;
        if (bits >= 64)
            return bits == 64
                ? (ulong)(value & ((BigInteger.One << 64) - BigInteger.One))
                : (ulong)(value & ((BigInteger.One << 64) - BigInteger.One));
        return (ulong)(value & ((BigInteger.One << bits) - BigInteger.One));
    }
}
