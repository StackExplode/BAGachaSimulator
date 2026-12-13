using BAGachaSimulator.Analyzer;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace BAGachaSimulator;

internal class Dependency<T>
{
    List<T> _deps = new List<T>();

    public ReadOnlySpan<T> Dependencies => CollectionsMarshal.AsSpan(_deps);

    public void AddDependency(T dep)
    {
        _deps.Add(dep);
    }

    public bool HasDependency(T dep)
    {
        return _deps.Any(x => ReferenceEquals(x, dep));
    }

    public bool RemoveDependency(T dep)
    {
        int idx = _deps.FindIndex(x => ReferenceEquals(x, dep));
        if (idx < 0) return false;
        _deps.RemoveAt(idx);
        return true;
    }

    public void ClearDependencies()
    {
        _deps.Clear();
    }
}

internal interface IDependable<T>
{
    Dependency<T> Dependency { get; }

    /// <summary>
    /// 适用于容器声明类型本身为 IList&lt;IDependable&lt;T&gt;&gt; 的场景。
    /// </summary>
    public static void SortDependencies<T>(IList<IDependable<T>> items) where T : class
        => SortCore<IDependable<T>, T>(items);

    /// <summary>
    /// 适用于直接传入具体类型集合（如 List&lt;MyNode&gt;，规避 IList&lt;T&gt; 不变性限制）的场景。
    /// </summary>
    public static void SortDependencies<T>(IList<T> items) where T : class, IDependable<T>
        => SortCore<T, T>(items);

    private static void SortCore<TItem, TDep>(IList<TItem> items)
        where TItem : class, IDependable<TDep>
        where TDep : class
    {
        if (items == null)
            throw new ArgumentNullException(nameof(items));

        if (items.IsReadOnly)
            throw new NotSupportedException("传入的集合为只读，无法原地重排。");

        int count = items.Count;
        if (count <= 1)
        {
            // 单节点仍需检查自环依赖
            if (count == 1 && items[0] is TDep single && items[0].Dependency?.HasDependency(single) == true)
                throw new InvalidOperationException("检测到自环依赖，元素索引：0。");
            return;
        }

        // 1. 建立 引用 -> 索引 映射表：O(V)
        var indexMap = new Dictionary<TDep, int>(count, ReferenceEqualityComparer.Instance);
        for (int i = 0; i < count; i++)
        {
            if (items[i] is TDep key && !indexMap.TryAdd(key, i))
                throw new ArgumentException($"集合中存在重复的对象引用，索引：{i}。", nameof(items));
        }

        // 2. 直接遍历各节点依赖列表构建有向图与入度表：O(V + E)
        // 若 items[i] 依赖 dep (depIdx)，则边方向为 depIdx -> i（被依赖项先执行）
        var dependents = new List<int>?[count];
        var inDegree = new int[count];
        var seenStamp = new int[count]; // 用于 O(1) 去除 _deps 中的重复依赖项

        for (int i = 0; i < count; i++)
        {
            var depContainer = items[i]?.Dependency;
            if (depContainer == null)
                continue;

            int stamp = i + 1;
            foreach (var dep in depContainer.Dependencies)
            {
                if (dep == null || !indexMap.TryGetValue(dep, out int depIdx))
                    continue; // 外部依赖（不在当前集合内），视为已满足

                if (depIdx == i)
                    throw new InvalidOperationException($"检测到自环依赖，元素索引：{i}。");

                if (seenStamp[depIdx] == stamp)
                    continue; // 同一节点重复添加了相同依赖，去重

                seenStamp[depIdx] = stamp;
                (dependents[depIdx] ??= new List<int>()).Add(i);
                inDegree[i]++;
            }
        }

        // 3. Kahn 算法拓扑排序与环路检测：O(V + E)
        var queue = new Queue<int>();
        for (int i = 0; i < count; i++)
        {
            if (inDegree[i] == 0)
                queue.Enqueue(i);
        }

        var sorted = new TItem[count];
        int writeIdx = 0;

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();
            sorted[writeIdx++] = items[current];

            var nextList = dependents[current];
            if (nextList == null)
                continue;

            for (int k = 0; k < nextList.Count; k++)
            {
                int next = nextList[k];
                if (--inDegree[next] == 0)
                    queue.Enqueue(next);
            }
        }

        if (writeIdx != count)
            throw new InvalidOperationException("检测到环路依赖，无法整理为串行执行序列。");

        // 4. 原地回写
        for (int i = 0; i < count; i++)
        {
            items[i] = sorted[i];
        }
    }



}

