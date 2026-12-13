using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;

internal class QuantileAnalyzer : AnalyzerBase<double[]>
{
    double[] diff;
    public override double[] Diff => diff;
    double[] quan;
    IAnalyzer<MyDictionary<int, int>> freq;
    FrequencyQuantileCalculator calc_old,calc_new;
    public QuantileAnalyzer(IAnalyzer<MyDictionary<int,int>> freq, double[] q)
    {
        this.freq = freq;
        this.quan = q;
        AddDependency(freq);
        diff = new double[quan.Length];
        OldResult = new double[quan.Length];
        NewResult = new double[quan.Length];
    }

    public override void RenderRTF(RichTextBox rich)
    {
        RtfTableBuilder table = new RtfTableBuilder( [100, 100, 100, 100 ]);
        table.AddRow(["分位点", "新机制" , "旧机制", "差值"], bold: true);
        for(int i = 0; i < quan.Length; i++)
        {
            double percent = OldResult[i] != 0 ? (diff[i] / OldResult[i]) * 100 : 0;
            table.AddRow([$"{quan[i]*100}%", NewResult[i].ToString("F2"), OldResult[i].ToString("F2"), $"{diff[i].ToSignedString("F2")}({percent.ToSignedString("F2")}%)"]);
        }
        rich.Rtf = table.Build();
    }

    protected override string ToDiffString(double[] diff)
    {
        return "(见分析)";
    }

    protected override string ToResultString(double[] result)
    {
        return "(见分析)";
    }

    protected override void _Analyze()
    {
        calc_old = new FrequencyQuantileCalculator(freq.OldResult);
        calc_new = new FrequencyQuantileCalculator(freq.NewResult);
        for (int i = 0; i < quan.Length; i++)
        {
            OldResult[i] = calc_old.Quantile(quan[i]);
            NewResult[i] = calc_new.Quantile(quan[i]);
            diff[i] = NewResult[i] - OldResult[i];
        }
    }

    protected override void _DrawPlot(Plotter plot)
    {
        //throw new NotImplementedException();
    }
}

internal class BoxLineAnalyzer : QuantileAnalyzer
{
    public BoxLineAnalyzer(IAnalyzer<MyDictionary<int, int>> freq) : base(freq, [0, 0.25, 0.5, 0.75, 1])
    {
    }

    protected override void _DrawPlot(Plotter plot)
    {
        plot.DrawQuantileBoxPlot([OldResult, NewResult],
            ["旧机制", "新机制"],
            valueFormat: "F2"
        );
    }
}

internal class BoxLineWithMeanAnalyzer : BoxLineAnalyzer
{
    IAnalyzer<double> meanAnalyzer;

    public BoxLineWithMeanAnalyzer(IAnalyzer<MyDictionary<int, int>> freq, IAnalyzer<double> meanAnalyzer) : base(freq)
    {
        this.meanAnalyzer = meanAnalyzer;
    }

    protected override void _DrawPlot(Plotter plot)
    {
        plot.DrawQuantileBoxPlot([OldResult, NewResult],
            ["旧机制", "新机制"],
            [meanAnalyzer.OldResult, meanAnalyzer.NewResult],
            valueFormat: "F2"
        );
    }
}


internal sealed class FrequencyQuantileCalculator
{
    private readonly int[] _keys;
    private readonly long[] _prefixSums;
    public long TotalCount { get; }

    public FrequencyQuantileCalculator(IReadOnlyDictionary<int, int> freqMap)
    {
        // 过滤掉 count <= 0 的项，保证前缀和严格递增（避免 BinarySearch 命中重复值）
        var pairs = freqMap.Where(kv => kv.Value > 0).ToArray();
        Array.Sort(pairs, (a, b) => a.Key.CompareTo(b.Key));

        _keys = new int[pairs.Length];
        _prefixSums = new long[pairs.Length];

        long sum = 0;
        for (int i = 0; i < pairs.Length; i++)
        {
            _keys[i] = pairs[i].Key;
            sum += pairs[i].Value;
            _prefixSums[i] = sum;
        }
        TotalCount = sum;
    }

    // 获取第 rank 个顺序统计量（1-based: 1 <= rank <= TotalCount）
    public int GetOrderStatistic(long rank)
    {
        int idx = Array.BinarySearch(_prefixSums, rank);
        if (idx < 0) idx = ~idx; // 未精确命中时，~idx 即为首个 > rank 的位置
        return _keys[idx];
    }

    // 默认使用 R-8（与 MathNet.Numerics Statistics.Quantile 默认口径一致）
    // 如果要对齐 Excel/NumPy (R-7)，改为: double h = 1.0 + (TotalCount - 1) * p;
    public double Quantile(double p)
    {
        if (TotalCount == 0) return double.NaN;
        if (p <= 0.0) return _keys[0];
        if (p >= 1.0) return _keys[^1];

        // Hyndman-Fan R-8 公式 (Math.NET 默认)
        double h = (TotalCount + 1.0 / 3.0) * p + 1.0 / 3.0;
        if (h <= 1.0) return _keys[0];
        if (h >= TotalCount) return _keys[^1];

        long lo = (long)Math.Floor(h);
        long hi = (long)Math.Ceiling(h);

        int vLo = GetOrderStatistic(lo);
        if (lo == hi) return vLo;

        int vHi = GetOrderStatistic(hi);
        return vLo == vHi ? vLo : vLo + (h - lo) * (vHi - vLo);
    }
}
