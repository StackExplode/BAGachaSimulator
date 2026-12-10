using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;

internal class GatchaExpectationAnalyzer : AnalyzerBase
{
    public override string Name => "出货期望抽数(原始)";
    protected override string DocName => "GatchaExpectationAnalyzer";
    MyDictionary<int, double> Y_old, Y_new;
    public GatchaExpectationAnalyzer(ReadOnlyMemory<GachaResult> oldSamples, ReadOnlyMemory<GachaResult> newSamples) : base(oldSamples, newSamples)
    {
        Y_old = new MyDictionary<int, double>();
        Y_new = new MyDictionary<int, double>();
    }
    protected override (double oldval, double newval) _Analyze()
    {
        double oldExpectation = 0;
        double newExpectation = 0;
        foreach (var old in oldSamples.Span)
        {
            Y_old[old.GachaTotalCount] += 1;
            oldExpectation += old.GachaTotalCount;
        }
        
        foreach (var newone in newSamples.Span)
        {
            Y_new[newone.GachaTotalCount] += 1;
            newExpectation += newone.GachaTotalCount;
        }
        
        oldExpectation /= oldSamples.Length;
        newExpectation /= newSamples.Length;
        return (oldExpectation, newExpectation);
    }
    protected override void _DrawPlot(Plotter plotter)
    {
        plotter.DrawScatter(Plotter.ToSmoothDistributionCurve(Y_old), "旧抽卡机制", 0);
        plotter.DrawScatter(Plotter.ToSmoothDistributionCurve(Y_new), "新抽卡机制", 0);
    }
}

internal class GatchaExpectationAnalyzerEx : AnalyzerBase
{
    public override string Name => "出货期望抽数(扣除里程)";

    protected override string DocName => "GatchaExpectationAnalyzerEx";

    MyDictionary<int, double> Y_old, Y_new;

    public GatchaExpectationAnalyzerEx(ReadOnlyMemory<GachaResult> oldSamples, ReadOnlyMemory<GachaResult> newSamples) : base(oldSamples, newSamples)
    {
        Y_old = new MyDictionary<int, double>();
        Y_new = new MyDictionary<int, double>();
    }

    int FreeGachaCount(int totalGacha)
    {
        var fun = (int x)=>
        {
            int cnt = 0;
            if (x >= 70)
                cnt += 10;
            if(x >= 130)
                cnt += 10;
            if(x >= 150)
                cnt += 10;
            if(x >= 170)
                cnt += 10;
            return cnt;
        };
        int cnt = fun(totalGacha);
        if(totalGacha >= 200)
            cnt += fun(totalGacha - 200);
        return cnt;
    }

    protected override (double oldval, double newval) _Analyze()
    {
        double oldExpectation = 0;
        double newExpectation = 0;
        foreach (var old in oldSamples.Span)
        {
            Y_old[old.GachaTotalCount] += 1;
            oldExpectation += old.GachaTotalCount;
        }
        foreach (var newone in newSamples.Span)
        {
            Y_new[newone.GachaTotalCount - FreeGachaCount(newone.GachaTotalCount)] += 1;
            newExpectation += newone.GachaTotalCount - FreeGachaCount(newone.GachaTotalCount);
        }
        oldExpectation /= oldSamples.Length;
        newExpectation /= newSamples.Length;
        return (oldExpectation, newExpectation);
    }
    protected override void _DrawPlot(Plotter plotter)
    {
        plotter.DrawScatter(Plotter.ToSmoothDistributionCurve(Y_old), "旧抽卡机制", 0);
        plotter.DrawScatter(Plotter.ToSmoothDistributionCurve(Y_new), "新抽卡机制", 0);
    }
}
