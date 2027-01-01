using Project.DBC.Parser.Model;

namespace Project.DBC.Parser.Gui.Services;

public sealed class ConflictInfo
{
    public string Other { get; init; } = string.Empty;
    public List<int> Bits { get; init; } = new();
}

public sealed class ConflictPair
{
    public string A { get; init; } = string.Empty;
    public string B { get; init; } = string.Empty;
    public List<int> Bits { get; init; } = new();
    public bool Multiplex { get; init; }
}

public sealed class LayoutAnalysis
{
    public int TotalBits { get; init; }
    public int UsedBits { get; init; }
    public int FreeBits { get; init; }
    public List<ConflictPair> ConflictPairs { get; init; } = new();
    public Dictionary<string, List<ConflictInfo>> ConflictMap { get; init; } = new();
    public Dictionary<string, List<int>> OutOfRange { get; init; } = new();

    public bool HasIssues => ConflictPairs.Count > 0 || OutOfRange.Count > 0;
}

public static class BitLayoutHelper
{
    public static List<int> SignalBits(DbcSignal signal)
    {
        var result = new List<int>();
        var length = Math.Clamp(signal.Length, 0, 64);
        var start = signal.StartBit;
        if (signal.ByteOrder == DbcByteOrder.BigEndian)
        {
            var bit = start;
            for (var i = 0; i < length; i++)
            {
                result.Add(bit);
                bit = bit % 8 == 0 ? bit + 15 : bit - 1;
            }
        }
        else
        {
            for (var i = 0; i < length; i++)
                result.Add(start + i);
        }

        return result;
    }

    public static bool BitsInRange(DbcSignal signal, int startOverride, int lengthOverride, int totalBits)
    {
        var test = new DbcSignal(signal.Name)
        {
            StartBit = startOverride,
            Length = lengthOverride,
            ByteOrder = signal.ByteOrder,
            MultiplexKind = signal.MultiplexKind,
            MultiplexValue = signal.MultiplexValue
        };
        var bits = SignalBits(test);
        if (bits.Count == 0)
            return false;
        return bits.All(b => b >= 0 && b < totalBits) && bits.Distinct().Count() == bits.Count;
    }

    public static bool BitsInRange(DbcMessage message, DbcSignal signal, int startOverride, int lengthOverride) =>
        BitsInRange(signal, startOverride, lengthOverride, message.Dlc * 8);

    public static int MaxLengthAtStart(DbcMessage message, DbcSignal signal)
    {
        var total = message.Dlc * 8;
        var max = 0;
        for (var len = 1; len <= Math.Min(64, total); len++)
        {
            if (BitsInRange(signal, signal.StartBit, len, total))
                max = len;
            else
                break;
        }

        return max;
    }

    public static bool SignalsConflict(DbcSignal a, DbcSignal b)
    {
        if (a.IsMultiplexed && b.IsMultiplexed && a.MultiplexValue != b.MultiplexValue)
            return false;
        var setA = SignalBits(a).ToHashSet();
        return SignalBits(b).Any(setA.Contains);
    }

    public static LayoutAnalysis AnalyzeLayout(DbcMessage message)
    {
        var total = Math.Max(0, message.Dlc * 8);
        var infos = message.Signals.Select(sig => (Signal: sig, Bits: SignalBits(sig))).ToList();
        var conflictPairs = new List<ConflictPair>();
        var conflictMap = new Dictionary<string, List<ConflictInfo>>();
        var outOfRange = new Dictionary<string, List<int>>();
        var inRangeUsed = new HashSet<int>();

        foreach (var info in infos)
        {
            var bad = info.Bits.Where(b => b < 0 || b >= total).ToList();
            if (bad.Count > 0)
                outOfRange[info.Signal.Name] = bad;
            foreach (var bit in info.Bits)
            {
                if (bit >= 0 && bit < total)
                    inRangeUsed.Add(bit);
            }
        }

        for (var i = 0; i < infos.Count; i++)
        {
            for (var j = i + 1; j < infos.Count; j++)
            {
                var a = infos[i].Signal;
                var b = infos[j].Signal;
                if (a.IsMultiplexed && b.IsMultiplexed && a.MultiplexValue != b.MultiplexValue)
                    continue;
                var setA = infos[i].Bits.ToHashSet();
                var shared = infos[j].Bits.Where(setA.Contains).Distinct().OrderBy(x => x).ToList();
                if (shared.Count == 0)
                    continue;
                conflictPairs.Add(new ConflictPair
                {
                    A = a.Name,
                    B = b.Name,
                    Bits = shared,
                    Multiplex = a.IsMultiplexed && b.IsMultiplexed
                });
                AddConflict(conflictMap, a.Name, new ConflictInfo { Other = b.Name, Bits = shared });
                AddConflict(conflictMap, b.Name, new ConflictInfo { Other = a.Name, Bits = shared });
            }
        }

        return new LayoutAnalysis
        {
            TotalBits = total,
            UsedBits = inRangeUsed.Count,
            FreeBits = Math.Max(0, total - inRangeUsed.Count),
            ConflictPairs = conflictPairs,
            ConflictMap = conflictMap,
            OutOfRange = outOfRange
        };
    }

    private static void AddConflict(Dictionary<string, List<ConflictInfo>> map, string name, ConflictInfo info)
    {
        if (!map.TryGetValue(name, out var list))
            map[name] = list = new List<ConflictInfo>();
        list.Add(info);
    }

    public static string FormatBitRanges(IEnumerable<int>? bits)
    {
        if (bits is null)
            return string.Empty;
        var sorted = bits.Distinct().OrderBy(x => x).ToList();
        if (sorted.Count == 0)
            return string.Empty;
        var parts = new List<string>();
        var start = sorted[0];
        var prev = sorted[0];
        for (var i = 1; i < sorted.Count; i++)
        {
            if (sorted[i] == prev + 1)
            {
                prev = sorted[i];
                continue;
            }

            parts.Add(start == prev ? $"bit {start}" : $"bit {start}–{prev}");
            start = prev = sorted[i];
        }

        parts.Add(start == prev ? $"bit {start}" : $"bit {start}–{prev}");
        return string.Join("、", parts);
    }

    public static string IssueText(LayoutAnalysis layout)
    {
        var parts = new List<string>();
        if (layout.ConflictPairs.Count > 0)
            parts.Add($"{layout.ConflictPairs.Count} overlap");
        if (layout.OutOfRange.Count > 0)
            parts.Add($"{layout.OutOfRange.Count} out of range");
        return parts.Count > 0 ? string.Join(" · ", parts) : "Layout valid";
    }

    private static List<int> CandidateStarts(DbcMessage message, DbcSignal signal)
    {
        var total = message.Dlc * 8;
        var aligned = new List<int>();
        var rest = new List<int>();
        for (var start = 0; start < total; start++)
        {
            if (!BitsInRange(signal, start, signal.Length, total))
                continue;
            if (signal.ByteOrder == DbcByteOrder.BigEndian)
            {
                if (start % 8 == 7)
                    aligned.Add(start);
                else
                    rest.Add(start);
            }
            else
            {
                rest.Add(start);
            }
        }

        return signal.ByteOrder == DbcByteOrder.BigEndian
            ? aligned.Concat(rest).ToList()
            : rest;
    }

    public static int? FindFreeStart(DbcMessage message, DbcSignal signal, IEnumerable<DbcSignal> others, int? nearStart = null)
    {
        var candidates = CandidateStarts(message, signal);
        if (nearStart is not null)
            candidates = candidates.OrderBy(c => Math.Abs(c - nearStart.Value)).ToList();
        foreach (var start in candidates)
        {
            var test = CloneForStart(signal, start);
            if (!others.Any(other => SignalsConflict(test, other)))
                return start;
        }

        return null;
    }

    public static int AutoArrange(DbcMessage message)
    {
        var ordered = message.Signals.Select((sig, index) => (sig, index))
            .OrderBy(x => x.sig.StartBit).ThenBy(x => x.index)
            .Select(x => x.sig).ToList();
        var placed = new List<DbcSignal>();
        var failed = 0;
        foreach (var sig in ordered)
        {
            var start = FindFreeStart(message, sig, placed);
            if (start is null)
            {
                failed++;
                continue;
            }

            sig.StartBit = start.Value;
            placed.Add(sig);
        }

        if (failed == 0)
        {
            message.Signals.Clear();
            message.Signals.AddRange(ordered);
        }

        return failed;
    }

    private static DbcSignal CloneForStart(DbcSignal signal, int start)
    {
        var test = new DbcSignal(signal.Name)
        {
            StartBit = start,
            Length = signal.Length,
            ByteOrder = signal.ByteOrder,
            MultiplexKind = signal.MultiplexKind,
            MultiplexValue = signal.MultiplexValue
        };
        return test;
    }
}
