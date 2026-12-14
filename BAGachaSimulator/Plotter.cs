using ScottPlot;
using ScottPlot.Colormaps;
using ScottPlot.Interactivity;
using ScottPlot.Interactivity.UserActionResponses;
using ScottPlot.Plottables;
using ScottPlot.WinForms;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using Color = ScottPlot.Color;

namespace BAGachaSimulator;
internal class Plotter
{
    FormsPlot formsPlot1;
    // 1. 抽离为类字段，全局复用
    private Marker _hoverMarker = null!;
    private Text _hoverText = null!;
    private Coordinates? _lastHighlighted;
    private string SafeFont;
    // 存放不需要被清空的常驻图元（以后加准星、警戒线等也可以往这里放）
    private readonly HashSet<IPlottable> _persistentPlottables = new();

    public Plotter(FormsPlot formsPlot)
    {
        formsPlot1 = formsPlot;
        InitPlot();
        formsPlot1.Plot.Legend.Alignment = Alignment.UpperRight;
        SafeFont = ScottPlot.Fonts.Detect("中文测试");
        formsPlot1.Plot.Font.Set(SafeFont);
        foreach (var axis in formsPlot1.Plot.Axes.GetAxes())
        {
            axis.TickLabelStyle.FontName = SafeFont;
        }
    }
    /// <summary>
    /// 一次性初始化：常驻 UI 图元、图例与交互事件
    /// </summary>
    private void InitPlot()
    {
        formsPlot1.Plot.ShowLegend();

        // 高亮选中点
        _hoverMarker = formsPlot1.Plot.Add.Marker(0, 0);
        _hoverMarker.Shape = MarkerShape.FilledCircle;
        _hoverMarker.Size = 17;
        _hoverMarker.LineWidth = 2;
        _hoverMarker.IsVisible = false;

        // 坐标提示文本
        _hoverText = formsPlot1.Plot.Add.Text("", 0, 0);
        _hoverText.LabelAlignment = Alignment.LowerLeft;
        _hoverText.LabelBold = true;
        _hoverText.OffsetX = 7;
        _hoverText.OffsetY = -7;
        _hoverText.IsVisible = false;
        _hoverText.FontColor = Colors.Black;
        _hoverText.LabelBackgroundColor = Colors.White;

        // 注册到常驻白名单
        _persistentPlottables.Add(_hoverMarker);
        _persistentPlottables.Add(_hoverText);

        // 事件只绑定一次
        formsPlot1.MouseMove += FormsPlot1_MouseMove;
        formsPlot1.MouseEnter += (s, e) => formsPlot1.Refresh();

        // 1. 禁用默认的左键双击 Benchmark（ScottPlot 5.0.41+）
        formsPlot1.UserInputProcessor.DoubleLeftClickBenchmark(false);
        // 如果版本较旧没有上述快捷方法，改用：
        // formsPlot1.UserInputProcessor.RemoveAll<DoubleClickBenchmark>();

        // 2. 注册自定义的左键双击响应
        var openInNewWindow = new DoubleClickResponse(
    StandardMouseButtons.Left,
    (plotControl, pixel) =>
    {
        if (plotControl is not FormsPlot ownerPlot)
            return;

        // 脱离当前鼠标事件回调栈后再模态弹窗，避免丢失 MouseUp 状态
        ownerPlot.BeginInvoke(() =>
        {
            Plot sharedPlot = ownerPlot.Plot;

            using var popupForm = new Form
            {
                Text = "独立图表窗口",
                Size = new Size(1000, 600),
                StartPosition = FormStartPosition.CenterParent
            };

            var popupPlot = new FormsPlot { Dock = DockStyle.Fill };
            popupPlot.Reset(sharedPlot); // 此处会将 sharedPlot.PlotControl 改为 popupPlot

            popupPlot.MouseMove += FormsPlot1_MouseMove;
            popupPlot.MouseEnter += (s, e) => popupPlot.Refresh();
            popupPlot.UserInputProcessor.DoubleLeftClickBenchmark(false);

            popupForm.Controls.Add(popupPlot);

            try
            {
                popupForm.ShowDialog(ownerPlot.FindForm());
            }
            finally
            {
                popupPlot.MouseMove -= FormsPlot1_MouseMove;

                // 关键：归还 PlotControl 所有权，并同步 DPI 缩放与 LastRender
                sharedPlot.PlotControl = ownerPlot;
                sharedPlot.ScaleFactor = ownerPlot.DisplayScale;
                ownerPlot.Refresh();
            }
        });
    });

        formsPlot1.UserInputProcessor.UserActionResponses.Add(openInNewWindow);
    }

    /// <summary>
    /// 每次添加曲线时仅处理曲线本身
    /// </summary>
    public Scatter DrawScatter(double[] xs, double[] ys, string legendText,ScottPlot.Color? color = null, double smooth = 0.0)
    {
        var scatter = formsPlot1.Plot.Add.Scatter(xs, ys, color);
        scatter.LegendText = legendText;
        scatter.MarkerSize = 0;

        if (smooth > 0.0)
        {
            scatter.Smooth = true;
            scatter.SmoothTension = smooth;
            scatter.PathStrategy = new ScottPlot.PathStrategies.QuadHalfPoint();
        }

        formsPlot1.Refresh();

        return scatter;
    }

    public Scatter DrawScatter(Coordinates[] coord,string legendText, ScottPlot.Color? color = null, double smooth = 0.0)
    {
        var scatter = formsPlot1.Plot.Add.Scatter(coord, color);
        scatter.LegendText = legendText;
        scatter.MarkerSize = 0;

        if (smooth > 0.0)
        {
            scatter.Smooth = true;
            scatter.SmoothTension = smooth;
            scatter.PathStrategy = new ScottPlot.PathStrategies.QuadHalfPoint();
        }

        formsPlot1.Refresh();

        return scatter;
    }

    public Scatter DrawScatter<K,V>(IDictionary<K, V> data, string legendText, ScottPlot.Color? color = null, double smooth = 0.0) where K : INumber<K> where V : INumber<V>
    {
        var coords = new Coordinates[data.Count];
        int idx = 0;
        foreach (var kv in data)
        {
            coords[idx++] = new Coordinates(Convert.ToDouble(kv.Key), Convert.ToDouble(kv.Value));
        }
        Array.Sort(coords, (a, b) => a.X.CompareTo(b.X)); // 确保 X 坐标严格递增
        return DrawScatter(coords, legendText, color, smooth);
    }

    /// <summary>
    /// 清空所有数据曲线，但保留常驻的 Marker / Text 等交互元素
    /// </summary>
    public void Clear()
    {
        // 方案一：排除白名单中的常驻元素，移除其余所有图元
        formsPlot1.Plot.PlottableList.RemoveAll(p => !_persistentPlottables.Contains(p));
        formsPlot1.Plot.Legend.ManualItems.Clear();
        // --- 如果你只想删 Scatter，也可以换成方案二： ---
        // formsPlot1.Plot.Remove<Scatter>();

        // --- 如果你需要 Clear() 重置调色板等状态，可以换成方案三： ---
        // formsPlot1.Plot.Clear();
        // foreach (var p in _persistentPlottables)
        //     formsPlot1.Plot.Add.Plottable(p);

        // 重置悬停状态，避免清空后画面残留高亮圆点和文字
        _lastHighlighted = null;
        _hoverMarker.IsVisible = false;
        _hoverText.IsVisible = false;

        foreach (var axis in formsPlot1.Plot.Axes.GetAxes())
        {
            axis.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic();
        }

        formsPlot1.Refresh();
    }

    private void FormsPlot1_MouseMove(object? sender, MouseEventArgs e)
    {
        if (sender is not FormsPlot activePlot) return;
        var formsPlot1 = activePlot; // 重新绑定局部变量，避免闭包捕获错误的实例

        var mousePixel = new Pixel(e.X, e.Y);
        var mouse = activePlot.Plot.GetCoordinates(mousePixel);

        const float maxPixelDistance = 15f;
        float minPixelDistSq = float.MaxValue;

        DataPoint? selected = null;
        Scatter? selectedScatter = null;

        var plottables = formsPlot1.Plot.PlottableList;
        for (int i = 0; i < plottables.Count; i++)
        {
            if (plottables[i] is not Scatter scatter || !scatter.IsVisible)
                continue;

            var nearest = scatter.Data.GetNearest(
                mouse, formsPlot1.Plot.LastRender, maxPixelDistance);

            if (!nearest.IsReal)
                continue;

            var ptPixel = formsPlot1.Plot.GetPixel(nearest.Coordinates);
            float dx = ptPixel.X - mousePixel.X;
            float dy = ptPixel.Y - mousePixel.Y;
            float distSq = dx * dx + dy * dy;

            if (distSq < minPixelDistSq)
            {
                minPixelDistSq = distSq;
                selected = nearest;
                selectedScatter = scatter;
            }
        }

        if (selected.HasValue && selectedScatter is not null)
        {
            var point = selected.Value;
            if (_hoverMarker.IsVisible && _lastHighlighted == point.Coordinates)
                return;

            _lastHighlighted = point.Coordinates;

            var color = selectedScatter.LineWidth > 0
                ? selectedScatter.LineColor
                : selectedScatter.MarkerStyle.FillColor;

            _hoverMarker.Location = point.Coordinates;
            _hoverMarker.MarkerStyle.LineColor = color;
            _hoverMarker.IsVisible = true;

            _hoverText.Location = point.Coordinates;
            _hoverText.LabelText = $"{point.X:0}, {point.Y:0.####}";
            _hoverText.LabelFontColor = color;
            _hoverText.IsVisible = true;

            formsPlot1.Plot.MoveToTop(_hoverMarker);
            formsPlot1.Plot.MoveToTop(_hoverText);

            formsPlot1.Refresh();
        }
        else if (_hoverMarker.IsVisible)
        {
            _lastHighlighted = null;
            _hoverMarker.IsVisible = false;
            _hoverText.IsVisible = false;
            formsPlot1.Refresh();
        }
    }


    /// <summary>
    /// 将频率分布转换为平滑的分布曲线
    public static ScottPlot.Coordinates[] ToSmoothDistributionCurve<K, V>(
    IDictionary<K, V> freq,
    int windowCount = 60)
    where K : INumber<K>
    where V : INumber<V>
    {
        if (freq.Count == 0 || windowCount <= 0)
            return Array.Empty<ScottPlot.Coordinates>();

        bool hasValid = false;
        K minX = K.Zero, maxX = K.Zero;

        foreach (var kv in freq)
        {
            if (kv.Value <= V.Zero) continue;

            if (!hasValid)
            {
                minX = maxX = kv.Key;
                hasValid = true;
            }
            else
            {
                if (kv.Key < minX) minX = kv.Key;
                if (kv.Key > maxX) maxX = kv.Key;
            }
        }

        if (!hasValid) return Array.Empty<ScottPlot.Coordinates>();

        double minXVal = double.CreateChecked(minX);
        double maxXVal = double.CreateChecked(maxX);
        double span = maxXVal - minXVal;
        double windowWidth = span > 0 ? span / windowCount : 0;

        var hasPeak = new bool[windowCount];
        var peaks = new ScottPlot.Coordinates[windowCount];

        foreach (var kv in freq)
        {
            if (kv.Value <= V.Zero) continue;

            double x = double.CreateChecked(kv.Key);
            double y = double.CreateChecked(kv.Value);

            int w = windowWidth > 0 ? (int)((x - minXVal) / windowWidth) : 0;
            w = Math.Clamp(w, 0, windowCount - 1);

            if (!hasPeak[w] || y > peaks[w].Y)
            {
                hasPeak[w] = true;
                peaks[w] = new ScottPlot.Coordinates(x, y);
            }
        }

        // 紧凑拷贝非空窗口的真实峰顶点（按窗口顺序遍历，X 天然严格递增）
        int validCount = 0;
        for (int i = 0; i < windowCount; i++)
            if (hasPeak[i]) validCount++;

        var result = new ScottPlot.Coordinates[validCount];
        int idx = 0;
        for (int i = 0; i < windowCount; i++)
            if (hasPeak[i]) result[idx++] = peaks[i];

        return result;
    }

    public void DrawVerticalLine(double x, string label,float width = 1,double deltaY = 0, ScottPlot.Color? color = null, LinePattern? pattern = null)
    {
        color = color ?? ScottPlot.Colors.Black;
        pattern = pattern ?? LinePattern.Solid;

        var plot = formsPlot1.Plot;

        var line = plot.Add.VerticalLine(x);
        line.Color = color.Value;
        line.LineWidth = width;
        line.LinePattern = pattern.Value;

        if(deltaY < 0)
            deltaY = plot.Axes.GetLimits().Top + deltaY; // 负数表示相对顶部偏移
        if(label is not null)
        {
            var text = plot.Add.Text($"{label}: {x:F2}", x, deltaY);
            text.LabelFontColor = color.Value;
            text.LabelFontSize = 14;
            text.LabelBold = true;
            text.Alignment = Alignment.LowerLeft;
        }
    }

    public void DrawBarSingle(string[] labels, double[] values, params ScottPlot.Color[] color)
    {
        var plot = formsPlot1.Plot;
        // 添加柱子
        for (int i = 0; i < values.Length; i++)
        {
            var bar = plot.Add.Bar(i, values[i]);
            bar.Color = i < color.Length ? color[i] : ScottPlot.Colors.Black;
           
        }

        // 设置 X 轴文本刻度
        var ticks = plot.Axes.Bottom.TickGenerator =
            new ScottPlot.TickGenerators.NumericManual(
                positions: Enumerable.Range(0, labels.Length).Select(i => (double)i).ToArray(),
                labels: labels
            );
    }

    /// <summary>
    /// 绘制纵向箱线图，标注 5 个分位数值，并可选叠加均值点。
    /// </summary>
    /// <param name="quantilesList">每项为长度 5 的数组，依次对应 [0%, 25%, 50%, 75%, 100%] 分位数。</param>
    /// <param name="labels">与 quantilesList 等长的 X 轴名称。</param>
    /// <param name="means">可选：与 quantilesList 等长的均值列表，传入后在箱体上叠加菱形标记并在左侧标注数值。</param>
    /// <param name="valueFormat">数值格式字符串（例如 "F1" 保留一位小数，"F0" 取整）。</param>
    public void DrawQuantileBoxPlot(
        IReadOnlyList<double[]> quantilesList,
        string[] labels,
        IReadOnlyList<double>? means = null, // [新增 1] 可选均值参数
        string valueFormat = "F1")
    {
        ArgumentNullException.ThrowIfNull(quantilesList);
        ArgumentNullException.ThrowIfNull(labels);

        var plot = formsPlot1.Plot;

        if (quantilesList.Count != labels.Length)
            throw new ArgumentException(
                $"参数必须等长：quantilesList 长度为 {quantilesList.Count}，labels 长度为 {labels.Length}。");

        if (means is not null && means.Count != quantilesList.Count)
            throw new ArgumentException(
                $"means 长度（{means.Count}）必须与 quantilesList 长度（{quantilesList.Count}）一致。");

        if (quantilesList.Count == 0)
            return;

        double globalMin = double.PositiveInfinity;
        double globalMax = double.NegativeInfinity;
        for (int i = 0; i < quantilesList.Count; i++)
        {
            double[] q = quantilesList[i];
            if (q is null || q.Length != 5)
                throw new ArgumentException(
                    $"第 {i} 项必须包含 5 个分位数值（0, 0.25, 0.5, 0.75, 1）。",
                    nameof(quantilesList));

            if (q[0] < globalMin) globalMin = q[0];
            if (q[4] > globalMax) globalMax = q[4];
        }
        double globalYRange = globalMax - globalMin;

        const double boxWidth = 0.36;
        const double sideTextOffsetX = boxWidth / 2.0 + 0.05;

        var palette = new ScottPlot.Palettes.Category10();
        var tickPositions = new double[quantilesList.Count];
        bool hasAnyMean = false;

        for (int i = 0; i < quantilesList.Count; i++)
        {
            double[] q = quantilesList[i];
            double min = q[0];
            double q1 = q[1];
            double median = q[2];
            double q3 = q[3];
            double max = q[4];

            double x = i;
            tickPositions[i] = x;

            Color baseColor = palette.GetColor(i);

            // 1. 绘制纵向箱线
            var box = new Box
            {
                Position = x,
                Width = boxWidth,
                WhiskerMin = min,
                BoxMin = q1,
                BoxMiddle = median,
                BoxMax = q3,
                WhiskerMax = max,
                FillColor = baseColor.WithAlpha(0.35),
            };
            box.Stroke.Color = baseColor;
            box.Stroke.Width = 1.5f;
            plot.Add.Box(box);

            // 2. 上下须标 Max / Min
            AddValueLabel(plot, max.ToString(valueFormat), x, max,
                Alignment.LowerCenter, offsetY: -4, bold: false, Colors.DimGray);

            AddValueLabel(plot, min.ToString(valueFormat), x, min,
                Alignment.UpperCenter, offsetY: 4, bold: false, Colors.DimGray);

            // 3. 箱体右侧标 Q1 / P50 / Q3（相等合并，过近错开）
            AddQuartileLabels(
                plot,
                x + sideTextOffsetX,
                q1,
                median,
                q3,
                globalYRange,
                valueFormat);

            // [新增 2] 叠加均值菱形点 + 左侧均值文本
            if (means is not null && !double.IsNaN(means[i]))
            {
                double mean = means[i];
                var meanMarker = plot.Add.Marker(
                    x: x,
                    y: mean,
                    shape: MarkerShape.FilledDiamond,
                    size: 9,
                    color: Colors.Crimson);
                meanMarker.MarkerStyle.OutlineColor = Colors.White;
                meanMarker.MarkerStyle.OutlineWidth = 1.2f;

                // 只给第一个均值点挂图例，避免图例重复出现多条“均值”
                if (!hasAnyMean)
                {
                    meanMarker.LegendText = "均值";
                    hasAnyMean = true;
                }

                AddValueLabel(
                    plot,
                    $"均值: {mean.ToString(valueFormat)}",
                    x - sideTextOffsetX,
                    mean,
                    Alignment.MiddleRight,
                    offsetY: 0,
                    bold: true,
                    Colors.Crimson);
            }
        }

        plot.Axes.Bottom.SetTicks(tickPositions, labels);
        //plot.Grid.XAxisStyle.IsVisible = false;

        // [新增 3] 有均值标签时加大左侧留白，并显示图例
        double leftMargin = hasAnyMean ? 0.24 : 0.12;
        plot.Axes.Margins(left: leftMargin, right: 0.25, bottom: 0.12, top: 0.12);

        if (hasAnyMean)
            plot.ShowLegend(Alignment.UpperRight);

        plot.Font.Automatic();

    }

    private static void AddQuartileLabels(
        Plot plot,
        double textX,
        double q1,
        double median,
        double q3,
        double globalYRange,
        string valueFormat)
    {
        const double eps = 1e-9;

        (string Name, double Value, bool IsMedian)[] raw =
        [
            ("Q1", q1, false),
            ("P50", median, true),
            ("Q3", q3, false),
        ];

        var groups = new List<(string Label, double Value, bool HasMedian)>(3);
        foreach (var item in raw)
        {
            if (groups.Count > 0 && Math.Abs(item.Value - groups[^1].Value) <= eps)
            {
                var last = groups[^1];
                groups[^1] = (
                    $"{last.Label}/{item.Name}",
                    last.Value,
                    last.HasMedian || item.IsMedian
                );
            }
            else
            {
                groups.Add((item.Name, item.Value, item.IsMedian));
            }
        }

        var offsetsY = new float[groups.Count];
        double minGap = globalYRange * 0.06;

        if (groups.Count == 2 && minGap > 0)
        {
            if (groups[1].Value - groups[0].Value < minGap)
            {
                offsetsY[0] = 7f;
                offsetsY[1] = -7f;
            }
        }
        else if (groups.Count == 3 && minGap > 0)
        {
            if (groups[1].Value - groups[0].Value < minGap)
                offsetsY[0] = 13f;
            if (groups[2].Value - groups[1].Value < minGap)
                offsetsY[2] = -13f;
        }

        for (int i = 0; i < groups.Count; i++)
        {
            var g = groups[i];
            string text = $"{g.Label}: {g.Value.ToString(valueFormat)}";
            AddValueLabel(
                plot,
                text,
                textX,
                g.Value,
                Alignment.MiddleLeft,
                offsetY: offsetsY[i],
                bold: g.HasMedian,
                color: g.HasMedian ? Colors.Black : Colors.DarkSlateGray);
        }
    }

    private static void AddValueLabel(
        Plot plot,
        string text,
        double x,
        double y,
        Alignment alignment,
        float offsetY,
        bool bold,
        Color color)
    {
        var label = plot.Add.Text(text, x, y);
        label.LabelAlignment = alignment;
        label.LabelFontSize = 11;
        label.LabelBold = bold;
        label.LabelFontColor = color;
        label.OffsetY = offsetY;
    }

    public ScottPlot.Plottables.BarPlot DrawMultiBars(
    IReadOnlyList<double[]> data,
    string[] xaxis,
    ScottPlot.Color?[]? color,
    IReadOnlyList<string[]>? note = null,
    string[]? legend = null)
    {
        var plot = formsPlot1.Plot;
        ArgumentNullException.ThrowIfNull(plot);
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(xaxis);

        int seriesCount = data.Count;

        if (seriesCount == 0)
            throw new ArgumentException("至少需要一个数据系列。", nameof(data));

        if (data[0] is null)
            throw new ArgumentException("数据系列不能为 null。", nameof(data));

        int categoryCount = data[0].Length;

        if (categoryCount == 0)
            throw new ArgumentException("至少需要一个分类。", nameof(data));

        if (xaxis.Length != categoryCount)
            throw new ArgumentException("X 轴文本数量必须与数据长度一致。", nameof(xaxis));

        // 检查数据维度
        for (int s = 0; s < seriesCount; s++)
        {
            if (data[s] is null || data[s].Length != categoryCount)
                throw new ArgumentException("所有数据系列必须具有相同长度。", nameof(data));
        }

        // 颜色允许两种排布：
        // 1. color[s]：一个系列使用一种颜色
        // 2. color[c * seriesCount + s]：每根柱子单独指定颜色
        bool perBarColor = color is not null &&
                           color.Length == checked(seriesCount * categoryCount);

        if (color is not null &&
            color.Length != seriesCount &&
            !perBarColor)
        {
            throw new ArgumentException(
                "颜色数量必须等于系列数量或柱子总数量。",
                nameof(color));
        }

        // 检查自定义标签
        bool useNote = note is { Count: > 0 };

        if (useNote)
        {
            if (note!.Count != seriesCount)
                throw new ArgumentException("Note 系列数量不匹配。", nameof(note));

            for (int s = 0; s < seriesCount; s++)
            {
                if (note[s] is null || note[s].Length != categoryCount)
                    throw new ArgumentException("Note 数据维度不匹配。", nameof(note));
            }
        }

        // 检查图例
        if (legend is not null && legend.Length != seriesCount)
            throw new ArgumentException("图例数量必须与数据系列数量一致。", nameof(legend));

        // 创建所有柱子
        var bars = new List<ScottPlot.Bar>(
            checked(seriesCount * categoryCount));

        for (int c = 0; c < categoryCount; c++)
        {
            for (int s = 0; s < seriesCount; s++)
            {
                double value = data[s][c];

                // 柱子位置：
                // 同一分类的柱子连续排列
                // 不同分类之间空出一个位置
                double position = c * (seriesCount + 1.0) + s;

                // 颜色
                ScottPlot.Color fillColor = ScottPlot.Colors.Black;

                if (color is not null)
                {
                    int colorIndex = perBarColor
                        ? c * seriesCount + s
                        : s;

                    fillColor = color[colorIndex] ?? ScottPlot.Colors.Black;
                }

                // 顶部文字
                string label = useNote &&
                               !string.IsNullOrWhiteSpace(note![s][c])
                    ? note[s][c]
                    : value.ToString("F2", CultureInfo.CurrentCulture);

                bars.Add(new ScottPlot.Bar
                {
                    Position = position,
                    Value = value,
                    FillColor = fillColor,
                    Label = label,
                });
            }
        }

        // 添加柱状图
        var barPlot = plot.Add.Bars(bars);

        // 标签渲染在所有柱子上方
        barPlot.LabelsOnTop = true;
        barPlot.ValueLabelStyle.FontSize = 12;

        // 手动生成图例
        for (int s = 0; s < seriesCount; s++)
        {
            ScottPlot.Color legendColor = color is null
                ? ScottPlot.Colors.Black
                : color[s] ?? ScottPlot.Colors.Black;

            plot.Legend.ManualItems.Add(new ScottPlot.LegendItem
            {
                LabelText = legend?[s] ?? $"系列 {s + 1}",
                FillColor = legendColor
            });
        }

        plot.Legend.IsVisible = true;
        //plot.Legend.Alignment = ScottPlot.Alignment.UpperLeft;

        // 设置 X 轴分类标签
        var ticks = new ScottPlot.Tick[categoryCount];

        for (int c = 0; c < categoryCount; c++)
        {
            double center = c * (seriesCount + 1.0)
                            + (seriesCount - 1) / 2.0;

            ticks[c] = new ScottPlot.Tick(center, xaxis[c]);
        }

        plot.Axes.Bottom.TickGenerator =
            new ScottPlot.TickGenerators.NumericManual(ticks);

        plot.Axes.Bottom.MajorTickStyle.Length = 0;

        

        // 底部贴近零线，顶部为柱顶标签预留空间
        plot.Axes.Margins(bottom: 0, top: 0.15);

        return barPlot;
    }

    public void DrawCircle(
    double x,
    double y,
    ScottPlot.Color color,
    float size = 7)
    {
        var plot = formsPlot1.Plot;

        var marker = plot.Add.Marker(x, y);
        marker.Shape = ScottPlot.MarkerShape.OpenCircle;
        marker.Color = color;
        marker.Size = size;
    }
}
