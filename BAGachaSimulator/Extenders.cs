using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator;
internal static class Extenders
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
}
