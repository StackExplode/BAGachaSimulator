using System;
using System.Buffers;
using System.Collections;
using System.Runtime.InteropServices;
using System.Threading;

namespace BAGachaSimulator;

public sealed unsafe class NativeArray<T> : MemoryManager<T>, IList<T>, IReadOnlyList<T> where T : unmanaged
{
    private nint _ptr;
    private readonly long _length;
    private readonly long _byteLength;

    public long Length => _length;
    public bool IsDisposed => Volatile.Read(ref _ptr) == 0;

    public NativeArray(long length, bool zeroed = true)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        _length = length;
        _byteLength = checked(length * sizeof(T));

        if (length > 0)
        {
            void* p = zeroed
                ? NativeMemory.AllocZeroed((nuint)length, (nuint)sizeof(T))
                : NativeMemory.Alloc((nuint)length, (nuint)sizeof(T));
            _ptr = (nint)p;
            GC.AddMemoryPressure(_byteLength);
        }
    }

    // 支持 ref var result = ref results[i];
    public ref T this[long index]
    {
        get
        {
            nint ptr = Volatile.Read(ref _ptr);
            if (ptr == 0 && _length > 0)
                throw new ObjectDisposedException(nameof(NativeArray<T>));
            if ((ulong)index >= (ulong)_length)
                throw new IndexOutOfRangeException();
            return ref *((T*)ptr + index);
        }
    }

    // 硬件级快速清零，替代原来的 for 循环
    public void Clear()
    {
        nint ptr = Volatile.Read(ref _ptr);
        if (ptr == 0)
        {
            if (_length == 0) return;
            throw new ObjectDisposedException(nameof(NativeArray<T>));
        }
        NativeMemory.Clear((void*)ptr, (nuint)_byteLength);
    }

    // 核心拦截点：外部只要读 ReadOnlyMemory<T>.Span 就会触发这里
    public override Span<T> GetSpan()
    {
        if (_length == 0) return Span<T>.Empty;
        nint ptr = Volatile.Read(ref _ptr);
        if (ptr == 0)
            throw new ObjectDisposedException(nameof(NativeArray<T>), "底层非托管数组已被强制释放。");
        if (_length > int.MaxValue)
            throw new OverflowException("元素数量超过单段 Span<T> 上限，请使用索引或分片读取。");
        return new Span<T>((void*)ptr, (int)_length);
    }

    // 非托管内存天然固定，无需 GC Pin
    public override MemoryHandle Pin(int elementIndex = 0)
    {
        nint ptr = Volatile.Read(ref _ptr);
        if (ptr == 0 && _length > 0)
            throw new ObjectDisposedException(nameof(NativeArray<T>));
        if ((uint)elementIndex > (uint)_length)
            throw new ArgumentOutOfRangeException(nameof(elementIndex));
        return new MemoryHandle((T*)ptr + elementIndex);
    }

    public override void Unpin() { }

    // 普通 struct 枚举器（非 ref struct），可直接支持 OutportToFile 里的 foreach + await
    public Enumerator GetEnumerator() => new(this);

    public struct Enumerator
    {
        private readonly NativeArray<T> _owner;
        private long _index;

        internal Enumerator(NativeArray<T> owner)
        {
            _owner = owner;
            _index = -1;
        }

        public bool MoveNext() => ++_index < _owner._length;
        public readonly ref T Current => ref _owner[_index];
    }

    public void Dispose() => ((IDisposable)this).Dispose();

    protected override void Dispose(bool disposing)
    {
        nint ptr = Interlocked.Exchange(ref _ptr, 0);
        if (ptr != 0)
        {
            NativeMemory.Free((void*)ptr);
            GC.RemoveMemoryPressure(_byteLength);
        }
    }

    ~NativeArray() => Dispose(false);

    public int Count => checked((int)_length);
    bool ICollection<T>.IsReadOnly => false; // 与 T[] 一致：允许改元素，禁止改长度

    // 1. 四个零拷贝隐式转换
    public static implicit operator Span<T>(NativeArray<T>? arr) => arr is null ? default : arr.GetSpan();
    public static implicit operator ReadOnlySpan<T>(NativeArray<T>? arr) => arr is null ? default : arr.GetSpan();
    public static implicit operator Memory<T>(NativeArray<T>? arr) => arr is null ? default : arr.Memory;
    public static implicit operator ReadOnlyMemory<T>(NativeArray<T>? arr) => arr is null ? default : arr.Memory;

    // 2. 显式实现集合索引器（按值读写，兼容所有 IList/IReadOnlyList 消费端）
    T IList<T>.this[int index]
    {
        get => this[index];
        set => this[index] = value;
    }
    T IReadOnlyList<T>.this[int index] => this[index];

    // 3. 兼容 IEnumerable<T> / LINQ（直接 foreach 仍走零分配 struct GetEnumerator）
    IEnumerator<T> IEnumerable<T>.GetEnumerator() => new BoxedEnumerator(this);
    IEnumerator IEnumerable.GetEnumerator() => new BoxedEnumerator(this);

    private sealed class BoxedEnumerator(NativeArray<T> owner) : IEnumerator<T>
    {
        private long _index = -1;
        public T Current => owner[_index];
        object IEnumerator.Current => Current;
        public bool MoveNext()
        {
            if (owner.IsDisposed) throw new ObjectDisposedException(nameof(NativeArray<T>));
            return ++_index < owner._length;
        }
        public void Reset() => _index = -1;
        public void Dispose() { }
    }

    // 4. 其余接口成员：查询/拷贝直走 Span，变长操作完全照搬 T[] 抛 NotSupportedException
    public int IndexOf(T item)
    {
        var span = GetSpan();
        var cmp = EqualityComparer<T>.Default;
        for (int i = 0; i < span.Length; i++)
            if (cmp.Equals(span[i], item)) return i;
        return -1;
    }

    public bool Contains(T item) => IndexOf(item) >= 0;
    public void CopyTo(T[] array, int arrayIndex) => GetSpan().CopyTo(array.AsSpan(arrayIndex));

    void ICollection<T>.Add(T item) => throw new NotSupportedException("Collection was of a fixed size.");
    void ICollection<T>.Clear() => throw new NotSupportedException("Collection was of a fixed size.");
    void IList<T>.Insert(int index, T item) => throw new NotSupportedException("Collection was of a fixed size.");
    bool ICollection<T>.Remove(T item) => throw new NotSupportedException("Collection was of a fixed size.");
    void IList<T>.RemoveAt(int index) => throw new NotSupportedException("Collection was of a fixed size.");
}