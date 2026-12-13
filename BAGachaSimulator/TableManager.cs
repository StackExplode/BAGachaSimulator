using BAGachaSimulator.Analyzer;
using BAGachaSimulator.Analyzer_old;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BAGachaSimulator;

public delegate void RowAnalyzeButtonClickEventHandler(DataGridViewRow row, object? tag);
internal class TableManager
{
    public event RowAnalyzeButtonClickEventHandler? RowAnalyzeButtonClick;
    DataGridView datagridview;
    int num = 0;
    public TableManager(DataGridView datagridview)
    {
        this.datagridview = datagridview;
        DrawHeaders();
        datagridview.CellContentClick += Datagridview_CellContentClick;
    }

    private void Datagridview_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        var dgv = datagridview;
        if (e.RowIndex < 0 || e.ColumnIndex < 0)
            return;

        // 判断是否点击最后一列
        if (e.ColumnIndex != dgv.Columns.Count - 1)
            return;

        RowAnalyzeButtonClick?.Invoke(dgv.Rows[e.RowIndex], dgv.Rows[e.RowIndex].Tag);
    }

    public void Clear()
    {
        datagridview.Rows.Clear();
        num = 0;
    }

    private void DrawHeaders()
    {
        var dgv = datagridview;

        dgv.Columns.Clear();
        dgv.Rows.Clear();

        // 基础设置
        dgv.AutoGenerateColumns = false;
        dgv.AllowUserToAddRows = false;
        dgv.AllowUserToDeleteRows = false;
        dgv.AllowUserToResizeColumns = false;
        dgv.AllowUserToResizeRows = false;
        dgv.AllowUserToOrderColumns = false;

        dgv.ReadOnly = true;
        dgv.MultiSelect = false;
        dgv.RowHeadersVisible = false;

        // 表头设置
        dgv.ColumnHeadersVisible = true;
        dgv.EnableHeadersVisualStyles = false;
        dgv.ColumnHeadersHeightSizeMode =
            DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        dgv.ColumnHeadersHeight = 25;

        dgv.ColumnHeadersDefaultCellStyle.Alignment =
            DataGridViewContentAlignment.MiddleCenter;
        dgv.ColumnHeadersDefaultCellStyle.BackColor =
            Color.FromArgb(230, 230, 230);
        dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
        dgv.ColumnHeadersDefaultCellStyle.Font =
            new Font("Microsoft YaHei", 10, FontStyle.Bold);

        // 列定义
        string[] headers = { "No.", "项目", "新机制", "旧机制","差值", "操作" };
        int[] widths = { 40, 160, 90, 90,130, 50 };

        for (int i = 0; i < 5; i++)
        {
            dgv.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = $"Column{i}",
                HeaderText = headers[i],
                Width = widths[i],
                SortMode = DataGridViewColumnSortMode.NotSortable,
                Resizable = DataGridViewTriState.False
            });
        }

        var btn_col = new DataGridViewButtonColumn
        {
            Name = "Column5",
            Text = "分析",
            HeaderText = headers[5],
            Width = widths[5],
            UseColumnTextForButtonValue = true,
        };

        dgv.Columns.Add(btn_col);

        // 行高
        dgv.RowTemplate.Height = 30;
        dgv.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;

        // 单元格样式
        dgv.DefaultCellStyle.Alignment =
            DataGridViewContentAlignment.MiddleCenter;
    }

    public void AddRow(string name,double oldval,double newval,object obj = null)
    {
        var dgv = datagridview;
        num++;
        double diff = newval - oldval;
        double diff_percent = diff / oldval * 100;
        int index = dgv.Rows.Add(num.ToString(), name, newval.ToString("F2"), oldval.ToString("F2"), $"{diff:F2}({diff_percent:F2}%)");
        dgv.Rows[index].Tag = obj;
    }

    public void AddRow(AnalyzerBase analyzer)
    {
        var dgv = datagridview;
        num++;
        double diff = analyzer.NewResult - analyzer.OldResult;
        double diff_percent = diff / analyzer.OldResult * 100;
        int index = dgv.Rows.Add(num.ToString(), analyzer.Name, analyzer.NewResult.ToString("F2"), analyzer.OldResult.ToString("F2"), $"{diff:F2}({diff_percent:F2}%)");
        dgv.Rows[index].Tag = analyzer;
    }

    public void AddRow(IAnalyzer analyzer)
    {
        var dgv = datagridview;
        num++;
        int index = dgv.Rows.Add(num.ToString(), analyzer.AnalyzerName, analyzer.NewResult, analyzer.OldResult, analyzer.Diff);
        dgv.Rows[index].Tag = analyzer;
    }

}
