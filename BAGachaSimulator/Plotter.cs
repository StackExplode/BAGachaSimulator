using ScottPlot;
using ScottPlot.Colormaps;
using ScottPlot.Plottables;
using ScottPlot.WinForms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator;
internal class Plotter
{
    FormsPlot formsPlot1;
    public Plotter(FormsPlot formsPlot)
    {
        formsPlot1 = formsPlot;
        formsPlot1.Plot.Legend.Alignment = Alignment.UpperRight;
    }

    public void Clear()
    {
        formsPlot1.Plot.Clear();
        formsPlot1.ClearEventHandlers(nameof(formsPlot1.MouseMove));
        formsPlot1.Refresh();
    }

    public void DrawScatter(double[] xs, double[] ys, string legendText,double smooth = 0.0)
    {
        var scatter1 = formsPlot1.Plot.Add.Scatter(xs, ys);
        scatter1.LegendText = legendText;
        scatter1.MarkerSize = 0;
        if (smooth > 0.0)
        {
            scatter1.Smooth = true;
            scatter1.SmoothTension = smooth;
            scatter1.PathStrategy = new ScottPlot.PathStrategies.QuadHalfPoint();
        }
        formsPlot1.Plot.ShowLegend();
        // 用于高亮选中点
        var marker = formsPlot1.Plot.Add.Marker(0, 0);
        marker.Shape = ScottPlot.MarkerShape.FilledCircle;
        marker.Size = 17;
        marker.LineWidth = 2;
        marker.IsVisible = false;

        // 用于显示坐标
        var text = formsPlot1.Plot.Add.Text("", 0, 0);
        text.LabelAlignment = ScottPlot.Alignment.LowerLeft;
        text.LabelBold = true;
        text.OffsetX = 7;
        text.OffsetY = -7;
        text.IsVisible = false;
        text.FontColor = ScottPlot.Colors.Black;
        text.LabelBackgroundColor = ScottPlot.Colors.White;

        ScottPlot.Coordinates? lastHighlighted = null;

        formsPlot1.MouseMove += (s, e) =>
        {
            var mousePixel = new ScottPlot.Pixel(e.X, e.Y);
            var mouse = formsPlot1.Plot.GetCoordinates(mousePixel);

            const float maxPixelDistance = 15f;
            float minPixelDistSq = float.MaxValue;

            ScottPlot.DataPoint? selected = null;
            ScottPlot.Plottables.Scatter? selectedScatter = null;

            // 直接按索引遍历 Plot 内部列表，零额外分配，自动覆盖运行时新增的所有曲线
            var plottables = formsPlot1.Plot.PlottableList;
            for (int i = 0; i < plottables.Count; i++)
            {
                if (plottables[i] is not ScottPlot.Plottables.Scatter scatter || !scatter.IsVisible)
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
                if (marker.IsVisible && lastHighlighted == point.Coordinates)
                    return;

                lastHighlighted = point.Coordinates;

                // 兼容纯线条（ScatterLine）与纯散点（ScatterPoints）的取色
                var color = selectedScatter.LineWidth > 0
                    ? selectedScatter.LineColor
                    : selectedScatter.MarkerStyle.FillColor;

                marker.Location = point.Coordinates;
                marker.MarkerStyle.LineColor = color;
                marker.IsVisible = true;

                text.Location = point.Coordinates;
                text.LabelText = $"{point.X:0}, {point.Y:0.####}";
                text.LabelFontColor = color;
                text.IsVisible = true;

                // 防止运行时后加入的新曲线把提示层遮挡在下面
                formsPlot1.Plot.MoveToTop(marker);
                formsPlot1.Plot.MoveToTop(text);

                formsPlot1.Refresh();
            }
            else if (marker.IsVisible)
            {
                lastHighlighted = null;
                marker.IsVisible = false;
                text.IsVisible = false;
                formsPlot1.Refresh();
            }
        };
        formsPlot1.Refresh();
    }

    public void DrawScatter(Coordinates[] data, string legendText, double smooth = 0.0)
    {
        var scatter1 = formsPlot1.Plot.Add.Scatter(data);
        scatter1.LegendText = legendText;
        scatter1.MarkerSize = 0;
        if (smooth > 0.0)
        {
            scatter1.Smooth = true;
            scatter1.SmoothTension = smooth;
            scatter1.PathStrategy = new ScottPlot.PathStrategies.QuadHalfPoint();
        }
        formsPlot1.Plot.ShowLegend();
        // 用于高亮选中点
        var marker = formsPlot1.Plot.Add.Marker(0, 0);
        marker.Shape = ScottPlot.MarkerShape.FilledCircle;
        marker.Size = 17;
        marker.LineWidth = 2;
        marker.IsVisible = false;

        // 用于显示坐标
        var text = formsPlot1.Plot.Add.Text("", 0, 0);
        text.LabelAlignment = ScottPlot.Alignment.LowerLeft;
        text.LabelBold = true;
        text.OffsetX = 7;
        text.OffsetY = -7;
        text.IsVisible = false;
        text.FontColor = ScottPlot.Colors.Black;
        text.LabelBackgroundColor = ScottPlot.Colors.White;

        // 鼠标移动事件
        ScottPlot.Coordinates? lastHighlighted = null;

        formsPlot1.MouseMove += (s, e) =>
        {
            var mousePixel = new ScottPlot.Pixel(e.X, e.Y);
            var mouse = formsPlot1.Plot.GetCoordinates(mousePixel);

            const float maxPixelDistance = 15f;
            float minPixelDistSq = float.MaxValue;

            ScottPlot.DataPoint? selected = null;
            ScottPlot.Plottables.Scatter? selectedScatter = null;

            // 直接按索引遍历 Plot 内部列表，零额外分配，自动覆盖运行时新增的所有曲线
            var plottables = formsPlot1.Plot.PlottableList;
            for (int i = 0; i < plottables.Count; i++)
            {
                if (plottables[i] is not ScottPlot.Plottables.Scatter scatter || !scatter.IsVisible)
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
                if (marker.IsVisible && lastHighlighted == point.Coordinates)
                    return;

                lastHighlighted = point.Coordinates;

                // 兼容纯线条（ScatterLine）与纯散点（ScatterPoints）的取色
                var color = selectedScatter.LineWidth > 0
                    ? selectedScatter.LineColor
                    : selectedScatter.MarkerStyle.FillColor;

                marker.Location = point.Coordinates;
                marker.MarkerStyle.LineColor = color;
                marker.IsVisible = true;

                text.Location = point.Coordinates;
                text.LabelText = $"{point.X:0}, {point.Y:0.####}";
                text.LabelFontColor = color;
                text.IsVisible = true;

                // 防止运行时后加入的新曲线把提示层遮挡在下面
                formsPlot1.Plot.MoveToTop(marker);
                formsPlot1.Plot.MoveToTop(text);

                formsPlot1.Refresh();
            }
            else if (marker.IsVisible)
            {
                lastHighlighted = null;
                marker.IsVisible = false;
                text.IsVisible = false;
                formsPlot1.Refresh();
            }
        };
        formsPlot1.Refresh();
    }

    public void Draw2Scatters(double[] xs, double[] ys1, double[] ys2, string legendText1, string legendText2, double smooth = 0.0)
    {
        DrawScatter(xs, ys1, legendText1, smooth);
        DrawScatter(xs, ys2, legendText2, smooth);
    }

    readonly struct CoordinatesXComparer : IComparer<ScottPlot.Coordinates>
    {
        public int Compare(ScottPlot.Coordinates a, ScottPlot.Coordinates b) => a.X.CompareTo(b.X);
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
