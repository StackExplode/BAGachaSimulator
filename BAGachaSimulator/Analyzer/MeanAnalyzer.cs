using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using MathNet;
using MathNet.Numerics.Statistics;

namespace BAGachaSimulator.Analyzer;
internal class MeanAnalyzer<T> : NumberAnalyzer<double>
{
    public override string AnalyzerName => "数学期望";
    ReadOnlyDataAccessory<double, T> old,@new;

    public MeanAnalyzer(ReadOnlyMemory<T> oldSamples, 
        ReadOnlyMemory<T> newSamples,
        Expression<Func<T,double>> expr
        )
    {
        old = new ReadOnlyDataAccessory<double, T>(oldSamples, expr);
        @new = new ReadOnlyDataAccessory<double, T>(newSamples, expr);
    }

    public override void Analyze()
    {
        OldResult = Statistics.Mean(old);
        NewResult = Statistics.Mean(@new);
    }
}
