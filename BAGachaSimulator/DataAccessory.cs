using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BAGachaSimulator;
public static class PatternCompiler
{
    public static Func<IReadOnlyList<K>, int, T> CompileRead<K, T>(Expression<Func<K, T>> expr)
    {
        ArgumentNullException.ThrowIfNull(expr);

        var list = Expression.Parameter(typeof(IReadOnlyList<K>), "list");
        var idx = Expression.Parameter(typeof(int), "idx");
        var item = expr.Parameters[0];

        var body = Expression.Block(
            typeof(T),
            new[] { item },
            EmitFastLoad<K>(list, idx, item, typeof(IReadOnlyList<K>)),
            expr.Body);

        return Expression.Lambda<Func<IReadOnlyList<K>, int, T>>(body, list, idx).Compile();
    }

    public static Action<IList<K>, int, T> CompileWrite<K, T, TMember>(
        Expression<Func<K, TMember>> target,
        Expression<Func<T, TMember>> valueMap)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(valueMap);

        var list = Expression.Parameter(typeof(IList<K>), "list");
        var idx = Expression.Parameter(typeof(int), "idx");
        var item = target.Parameters[0];
        var val = valueMap.Parameters[0];

        var listIndexer = typeof(List<K>).GetProperty("Item")!;
        var iListIndexer = typeof(IList<K>).GetProperty("Item")!;

        // valueMap 含变换表达式时只求值一次，避免在多分支里重复展开 IL
        var mappedVar = valueMap.Body != val ? Expression.Variable(typeof(TMember), "mappedVal") : null;
        Expression valExpr = mappedVar ?? (Expression)val;

        var vars = new List<ParameterExpression>(4);
        var stmts = new List<Expression>(3);

        if (mappedVar is not null)
        {
            vars.Add(mappedVar);
            stmts.Add(Expression.Assign(mappedVar, valueMap.Body));
        }

        if (target.Body == item)
        {
            // 整元素替换：k => k
            var arr = Expression.Variable(typeof(K[]), "arr");
            var concreteList = Expression.Variable(typeof(List<K>), "concreteList");
            vars.Add(arr);
            vars.Add(concreteList);

            stmts.Add(Expression.IfThenElse(
                Expression.NotEqual(
                    Expression.Assign(arr, Expression.TypeAs(list, typeof(K[]))),
                    Expression.Constant(null, typeof(K[]))),
                Expression.Assign(Expression.ArrayAccess(arr, idx), valExpr),
                Expression.IfThenElse(
                    Expression.NotEqual(
                        Expression.Assign(concreteList, Expression.TypeAs(list, typeof(List<K>))),
                        Expression.Constant(null, typeof(List<K>))),
                    Expression.Assign(Expression.MakeIndex(concreteList, listIndexer, new[] { idx }), valExpr),
                    Expression.Assign(Expression.MakeIndex(list, iListIndexer, new[] { idx }), valExpr))));
        }
        else if (typeof(K).IsValueType)
        {
            // struct K：K[] 走 ldelema 原地修改（零拷贝），List<K> / IList<K> 走 Read-Modify-Write
            var arr = Expression.Variable(typeof(K[]), "arr");
            var concreteList = Expression.Variable(typeof(List<K>), "concreteList");
            vars.Add(item);
            vars.Add(arr);
            vars.Add(concreteList);

            var arrSlot = Expression.ArrayAccess(arr, idx);
            var arrLhs = new ParamReplacer(item, arrSlot).Visit(target.Body)!;
            var listSlot = Expression.MakeIndex(concreteList, listIndexer, new[] { idx });
            var iListSlot = Expression.MakeIndex(list, iListIndexer, new[] { idx });

            stmts.Add(Expression.IfThenElse(
                Expression.NotEqual(
                    Expression.Assign(arr, Expression.TypeAs(list, typeof(K[]))),
                    Expression.Constant(null, typeof(K[]))),
                Expression.Assign(arrLhs, valExpr),
                Expression.IfThenElse(
                    Expression.NotEqual(
                        Expression.Assign(concreteList, Expression.TypeAs(list, typeof(List<K>))),
                        Expression.Constant(null, typeof(List<K>))),
                    Expression.Block(
                        Expression.Assign(item, listSlot),
                        Expression.Assign(target.Body, valExpr),
                        Expression.Assign(listSlot, item)),
                    Expression.Block(
                        Expression.Assign(item, iListSlot),
                        Expression.Assign(target.Body, valExpr),
                        Expression.Assign(iListSlot, item)))));
        }
        else
        {
            // class K：快路径取出引用后直接原地改成员，不触发集合槽位二次写入
            vars.Add(item);
            stmts.Add(EmitFastLoad<K>(list, idx, item, typeof(IList<K>)));
            stmts.Add(Expression.Assign(target.Body, valExpr));
        }

        var body = Expression.Block(typeof(void), vars, stmts);
        return Expression.Lambda<Action<IList<K>, int, T>>(body, list, idx, val).Compile();
    }

    private static Expression EmitFastLoad<K>(
        ParameterExpression list,
        ParameterExpression idx,
        ParameterExpression targetItem,
        Type ifaceType)
    {
        var arr = Expression.Variable(typeof(K[]), "arr");
        var concreteList = Expression.Variable(typeof(List<K>), "concreteList");
        var listIndexer = typeof(List<K>).GetProperty("Item")!;
        var ifaceIndexer = ifaceType.GetProperty("Item")!;

        return Expression.Block(
            new[] { arr, concreteList },
            Expression.IfThenElse(
                Expression.NotEqual(
                    Expression.Assign(arr, Expression.TypeAs(list, typeof(K[]))),
                    Expression.Constant(null, typeof(K[]))),
                Expression.Assign(targetItem, Expression.ArrayIndex(arr, idx)),
                Expression.IfThenElse(
                    Expression.NotEqual(
                        Expression.Assign(concreteList, Expression.TypeAs(list, typeof(List<K>))),
                        Expression.Constant(null, typeof(List<K>))),
                    Expression.Assign(targetItem, Expression.MakeIndex(concreteList, listIndexer, new[] { idx })),
                    Expression.Assign(targetItem, Expression.MakeIndex(list, ifaceIndexer, new[] { idx })))));
    }

    private sealed class ParamReplacer(ParameterExpression from, Expression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node)
            => node == from ? to : base.VisitParameter(node);
    }
}

public readonly struct WritePattern<K, T>
{
    private readonly Func<Action<IList<K>, int, T>>? _compiler;

    private WritePattern(Func<Action<IList<K>, int, T>> compiler) => _compiler = compiler;

    internal Action<IList<K>, int, T> Compile()
        => _compiler?.Invoke() ?? throw new InvalidOperationException("WritePattern 未初始化，请使用 Direct 或 Map 构造。");

    public static WritePattern<K, T> Direct(Expression<Func<K, T>> target)
        => Map(target, v => v);

    public static WritePattern<K, T> Map<TMember>(
        Expression<Func<K, TMember>> target,
        Expression<Func<T, TMember>> valueMap)
        => new(() => PatternCompiler.CompileWrite(target, valueMap));
}

public class ReadOnlyDataAccessory<T, K> : IReadOnlyList<T>
{
    protected IReadOnlyList<K> _source;
    protected int _offset;
    protected int _length;
    protected readonly Func<IReadOnlyList<K>, int, T> _getter;

    public ReadOnlyDataAccessory(IReadOnlyList<K> source, Expression<Func<K, T>> pattern)
        : this(source, PatternCompiler.CompileRead(pattern)) { }

    public ReadOnlyDataAccessory(IReadOnlyList<K> source, Func<IReadOnlyList<K>, int, T> compiledGetter)
        : this(source ?? Array.Empty<K>(), 0, source?.Count ?? 0, compiledGetter) { }

    public ReadOnlyDataAccessory(ReadOnlyMemory<K> source, Expression<Func<K, T>> pattern)
    : this(source, PatternCompiler.CompileRead(pattern)) { }

    public ReadOnlyDataAccessory(ReadOnlyMemory<K> source, Func<IReadOnlyList<K>, int, T> compiledGetter)
        : this(UnwrapMemory(source, out int offset, out int length), offset, length, compiledGetter) { }

    private static IReadOnlyList<K> UnwrapMemory(ReadOnlyMemory<K> memory, out int offset, out int length)
    {
        if (memory.IsEmpty)
        {
            offset = 0;
            length = 0;
            return Array.Empty<K>();
        }
        if (MemoryMarshal.TryGetArray(memory, out var seg) && seg.Array is not null)
        {
            offset = seg.Offset;
            length = seg.Count;
            return seg.Array; // 零分配，直接命中 PatternCompiler 里的 K[] 快路径
        }
        offset = 0;
        length = memory.Length;
        return new ReadOnlyMemoryAdapter(memory); // 非数组源（如 MemoryManager）回退
    }

    private sealed class ReadOnlyMemoryAdapter(ReadOnlyMemory<K> memory) : IReadOnlyList<K>
    {
        public K this[int index] => memory.Span[index];
        public int Count => memory.Length;
        public IEnumerator<K> GetEnumerator()
        {
            for (int i = 0; i < memory.Length; i++)
                yield return memory.Span[i];
        }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
    public virtual void Rebind(ReadOnlyMemory<K> newSource)
    {
        _source = UnwrapMemory(newSource, out int offset, out int length);
        _offset = offset;
        _length = length;
    }

    protected ReadOnlyDataAccessory(IReadOnlyList<K> source, int offset, int length, Func<IReadOnlyList<K>, int, T> getter)
    {
        _source = source;
        _offset = offset;
        _length = length;
        _getter = getter;
    }

    public int Length => _length;
    public int Count => _length;

    /// <summary>探测底层集合是否支持元素级原地写入</summary>
    public bool CanUpgradeToWritable => TryExtractWritable(_source, out _);

    public T this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            if ((uint)index >= (uint)_length)
                throw new IndexOutOfRangeException();
            return _getter(_source, _offset + index);
        }
    }

    public virtual void Rebind(IReadOnlyList<K> newSource)
    {
        _source = newSource ?? Array.Empty<K>();
        _offset = 0;
        _length = _source.Count;
    }

    public ReadOnlyDataAccessory<T, K> Slice(int start, int length)
    {
        ValidateSlice(start, length);
        return new ReadOnlyDataAccessory<T, K>(_source, _offset + start, length, _getter);
    }

    // --- 互转 API ---

    /// <summary>返回严格只读视图（阻断强转回 DataAccessory；本身已是纯只读时零分配返回 this）</summary>
    public ReadOnlyDataAccessory<T, K> AsReadOnly()
        => GetType() == typeof(ReadOnlyDataAccessory<T, K>)
            ? this
            : new ReadOnlyDataAccessory<T, K>(_source, _offset, _length, _getter);

    /// <summary>快速还原：仅当当前实例原本就是 DataAccessory 时成功，零分配零编译</summary>
    public bool TryAsWritable([NotNullWhen(true)] out DataAccessory<T, K>? writable)
    {
        if (this is DataAccessory<T, K> existing)
        {
            writable = existing;
            return true;
        }
        writable = null;
        return false;
    }

    /// <summary>升级为可写视图（使用预编译 setter，热路径零编译、复用已编译 getter 与当前切片）</summary>
    public bool TryAsWritable(
        Action<IList<K>, int, T> compiledSetter,
        [NotNullWhen(true)] out DataAccessory<T, K>? writable)
    {
        ArgumentNullException.ThrowIfNull(compiledSetter);
        if (!TryExtractWritable(_source, out var list))
        {
            writable = null;
            return false;
        }
        writable = new DataAccessory<T, K>(_source, list, _offset, _length, _getter, compiledSetter);
        return true;
    }

    /// <summary>升级为可写视图（使用表达式树写模式；底层不可写时短路失败，不浪费编译开销）</summary>
    public bool TryAsWritable(
        WritePattern<K, T> writePattern,
        [NotNullWhen(true)] out DataAccessory<T, K>? writable)
    {
        if (!TryExtractWritable(_source, out var list))
        {
            writable = null;
            return false;
        }
        writable = new DataAccessory<T, K>(_source, list, _offset, _length, _getter, writePattern.Compile());
        return true;
    }

    public DataAccessory<T, K> AsWritable(WritePattern<K, T> writePattern)
        => TryAsWritable(writePattern, out var w)
            ? w
            : throw new NotSupportedException("底层集合不支持原地写入，无法升级为 DataAccessory。");

    public DataAccessory<T, K> AsWritable(Action<IList<K>, int, T> compiledSetter)
        => TryAsWritable(compiledSetter, out var w)
            ? w
            : throw new NotSupportedException("底层集合不支持原地写入，无法升级为 DataAccessory。");

    // --- 内部辅助 ---

    protected void ValidateSlice(int start, int length)
    {
        if ((uint)start > (uint)_length || (uint)length > (uint)(_length - start))
            throw new ArgumentOutOfRangeException();
    }

    protected static bool CanMutateElements(IList<K> list)
        => !list.IsReadOnly || list is K[] || list is ArraySegment<K>;

    protected static bool TryExtractWritable(IReadOnlyList<K> source, [NotNullWhen(true)] out IList<K>? writable)
    {
        if (source is ListReadOnlyAdapter adapter)
        {
            writable = adapter.Inner;
            return CanMutateElements(writable);
        }
        if (source is IList<K> list && CanMutateElements(list))
        {
            writable = list;
            return true;
        }
        writable = null;
        return false;
    }

    protected static IReadOnlyList<K> WrapAsReadOnly(IList<K> list)
        => list as IReadOnlyList<K> ?? new ListReadOnlyAdapter(list);

    protected sealed class ListReadOnlyAdapter(IList<K> inner) : IReadOnlyList<K>
    {
        public IList<K> Inner => inner;
        public K this[int index] => inner[index];
        public int Count => inner.Count;
        public IEnumerator<K> GetEnumerator() => inner.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => inner.GetEnumerator();
    }

    public Enumerator GetEnumerator() => new(_source, _offset, _length, _getter);
    IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public struct Enumerator : IEnumerator<T>
    {
        private readonly IReadOnlyList<K> _source;
        private readonly int _end;
        private readonly Func<IReadOnlyList<K>, int, T> _getter;
        private int _index;

        internal Enumerator(IReadOnlyList<K> source, int offset, int length, Func<IReadOnlyList<K>, int, T> getter)
        {
            _source = source;
            _index = offset - 1;
            _end = offset + length;
            _getter = getter;
        }

        public T Current => _getter(_source, _index);
        object? IEnumerator.Current => Current;
        public bool MoveNext() => ++_index < _end;
        public void Reset() => throw new NotSupportedException();
        public void Dispose() { }
    }
}

    public sealed class DataAccessory<T, K> : ReadOnlyDataAccessory<T, K>
    {
        private IList<K> _writableSource;
        private readonly Action<IList<K>, int, T> _setter;

    public DataAccessory(Memory<K> source, Expression<Func<K, T>> readPattern, WritePattern<K, T> writePattern)
: this(source, PatternCompiler.CompileRead(readPattern), writePattern.Compile()) { }

    public DataAccessory(
        Memory<K> source,
        Func<IReadOnlyList<K>, int, T> compiledGetter,
        Action<IList<K>, int, T> compiledSetter)
        : this(UnwrapWritableMemory(source), compiledGetter, compiledSetter) { }

    private DataAccessory(
        (IList<K> List, int Offset, int Length) u,
        Func<IReadOnlyList<K>, int, T> getter,
        Action<IList<K>, int, T> setter)
        : base(WrapAsReadOnly(u.List), u.Offset, u.Length, getter)
    {
        _writableSource = u.List;
        _setter = setter;
    }

    public void Rebind(Memory<K> newSource)
    {
        var (list, offset, length) = UnwrapWritableMemory(newSource);
        _writableSource = list;
        _source = WrapAsReadOnly(list);
        _offset = offset;
        _length = length;
    }

    public override void Rebind(ReadOnlyMemory<K> newSource)
        => throw new NotSupportedException("DataAccessory 不能重新绑定到只读的 ReadOnlyMemory<K>，请传入 Memory<K> 或可写 IList<K>。");

    private static (IList<K> List, int Offset, int Length) UnwrapWritableMemory(Memory<K> memory)
    {
        if (memory.IsEmpty)
            return (Array.Empty<K>(), 0, 0);

        // 底层是 K[] 时零分配拆包，直接走 PatternCompiler 的数组快路径
        if (MemoryMarshal.TryGetArray((ReadOnlyMemory<K>)memory, out var seg) && seg.Array is not null)
            return (seg.Array, seg.Offset, seg.Count);

        // 非数组源（如自定义 MemoryManager）回退到定长适配器
        return (new MemoryAdapter(memory), 0, memory.Length);
    }

    private sealed class MemoryAdapter(Memory<K> memory) : IList<K>, IReadOnlyList<K>
    {
        public K this[int index]
        {
            get => memory.Span[index];
            set => memory.Span[index] = value;
        }

        public int Count => memory.Length;
        public bool IsReadOnly => false; // 保证 CanMutateElements 与 AsReadOnly -> AsWritable 互转正常识别

        public int IndexOf(K item)
        {
            var span = memory.Span;
            var comparer = EqualityComparer<K>.Default;
            for (int i = 0; i < span.Length; i++)
                if (comparer.Equals(span[i], item)) return i;
            return -1;
        }

        public bool Contains(K item) => IndexOf(item) >= 0;

        public void CopyTo(K[] array, int arrayIndex)
        {
            ArgumentNullException.ThrowIfNull(array);
            memory.Span.CopyTo(array.AsSpan(arrayIndex));
        }

        public IEnumerator<K> GetEnumerator()
        {
            for (int i = 0; i < memory.Length; i++)
                yield return memory.Span[i];
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        void ICollection<K>.Add(K item) => throw new NotSupportedException("Memory<K> 为定长缓冲区，不支持改变长度。");
        void ICollection<K>.Clear() => throw new NotSupportedException("Memory<K> 为定长缓冲区，不支持改变长度。");
        void IList<K>.Insert(int index, K item) => throw new NotSupportedException("Memory<K> 为定长缓冲区，不支持改变长度。");
        bool ICollection<K>.Remove(K item) => throw new NotSupportedException("Memory<K> 为定长缓冲区，不支持改变长度。");
        void IList<K>.RemoveAt(int index) => throw new NotSupportedException("Memory<K> 为定长缓冲区，不支持改变长度。");
    }


    public DataAccessory(IList<K> source, Expression<Func<K, T>> readPattern, WritePattern<K, T> writePattern)
            : this(source, PatternCompiler.CompileRead(readPattern), writePattern.Compile()) { }

        public DataAccessory(IList<K> source, Func<IReadOnlyList<K>, int, T> compiledGetter, Action<IList<K>, int, T> compiledSetter)
            : base(WrapAsReadOnly(ValidateWritable(source)), compiledGetter)
        {
            _writableSource = source ?? Array.Empty<K>();
            _setter = compiledSetter;
        }

        internal DataAccessory(
            IReadOnlyList<K> readSource,
            IList<K> writeSource,
            int offset,
            int length,
            Func<IReadOnlyList<K>, int, T> getter,
            Action<IList<K>, int, T> setter)
            : base(readSource, offset, length, getter)
        {
            _writableSource = writeSource;
            _setter = setter;
        }



        public void Rebind(IList<K> newSource)
        {
            _writableSource = ValidateWritable(newSource);
            base.Rebind(WrapAsReadOnly(_writableSource));
        }

        public override void Rebind(IReadOnlyList<K> newSource)
        {
            if (TryExtractWritable(newSource ?? Array.Empty<K>(), out var writable))
                Rebind(writable);
            else
                throw new NotSupportedException("DataAccessory 只能重新绑定到支持元素写入的 IList<K>。");
        }

        public new T this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => base[index];
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)index >= (uint)_length)
                    throw new IndexOutOfRangeException();
                _setter(_writableSource, _offset + index, value);
            }
        }

        public new DataAccessory<T, K> Slice(int start, int length)
        {
            ValidateSlice(start, length);
            return new DataAccessory<T, K>(_source, _writableSource, _offset + start, length, _getter, _setter);
        }

        private static IList<K> ValidateWritable(IList<K>? source)
        {
            var list = source ?? Array.Empty<K>();
            if (!CanMutateElements(list))
                throw new NotSupportedException("传入的 IList<K> 为只读集合，不支持写入。");
            return list;
        }
}