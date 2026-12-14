using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;

internal class DevideAnalyzer : NumberAnalyzer<double>
{
    public override string AnalyzerName { get; set; }

    IAnalyzer<double> gacha, mesupig;


    public void SetDependency(IAnalyzer<double> gacha, IAnalyzer<double> mesupig)
    {
        this.gacha = gacha;
        this.mesupig = mesupig;
        AddDependency(gacha);
        AddDependency(mesupig);
    }


    protected override void _Analyze()
    {
        OldResult = mesupig.OldResult / gacha.OldResult;
        NewResult = mesupig.NewResult / gacha.NewResult;
    }

    protected override void _DrawPlot(Plotter plot)
    {
        string[] labels = { "旧机制", "新机制" };
        double[] values = { OldResult, NewResult };
        plot.DrawBarSingle(labels, values, ScottPlot.Colors.Blue, ScottPlot.Colors.Red);
    }
}
