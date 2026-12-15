using BAGachaSimulator.Analyzer;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace BAGachaSimulator;
public static class Extenders
{
    public static void ClearEventHandlers(
        this Control control,
        string eventName)
    {
        const BindingFlags flags =
            BindingFlags.Static |
            BindingFlags.NonPublic;

        var keyField = typeof(Control).GetField(
            $"s_{char.ToLowerInvariant(eventName[0])}{eventName.Substring(1)}Event",
            flags);

        if (keyField == null)
            throw new ArgumentException(
                $"找不到事件 Key：{eventName}");

        var key = keyField.GetValue(null);

        var events = (EventHandlerList)typeof(Control)
            .GetProperty(
                "Events",
                BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(control)!;

        events.RemoveHandler(key!, events[key!]);
    }

    public static double[] ToDoubleArray(this int[] source)
    {
        var result = new double[source.Length];

        for (int i = 0; i < source.Length; i++)
            result[i] = source[i];

        return result;
    }

    public sealed record EnumItem<TEnum>(TEnum Value, string Description)
    where TEnum : struct, Enum;
    public static void BindEnum<TEnum>(this ComboBox comboBox)
        where TEnum : struct, Enum
    {
        var items = typeof(TEnum)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => new EnumItem<TEnum>(
                Value: (TEnum)f.GetValue(null)!,
                Description: f.GetCustomAttribute<DescriptionAttribute>()?.Description ?? f.Name))
            .ToList();

        // 必须先设置 DisplayMember 和 ValueMember，最后再赋 DataSource
        comboBox.DisplayMember = nameof(EnumItem<TEnum>.Description);
        comboBox.ValueMember = nameof(EnumItem<TEnum>.Value);
        comboBox.DataSource = items;
    }

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "OnSelectedIndexChanged")]
    private static extern void CallOnSelectedIndexChanged(ComboBox target, EventArgs e);

    // 设索引并保证必触发一次（不等走原生 setter，相等直接补发）
    public static void ForceSelectIndex(this ComboBox cb, int index)
    {
        if (cb.SelectedIndex != index)
            cb.SelectedIndex = index;
        else
            CallOnSelectedIndexChanged(cb, EventArgs.Empty);
    }

    public static string ToSignedString<T>(
        this T value,
        string? format = null,
        IFormatProvider? provider = null)
        where T : INumber<T>
    {
        if (value == T.Zero) value = T.Zero; // 消除 IEEE 754 浮点 -0.0 输出 "-0.00"
        string s = value.ToString(format, provider);
        return value > T.Zero && T.IsFinite(value) ? "+" + s : s;
    }

    public static string ToShortString(this double val,string? format = null)
    {
        //K、M、B
        if (val >= 1_000_000_000)
            return (val / 1_000_000_000.0).ToString(format) + "B";
        else if (val >= 1_000_000)
            return (val / 1_000_000.0).ToString(format) + "M";
        else if (val >= 1_000)
            return (val / 1_000.0).ToString(format) + "K";
        else
            return val.ToString(format);
    }

    public static string ToShortString(this int val, string? format = null)
    {
        //K、M、B
        if (val >= 1_000_000_000)
            return (val / 1_000_000_000.0).ToString(format) + "B";
        else if (val >= 1_000_000)
            return (val / 1_000_000.0).ToString(format) + "M";
        else if (val >= 1_000)
            return (val / 1_000.0).ToString(format) + "K";
        else
            return val.ToString(format);
    }

    public static string ToShortString(this long val, string? format = null)
    {
        //K、M、B
        if (val >= 1_000_000_000)
            return (val / 1_000_000_000.0).ToString(format) + "B";
        else if (val >= 1_000_000)
            return (val / 1_000_000.0).ToString(format) + "M";
        else if (val >= 1_000)
            return (val / 1_000.0).ToString(format) + "K";
        else
            return val.ToString(format);
    }

    public static void ReplacePlaceholders(
    this RichTextBox rtb,
    IReadOnlyDictionary<string, string> values)
    {
        string pattern = @"%[^%]+%";

        var matches = Regex.Matches(rtb.Text, pattern);

        rtb.SuspendLayout();

        try
        {
            for (int i = matches.Count - 1; i >= 0; i--)
            {
                var match = matches[i];

                if (!values.TryGetValue(match.Value, out var replacement))
                    continue;

                rtb.Select(match.Index, match.Length);
                rtb.SelectedText = replacement ?? "";
            }
        }
        finally
        {
            rtb.ResumeLayout();
        }
    }
}
