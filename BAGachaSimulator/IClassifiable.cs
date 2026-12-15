using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace BAGachaSimulator;

internal interface IClassifiable<T> where T : Enum
{
    public T Class { get; set; }
    public bool IsHidden { get; set; }
    protected string? _ClassName { get; set; }

    public string ClassName => _ClassName ?? (_ClassName = GetName());

    private string GetName()
    {
        //Read description attribute
        var type = typeof(T);
        var memInfo = type.GetMember(Class.ToString());
        var attributes = memInfo[0].GetCustomAttributes(typeof(System.ComponentModel.DescriptionAttribute), false);
        if (attributes.Length > 0)
        {
            return ((System.ComponentModel.DescriptionAttribute)attributes[0]).Description;
        }
        return Class.ToString();
    }

}

internal static class StatefulExtensions
{
    // 静态扩展成员使用无名接收者参数；二元运算符需至少有一个参数是被扩展类型 (CS9319)
    extension<T>(IClassifiable<T>) where T : Enum
    {
        public static bool operator ==(IClassifiable<T>? left, T right) =>
            left is not null && left.Class.Equals(right);

        public static bool operator !=(IClassifiable<T>? left, T right) =>
            !(left == right);

        // 对称重载，支持把 enum 写在左边
        public static bool operator ==(T left, IClassifiable<T>? right) =>
            right == left;

        public static bool operator !=(T left, IClassifiable<T>? right) =>
            !(left == right);
    }
}


enum AnalyzeType
{
    [Description("(全部)")]
    All = 0,
    [Description("抽取次数")]
    GachaCount,
    [Description("母猪石")]
    MesuPigStone,
    [Description("其他副产物")]
    Other,
    [Description("自定义")]
    UserDefined,
}