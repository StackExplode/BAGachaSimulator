using BAGachaSimulator.Analyzer;
using Fractions;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using static SkiaSharp.HarfBuzz.SKShaper;


namespace BAGachaSimulator;
internal delegate GachaResult GachaFunc(ref WorkerData data);
internal delegate bool GachaStopConditionFunc(ref WorkerData data,ref GachaResult result);

internal class Simulator : IDisposable
{
    public static int HistoricalStar3Students { get; set; } = 100;
    public static int HistoricalFesStudent { get; set; } = 8;

 
    protected long maxCount;
    protected int coreCount;


    public static int[] GachaRates;

    public static int[] GachaRates_Fes;

    public static int[] SmallPittyRates;

    public static int[] SmallPittyRates_Fes;

    protected static void BuildRates()
    {
        var up1 = new Fraction(7, 1000);
        var up2 = new Fraction(23, 1000) / (HistoricalStar3Students + 1);
        var star3 = new Fraction(30, 1000) - up1 - up2;
        var star2 = new Fraction(185, 1000);
        var star1 = new Fraction(785, 1000);
        GachaRates = BuildProbabilityThresholds([up1, up2, star3, star2, star1]);

        var pitty_up1 = new Fraction(1, 2);
        var pitty_up2 = new Fraction(1, 2) / (HistoricalStar3Students + 1);
        var pitty_star3 = 1 - pitty_up1 - pitty_up2;
        SmallPittyRates = BuildProbabilityThresholds([pitty_up1, pitty_up2, pitty_star3]);
    }

    protected static void BuildFesRates()
    {
        var up1 = new Fraction(7, 1000);
        var up2 = new Fraction(9, 1000) / (HistoricalFesStudent + 1);
        var fes_old = new Fraction(9, 1000) - up2;
        var star3 = new Fraction(44, 1000);
        var star2 = new Fraction(185, 1000);
        var star1 = new Fraction(755, 1000);
        GachaRates_Fes = BuildProbabilityThresholds([up1, up2, fes_old, star3, star2, star1]);

        var pitty_up1 = new Fraction(1, 2);
        var pitty_up2 = new Fraction(9, 1000) / (HistoricalFesStudent + 1);
        var pitty_fes_old = new Fraction(9, 1000) - pitty_up2;
        var pitty_star3 = new Fraction(491, 1000);
        SmallPittyRates_Fes = BuildProbabilityThresholds([pitty_up1, pitty_up2, pitty_fes_old, pitty_star3]);
    }

    protected NativeArray<GachaResult> results;
    public ReadOnlyMemory<GachaResult> Results => results.Memory;


    protected static (string message, string[] default_vals)? RequestParams { get; set; } = null;
    protected static string[]? Params;
    public static bool InputParams()
    {
        if(RequestParams is null)
            return true;
        Params = InputForm.Show("请输入参数", RequestParams.Value.message, RequestParams.Value.default_vals);
        return Params != null;
    }

    public Simulator(long maxCount, int coreCount)
    {
        this.maxCount = maxCount;
        this.coreCount = coreCount;
        RequestParams = null;
        results = new NativeArray<GachaResult>(maxCount);
    }

    public static int[] BuildProbabilityThresholds(IReadOnlyList<Fraction> probabilities)
    {
        ArgumentNullException.ThrowIfNull(probabilities);

        if (probabilities.Count == 0)
            throw new ArgumentException("Probability table is empty.");

        // 统一约分
        var fractions = probabilities
            .Select(p => p.Reduce())
            .ToArray();

        // 验证概率合法性
        foreach (var p in fractions)
        {
            if (p.Denominator.Sign <= 0 || p.Numerator.Sign < 0)
                throw new ArgumentException("Invalid probability.");
        }

        // 检查概率总和是否严格等于 1
        Fraction sum = fractions.Aggregate(
            new Fraction(0, 1),
            (current, p) => current + p);

        if (sum.Reduce() != new Fraction(1, 1))
            throw new ArgumentException("Probability sum must equal 1.");

        // 计算分母最小公倍数
        static BigInteger Lcm(BigInteger a, BigInteger b)
            => a / BigInteger.GreatestCommonDivisor(a, b) * b;

        BigInteger commonDenominator = BigInteger.One;

        foreach (var p in fractions)
            commonDenominator = Lcm(commonDenominator, p.Denominator);

        // 转换为整数权重
        BigInteger[] weights = fractions
            .Select(p => p.Numerator * (commonDenominator / p.Denominator))
            .ToArray();

        // 计算权重最大公约数
        BigInteger gcd = weights.Aggregate(
            BigInteger.Zero,
            BigInteger.GreatestCommonDivisor);

        // 约化并生成累计门限
        int[] thresholds = new int[weights.Length];
        int accumulated = 0;

        for (int i = 0; i < weights.Length; i++)
        {
            int weight = checked((int)(weights[i] / gcd));
            accumulated = checked(accumulated + weight);
            thresholds[i] = accumulated;
        }

        return thresholds;
    }

    //public void ClearResults()
    //{
    //    for (int i = 0; i < results.Length; i++)
    //        results[i] = default;
    //}

    public virtual async Task Simulate(GachaFunc gacha, GachaStopConditionFunc stopConditon)
    {
        BuildRates();
        BuildFesRates();
        if (coreCount == 0)
            coreCount = Environment.ProcessorCount;
        await Task.Run(() => {
            Parallel.For(0, maxCount, new ParallelOptions { MaxDegreeOfParallelism = coreCount },
                (i) =>
                {
                    WorkerData workerData = new WorkerData();
                    if(IsOverrided(Alloc_WorkerData_Extradata))
                        workerData.ExtraDataHandle = GCHandle.Alloc(Alloc_WorkerData_Extradata(i, ref workerData), GCHandleType.Normal);

                    ref var result = ref results[i];
                    while (true)
                    {
                        var rst = gacha(ref workerData);
                        result += rst;
                        result.GachaTotalCount = workerData.GachaCount;

                        if(stopConditon(ref workerData, ref result))
                            break;

                    }
                    workerData.ExtraDataHandle?.Free();
                });
        });
    }

    public virtual Task Simulate(GachaFunc gacha, bool istwoup)
    {
        return  Simulate(gacha, (ref WorkerData workerData, ref GachaResult result) => {
            if (result.Up1Count > 0 && (result.Up2Count > 0 || !istwoup))
                return true;
            else if (result.Up1Count > 0)
            {
                result.SwapPool(workerData);
            }
            return false;
        });
    }

    public virtual Task Simulate()
    {
        throw new NotImplementedException("只允许继承它并重写它！");
    }

    public static GachaResult Gacha10Ren_Normal_Old(ref WorkerData data)
    {
        GachaResult rst = new GachaResult();
        for (int i = 1; i <= 10; i++)
        {
            int rnd = data.random.Next(GachaRates[^1]);
            if (rnd < GachaRates[0]) //当期Up
            {
                rst.Up1Count++;
                rst.UpCharaShardFix += 70;
                rst.Up1AppearLast = i;
            }
            else if (rnd < GachaRates[1]) //当期非Up
            {
                if (data.IsFirstUp2)
                {
                    rst.UpCharaShardFix -= 30; //首次歪出非up当期，不给碎片
                    data.IsFirstUp2 = false;
                }
                rst.Up2Count++;
            }
            else if (rnd < GachaRates[2])   //歪3星
            {
                rst.Star3Count++;
            }
            else if (rnd < GachaRates[3] //歪2星
                || i == 10)   //十连最后必出2星以上
            {
                rst.Star2Count++;
            }
            else                            //歪1星
            {
                rst.Star1Count++;
            }
        }
        data.PittyCount += 10;
        data.GachaCount += 10;
        if(data.PittyCount >= 200)
        {
            if(rst.Up1Count > 0)
                rst.Up2Count++;
            else
                rst.Up1Count++;
            rst.UpCharaShardFix += 70; //只要消费保底就必然是up给碎片
            data.PittyCount -= 200; 
        }
        return rst;
    }

    public static GachaResult Gacha10Ren_Fes_Old(ref WorkerData data)
    {
        GachaResult rst = new GachaResult();
        for (int i = 1; i <= 10; i++)
        {
            int rnd = data.random.Next(GachaRates_Fes[^1]);
            if (rnd < GachaRates_Fes[0]) //当期Up
            {
                rst.Up1Count++;
                rst.UpCharaShardFix += 70;
                rst.Up1AppearLast = i;
            }
            else if (rnd < GachaRates_Fes[1]) //当期非Up
            {
                if (data.IsFirstUp2)
                {
                    rst.UpCharaShardFix -= 30; //首次歪出非up当期，不给碎片
                    data.IsFirstUp2 = false;
                }
                rst.Up2Count++;
            }
            else if (rnd < GachaRates_Fes[2]) //歪往期Fes
            {
                rst.FesOtherCount++;
            }
            else if (rnd < GachaRates_Fes[3]) //歪常驻3星
            {
                rst.Star3Count++;
            }
            else if (rnd < GachaRates_Fes[4] //歪2星
                || i == 10) //十连最后必出2星以上
            {
                rst.Star2Count++;
            }
            else //歪1星
            {
                rst.Star1Count++;
            }
        }
        data.PittyCount += 10;
        data.GachaCount += 10;
        if (data.PittyCount >= 200)
        {
            if (rst.Up1Count > 0)
                rst.Up2Count++;
            else
                rst.Up1Count++;
            rst.UpCharaShardFix += 70; //只要消费保底就必然是up给碎片
            data.PittyCount -= 200;
        }
        return rst;
    }

    public static GachaResult Gacha10Ren_Fes_New(ref WorkerData data)
    {
        GachaResult rst = new GachaResult();
        for (int i = 1; i <= 10; i++)
        {
            int pitty = 0, rnd = 0;
            if (data.PittyCount == 99)
            {
                pitty = 1;
                rnd = data.random.Next(SmallPittyRates_Fes[^1]);
            }
            else if (data.PittyCount == 199)
                pitty = 2;
            else
                rnd = data.random.Next(GachaRates_Fes[^1]);

            if ((pitty == 0 && rnd < GachaRates_Fes[0]) || //当期Up
                pitty == 2 || //新大保底
                (pitty == 1 && rnd < SmallPittyRates_Fes[0])) //新小保底成功
            {
                rst.Up1Count++;
                rst.UpCharaShardFix += 70;
                rst.Up1AppearLast = i;
                data.PittyCount = 0;
            }
            else if ((pitty == 0 && rnd < GachaRates_Fes[1]) || //当期非Up
                (pitty == 1 && rnd < SmallPittyRates_Fes[1])) //新小保底歪当期非Up
            {
                if (data.IsFirstUp2)
                {
                    rst.UpCharaShardFix -= 30; //首次歪出非up当期，不给碎片
                    data.IsFirstUp2 = false;
                }
                rst.Up2Count++;
                data.PittyCount++;
            }
            else if ((pitty == 0 && rnd < GachaRates_Fes[2]) || //歪往期Fes
                (pitty == 1 && rnd < SmallPittyRates_Fes[2])) //新小保底歪往期Fes
            {
                rst.FesOtherCount++;
                data.PittyCount++;
            }
            else if ((pitty == 0 && rnd < GachaRates_Fes[3]) || //歪常驻3星
                pitty == 1) //新小保底歪常驻3星
            {
                rst.Star3Count++;
                data.PittyCount++;
            }
            else if (rnd < GachaRates_Fes[4] //歪2星
                || i == 10) //十连最后必出2星以上
            {
                rst.Star2Count++;
                data.PittyCount++;
            }
            else //歪1星
            {
                rst.Star1Count++;
                data.PittyCount++;
            }
        }
        data.GachaCount += 10;
        return rst;
    }

    public static GachaResult Gacha10Ren_Normal_New(ref WorkerData data)
    {
        GachaResult rst = new GachaResult();
        for (int i = 1; i <= 10; i++)
        {
            int pitty = 0, rnd = 0;
            if (data.PittyCount == 99)
            {
                pitty = 1;
                rnd = data.random.Next(SmallPittyRates[^1]);
            }
            else if(data.PittyCount == 199)
                pitty = 2;
            else
                rnd = data.random.Next(GachaRates[^1]);


            if ((pitty == 0 && rnd < GachaRates[0]) || //当期Up
                pitty == 2 || //新大保底
                (pitty == 1 && rnd < SmallPittyRates[0])) //新小保底成功
            {
                rst.Up1Count++;
                rst.UpCharaShardFix += 70;
                rst.Up1AppearLast = i;
                data.PittyCount = 0;
            }
            else if ((pitty == 0 && rnd < GachaRates[1]) || //当期非Up
                (pitty == 1 && rnd < SmallPittyRates[1])) //新小保底歪当期非Up
            {
                if (data.IsFirstUp2)
                {
                    rst.UpCharaShardFix -= 30; //首次歪出非up当期，不给碎片
                    data.IsFirstUp2 = false;
                }
                rst.Up2Count++;
                data.PittyCount++;
            }
            else if ((pitty == 0 && rnd < GachaRates[2]) || //歪3星
                pitty == 1)  //新小保底歪普通
            {
                rst.Star3Count++;
                data.PittyCount++;
            }
            else if (rnd < GachaRates[3] //歪2星
                || i == 10)   //十连最后必出2星以上
            {
                rst.Star2Count++;
                data.PittyCount++;
            }
            else                            //歪1星
            {
                rst.Star1Count++;
                data.PittyCount++;
            }
            
        }
        data.GachaCount += 10;
        return rst;
    }

    public async Task OutportToFile(string fname)
    {
        using (var fs = new FileStream(fname, FileMode.Create, FileAccess.Write))
        {
            using (var sw = new StreamWriter(fs, Encoding.UTF8))
            {
                long i = 1;
                sw.WriteLine(results.Length);
                await sw.WriteLineAsync("No,Up1AppearLast,Up1Count,Up2Count,UpCharaShardFix,FesOtherCount,Star3Count,Star2Count,Star1Count,GachaTotalCount,LastPollSwapPoint");
                foreach (var r in results)
                {
                    await sw.WriteLineAsync(i++ + "," + r.ToCSVRow());
                }
            }
        }
    }

    public async Task ImportFromFile(string fname, string spliter = ",")
    {
        using (var fs = new FileStream(fname, FileMode.Open, FileAccess.Read))
        {
            using (var sr = new StreamReader(fs, Encoding.UTF8))
            {
                long i = 0;
                string? line;
                while ((line = await sr.ReadLineAsync()) != null)
                {
                    if (i <= 1)
                    {
                        i++;
                        continue;
                    }
                    var parts = line.Split(spliter);
                    if (parts.Length < 11)
                        throw new Exception($"Invalid data format at line {i + 1}.");
                    results[i - 2] = new GachaResult
                    {
                        Up1AppearLast = int.Parse(parts[1]),
                        Up1Count = int.Parse(parts[2]),
                        Up2Count = int.Parse(parts[3]),
                        UpCharaShardFix = int.Parse(parts[4]),
                        FesOtherCount = int.Parse(parts[5]),
                        Star3Count = int.Parse(parts[6]),
                        Star2Count = int.Parse(parts[7]),
                        Star1Count = int.Parse(parts[8]),
                        GachaTotalCount = int.Parse(parts[9]),
                        LastPollSwapPoint = int.Parse(parts[10])
                    };
                    i++;
                }
            }
        }
    }

    public void ClearResults() => results?.Clear();

    public void ClearData()
    {
        results?.Dispose(); // 物理内存瞬间归还 OS，无需 GC.Collect()
        results = null;
    }

    public void Dispose()
    {
        ClearData();
        GC.SuppressFinalize(this);
    }

    static bool IsOverrided(Delegate a)
    {
        return a.Method.DeclaringType != typeof(Simulator);
    }

    bool need_free = false;
    void _Alloc_Result_Extradata()
    {
        if(!IsOverrided(Alloc_Result_Extradata))
            return;
        Parallel.For(0, results.Length, new ParallelOptions { MaxDegreeOfParallelism = coreCount }, (i) =>
        {
            ref var r = ref results[i];
            r.ExtraDataHandle = GCHandle.Alloc(Alloc_Result_Extradata(i, ref r), GCHandleType.Normal);
        });
        need_free = true;
    }

    protected virtual object Alloc_Result_Extradata(long i, ref GachaResult r)
    {
        return null;
    }

    protected virtual object Alloc_WorkerData_Extradata(long i, ref WorkerData w)
    {
        return null;
    }

    // 关键连坐：哪怕没手动调 ClearData，只要 Simulator 离开作用域被回收，立刻强杀底层大内存
    ~Simulator()
    {
        if (need_free)
        {
            Parallel.For(0, results.Length, new ParallelOptions { MaxDegreeOfParallelism = coreCount }, (i) =>
            {
                ref var r = ref results[i];
                if (r.ExtraDataHandle.HasValue)
                {
                    r.ExtraDataHandle.Value.Free();
                    r.ExtraDataHandle = null;
                }
            });
        }
        ClearData();      
    }
}

struct GachaResult
{

    public int Up1AppearLast = 0;
    public int Up1Count = 0;
    public int Up2Count = 0;
    public int UpCharaShardFix = 0;
    public int FesOtherCount = 0;
    public int Star3Count = 0;
    public int Star2Count = 0;
    public int Star1Count = 0;
    public int GachaTotalCount = 0;

    public GCHandle? ExtraDataHandle;

    public object? ExtraData => ExtraDataHandle?.Target;

    public int LastPollSwapPoint = -1;

    public GachaResult()
    {
        
    }

    public void SwapPool(WorkerData workerData)
    {
        workerData.IsFirstUp2 = (Up1Count > 0);
        var temp = Up2Count;
        Up2Count = Up1Count;
        Up1Count = temp;
        LastPollSwapPoint = GachaTotalCount;
    }

    public void Add(GachaResult r)
    {
        this.Up1AppearLast = r.Up1AppearLast;
        this.Up1Count += r.Up1Count;
        this.Up2Count += r.Up2Count;
        this.UpCharaShardFix += r.UpCharaShardFix;
        this.FesOtherCount += r.FesOtherCount;
        this.Star3Count += r.Star3Count;
        this.Star2Count += r.Star2Count;
        this.Star1Count += r.Star1Count;
        this.GachaTotalCount += r.GachaTotalCount;
        this.LastPollSwapPoint = r.LastPollSwapPoint >= 0 ? r.LastPollSwapPoint : LastPollSwapPoint;
    }

    public void operator +=(in GachaResult r)
    {
        this.Add(r);
    }

    public int MesuPigStoneCount => (Up1Count + Up2Count + Star3Count + FesOtherCount) * 50 +
                                    Star2Count * 10 +
                                    Star1Count * 1 -
                                    (Up2Count > 0 ? 100 : 50);


    public int UpCharaStardCount => (Up1Count + Up2Count) * 30 + UpCharaShardFix;
    public int Star3CharaShardCount => Star3Count * 30;
    public int Star2CharaShardCount => Star2Count * 5;
    public int Star1CharaShardCount => Star1Count * 1;

    public int MesuPigStoneCountNew => MesuPigStoneCount + ExtraMesuPigStoneCount(GachaTotalCount);
    public int GachaTotalCountNew => GachaTotalCount - FreeGachaCount(GachaTotalCount);

    public static int ExtraMesuPigStoneCount(int totalGacha)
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
        if (totalGacha > 400)
            cnt += (totalGacha - 400) / 10;
        return cnt;
    }

    public static int FreeGachaCount(int totalGacha)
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

    public string ToCSVRow()
    {
        return $"{Up1AppearLast},{Up1Count},{Up2Count},{UpCharaShardFix},{FesOtherCount},{Star3Count},{Star2Count},{Star1Count},{GachaTotalCount},{LastPollSwapPoint}";
    }
}

struct WorkerData
{
    public Random random { get; set; } = Random.Shared;
    public int GachaCount = 0;
    public int PittyCount = 0;
    public bool IsFirstUp2 = true;
    public GCHandle? ExtraDataHandle;
    public object? ExtraData => ExtraDataHandle?.Target;

    public WorkerData()
    {
        
    }
}
