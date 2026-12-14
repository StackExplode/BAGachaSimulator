using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator.Analyzer;
internal class SankRateAnalyzer<T> : NumberAnalyzer<double> where T : INumber<T>
{
    IAnalyzer<IDictionary<T, int>> freq;
    public SankRateAnalyzer(IAnalyzer<IDictionary<T, int>> freq)
    {
        this.freq = freq;
        AddDependency(freq);
        old_sank = new Dictionary<T, double>();
        new_sank = new Dictionary<T, double>();
    }

    public override void RenderRTF(RichTextBox rich)
    {
        rich.Text = "当你进行了X次操作，却达不到目的的概率。";
    }

    Dictionary<T,double> old_sank, new_sank; //沉船率

    private static double ComputeSankTopB(
    IDictionary<T, int> freqDict,
    Dictionary<T, double> sankOut,
    int batchSize)
    {
        sankOut.Clear();
        int count = freqDict.Count;
        if (count == 0) return 0;

        int b = Math.Clamp(batchSize, 1, count);
        T[] heap = new T[b]; // 如果高频调用，可换成 ArrayPool<T>.Shared.Rent(b)

        long total = 0;
        long acc = 0;
        double meanSank = 0;
        int processed = 0;
        bool hasLast = false;
        T lastMax = default!;

        while (processed < count)
        {
            int len = 0;

            foreach (var kv in freqDict)
            {
                T key = kv.Key;
                if (!hasLast)
                    total += kv.Value; // 第一趟顺便统计总样本数
                else if (key.CompareTo(lastMax) <= 0)
                    continue;          // 已处理过的批次直接跳过

                if (len < b)
                {
                    // 堆未满：插入末尾并上浮（维护大顶堆）
                    int idx = len++;
                    heap[idx] = key;
                    while (idx > 0)
                    {
                        int parent = (idx - 1) >> 1;
                        if (heap[parent].CompareTo(heap[idx]) >= 0) break;
                        (heap[parent], heap[idx]) = (heap[idx], heap[parent]);
                        idx = parent;
                    }
                }
                else if (key.CompareTo(heap[0]) < 0)
                {
                    // 找到更小的 Key：替换堆顶并下沉
                    heap[0] = key;
                    int idx = 0;
                    while (true)
                    {
                        int left = (idx << 1) + 1;
                        if (left >= b) break;
                        int largest = left;
                        int right = left + 1;
                        if (right < b && heap[right].CompareTo(heap[left]) > 0)
                            largest = right;
                        if (heap[idx].CompareTo(heap[largest]) >= 0) break;
                        (heap[idx], heap[largest]) = (heap[largest], heap[idx]);
                        idx = largest;
                    }
                }
            }

            if (len == 0 || total == 0) break;

            // 本批 B 个元素原地升序排列，然后按序累加
            heap.AsSpan(0, len).Sort();

            double invTotal = 1.0 / total;
            for (int i = 0; i < len; i++)
            {
                T key = heap[i];
                acc += freqDict[key];
                double sank = 1.0 - acc * invTotal;
                sankOut[key] = sank;
                processed++;
                meanSank += (sank - meanSank) / processed;
            }

            lastMax = heap[len - 1];
            hasLast = true;
        }

        return meanSank;
    }
    protected override void _Analyze()
    {
        int old_len = freq.OldResult.Count;
        int new_len = freq.NewResult.Count;
        OldResult = NewResult = 0;
        long old =0, @new = 0;
        long old_sum = freq.OldResult.Values.Sum();
        long new_sum = freq.NewResult.Values.Sum();

        int i = 0;
        foreach(var kv in freq.OldResult)
        {
            old += kv.Value;
            double sank = 1 - (double)old / old_sum;
            old_sank[kv.Key] = sank;
            i++;
            OldResult += (sank - OldResult) / i;
        }

        i = 0;
        foreach (var kv in freq.NewResult)
        {
            @new += kv.Value;
            new_sank[kv.Key] = 1 - (double)@new / new_sum;
            i++;
            NewResult += (new_sank[kv.Key] - NewResult) / i;
        }

    }

    protected override void _DrawPlot(Plotter plot)
    {
        plot.DrawScatter(old_sank, "旧机制", ScottPlot.Colors.Blue);
        plot.DrawScatter(new_sank, "新机制", ScottPlot.Colors.Red);
    }
}
