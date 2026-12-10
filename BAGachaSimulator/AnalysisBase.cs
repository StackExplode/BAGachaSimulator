using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator;
internal abstract class AnalysisBase
{
    double[] oldSamples;
    double[] newSamples;
    bool isAnalyzed = false;

    public abstract string Name { get; }
    public abstract string DrawKey { get; }
    public double OldResult { get; protected set; }
    public double NewResult { get; protected set; }

    public static readonly double[] X_Axis = new double[401];

    static AnalysisBase()
    {
        for (int i = 0; i < X_Axis.Length; i++)
            X_Axis[i] = i;
    }

    public AnalysisBase(double[] oldSamples, double[] newSamples)
    {
        this.oldSamples = oldSamples;
        this.newSamples = newSamples;
    }

    protected abstract (double oldval, double newval) _Analyze();
    protected abstract void _DrawPlot(Plotter plotter);

    public void Analyze()
    {
        if (isAnalyzed)
            return;
        var rst = _Analyze();
        this.OldResult = rst.oldval;
        this.NewResult = rst.newval;
        isAnalyzed = true;
    }

    public void DrawPlot(Plotter plotter,string currentDrawing)
    {
        if(currentDrawing == DrawKey)
            return;
        _DrawPlot(plotter);
    }
}
