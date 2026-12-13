using System.Drawing;
using System.Text;

public sealed class RtfTableBuilder
{
    public enum Align { Left, Center, Right }

    private readonly int[] _colWidthsTwips; // 1 pt = 20 twips, 1 cm ≈ 567 twips
    private readonly Align[] _colAligns;
    private readonly List<Color> _colors = new() { Color.Black };
    private readonly StringBuilder _rows = new();

    public RtfTableBuilder(int[] colWidthsPt, Align[]? colAligns = null)
    {
        _colWidthsTwips = colWidthsPt.Select(pt => pt * 20).ToArray();
        _colAligns = colAligns ?? Enumerable.Repeat(Align.Center, colWidthsPt.Length).ToArray();
    }

    public int RegisterColor(Color c)
    {
        int idx = _colors.IndexOf(c);
        if (idx >= 0) return idx + 1; // RTF \cf / \clcbpat 索引从 1 开始
        _colors.Add(c);
        return _colors.Count;
    }

    public RtfTableBuilder AddRow(
        string[] cells,
        bool bold = false,
        Color? bgColor = null,
        Color? textColor = null,
        bool borders = true)
    {
        int bgIdx = bgColor.HasValue ? RegisterColor(bgColor.Value) : 0;
        int fgIdx = textColor.HasValue ? RegisterColor(textColor.Value) : 1;

        // \trowd 开始一行；\trgaph 设单元格水平内边距（单位 twips）
        _rows.Append(@"\trowd\trgaph108\trleft0");

        int rightEdge = 0;
        for (int i = 0; i < _colWidthsTwips.Length; i++)
        {
            rightEdge += _colWidthsTwips[i]; // \cellx 是累计右边界，不是单列宽
            if (borders)
                _rows.Append(@"\clbrdrt\brdrs\brdrw10\clbrdrl\brdrs\brdrw10\clbrdrb\brdrs\brdrw10\clbrdrr\brdrs\brdrw10");
            if (bgIdx > 0)
                _rows.Append($@"\clcbpat{bgIdx}");
            _rows.Append($@"\cellx{rightEdge}");
        }

        for (int i = 0; i < _colWidthsTwips.Length; i++)
        {
            string alignTag = _colAligns[i] switch
            {
                Align.Center => @"\qc",
                Align.Right => @"\qr",
                _ => @"\ql"
            };
            string text = i < cells.Length ? EscapeRtf(cells[i]) : "";
            _rows.Append($@"\pard\intbl{alignTag}\cf{fgIdx}{(bold ? @"\b " : " ")}{text}{(bold ? @"\b0" : "")}\cell");
        }
        _rows.AppendLine(@"\row");
        return this;
    }

    public string Build(string fontName = "Microsoft YaHei", int fontSizePt = 9)
    {
        var sb = new StringBuilder();
        sb.Append(@"{\rtf1\ansi\deff0");
        sb.Append($@"{{\fonttbl{{\f0\fnil\fcharset134 {EscapeRtf(fontName)};}}}}");
        sb.Append(@"{\colortbl;");
        foreach (var c in _colors)
            sb.Append($@"\red{c.R}\green{c.G}\blue{c.B};");
        sb.Append('}');
        sb.Append($@"\f0\fs{fontSizePt * 2} "); // RTF 字号单位是半磅（half-points）
        sb.Append(_rows);
        sb.Append(@"\pard}");
        return sb.ToString();
    }

    // 处理 RTF 保留字及中文/非 ASCII 字符（\uN? 编码）
    private static string EscapeRtf(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char ch in s)
        {
            switch (ch)
            {
                case '\\': sb.Append(@"\\"); break;
                case '{': sb.Append(@"\{"); break;
                case '}': sb.Append(@"\}"); break;
                case '\n': sb.Append(@"\line "); break;
                default:
                    if (ch <= 0x7F) sb.Append(ch);
                    else sb.Append($@"\u{(short)ch}?"); // RTF \u 要求有符号 16 位整数
                    break;
            }
        }
        return sb.ToString();
    }
}