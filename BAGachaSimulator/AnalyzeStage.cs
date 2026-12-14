using BAGachaSimulator.Analyzer;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator;

internal class AnalyzeStage
{
    protected TableManager table;
    protected ReadOnlyMemory<GachaResult> oldResult;
    protected ReadOnlyMemory<GachaResult> newResult;
    private int CoreNum { get; set; }

    List<IAnalyzer> analyzers = new List<IAnalyzer>();

    private T AddAnalyzer<T>(Action<T>? config, params object[] args) where T : IAnalyzer
    {
        var analyzer = (T)Activator.CreateInstance(typeof(T), args)!;
        config?.Invoke(analyzer);
        analyzers.Add(analyzer);
        return analyzer;
    }

    private T AddAnalyzer<T>(params object[] args) where T : IAnalyzer => AddAnalyzer<T>(null, args);

    private T AddAnalyzer<T>(T analyzer) where T : IAnalyzer
    {
        analyzers.Add(analyzer);
        return analyzer;
    }

    private T AddAnalyzer<T>(T analyzer,string name,AnalyzeType type) where T : IAnalyzer
    {
        analyzer.AnalyzerName = name;
        analyzer.Class = type;
        analyzers.Add(analyzer);
        return analyzer;
    }

    private T AddAnalyzer<T>(T analyzer, AnalyzeType type) where T : IAnalyzer
    {
        analyzer.Class = type;
        analyzers.Add(analyzer);
        return analyzer;
    }


    public AnalyzeStage(TableManager table, ReadOnlyMemory<GachaResult> oldResult, ReadOnlyMemory<GachaResult> newResult,int coteNum)
    {
        this.table = table;
        this.oldResult = oldResult;
        this.newResult = newResult;
        this.CoreNum = coteNum;
    }

    public async Task Analyze()
    {
        var runner = DependencyStage.Create(analyzers,CoreNum);
        await runner.ExecuteAsync((a) => a.Analyze());
    }

    public void FilterDisplay(AnalyzeType type)
    {
        table.Clear();
        foreach (var a in analyzers)
        {
            if (!a.IsHidden && (type == AnalyzeType.All || a == type))
                table.AddRow(a);
        }
    }

    public void InitAnalyzers()
    {
        var freq_gacha = AddAnalyzer(new IntFreqencyAnalyzer<GachaResult>(oldResult, newResult, x => x.GachaTotalCount), AnalyzeType.GachaCount);

        var freq_gacha_real = AddAnalyzer(new IntFreqencyAnalyzer<GachaResult>(oldResult, newResult, x => x.GachaTotalCount, x => x.GachaTotalCountNew), AnalyzeType.GachaCount);

        var mean_gacha = AddAnalyzer(new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.GachaTotalCount), "抽奖期望(原始)", AnalyzeType.GachaCount);
        mean_gacha.SetDependency(freq_gacha);

        var mean_gacha_real = AddAnalyzer(new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.GachaTotalCount, x => x.GachaTotalCountNew), "抽奖期望(补正)", AnalyzeType.GachaCount);
        mean_gacha_real.SetDependency(freq_gacha_real);

        var std_gacha = AddAnalyzer(new SDAnalyzer<int, GachaResult>(oldResult, newResult, x => x.GachaTotalCount, x=> x.GachaTotalCountNew), "抽奖标准差", AnalyzeType.GachaCount);
        std_gacha.SetDependency(freq_gacha_real);

        var freq_mesupig = AddAnalyzer(new IntFreqencyAnalyzer<GachaResult>(oldResult, newResult, x => x.MesuPigStoneCount, x => x.MesuPigStoneCountNew),AnalyzeType.MesuPigStone);
        freq_mesupig.IsPlotSmooth = true;

        var mean_mesupig = AddAnalyzer(new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.MesuPigStoneCount, x => x.MesuPigStoneCountNew), "母猪石期望", AnalyzeType.MesuPigStone);
        mean_mesupig.SetDependency(freq_mesupig);

        var mesupigpergacha = AddAnalyzer(new DevideAnalyzer(), "每抽获取母猪石期望", AnalyzeType.MesuPigStone);
        mesupigpergacha.SetDependency(mean_gacha_real, mean_mesupig);

        var boxline_mesupig = AddAnalyzer(new BoxLineWithMeanAnalyzer(freq_mesupig, mean_mesupig), "母猪石箱线图", AnalyzeType.MesuPigStone);

        var quan_gacha = AddAnalyzer(new QuantileAnalyzer(freq_gacha_real, [0.001,0.01,0.1,0.8,0.9,0.95,0.99]), "抽奖两端分位数", AnalyzeType.GachaCount);

        var boxline_gacha = AddAnalyzer(new BoxLineWithMeanAnalyzer(freq_gacha_real, mean_gacha_real), "抽奖箱线图", AnalyzeType.GachaCount);

        var confidence = AddAnalyzer(new ConfidenceAnalyzer(mean_gacha_real, std_gacha, oldResult.Length), "抽奖置信区间", AnalyzeType.GachaCount);

        //平均当期角色碎片收益
        var mean_upshard = AddAnalyzer(new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.UpCharaStardCount), "当期角色碎片期望", AnalyzeType.Other);
        var upshard_pergacha = AddAnalyzer(new DevideAnalyzer(), "每抽获取当期角色碎片", AnalyzeType.Other);
        upshard_pergacha.SetDependency(mean_gacha_real, mean_upshard);

        //歪出3星角色收益
        var mean_3star = AddAnalyzer(new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.Star3Count), "歪出3星角色期望", AnalyzeType.Other);
        var star3_pergacha = AddAnalyzer(new DevideAnalyzer(), "每抽歪出3星角色", AnalyzeType.Other);
        star3_pergacha.SetDependency(mean_gacha_real, mean_3star);

        //歪出2星角色收益
        var mean_2star = AddAnalyzer(new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.Star2Count), "歪出2星角色期望", AnalyzeType.Other);
        var star2_pergacha = AddAnalyzer(new DevideAnalyzer(), "每抽歪出2星角色", AnalyzeType.Other);
        star2_pergacha.SetDependency(mean_gacha_real, mean_2star);

        //歪出1星角色收益
        var mean_1star = AddAnalyzer(new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.Star1Count), "歪出1星角色期望", AnalyzeType.Other);
        var star1_pergacha = AddAnalyzer(new DevideAnalyzer(), "每抽歪出1星角色", AnalyzeType.Other);
        star1_pergacha.SetDependency(mean_gacha_real, mean_1star);

        //平均换池点
        var mean_poolpoint = AddAnalyzer(new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.LastPollSwapPoint), "平均换池点(原始)", AnalyzeType.GachaCount);

        var upside_sd = AddAnalyzer(new SDAnalyzer<int, GachaResult>(oldResult, newResult, x => x.GachaTotalCount, x => x.GachaTotalCountNew,1,200,160), "上偏标准差", AnalyzeType.GachaCount);
        upside_sd.SetDependency(freq_gacha_real);

        var downside_sd = AddAnalyzer(new SDAnalyzer<int, GachaResult>(oldResult, newResult, x => x.GachaTotalCount, x => x.GachaTotalCountNew, -1, 200, 160), "下偏标准差", AnalyzeType.GachaCount);
        downside_sd.SetDependency(freq_gacha_real);

        var test = AddAnalyzer(new SegCountAnalyzer<int>(freq_gacha_real, [0.1, 0.25, 0.75, 0.9]),"测试", AnalyzeType.GachaCount);
        test.SetSegNames(["欧皇\n前10%", "好运", "凡人", "霉运", "非酋"]);

        ReadOnlyDataAccessory<int, GachaResult> olddata = new ReadOnlyDataAccessory<int, GachaResult>(oldResult, x => x.GachaTotalCount);
        ReadOnlyDataAccessory<int, GachaResult> newdata = new ReadOnlyDataAccessory<int, GachaResult>(newResult, x => x.GachaTotalCountNew);
        var test2 = AddAnalyzer(new SegMeanAnalyzer<int>(olddata,newdata, [0.1, 0.25, 0.75, 0.9]),"测试", AnalyzeType.GachaCount);
        test2.SetSegNames(["欧皇", "好运", "凡人", "霉运", "非酋"]);

        var sym_rate = AddAnalyzer(new FreeCalculate2Analyzers<double[], double>
            (test2, mean_gacha_real, (a, b) => {
                return (a[^1] - b) / (b - a[0]);
            }),"首尾对称率", AnalyzeType.GachaCount);

        var sank = AddAnalyzer(new SankRateAnalyzer<int>(freq_gacha_real), "沉船率", AnalyzeType.GachaCount);

    }
}
