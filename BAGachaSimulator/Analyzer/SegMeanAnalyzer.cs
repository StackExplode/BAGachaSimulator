using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;

internal class SegMeanAnalyzer<T> : AnalyzerBase<double[]> where T : INumber<T>
{
    public override double[] Diff => null;
    IReadOnlyList<T> old_data, new_data;
    T[] segpoints_old, segpoints_new;
    double[] segpoints_per;

    public SegMeanAnalyzer(IReadOnlyList<T> old_data, IReadOnlyList<T> new_data, T[] segpoints_old, T[] segpoints_new)
    {
        this.old_data = old_data;
        this.new_data = new_data;
        this.segpoints_old = segpoints_old;
        this.segpoints_new = segpoints_new;
        if (segpoints_old.Length != segpoints_new.Length)
            throw new ArgumentException("旧机制分段点与新机制分段点长度必须一致。");
    }

    public SegMeanAnalyzer(IReadOnlyList<T> old_data, IReadOnlyList<T> new_data, double[] segpoints_per)
    {
        this.old_data = old_data;
        this.new_data = new_data;
        this.segpoints_old = null;
        this.segpoints_new = null;
        this.segpoints_per = segpoints_per;
    }

    public override void RenderRTF(RichTextBox rich)
    {
        rich.Text = "不言而喻，一目了然";
    }

    protected override string ToDiffString(double[] diff)
    {
        return "(见图)";
    }

    protected override string ToResultString(double[] result)
    {
        return "(见图)";
    }

    string[] note_old, note_new;
    protected override void _Analyze()
    {
        if (segpoints_per is not null)
        {
            (OldResult, segpoints_old) = CalcRankSegmentMeansMsb(old_data, segpoints_per);
            (NewResult, segpoints_new) = CalcRankSegmentMeansMsb(new_data, segpoints_per);
        }
        else
        {
            OldResult = CalcValueSegmentMeans(old_data, segpoints_old);
            NewResult = CalcValueSegmentMeans(new_data, segpoints_new);
        }

        int bucketCount = OldResult.Length;
        note_old = new string[bucketCount];
        note_new = new string[bucketCount];

        for (int i = 0; i < bucketCount; i++)
        {
            note_old[i] = $"{OldResult[i]:F2}";
            note_new[i] = $"{NewResult[i]:F2}";
        }
    }


    string[] SegNames;
    public void SetSegNames(string[] names)
    {
        if ((segpoints_old != null && names.Length != segpoints_old.Length + 1) || (segpoints_per != null && names.Length != segpoints_per.Length + 1))
            throw new ArgumentException("分段名称数量必须与分段点数量一致。");
        SegNames = names;
    }

    protected override void _DrawPlot(Plotter plot)
    {
        plot.DrawMultiBars([OldResult, NewResult],
                            SegNames,
                            [ScottPlot.Colors.Blue, ScottPlot.Colors.Red],
                            note: [note_old, note_new],
                            legend: ["旧机制", "新机制"]);
    }

    public static T[] GetPercentilePoints(T[] data, double[] percentiles)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(percentiles);
        if (data.Length == 0)
            throw new ArgumentException("数据数组不能为空。", nameof(data));

        T[] sorted = (T[])data.Clone();
        Array.Sort(sorted);
        return GetPercentilePointsFromSorted(sorted, percentiles);
    }

    private static T[] GetPercentilePointsFromSorted(T[] sorted, double[] percentiles)
    {
        int n = sorted.Length;
        T[] result = new T[percentiles.Length];

        for (int i = 0; i < percentiles.Length; i++)
        {
            double p = percentiles[i];
            if (double.IsNaN(p) || p < 0.0 || p > 1.0)
                throw new ArgumentOutOfRangeException(nameof(percentiles), $"分位点 {p} 必须在 [0, 1] 范围内。");

            if (p == 0.0)
                result[i] = sorted[0];
            else if (p == 1.0)
                result[i] = sorted[n - 1];
            else
                result[i] = sorted[Math.Clamp((int)Math.Ceiling(p * n) - 1, 0, n - 1)];
        }

        return result;
    }

    private static (double[] Means, T[] Points) CalcRankSegmentMeansMsb(
         IReadOnlyList<T> data,
         double[] segpoints)
    {
        int bitWidth = GetSupportedBitWidth(); // 不支持的类型直接抛 NotImplementedException

        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(segpoints);

        int n = data.Count;
        if (n == 0)
            throw new ArgumentException("数据不能为空。", nameof(data));

        int m = segpoints.Length;
        for (int i = 0; i < m; i++)
        {
            double p = segpoints[i];
            if (double.IsNaN(p) || p <= 0.0 || p >= 1.0)
                throw new ArgumentOutOfRangeException(nameof(segpoints), $"分位点 {p} 必须在 (0, 1) 开区间内。");
            if (i > 0 && p <= segpoints[i - 1])
                throw new ArgumentException("分位点必须严格递增。", nameof(segpoints));
        }

        // 1. MSB 基数选择：逐 16 位精确锁定所有 m 个分位点的保序整数键
        ulong[] qKeys = FindQuantileKeysMsb(data, segpoints, bitWidth);

        T[] points = new T[m];
        for (int i = 0; i < m; i++)
        {
            points[i] = FromOrderedKey(qKeys[i]);
        }

        // 2. 对分位键去重，将值域划为 (2u + 1) 个区域：偶数=开区间，奇数=精确边界点
        ulong[] uKeys = new ulong[m];
        int u = 0;
        for (int i = 0; i < m; i++)
        {
            if (u == 0 || qKeys[i] != uKeys[u - 1])
                uKeys[u++] = qKeys[i];
        }

        int regionCount = (u << 1) + 1;
        long[] regionCounts = new long[regionCount];
        double[] regionSums = new double[regionCount];

        // 3. 最终趟扫描：按区域累加人数与数值和
        for (int i = 0; i < n; i++)
        {
            T val = data[i];
            ulong key = ToOrderedKey(val);

            int lo = 0, hi = u;
            while (lo < hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                if (uKeys[mid] < key) lo = mid + 1;
                else hi = mid;
            }

            int region = (lo < u && uKeys[lo] == key) ? (lo << 1) + 1 : (lo << 1);
            regionCounts[region]++;
            regionSums[region] += double.CreateChecked(val);
        }

        // 4. 双指针按人数分位精确切分求各段均值
        int bucketCount = m + 1;
        double[] means = new double[bucketCount];

        int r = 0;
        while (r < regionCount && regionCounts[r] == 0) r++;
        long regStart = 0;
        long regEnd = r < regionCount ? regionCounts[r] : 0;

        for (int b = 0; b < bucketCount; b++)
        {
            double segStart = b == 0 ? 0.0 : segpoints[b - 1] * n;
            double segEnd = b < m ? segpoints[b] * n : n;
            double segWidth = segEnd - segStart;
            double weightedSum = 0.0;

            while (r < regionCount && regStart < segEnd)
            {
                double overlap = Math.Min((double)regEnd, segEnd) - Math.Max((double)regStart, segStart);
                if (overlap > 0.0)
                {
                    if ((r & 1) == 0)
                    {
                        // 开区间绝不会被分位点切开，整块并入
                        weightedSum += regionSums[r];
                    }
                    else
                    {
                        // 边界点内所有元素同值，按重叠长度精确折算
                        double pointVal = double.CreateChecked(FromOrderedKey(uKeys[r >> 1]));
                        weightedSum += pointVal * overlap;
                    }
                }

                if (regEnd <= segEnd)
                {
                    regStart = regEnd;
                    r++;
                    while (r < regionCount && regionCounts[r] == 0) r++;
                    if (r < regionCount)
                        regEnd += regionCounts[r];
                }
                else
                {
                    break;
                }
            }

            means[b] = segWidth > 0.0 ? weightedSum / segWidth : double.NaN;
        }

        return (means, points);
    }

    private static ulong[] FindQuantileKeysMsb(IReadOnlyList<T> data, double[] segpoints, int bitWidth)
    {
        int n = data.Count;
        int m = segpoints.Length;
        ulong[] prefixes = new ulong[m];
        if (m == 0)
            return prefixes;

        // 1-based 目标秩：ceil(p * N)
        long[] remainingRanks = new long[m];
        for (int i = 0; i < m; i++)
        {
            remainingRanks[i] = Math.Clamp((long)Math.Ceiling(segpoints[i] * n), 1L, n);
        }

        const int Radix = 1 << 16; // 65536
        int numPasses = bitWidth >> 4; // 32-bit -> 2 趟，64-bit -> 4 趟

        // Pass 0：最高 16 位，仅需单个直方图
        {
            int shift = (numPasses - 1) * 16;
            int[] hist = ArrayPool<int>.Shared.Rent(Radix);
            try
            {
                Array.Clear(hist, 0, Radix);
                for (int i = 0; i < n; i++)
                {
                    hist[(int)(ToOrderedKey(data[i]) >> shift)]++;
                }

                long cum = 0;
                int t = 0;
                for (int b = 0; b < Radix && t < m; b++)
                {
                    int c = hist[b];
                    while (t < m && remainingRanks[t] <= cum + c)
                    {
                        prefixes[t] = (ulong)b;
                        remainingRanks[t] -= cum;
                        t++;
                    }
                    cum += c;
                }
            }
            finally
            {
                ArrayPool<int>.Shared.Return(hist);
            }
        }

        // Pass 1 .. numPasses - 1：仅对活跃前缀的下一段 16 位建直方图
        ulong[] uniquePrefixes = new ulong[m];
        int[] groupEnds = new int[m];

        for (int pass = 1; pass < numPasses; pass++)
        {
            int shift = (numPasses - 1 - pass) * 16;
            int hiShift = shift + 16;

            // 前缀天然有序，线性去重并记录每组在 [0..m) 中的结束位置
            int u = 0;
            for (int t = 0; t < m; t++)
            {
                if (u == 0 || prefixes[t] != uniquePrefixes[u - 1])
                {
                    uniquePrefixes[u] = prefixes[t];
                    u++;
                }
                groupEnds[u - 1] = t + 1;
            }

            ulong minPrefix = uniquePrefixes[0];
            ulong maxPrefix = uniquePrefixes[u - 1];
            int totalBuckets = u * Radix;

            int[] hist = ArrayPool<int>.Shared.Rent(totalBuckets);
            try
            {
                Array.Clear(hist, 0, totalBuckets);
                for (int i = 0; i < n; i++)
                {
                    ulong key = ToOrderedKey(data[i]);
                    ulong hi = key >> hiShift;
                    if (hi < minPrefix || hi > maxPrefix)
                        continue;

                    int g = FindPrefix(uniquePrefixes, u, hi);
                    if (g < 0)
                        continue;

                    int bucket = (int)((key >> shift) & 0xFFFFUL);
                    hist[(g << 16) + bucket]++;
                }

                int t = 0;
                for (int g = 0; g < u; g++)
                {
                    int offset = g << 16;
                    int tEnd = groupEnds[g];
                    long cum = 0;
                    for (int b = 0; b < Radix && t < tEnd; b++)
                    {
                        int c = hist[offset + b];
                        while (t < tEnd && remainingRanks[t] <= cum + c)
                        {
                            prefixes[t] = (prefixes[t] << 16) | (ulong)b;
                            remainingRanks[t] -= cum;
                            t++;
                        }
                        cum += c;
                    }
                }
            }
            finally
            {
                ArrayPool<int>.Shared.Return(hist);
            }
        }

        return prefixes;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int FindPrefix(ulong[] sortedPrefixes, int count, ulong target)
    {
        if (count <= 8)
        {
            for (int i = 0; i < count; i++)
            {
                if (sortedPrefixes[i] == target) return i;
            }
            return -1;
        }

        int lo = 0, hi = count - 1;
        while (lo <= hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            ulong v = sortedPrefixes[mid];
            if (v == target) return mid;
            if (v < target) lo = mid + 1;
            else hi = mid - 1;
        }
        return -1;
    }

    private static double[] CalcValueSegmentMeans(IReadOnlyList<T> data, T[] breakpoints)
    {
        int m = breakpoints.Length;
        for (int i = 1; i < m; i++)
        {
            if (breakpoints[i] < breakpoints[i - 1])
                throw new ArgumentException("分段点数组必须为非递减有序。", nameof(breakpoints));
        }

        int bucketCount = m + 1;
        double[] sums = new double[bucketCount];
        long[] counts = new long[bucketCount];

        for (int i = 0; i < data.Count; i++)
        {
            T val = data[i];
            int lo = 0, hi = m;
            while (lo < hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                if (breakpoints[mid] < val) lo = mid + 1;
                else hi = mid;
            }

            sums[lo] += double.CreateChecked(val);
            counts[lo]++;
        }

        for (int i = 0; i < bucketCount; i++)
        {
            sums[i] = counts[i] > 0 ? sums[i] / counts[i] : double.NaN;
        }

        return sums;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int GetSupportedBitWidth()
    {
        if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float))
            return 32;
        if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double))
            return 64;

        throw new NotImplementedException($"MSB 基数选择暂不支持类型 {typeof(T).Name}。");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong ToOrderedKey(T value)
    {
        if (typeof(T) == typeof(int))
            return (uint)Unsafe.As<T, int>(ref value) ^ 0x8000_0000U;
        if (typeof(T) == typeof(uint))
            return Unsafe.As<T, uint>(ref value);
        if (typeof(T) == typeof(long))
            return (ulong)Unsafe.As<T, long>(ref value) ^ 0x8000_0000_0000_0000UL;
        if (typeof(T) == typeof(ulong))
            return Unsafe.As<T, ulong>(ref value);
        if (typeof(T) == typeof(float))
        {
            float f = Unsafe.As<T, float>(ref value);
            if (float.IsNaN(f)) throw new ArgumentException("数据中不能包含 NaN。");
            uint bits = BitConverter.SingleToUInt32Bits(f == 0f ? 0f : f);
            return bits ^ ((uint)(-(int)(bits >> 31)) | 0x8000_0000U);
        }
        if (typeof(T) == typeof(double))
        {
            double d = Unsafe.As<T, double>(ref value);
            if (double.IsNaN(d)) throw new ArgumentException("数据中不能包含 NaN。");
            ulong bits = BitConverter.DoubleToUInt64Bits(d == 0.0 ? 0.0 : d);
            return bits ^ ((ulong)(-(long)(bits >> 63)) | 0x8000_0000_0000_0000UL);
        }

        throw new NotImplementedException($"MSB 基数选择暂不支持类型 {typeof(T).Name}。");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static T FromOrderedKey(ulong key)
    {
        if (typeof(T) == typeof(int))
        {
            int v = (int)((uint)key ^ 0x8000_0000U);
            return Unsafe.As<int, T>(ref v);
        }
        if (typeof(T) == typeof(uint))
        {
            uint v = (uint)key;
            return Unsafe.As<uint, T>(ref v);
        }
        if (typeof(T) == typeof(long))
        {
            long v = (long)(key ^ 0x8000_0000_0000_0000UL);
            return Unsafe.As<long, T>(ref v);
        }
        if (typeof(T) == typeof(ulong))
        {
            return Unsafe.As<ulong, T>(ref key);
        }
        if (typeof(T) == typeof(float))
        {
            uint k32 = (uint)key;
            uint mask = ((k32 >> 31) - 1U) | 0x8000_0000U;
            float v = BitConverter.UInt32BitsToSingle(k32 ^ mask);
            return Unsafe.As<float, T>(ref v);
        }
        if (typeof(T) == typeof(double))
        {
            ulong mask = ((key >> 63) - 1UL) | 0x8000_0000_0000_0000UL;
            double v = BitConverter.UInt64BitsToDouble(key ^ mask);
            return Unsafe.As<double, T>(ref v);
        }

        throw new NotImplementedException($"MSB 基数选择暂不支持类型 {typeof(T).Name}。");
    }
}
