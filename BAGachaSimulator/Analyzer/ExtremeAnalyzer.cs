using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;

internal class ExtremeAnalyzer<T> : NumberAnalyzer<T> where T : INumber<T>
{
    IAnalyzer<IDictionary<T, int>> freq;
    bool ismin;
    public ExtremeAnalyzer(IAnalyzer<IDictionary<T, int>> freq,bool ismin = true)
    {
        this.freq = freq;
        this.ismin = ismin;
        AddDependency(freq);
    }

    long total_old, total_new;
    protected override void _Analyze()
    {
        if(ismin)
        {
            OldResult = freq.OldResult.Keys.Min();
            NewResult = freq.NewResult.Keys.Min();
        }
        else
        {
            OldResult = freq.OldResult.Keys.Max();
            NewResult = freq.NewResult.Keys.Max();
        }
        total_old = freq.OldResult.Values.Sum();
        total_new = freq.NewResult.Values.Sum();

    }
    public override void RenderRTF(RichTextBox rich)
    {
        string s = ismin ? "小" : "大";
        rich.Text = $"极{s}值：\n旧机制：{OldResult}，占比{(double)freq.OldResult[OldResult] / total_old:P2}\n新机制：{NewResult}，占比{(double)freq.NewResult[NewResult] / total_new:P2}";
    }


    protected override void _DrawPlot(Plotter plot)
    {
        
    }
}
