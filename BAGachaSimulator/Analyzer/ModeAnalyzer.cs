using MathNet.Numerics.Statistics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;

internal class ModeAnalyzer<T> : NumberAnalyzer<T> where T : INumber<T>
{
    IAnalyzer<IDictionary<T, int>> freq;
    public ModeAnalyzer(IAnalyzer<IDictionary<T, int>> freq)
    {
        this.freq = freq;
        AddDependency(freq);
    }

    long total_old, total_new;
    protected override void _Analyze()
    {
        OldResult = freq.OldResult.MaxBy(x => x.Value).Key;
        NewResult = freq.NewResult.MaxBy(x => x.Value).Key;
        total_old = freq.OldResult.Values.Sum();
        total_new = freq.NewResult.Values.Sum();
    }

    public override void RenderRTF(RichTextBox rich)
    {
        rich.Text = $"众数：\n旧机制：{OldResult}，占比{(double)freq.OldResult[OldResult] / total_old:P2}\n新机制：{NewResult}，占比{(double)freq.NewResult[NewResult] / total_new:P2}";
    }

    protected override void _DrawPlot(Plotter plot)
    {
        PrivateDrawPlot(freq, plot);
        plot.DrawCircle(double.CreateChecked(OldResult), freq.OldResult[OldResult], ScottPlot.Colors.Blue,12);
        plot.DrawCircle(double.CreateChecked(NewResult), freq.NewResult[NewResult], ScottPlot.Colors.Red,12);
    }
}
