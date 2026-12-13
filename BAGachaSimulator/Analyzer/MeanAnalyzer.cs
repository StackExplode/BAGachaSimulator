using MathNet;
using MathNet.Numerics.Statistics;
using ScottPlot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;
internal class MeanAnalyzer<T,K> : NumberAnalyzer<double> where T : INumber<T>
{
    public override string AnalyzerName { get; set; } = "数学期望";

    ReadOnlyDataAccessory<T, K> oldSamples,newSamples;

    public MeanAnalyzer(ReadOnlyMemory<K> oldSamples, 
        ReadOnlyMemory<K> newSamples,
        Expression<Func<K, T>> expr1,
        Expression<Func<K, T>> expr2 = null
        )
    {
        this.oldSamples = new ReadOnlyDataAccessory<T, K>(oldSamples, expr1);
        this.newSamples = new ReadOnlyDataAccessory<T, K>(newSamples, expr2 ?? expr1);

    }



    protected override void _Analyze()
    {

        OldResult = Statistics.Mean(oldSamples.Select(x => double.CreateChecked(x)));
        NewResult = Statistics.Mean(newSamples.Select(x => double.CreateChecked(x)));

    }

    IntFreqencyAnalyzer<K> freq;
    public void SetDependency(IntFreqencyAnalyzer<K> freq)
    {
        this.freq = freq;
        AddDependency(freq);
    }

    

    protected override void _DrawPlot(Plotter plot)
    {       
        PrivateDrawPlot(freq, plot);
        plot.DrawVerticalLine(OldResult,null , 2, 0, ScottPlot.Colors.Blue, LinePattern.Dashed );
        plot.DrawVerticalLine(NewResult, null, 2, 0, ScottPlot.Colors.Red, LinePattern.Dashed);
    }
}
