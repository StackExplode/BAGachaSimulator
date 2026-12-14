using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;
internal class FreeCalculate2Analyzers<T1, T2> : NumberAnalyzer<double>
{
    IAnalyzer<T1> a1;
    IAnalyzer<T2> a2;
    Func<T1, T2, double> calculateFunc;

    public FreeCalculate2Analyzers(IAnalyzer<T1> a1, IAnalyzer<T2> a2, Func<T1, T2, double> calculateFunc)
    {
        this.a1 = a1;
        this.a2 = a2;
        this.calculateFunc = calculateFunc;
        AddDependency(a1);
        AddDependency(a2);
    }

    protected override void _Analyze()
    {
        OldResult = calculateFunc(a1.OldResult, a2.OldResult);
        NewResult = calculateFunc(a1.NewResult, a2.NewResult);
    }

    protected override void _DrawPlot(Plotter plot)
    {
        string[] labels = { "旧机制", "新机制" };
        double[] values = { OldResult, NewResult };
        plot.DrawBarSingle(labels, values, ScottPlot.Colors.Blue, ScottPlot.Colors.Red);
    }
}
