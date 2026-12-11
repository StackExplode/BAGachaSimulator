using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static SkiaSharp.HarfBuzz.SKShaper;


namespace BAGachaSimulator;
internal delegate GachaResult GachaFunc(ref WorkerData data);
internal delegate bool GachaStopConditionFunc(ref WorkerData data,ref GachaResult result);
internal class Simulator
{
    long maxCount;
    int coreCount;
    public static readonly int[] GachaRates =
    {
        70, //当期Up
        72, //当期非Up
        300,    //歪3星
        2150,   //歪2星
    };

    public static readonly int[] GachaRates_Fes =
    {
        70, //当期Fes Up
        85, //当期Fes 非Up
        160, //往期Fes
        600, //歪3星
        2450, //歪2星
    };

    GachaResult[] results;
    public ReadOnlyMemory<GachaResult> Results => results;

    public Simulator(long maxCount, int coreCount)
    {
        this.maxCount = maxCount;
        this.coreCount = coreCount;
        results = new GachaResult[maxCount];
    }

    public void ClearResults()
    {
        for (int i = 0; i < results.Length; i++)
            results[i] = default;
    }

    public async Task Simulate(GachaFunc gacha, GachaStopConditionFunc stopConditon)
    {
        if (coreCount == 0)
            coreCount = Environment.ProcessorCount;
        await Task.Run(() => {
            Parallel.For(0, maxCount, new ParallelOptions { MaxDegreeOfParallelism = coreCount },
                (i) =>
                {
                    WorkerData workerData = new WorkerData();
                    ref var result = ref results[i];
                    while (true)
                    {
                        var rst = gacha(ref workerData);
                        result += rst;
                        result.GachaTotalCount = workerData.GachaCount;

                        if(stopConditon(ref workerData, ref result))
                            break;

                    }
                    
                });
        });
    }

    public Task Simulate(GachaFunc gacha, bool istwoup)
    {
        return  Simulate(gacha, (ref WorkerData workerData, ref GachaResult result) => {
            if (result.Up1Count > 0 && (result.Up2Count > 0 || !istwoup))
                return true;
            else if (result.Up1Count > 0)
            {
                var temp = result.Up2Count;
                result.Up2Count = result.Up1Count;
                result.Up1Count = temp;
                workerData.IsFirstUp2 = false;
            }
            return false;
        });
    }

    public static GachaResult Gacha10Ren_Normal_Old(ref WorkerData data)
    {
        GachaResult rst = new GachaResult();
        for (int i = 1; i <= 10; i++)
        {
            int rnd = data.random.Next(10000);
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

    public static GachaResult Gacha10Ren_Normal_New(ref WorkerData data)
    {
        GachaResult rst = new GachaResult();
        for (int i = 1; i <= 10; i++)
        {
            
            int rnd = data.random.Next(10000);

            if (rnd < GachaRates[0] || //当期Up
                data.PittyCount == 199 || //新大保底
                (data.PittyCount == 99 && rnd < 5000)) //新小保底成功
            {
                rst.Up1Count++;
                rst.UpCharaShardFix += 70;
                rst.Up1AppearLast = i;
                data.PittyCount = 0;
            }
            else if (rnd < GachaRates[1] || //当期非Up
                (data.PittyCount == 99 && rnd < 5043)) //新小保底歪当期非Up
            {
                if (data.IsFirstUp2)
                {
                    rst.UpCharaShardFix -= 30; //首次歪出非up当期，不给碎片
                    data.IsFirstUp2 = false;
                }
                rst.Up2Count++;
                data.PittyCount++;
            }
            else if (rnd < GachaRates[2] || //歪3星
                data.PittyCount == 99)  //新小保底歪普通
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
    public GachaResult()
    {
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
    }

    public void operator +=(in GachaResult r)
    {
        this.Add(r);
    }

    public int MesuPigStoneCount
    {
        get
        {
            return (Up1Count+ Up2Count + Star3Count) * 50+
                Star2Count * 10 +
                Star1Count * 1 -
                (Up2Count > 0 ? 100 : 50);
        }
    }

    public int UpCharaStardCount => (Up1Count + Up2Count) * 30 + UpCharaShardFix;
    public int Star3CharaShardCount => Star3Count * 30;
    public int Star2CharaShardCount => Star2Count * 5;
    public int Star1CharaShardCount => Star1Count * 1;
}

struct WorkerData
{
    public Random random => Random.Shared;
    public int GachaCount = 0;
    public int PittyCount = 0;
    public bool IsFirstUp2 = true;

    public WorkerData()
    {
        
    }
}
