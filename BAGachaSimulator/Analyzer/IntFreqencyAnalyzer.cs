using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;

internal class IntFreqencyAnalyzer<K> : AnalyzerBase<IDictionary<int, int>> 
{
    public override IDictionary<int, int> Diff => null;

    public override string AnalyzerName { get; set; } = "整数频度分析";

    public override bool IsHidden => true;

    ReadOnlyDataAccessory<int, K> oldSamples, newSamples;
    IDictionary<int, int> old, @new;

    public IntFreqencyAnalyzer(ReadOnlyMemory<K> oldSamples,
        ReadOnlyMemory<K> newSamples,
        Expression<Func<K, int>> expr1,
        Expression<Func<K, int>> expr2 = null
        )
    {
        this.oldSamples = new ReadOnlyDataAccessory<int, K>(oldSamples, expr1);
        this.newSamples = new ReadOnlyDataAccessory<int, K>(newSamples, expr2 ?? expr1);
        old = OldResult = new MyDictionary<int,int>();
        @new = NewResult = new MyDictionary<int, int>();
    }

    public override void RenderRTF(RichTextBox rich)
    {
        
    }

    protected override string ToDiffString(IDictionary<int, int> diff)
    {
        return "";
    }

    protected override string ToResultString(IDictionary<int, int> result)
    {
        return "";
    }

    protected override void _Analyze()
    {
        foreach (var item in oldSamples)
        {
            old[item]++;
        }
        foreach (var item in newSamples)
        {
            @new[item]++;
        }
    }

    public bool IsPlotSmooth { get; set; } = false;

    

    protected override void _DrawPlot(Plotter plot)
    {
        if (IsPlotSmooth)
        {
            plot.DrawScatter(Plotter.ToSmoothDistributionCurve(old), "旧机制", ScottPlot.Colors.Blue);
            plot.DrawScatter(Plotter.ToSmoothDistributionCurve(@new), "新机制", ScottPlot.Colors.Red);
        }
        else
        {
            plot.DrawScatter(old, "旧机制", ScottPlot.Colors.Blue);
            plot.DrawScatter(@new, "新机制", ScottPlot.Colors.Red);
        }
    }
}
