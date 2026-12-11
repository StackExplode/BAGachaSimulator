namespace BAGachaSimulator;

using BAGachaSimulator.Analyzer;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Dynamic;

public class DynamicTable : DynamicObject, IEnumerable<KeyValuePair<object, object?>>
{
    private readonly Dictionary<object, object?> _map;

    public DynamicTable()
    {
        _map = new Dictionary<object, object?>();
        
    }

    public DynamicTable(IEqualityComparer<object> comparer)
    {
        _map = new Dictionary<object, object?>(comparer);
    }

    // 字典风格：string/int/object 键
    public object? this[object key]
    {
        get => _map.TryGetValue(NormalizeKey(key), out var v) ? v : null;
        set => _map[NormalizeKey(key)] = value;
    }

    public object? this[string key]
    {
        get => this[(object)key];
        set => this[(object)key] = value;
    }

    public object? this[int key]
    {
        get => this[(object)key];
        set => this[(object)key] = value;
    }

    // dynamic 成员访问：obj.Name <=> obj["Name"]
    public override bool TryGetMember(GetMemberBinder binder, out object? result)
    {
        return _map.TryGetValue(binder.Name, out result);
    }

    public override bool TrySetMember(SetMemberBinder binder, object? value)
    {
        _map[binder.Name] = value;
        return true;
    }

    public override bool TryDeleteMember(DeleteMemberBinder binder)
    {
        return _map.Remove(binder.Name);
    }

    // 可选：支持 obj.Foo(1,2) 这种函数调用（当 Foo 存的是 Delegate）
    public override bool TryInvokeMember(InvokeMemberBinder binder, object?[]? args, out object? result)
    {
        result = null;
        if (!_map.TryGetValue(binder.Name, out var fn) || fn is not Delegate d) return false;
        result = d.DynamicInvoke(args);
        return true;
    }

    public bool ContainsKey(object key) => _map.ContainsKey(NormalizeKey(key));
    public bool Remove(object key) => _map.Remove(NormalizeKey(key));
    public int Count => _map.Count;
    public void Clear() => _map.Clear();

    public IEnumerator<KeyValuePair<object, object?>> GetEnumerator() => _map.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static object NormalizeKey(object key)
    {
        if (key is null) throw new ArgumentNullException(nameof(key));
        return key; // 保留 string / int 原样；其他类型也可做键
    }
}