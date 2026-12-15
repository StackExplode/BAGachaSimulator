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

    protected List<IAnalyzer> analyzers = new List<IAnalyzer>();

    protected T AddAnalyzer<T>(Action<T>? config, params object[] args) where T : IAnalyzer
    {
        var analyzer = (T)Activator.CreateInstance(typeof(T), args)!;
        config?.Invoke(analyzer);
        analyzers.Add(analyzer);
        return analyzer;
    }

    protected T AddAnalyzer<T>(params object[] args) where T : IAnalyzer => AddAnalyzer<T>(null, args);

    protected T AddAnalyzer<T>(T analyzer) where T : IAnalyzer
    {
        analyzers.Add(analyzer);
        return analyzer;
    }

    protected T AddAnalyzer<T>(T analyzer,string name,AnalyzeType type) where T : IAnalyzer
    {
        analyzer.AnalyzerName = name;
        analyzer.Class = type;
        analyzers.Add(analyzer);
        return analyzer;
    }

    protected T AddAnalyzer<T>(T analyzer, AnalyzeType type) where T : IAnalyzer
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

    public virtual void InitAnalyzers()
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

        double[] mesu_range = Enumerable.Range(1, 9).Select(i => i / 10.0).ToArray();
        string[] range_lables = Enumerable.Range(0, 10).Select(i => $"{i / 10.0:P}~{(i + 1) / 10.0:P}").ToArray();
        var test0 = AddAnalyzer(new SegCountAnalyzer<int>(freq_gacha_real, mesu_range), "母猪石均匀分布", AnalyzeType.GachaCount);
        test0.SetSegNames(range_lables);

        var boxline_mesupig = AddAnalyzer(new BoxLineWithMeanAnalyzer(freq_mesupig, mean_mesupig), "母猪石箱线图", AnalyzeType.MesuPigStone);

        var quan_gacha = AddAnalyzer(new QuantileAnalyzer(freq_gacha_real, [0.001,0.01,0.1,0.8,0.9,0.95,0.99]), "抽奖两端分位数", AnalyzeType.GachaCount);

        var boxline_gacha = AddAnalyzer(new BoxLineWithMeanAnalyzer(freq_gacha_real, mean_gacha_real), "抽奖箱线图", AnalyzeType.GachaCount);

        var confidence = AddAnalyzer(new ConfidenceAnalyzer(mean_gacha_real, std_gacha, oldResult.Length), "抽奖置信区间", AnalyzeType.GachaCount);

        //平均当期角色碎片收益
        var mean_upshard = AddAnalyzer(new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.UpCharaStardCount), "当期角色碎片期望", AnalyzeType.Other);
        var upshard_pergacha = AddAnalyzer(new DevideAnalyzer(), "每抽获取当期角色碎片", AnalyzeType.Other);
        upshard_pergacha.SetDependency(mean_gacha_real, mean_upshard);

        //平均当期角色数量
        var mean_upchara = AddAnalyzer(new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.Up1Count + x.Up2Count), "当期角色数量期望", AnalyzeType.Other);
        var upchara_pergacha = AddAnalyzer(new DevideAnalyzer(), "每抽获取当期角色数量", AnalyzeType.Other);
        upchara_pergacha.SetDependency(mean_gacha_real, mean_upchara);

        //平均往期Fes角色数量
        var mean_feschara = AddAnalyzer(new MeanAnalyzer<int, GachaResult>(oldResult, newResult, x => x.FesOtherCount), "往期Fes角色数量期望", AnalyzeType.Other);
        var feschara_pergacha = AddAnalyzer(new DevideAnalyzer(), "每抽获取往期Fes角色数量", AnalyzeType.Other);
        feschara_pergacha.SetDependency(mean_gacha_real, mean_feschara);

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

        var test = AddAnalyzer(new SegCountAnalyzer<int>(freq_gacha_real, [0.1, 0.25, 0.75, 0.9]),"抽奖欧非人数分布", AnalyzeType.GachaCount);
        test.SetSegNames(["欧皇\n前10%", "好运\n10%~25%", "凡人\n25%~75%", "霉运\n75%~90%", "非酋\n后10%"]);

        ReadOnlyDataAccessory<int, GachaResult> olddata = new ReadOnlyDataAccessory<int, GachaResult>(oldResult, x => x.GachaTotalCount);
        ReadOnlyDataAccessory<int, GachaResult> newdata = new ReadOnlyDataAccessory<int, GachaResult>(newResult, x => x.GachaTotalCountNew);
        var test2 = AddAnalyzer(new SegMeanAnalyzer<int>(olddata,newdata, [0.1, 0.25, 0.75, 0.9]),"欧非平均抽卡次数", AnalyzeType.GachaCount);
        test2.SetSegNames(["欧皇\n前10%", "好运\n10%~25%", "凡人\n25%~75%", "霉运\n75%~90%", "非酋\n后10%"]);

        var sym_rate = AddAnalyzer(new FreeCalculate2Analyzers<double[], double>
            (test2, mean_gacha_real, (a, b) => {
                return (a[^1] - b) / (b - a[0]);
            }),"首尾对称率", AnalyzeType.GachaCount);

        var sank0 = AddAnalyzer(new SankRateAnalyzer<int>(freq_gacha), "抽卡沉船率(原始)", AnalyzeType.GachaCount);
        var sank = AddAnalyzer(new SankRateAnalyzer<int>(freq_gacha_real), "抽卡沉船率", AnalyzeType.GachaCount);

        var conprob = AddAnalyzer(new ConditionalProbAnalyzer<int>(freq_gacha), "抽卡条件概率(原始)", AnalyzeType.GachaCount);

        var mode = AddAnalyzer(new ModeAnalyzer<int>(freq_gacha_real), "抽卡众数", AnalyzeType.GachaCount);

        var max = AddAnalyzer(new ExtremeAnalyzer<int>(freq_gacha_real, false), "抽卡最大值", AnalyzeType.GachaCount);
        var min = AddAnalyzer(new ExtremeAnalyzer<int>(freq_gacha_real, true), "抽卡最小值", AnalyzeType.GachaCount);
    }
}
