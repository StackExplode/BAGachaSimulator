using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;

internal class ConfidenceAnalyzer : NumberAnalyzer<double>
{
    long sample_count;

    IAnalyzer<double> mean, sd;
    public ConfidenceAnalyzer(IAnalyzer<double> mean, IAnalyzer<double> sd,long sample_count)
    {
        this.mean = mean;
        this.sd = sd;
        this.sample_count = sample_count;
        AddDependency(mean);
        AddDependency(sd);
    }

    protected override string ToResultString(double result)
    {
        return $"±{result:F2}";
    }

    protected override void _Analyze()
    {
        OldResult = 1.96 * sd.OldResult / Math.Sqrt(sample_count);
        NewResult = 1.96 * sd.NewResult / Math.Sqrt(sample_count);
    }

    protected override void _DrawPlot(Plotter plot)
    {
        
    }

    public override void RenderRTF(RichTextBox rich)
    {
        rich.Text = "95%置信区间,代表期望值的不确定性范围。";
    }
}
