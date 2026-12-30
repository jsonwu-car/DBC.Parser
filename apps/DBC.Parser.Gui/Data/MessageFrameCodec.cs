using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using DBC.Parser.Gui.Data.Validation;
using DBC.Parser.Model;

namespace DBC.Parser.Gui.Data;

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
        var intel = signal.ByteOrder != DbcByteOrder.BigEndian;
        var totalBits = bytes.Length * 8;
        for (var i = 0; i < length; i++)
        {
            var p = bits[i];
            if (p < 0 || p >= totalBits)
                continue;
            var shift = intel ? i : length - 1 - i;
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
            BigInteger rawU;
            if (signal.ValueType == DbcValueType.Float)
            {
                var data = BitConverter.GetBytes((float)rawValue);
                rawU = new BigInteger(data, isUnsigned: true, isBigEndian: false);
            }
            else
            {
                var data = BitConverter.GetBytes(rawValue);
                rawU = new BigInteger(data, isUnsigned: true, isBigEndian: false);
            }

            WriteRawBits(signal, rawU, bytes);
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
        return PackRawNumber(signal, (physical - offset) / factor, bytes);
    }

    public static DecodedSignal Decode(DbcSignal signal, byte[] bytes)
    {
        var bits = BitLayoutHelper.SignalBits(signal);
        var length = bits.Count;
        var intel = signal.ByteOrder != DbcByteOrder.BigEndian;
        var totalBits = bytes.Length * 8;
        var rawU = BigInteger.Zero;
        foreach (var (p, i) in bits.Select((p, i) => (p, i)))
        {
            if (p < 0 || p >= totalBits)
                continue;
            if (((bytes[p >> 3] >> (p & 7)) & 1) == 1)
                rawU |= BigInteger.One << (intel ? i : length - 1 - i);
        }

        var factor = signal.Factor;
        var offset = signal.Offset;
        var inRange = length > 0 && bits.All(b => b >= 0 && b < totalBits);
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

            var phys = rawNumber * factor + offset;
            return new DecodedSignal
            {
                RawU = rawU,
                RawBig = null,
                RawNumber = rawNumber,
                RawText = FormatTestNumber(rawNumber),
                Phys = phys,
                PhysText = FormatTestNumber(phys),
                InRange = inRange
            };
        }

        var rawBig = rawU;
        if (signal.IsSigned && length > 0 && !((rawU >> (length - 1)) & BigInteger.One).IsZero)
            rawBig = rawU - (BigInteger.One << length);
        var rawNum = (double)rawBig;
        var physical = rawNum * factor + offset;
        return new DecodedSignal
        {
            RawU = rawU,
            RawBig = rawBig,
            RawNumber = rawNum,
            RawText = rawBig.ToString(CultureInfo.InvariantCulture),
            Phys = physical,
            PhysText = FormatTestNumber(physical),
            InRange = inRange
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
}
