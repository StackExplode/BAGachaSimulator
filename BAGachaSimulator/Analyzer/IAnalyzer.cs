using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;
internal interface IAnalyzer : IDependable<IAnalyzer>, IClassifiable<AnalyzeType>
{
    string AnalyzerName { get; set; }


    bool IsAnalyzed
    { 
        get;
        protected set;
    }
    protected abstract void _Analyze();

    public void Analyze()
    {
        if (IsAnalyzed)
            return;
        _Analyze();
        IsAnalyzed = true;
    }

    public async Task AnalyzeAsync()
    {
        await Task.Run(() =>
        {
            Analyze();
        });
    }
    protected abstract void _DrawPlot(Plotter plot);
    public void DrawPlot(Plotter plot,ref object obj)
    {
        if(!ReferenceEquals(obj,this))
        {
            plot.Clear();
            _DrawPlot(plot);
            obj = this;
        }
    }

    void RenderRTF(RichTextBox rich);
    public string OldResult { get; }
    public string NewResult { get; }
    public string Diff { get; }
    protected static void CallDrawPlot(IAnalyzer a, Plotter plot)
    {
        a._DrawPlot(plot);
    }

    protected static void CallAnalyze(IAnalyzer a)
    {
        a._Analyze();
    }

}

internal interface IAnalyzer<T> : IAnalyzer
{
    public T OldResult { get; protected set; }
    public T NewResult { get; protected set; }
    public T Diff { get; }
    protected abstract string ToReultString(T result);
    protected abstract string ToDiffString(T diff);
    string IAnalyzer.OldResult => ToReultString(OldResult);
    string IAnalyzer.NewResult => ToReultString(NewResult);
    string IAnalyzer.Diff => ToDiffString(Diff);
}

internal abstract class AnalyzerBase<T> : IAnalyzer<T>
{
    public abstract T Diff { get; }
    public virtual string AnalyzerName { get; set; }

    Dependency<IAnalyzer> dep = new Dependency<IAnalyzer>();
    public Dependency<IAnalyzer> Dependency => dep;

    public virtual bool IsHidden { get; set; } = false;

    public abstract void RenderRTF(RichTextBox rich);
    protected abstract string ToDiffString(T diff);
    protected abstract string ToResultString(T result);
    protected abstract void _Analyze(); 
    protected abstract void _DrawPlot(Plotter plot);

    public virtual T OldResult { get; protected set; }
    public virtual T NewResult { get; protected set; }
    public virtual bool IsAnalyzed { get; protected set; } = false;

    //Work around. Fuck Microsoft!
    T IAnalyzer<T>.OldResult { get => OldResult; set => OldResult = value; }
    T IAnalyzer<T>.NewResult { get => NewResult; set => NewResult = value; }
    bool IAnalyzer.IsAnalyzed { get => IsAnalyzed; set => IsAnalyzed = value; }
    void IAnalyzer._Analyze() => _Analyze();
    void IAnalyzer._DrawPlot(Plotter plot) => _DrawPlot(plot);
    string IAnalyzer<T>.ToReultString(T result) => ToResultString(result);
    string IAnalyzer<T>.ToDiffString(T diff) => ToDiffString(diff);


    public AnalyzeType Class { get; set; }
    string? IClassifiable<AnalyzeType>._ClassName { get; set; }

    public ReadOnlySpan<IAnalyzer> Dependencies => ((IDependable<IAnalyzer>)this).Dependency.Dependencies;
    public void AddDependency(IAnalyzer dep) => ((IDependable<IAnalyzer>)this).Dependency.AddDependency(dep);
    public bool HasDependency(IAnalyzer dep) => ((IDependable<IAnalyzer>)this).Dependency.HasDependency(dep);

    protected static void PrivateDrawPlot(IAnalyzer freq, Plotter plot)
    {
        if (freq is not null)
            AnalyzerAccessor.DrawPlot(freq, plot);
    }
}


file static class AnalyzerAccessor
{
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "_DrawPlot")]
    public static extern void DrawPlot(IAnalyzer freq, Plotter plot);
}

internal abstract class NumberAnalyzer<T> : AnalyzerBase<T> where T : INumber<T>
{
    protected override abstract void _Analyze();

    public override T Diff => NewResult - OldResult;

    
    protected override string ToResultString(T result)
    {
        return result.ToString("F2",null);
    }

    protected override string ToDiffString(T diff)
    {
        if (OldResult == T.Zero)
        {
            return "N/A";
        }
        double percent = double.CreateChecked(Diff) * 100.0 / double.CreateChecked(OldResult);
        return $"{diff.ToSignedString("F2")}({percent.ToSignedString("F2")}%)"; 
    }

    protected override abstract void _DrawPlot(Plotter plot);
    public override void RenderRTF(RichTextBox rich)
    {
        rich.Text = "无解析说明。";
    }
}

