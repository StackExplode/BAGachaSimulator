using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;
internal interface IAnalyzer
{
    string AnalyzerName { get; }
    void Analyze();
    public async Task AnalyzeAsync()
    {
        await Task.Run(() =>
        {
            Analyze();
        });
    }
}

internal interface IAnalyzer<T> : IAnalyzer
{
    public T OldResult { get; protected set; }
    public T NewResult { get; protected set; }
    public T Diff { get; }
    string ToReultString(T result);
    string ToDiffString(T diff);
}

internal abstract class NumberAnalyzer<T> : IAnalyzer<T> where T : INumber<T>
{
    public abstract string AnalyzerName { get; }
    public abstract void Analyze();

    public virtual T OldResult { get; protected set; }
    public virtual T NewResult { get; protected set; }

    //Work around. Fuck Microsoft!
    T IAnalyzer<T>.OldResult { get => OldResult; set => OldResult = value; }
    T IAnalyzer<T>.NewResult { get => NewResult; set => NewResult = value; }

    public T Diff => NewResult - OldResult;

    public string ToReultString(T result)
    {
        return result.ToString("F2",null);
    }

    public string ToDiffString(T diff)
    {
        if (OldResult == T.Zero)
        {
            return "N/A";
        }
        double percent = double.CreateChecked(Diff) * 100.0 / double.CreateChecked(OldResult);
        return percent.ToString("F2", null) + "%";
    }
}