using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator;

internal static class DependencyStage
{
    public static DependencyStage<T, T> Create<T>(
        IReadOnlyList<T> items,
        int maxParallelism = 0)
        where T : class, IDependable<T>
        => new(items, maxParallelism);

    public static DependencyStage<IDependable<T>, T> Create<T>(
        IReadOnlyList<IDependable<T>> items,
        int maxParallelism = 0)
        where T : class
        => new(items, maxParallelism);
}

internal sealed class DependencyStage<TItem, TDep>
    where TItem : class, IDependable<TDep>
    where TDep : class
{
    private readonly TItem[] _items;
    private readonly int[] _initialInDegree;
    private readonly List<int>?[] _dependents;
    private readonly int[] _initialReady;
    private int _maxParallelism;

    /// <summary>
    /// 舞台最大并发槽位数。0 表示不限制。
    /// </summary>
    public int MaxParallelism
    {
        get => _maxParallelism;
        set
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), "最大并行数不能为负数，0 表示不限制。");
            _maxParallelism = value;
        }
    }

    public int Count => _items.Length;

    public DependencyStage(IReadOnlyList<TItem> items, int maxParallelism = 0)
    {
        if (items == null)
            throw new ArgumentNullException(nameof(items));

        MaxParallelism = maxParallelism;

        int count = items.Count;
        _items = new TItem[count];
        _initialInDegree = new int[count];
        _dependents = new List<int>?[count];

        if (count == 0)
        {
            _initialReady = Array.Empty<int>();
            return;
        }

        // 1. 建立 引用 -> 索引 映射：O(V)
        var indexMap = new Dictionary<TDep, int>(count, ReferenceEqualityComparer.Instance);
        for (int i = 0; i < count; i++)
        {
            var item = items[i]
                ?? throw new ArgumentException($"索引 {i} 处的元素为 null。", nameof(items));
            _items[i] = item;

            if (item is TDep key && !indexMap.TryAdd(key, i))
                throw new ArgumentException($"集合中存在重复的对象引用，索引：{i}。", nameof(items));
        }

        // 2. 构建反向邻接表与初始入度（不假定输入顺序）：O(V + E)
        var seenStamp = new int[count];
        var readyList = new List<int>();

        for (int i = 0; i < count; i++)
        {
            var depContainer = _items[i].Dependency;
            if (depContainer != null)
            {
                int stamp = i + 1;
                foreach (var dep in depContainer.Dependencies)
                {
                    if (dep == null || !indexMap.TryGetValue(dep, out int depIdx))
                        continue; // 外部依赖视为已满足

                    if (depIdx == i)
                        throw new InvalidOperationException($"检测到自环依赖，元素索引：{i}。");

                    if (seenStamp[depIdx] == stamp)
                        continue; // 同一节点重复声明相同依赖时去重

                    seenStamp[depIdx] = stamp;
                    (_dependents[depIdx] ??= new List<int>()).Add(i);
                    _initialInDegree[i]++;
                }
            }

            if (_initialInDegree[i] == 0)
                readyList.Add(i);
        }

        // 3. Kahn 算法验环：O(V + E)
        ValidateAcyclic(readyList);

        _initialReady = readyList.ToArray();
    }

    private void ValidateAcyclic(List<int> initialReady)
    {
        var remaining = (int[])_initialInDegree.Clone();
        var queue = new Queue<int>(initialReady);
        int visited = 0;

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();
            visited++;

            var downstream = _dependents[current];
            if (downstream == null)
                continue;

            for (int i = 0; i < downstream.Count; i++)
            {
                int next = downstream[i];
                if (--remaining[next] == 0)
                    queue.Enqueue(next);
            }
        }

        if (visited != _items.Length)
            throw new InvalidOperationException("检测到环路依赖，无法调度执行。");
    }

    /// <summary>
    /// 异步驱动舞台动态调度执行所有任务。
    /// </summary>
    public async Task ExecuteAsync(
        Func<TItem, CancellationToken, Task> executor,
        CancellationToken cancellationToken = default)
    {
        if (executor == null)
            throw new ArgumentNullException(nameof(executor));

        cancellationToken.ThrowIfCancellationRequested();

        if (_items.Length == 0)
            return;

        using var state = new RunState(
            _initialInDegree,
            _initialReady,
            _maxParallelism,
            cancellationToken);

        var initialBatch = state.DequeueBatch();
        LaunchBatch(initialBatch, executor, state);

        await state.Completion.Task.ConfigureAwait(false);
    }

    public Task ExecuteAsync(
        Action<TItem, CancellationToken> executor,
        CancellationToken cancellationToken = default)
    {
        if (executor == null)
            throw new ArgumentNullException(nameof(executor));

        return ExecuteAsync((item, ct) =>
        {
            executor(item, ct);
            return Task.CompletedTask;
        }, cancellationToken);
    }

    public Task ExecuteAsync(Action<TItem> executor, CancellationToken cancellationToken = default)
    {
        if (executor == null)
            throw new ArgumentNullException(nameof(executor));

        return ExecuteAsync((item, _) =>
        {
            executor(item);
            return Task.CompletedTask;
        }, cancellationToken);
    }

    public void Execute(Action<TItem> executor, CancellationToken cancellationToken = default)
        => ExecuteAsync(executor, cancellationToken).GetAwaiter().GetResult();

    private void LaunchBatch(
        List<int>? batch,
        Func<TItem, CancellationToken, Task> executor,
        RunState state)
    {
        if (batch == null)
            return;

        for (int i = 0; i < batch.Count; i++)
        {
            int idx = batch[i];
            _ = Task.Run(() => RunNodeAsync(idx, executor, state));
        }
    }

    private async Task RunNodeAsync(
        int idx,
        Func<TItem, CancellationToken, Task> executor,
        RunState state)
    {
        Exception? error = null;
        try
        {
            state.Token.ThrowIfCancellationRequested();
            await executor(_items[idx], state.Token).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            error = ex;
        }

        state.OnNodeFinished(
            error,
            _dependents[idx],
            out var nextBatch,
            out bool shouldCancel,
            out bool isFinished);

        if (shouldCancel)
            state.TriggerInternalCancel();

        if (nextBatch != null)
            LaunchBatch(nextBatch, executor, state);

        if (isFinished)
            state.ResolveCompletion();
    }

    private sealed class RunState : IDisposable
    {
        private readonly object _gate = new();
        private readonly int[] _remainingDeps;
        private readonly Queue<int> _ready;
        private readonly int _maxParallelism;
        private readonly CancellationToken _externalToken;
        private readonly CancellationTokenSource _linkedCts;
        private readonly List<Exception> _exceptions = new();

        private int _runningCount;
        private bool _faulted;

        public TaskCompletionSource Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public CancellationToken Token => _linkedCts.Token;

        public RunState(
            int[] initialInDegree,
            int[] initialReady,
            int maxParallelism,
            CancellationToken externalToken)
        {
            _remainingDeps = (int[])initialInDegree.Clone();
            _ready = new Queue<int>(initialReady);
            _maxParallelism = maxParallelism;
            _externalToken = externalToken;
            _linkedCts = CancellationTokenSource.CreateLinkedTokenSource(externalToken);
        }

        public List<int>? DequeueBatch()
        {
            lock (_gate)
            {
                return DequeueBatchLocked();
            }
        }

        public void OnNodeFinished(
            Exception? error,
            List<int>? downstream,
            out List<int>? nextBatch,
            out bool shouldCancel,
            out bool isFinished)
        {
            nextBatch = null;
            shouldCancel = false;
            isFinished = false;

            lock (_gate)
            {
                _runningCount--;

                if (error != null)
                {
                    bool isExpectedCancel =
                        error is OperationCanceledException && _linkedCts.IsCancellationRequested;

                    if (!isExpectedCancel)
                    {
                        _exceptions.Add(error);
                        if (!_faulted)
                        {
                            _faulted = true;
                            shouldCancel = true;
                        }
                    }
                }
                else if (downstream != null)
                {
                    for (int i = 0; i < downstream.Count; i++)
                    {
                        int next = downstream[i];
                        if (--_remainingDeps[next] == 0)
                            _ready.Enqueue(next);
                    }
                }

                if (!_faulted && !_linkedCts.IsCancellationRequested)
                {
                    nextBatch = DequeueBatchLocked();
                }

                if (_runningCount == 0)
                {
                    isFinished = true;
                }
            }
        }

        private List<int>? DequeueBatchLocked()
        {
            if (_ready.Count == 0)
                return null;

            int availableSlots = _maxParallelism == 0
                ? _ready.Count
                : _maxParallelism - _runningCount;

            if (availableSlots <= 0)
                return null;

            int take = Math.Min(availableSlots, _ready.Count);
            var batch = new List<int>(take);
            for (int i = 0; i < take; i++)
            {
                batch.Add(_ready.Dequeue());
                _runningCount++;
            }

            return batch;
        }

        public void TriggerInternalCancel() => _linkedCts.Cancel();

        public void ResolveCompletion()
        {
            if (_exceptions.Count == 1)
            {
                Completion.TrySetException(_exceptions[0]);
            }
            else if (_exceptions.Count > 1)
            {
                Completion.TrySetException(new AggregateException(_exceptions));
            }
            else if (_externalToken.IsCancellationRequested)
            {
                Completion.TrySetCanceled(_externalToken);
            }
            else
            {
                Completion.TrySetResult();
            }
        }

        public void Dispose() => _linkedCts.Dispose();
    }
}
