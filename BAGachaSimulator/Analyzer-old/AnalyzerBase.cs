using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BAGachaSimulator;

namespace BAGachaSimulator.Analyzer_old;

[Obsolete("废弃！")]
internal abstract class AnalyzerBase
{
    protected ReadOnlyMemory<GachaResult>  oldSamples;
    protected ReadOnlyMemory<GachaResult> newSamples;
    protected Dictionary<string, object> ExtraAnalysisData = new Dictionary<string, object>();
    bool isAnalyzed = false;

    public abstract string Name { get; }
    protected Guid DrawKey { get; }
    public double OldResult { get; protected set; }
    public double NewResult { get; protected set; }
    protected abstract string DocName { get; }

    public static readonly double[] X_Axis = new double[401];

    static AnalyzerBase()
    {
        for (int i = 0; i < X_Axis.Length; i++)
            X_Axis[i] = i;
    }

    public AnalyzerBase(ReadOnlyMemory<GachaResult> oldSamples, ReadOnlyMemory<GachaResult> newSamples)
    {
        this.oldSamples = oldSamples;
        this.newSamples = newSamples;
        DrawKey = Guid.NewGuid();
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

    public async Task AnalyzeAsync()
    {
        await Task.Run(() =>
        {
            Analyze();
        });
    }

    public void DrawPlot(Plotter plotter,ref Guid currentDrawing)
    {
        if(currentDrawing == DrawKey)
            return;
        plotter.Clear();
        _DrawPlot(plotter);
        currentDrawing = DrawKey;
    }

    public void RenderRTF(RichTextBox richTextBox)
    {
        string fname = $"docs/{this.DocName}.rtf";
        if (!File.Exists(fname))
        {
            richTextBox.Text = $"未找到文档文件: {fname}";
            return;
        }

        string s = File.ReadAllText(fname);
        s = s.Replace("%oldValue%", this.OldResult.ToString("F2"));
        s = s.Replace("%newValue%", this.NewResult.ToString("F2"));
        foreach(var kv in ExtraAnalysisData)
        {
            s = s.Replace($"%{kv.Key}%", kv.Value.ToString());
        }
        richTextBox.Rtf = s;
    }

    public void ResetAnalysis()
    {
        isAnalyzed = false;
        OldResult = 0;
        NewResult = 0;
        ExtraAnalysisData.Clear();
    }
}
