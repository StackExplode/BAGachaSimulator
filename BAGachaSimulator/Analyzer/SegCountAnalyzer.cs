using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;

internal class SegCountAnalyzer<T> : AnalyzerBase<double[]> where T : INumber<T>
{
    public override double[] Diff => null;


    IAnalyzer<MyDictionary<T, int>> freq;
    T[] segpoits_old;
    T[] segpoits_new;
    double[] segpoits_per;

    public SegCountAnalyzer(IAnalyzer<MyDictionary<T, int>> freq, T[] segpoints_old, T[] segpoints_new)
    {
        this.freq = freq;
        this.segpoits_old = segpoints_old;
        this.segpoits_new = segpoints_new;
        if(segpoints_old.Length != segpoints_new.Length)
            throw new ArgumentException("旧机制分段点与新机制分段点长度必须一致。");
        AddDependency(freq);
    }

    public SegCountAnalyzer(IAnalyzer<MyDictionary<T, int>> freq, double[] segpoints)  
    {
        this.freq = freq;
        this.segpoits_per = segpoints;
        AddDependency(freq);
    }

    public static T[] GetPercentilePoints(IReadOnlyDictionary<T, int> frequencyMap,double[] percentiles)
    {
        ArgumentNullException.ThrowIfNull(frequencyMap);
        ArgumentNullException.ThrowIfNull(percentiles);

        int capacity = frequencyMap.Count;
        if (capacity == 0)
            throw new ArgumentException("频次字典不能为空。", nameof(frequencyMap));

        // 1. 提取有效项：必须跳过 count == 0，确保后续前缀和严格单调递增
        T[] keys = new T[capacity];
        long[] prefixSums = new long[capacity];
        int validCount = 0;

        foreach (var (key, count) in frequencyMap)
        {
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(frequencyMap), $"键 {key} 的频次不能为负数。");
            if (count == 0)
                continue;

            keys[validCount] = key;
            prefixSums[validCount] = count;
            validCount++;
        }

        if (validCount == 0)
            throw new ArgumentException("总样本数必须大于 0。", nameof(frequencyMap));

        // 2. 按键升序同步排序（INumber<T> 已继承 IComparable<T>）
        Array.Sort(keys, prefixSums, 0, validCount);

        // 3. 原地计算前缀和（用 long 防止大样本模拟溢出 int）
        for (int i = 1; i < validCount; i++)
        {
            prefixSums[i] += prefixSums[i - 1];
        }
        long totalCount = prefixSums[validCount - 1];

        // 4. 二分查找每个百分点对应的真实数值点
        T[] result = new T[percentiles.Length];
        for (int i = 0; i < percentiles.Length; i++)
        {
            double p = percentiles[i];
            if (double.IsNaN(p) || p < 0.0 || p > 1.0)
                throw new ArgumentOutOfRangeException(nameof(percentiles), $"百分点 {p} 必须在 [0, 1] 范围内。");

            if (p == 0.0)
            {
                result[i] = keys[0];
                continue;
            }
            if (p == 1.0)
            {
                result[i] = keys[validCount - 1];
                continue;
            }

            // 计算 1-based 目标秩：满足累计频次 >= ceil(p * N) 的第一个位置
            long targetRank = (long)Math.Ceiling(p * totalCount);
            targetRank = Math.Clamp(targetRank, 1L, totalCount);

            int idx = Array.BinarySearch(prefixSums, 0, validCount, targetRank);
            if (idx < 0)
            {
                idx = ~idx; // 未精确命中时，~idx 即为第一个严格大于 targetRank 的索引
            }

            result[i] = keys[idx];
        }

        return result;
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
        if(segpoits_per is not null)
        {
            segpoits_old = GetPercentilePoints(freq.OldResult, segpoits_per);
            segpoits_new = GetPercentilePoints(freq.NewResult, segpoits_per);
        }

        OldResult = new double[segpoits_old.Length + 1];
        NewResult = new double[segpoits_new.Length + 1];

        foreach (var kv in freq.OldResult)
        {
            for (int i = 0; i < segpoits_old.Length; i++)
            {
                if (kv.Key <= segpoits_old[i])
                {
                    OldResult[i] += kv.Value;
                    break;
                }
            }
            if(kv.Key > segpoits_old[^1])
            {
                OldResult[^1] += kv.Value;
            }
        }

        foreach (var kv in freq.NewResult)
        {
            for (int i = 0; i < segpoits_new.Length; i++)
            {
                if (kv.Key <= segpoits_new[i])
                {
                    NewResult[i] += kv.Value;
                    break;
                }
            }
            if (kv.Key > segpoits_new[^1])
            {
                NewResult[^1] += kv.Value;
            }
        }

        note_old = new string[OldResult.Length];
        note_new = new string[NewResult.Length];
        var total_old = freq.OldResult.Sum(x => x.Value);
        var total_new = freq.NewResult.Sum(x => x.Value);
        for(int i=0;i< note_old.Length;i++)
        {
            note_old[i] = $"{OldResult[i].ToShortString("F1")}\n{(OldResult[i] / total_old * 100):F2}%";
            note_new[i] = $"{NewResult[i].ToShortString("F1")}\n{(NewResult[i] / total_new * 100):F2}%";
        }
    }

    string[] SegNames;
    public void SetSegNames(string[] names)
    {
        if ((segpoits_old != null && names.Length != segpoits_old.Length + 1) || (segpoits_per != null && names.Length != segpoits_per.Length + 1))
            throw new ArgumentException("分段名称数量必须与分段点数量一致。");
        SegNames = names;
    }

    protected override void _DrawPlot(Plotter plot)
    {
        plot.DrawMultiBars([OldResult,NewResult],
                            SegNames,
                            [ScottPlot.Colors.Blue, ScottPlot.Colors.Red],
                            note: [note_old, note_new],
                            legend: ["旧机制", "新机制"]);
    }

    

}
