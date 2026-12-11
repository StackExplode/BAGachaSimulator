using ScottPlot;
using ScottPlot.Colormaps;
using ScottPlot.Plottables;
using ScottPlot.WinForms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator;
internal class Plotter
{
    FormsPlot formsPlot1;
    // 1. 抽离为类字段，全局复用
    private Marker _hoverMarker = null!;
    private Text _hoverText = null!;
    private Coordinates? _lastHighlighted;

    // 存放不需要被清空的常驻图元（以后加准星、警戒线等也可以往这里放）
    private readonly HashSet<IPlottable> _persistentPlottables = new();

    public Plotter(FormsPlot formsPlot)
    {
        formsPlot1 = formsPlot;
        InitPlot();
        formsPlot1.Plot.Legend.Alignment = Alignment.UpperRight;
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

    public Scatter DrawScatter<K,V>(IDictionary<K, V> data, string legendText, ScottPlot.Color? color = null, double smooth = 0.0) where K : IBinaryNumber<K> where V : IBinaryNumber<V>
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

        formsPlot1.Refresh();
    }

    private void FormsPlot1_MouseMove(object? sender, MouseEventArgs e)
    {
        var mousePixel = new Pixel(e.X, e.Y);
        var mouse = formsPlot1.Plot.GetCoordinates(mousePixel);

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
    public static ScottPlot.Coordinates[] ToSmoothDistributionCurve(Dictionary<int, double> freq, int windowCount = 60)
    {
        if (freq.Count == 0) return Array.Empty<ScottPlot.Coordinates>();

        int minX = int.MaxValue, maxX = int.MinValue;
        foreach (var kv in freq)
        {
            if (kv.Value <= 0) continue;
            if (kv.Key < minX) minX = kv.Key;
            if (kv.Key > maxX) maxX = kv.Key;
        }
        if (minX > maxX) return Array.Empty<ScottPlot.Coordinates>();

        double span = Math.Max(1.0, (double)maxX - minX);
        double windowWidth = span / windowCount;

        var hasPeak = new bool[windowCount];
        var peaks = new ScottPlot.Coordinates[windowCount];

        foreach (var kv in freq)
        {
            if (kv.Value <= 0) continue;
            int w = (int)((kv.Key - minX) / windowWidth);
            if (w >= windowCount) w = windowCount - 1;

            if (!hasPeak[w] || kv.Value > peaks[w].Y)
            {
                hasPeak[w] = true;
                peaks[w] = new ScottPlot.Coordinates(kv.Key, kv.Value);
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
}
