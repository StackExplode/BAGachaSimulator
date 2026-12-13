using MathNet.Numerics.Statistics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;

internal class SDAnalyzer<T, K> : NumberAnalyzer<double> where T : INumber<T>
{
    public override string AnalyzerName { get; set; } = "标准差";
    ReadOnlyDataAccessory<T, K> oldSamples, newSamples;
    public SDAnalyzer(ReadOnlyMemory<K> oldSamples,
        ReadOnlyMemory<K> newSamples,
        Expression<Func<K, T>> expr1,
        Expression<Func<K, T>> expr2 = null
        )
    {
        this.oldSamples = new ReadOnlyDataAccessory<T, K>(oldSamples, expr1);
        this.newSamples = new ReadOnlyDataAccessory<T, K>(newSamples, expr2 ?? expr1);
    }

    public static double StandardDeviation(IEnumerable<T> values) 
    {
        long n = 0;
        double mean = 0;
        double m2 = 0;

        foreach (T x in values)
        {
            n++;
            double dx = double.CreateChecked(x);
            double delta = dx - mean;
            mean += delta / n;
            double delta2 = dx - mean;

            m2 += delta * delta2;
        }

        return n == 0 ? double.NaN : Math.Sqrt(m2 / n);
    }

    protected override void _Analyze()
    {
        OldResult = StandardDeviation(oldSamples);
        NewResult = StandardDeviation(newSamples);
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
    }
}
