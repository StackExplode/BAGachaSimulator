using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer_old;

[Obsolete("废弃！", true)]
internal class MesuPigStoneAnalyzer : AnalyzerBase
{
    MyDictionary<int, double> Y_old, Y_new;
    public MesuPigStoneAnalyzer(ReadOnlyMemory<GachaResult> oldSamples, ReadOnlyMemory<GachaResult> newSamples) : base(oldSamples, newSamples)
    {
        Y_new = new MyDictionary<int, double>();
        Y_old = new MyDictionary<int, double>();
    }

    public override string Name => "母猪石期望";

    protected override string DocName => "MesuPigStoneAnalyzer";

    private int ExtraMesuPigStoneCount(int totalGacha)
    {
        int cnt = 0;
        if (totalGacha >= 30)
            cnt += 10;
        if (totalGacha >= 110)
            cnt += 20;
        if (totalGacha >= 230)
            cnt += 10;
        if (totalGacha >= 310)
            cnt += 20;
        return cnt;
    }

    protected override (double oldval, double newval) _Analyze()
    {
        double oldExpectation = 0;
        double newExpectation = 0;
        foreach (var old in oldSamples.Span)
        {
            Y_old[old.MesuPigStoneCount] += 1;
            oldExpectation += old.MesuPigStoneCount;
        }
        foreach (var newone in newSamples.Span)
        {
            Y_new[newone.MesuPigStoneCount + ExtraMesuPigStoneCount(newone.GachaTotalCount)] += 1;
            newExpectation += newone.MesuPigStoneCount + ExtraMesuPigStoneCount(newone.GachaTotalCount);
        }
        
        oldExpectation /= oldSamples.Length;
        newExpectation /= newSamples.Length;
        return (oldExpectation, newExpectation);
    }

    protected override void _DrawPlot(Plotter plotter)
    {
        plotter.DrawScatter(Plotter.ToSmoothDistributionCurve(Y_old), "旧抽卡机制");
        plotter.DrawScatter(Plotter.ToSmoothDistributionCurve(Y_new), "新抽卡机制");
    }
}
