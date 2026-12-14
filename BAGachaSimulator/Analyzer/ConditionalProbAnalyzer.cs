using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace BAGachaSimulator.Analyzer;

internal class ConditionalProbAnalyzer<T> : AnalyzerBase<IDictionary<T, double>> where T : INumber<T>
{
    IAnalyzer<IDictionary<T, int>> freq;

    public ConditionalProbAnalyzer(IAnalyzer<IDictionary<T, int>> freq)
    {
        this.freq = freq;
        AddDependency(freq);
        OldResult = new MyDictionary<T, double>();
        NewResult = new MyDictionary<T, double>();
    }

    public override IDictionary<T, double> Diff => null;

    public override void RenderRTF(RichTextBox rich)
    {
        rich.Text = "当你做了X次操作以前都没达到目次，却在第X次达到目的的概率。";
    }

    public static void CalcHazard(IDictionary<T, int> data, IDictionary<T, double> hazard) //o(N^2)，有待优化
    {
        foreach (var (pull, count) in data)
        {
            long remaining = 0;

            foreach (var (otherPull, otherCount) in data)
            {
                if (otherPull >= pull)
                    remaining += otherCount;
            }

            double h = (double)count / remaining;
            hazard[pull] = h;
        }
    }

    protected override string ToDiffString(IDictionary<T, double> diff)
    {
        return "(见图)";
    }

    protected override string ToResultString(IDictionary<T, double> result)
    {
        return "(见图)";
    }

    protected override void _Analyze()
    {
        CalcHazard(freq.OldResult, OldResult);
        CalcHazard(freq.NewResult, NewResult);
    }

    protected override void _DrawPlot(Plotter plot)
    {
        plot.DrawScatter(OldResult, "旧机制", ScottPlot.Colors.Blue);
        plot.DrawScatter(NewResult, "新机制", ScottPlot.Colors.Red);
    }
}
