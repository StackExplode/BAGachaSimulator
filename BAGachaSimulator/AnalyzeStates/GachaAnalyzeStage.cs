using BAGachaSimulator.Analyzer;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.AnalyzeStates;

[Obsolete("废弃！", true)]
internal class GachaAnalyzeStage : AnalyzeStageBase
{
    public override string Name => "抽卡分析";
    public GachaAnalyzeStage(TableManager table, ReadOnlyMemory<GachaResult> oldResult, ReadOnlyMemory<GachaResult> newResult) : base(table, oldResult, newResult)
    {
    }

    int FreeGachaCount(int totalGacha)
    {
        var fun = (int x) =>
        {
            int cnt = 0;
            if (x >= 70)
                cnt += 10;
            if (x >= 130)
                cnt += 10;
            if (x >= 150)
                cnt += 10;
            if (x >= 170)
                cnt += 10;
            return cnt;
        };
        int cnt = fun(totalGacha);
        if (totalGacha >= 200)
            cnt += fun(totalGacha - 200);
        return cnt;
    }

    protected override async Task _Analyze()
    {
        var a1 = new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.GachaTotalCount) { AnalyzerName = "数学期望(原始)" };
        await DoAnalyze(a1);

        var a2 = new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.GachaTotalCount, x => x.GachaTotalCount - FreeGachaCount(x.GachaTotalCount)) { AnalyzerName = "数学期望(修正)" };
        await DoAnalyze(a2);

        var a3 = new SDAnalyzer<int, GachaResult>(oldResult, newResult, x => x.GachaTotalCount, x => x.GachaTotalCount - FreeGachaCount(x.GachaTotalCount)) { AnalyzerName = "标准差(修正)" };
        await DoAnalyze(a3);
    }

}
