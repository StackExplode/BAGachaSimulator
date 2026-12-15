using BAGachaSimulator.Analyzer;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.AnalyzeStates;

[Obsolete("废弃！", true)]
internal class MesuPigStoneAnalyzeStage : AnalyzeStageBase
{
    public override string Name => "母猪石分析";
    public MesuPigStoneAnalyzeStage(TableManager table, ReadOnlyMemory<GachaResult> oldResult, ReadOnlyMemory<GachaResult> newResult) : base(table, oldResult, newResult)
    {
    }

    private int ExtraMesuPigStoneCount(int totalGacha)
    {
        int cnt = 0;
        if (totalGacha >= 30)
            cnt += 10;
        if (totalGacha >= 110)
            cnt += 20;
        if (totalGacha >= 230)
            cnt += 10;
        if (totalGacha >= 310)
            cnt += 20;
        return cnt;
    }

    protected override async Task _Analyze()
    {
        var a1 = new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.MesuPigStoneCount) { AnalyzerName = "数学期望(原始)" };
        //a1.IsPlotSmooth = true;
        await DoAnalyze(a1);
        var a2 = new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.MesuPigStoneCount, x => x.MesuPigStoneCount + ExtraMesuPigStoneCount(x.GachaTotalCount)) { AnalyzerName = "数学期望(修正)" };
        //a2.IsPlotSmooth = true;
        await DoAnalyze(a2);
    }

}
