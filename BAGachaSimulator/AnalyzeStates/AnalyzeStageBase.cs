using BAGachaSimulator.Analyzer;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.AnalyzeStates;

[Obsolete("废弃！",true)]
internal abstract class AnalyzeStageBase
{

    protected TableManager table;
    protected ReadOnlyMemory<GachaResult> oldResult;
    protected ReadOnlyMemory<GachaResult> newResult;

    public abstract string Name { get; }

    protected abstract Task _Analyze();

    public async Task Analyze()
    {
        table.Clear();
        await _Analyze();
    }

    public AnalyzeStageBase(TableManager table,ReadOnlyMemory<GachaResult> oldResult, ReadOnlyMemory<GachaResult> newResult)
    {
        this.table = table;
        this.oldResult = oldResult;
        this.newResult = newResult;
        table.Clear();
    }

    public async Task DoAnalyze(IAnalyzer a)
    {
        await a.AnalyzeAsync();
        table.AddRow(a);
    }

}
