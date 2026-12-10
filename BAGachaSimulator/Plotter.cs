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
    }

    public void Clear()
    {
        formsPlot1.Plot.Clear();
        formsPlot1.ClearEventHandlers(nameof(formsPlot1.MouseMove));
        formsPlot1.Refresh();
    }

    public void DrawScatter(double[] xs, double[] ys, string legendText)
    {
        var scatter1 = formsPlot1.Plot.Add.Scatter(xs, ys);
        scatter1.LegendText = legendText;
        scatter1.MarkerSize = 0;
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
        formsPlot1.MouseMove += (s, e) =>
        {
            var mousePixel = new ScottPlot.Pixel(e.X, e.Y);
            var mouse = formsPlot1.Plot.GetCoordinates(mousePixel);

            var nearest1 = scatter1.Data.GetNearest(
                mouse, formsPlot1.Plot.LastRender);

            // 找到两条曲线中距离鼠标最近的点
            ScottPlot.DataPoint? selected = null;
            ScottPlot.Plottables.Scatter? selectedScatter = null;

            double minDistance = double.MaxValue;

            if (nearest1.IsReal)
            {
                double distance = nearest1.Coordinates.Distance(mouse);

                if (distance < minDistance)
                {
                    minDistance = distance;
                    selected = nearest1;
                    selectedScatter = scatter1;
                }
            }
            // 仅在鼠标距离数据点足够近时显示
            const double maxDistance = 15;

            if (selected.HasValue && minDistance <= maxDistance)
            {
                var point = selected.Value;

                marker.Location = point.Coordinates;
                marker.MarkerStyle.LineColor =
                    selectedScatter!.MarkerStyle.FillColor;
                marker.IsVisible = true;

                text.Location = point.Coordinates;
                text.LabelText = $"{point.X:F2}, {point.Y:F2}";
                text.LabelFontColor =
                    selectedScatter.MarkerStyle.FillColor;
                text.IsVisible = true;
            }
            else
            {
                marker.IsVisible = false;
                text.IsVisible = false;
            }

            formsPlot1.Refresh();
        };
        formsPlot1.Refresh();
    }

    public void Draw2Scatters(double[] xs, double[] ys1, double[] ys2, string legendText1, string legendText2)
    {
        DrawScatter(xs, ys1, legendText1);
        DrawScatter(xs, ys2, legendText2);
    }
}
