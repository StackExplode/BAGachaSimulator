using BAGachaSimulator.Analyzer_old;
using ScottPlot;

namespace BAGachaSimulator
{
    public partial class Form1 : Form
    {
        TableManager tableManager;
        Plotter plotter;

        public Form1()
        {
            InitializeComponent();
            tableManager = new TableManager(this.dataGridView1);
            plotter = new Plotter(this.formsPlot1);
            string font = ScottPlot.Fonts.Detect("中文测试");
            formsPlot1.Plot.Legend.FontName = font;
            tableManager.RowAnalyzeButtonClick += TableManager_RowAnalyzeButtonClick;

        }

        Guid currentPlotkey = Guid.Empty;
        private void TableManager_RowAnalyzeButtonClick(DataGridViewRow row, object? tag)
        {
            AnalyzerBase analyzer = tag as AnalyzerBase;
            if (analyzer != null)
            {
                analyzer.DrawPlot(plotter,ref currentPlotkey);   
                analyzer.RenderRTF(this.richTextBox1);
                formsPlot1.Plot.Axes.AutoScale();
                formsPlot1.Refresh();
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            double[] xs = { 1, 2, 3, 4, 5 };
            double[] ys1 = { 1, 4, 9, 16, 25 };
            double[] ys2 = { 2, 3, 5, 7, 11 };
            formsPlot1.MouseMove += (_, _) => { };

            Plotter plot = new Plotter(this.formsPlot1);
            plot.Clear();
            //plot.Draw2Scatters(xs, ys1, ys2, "测试1", "测试2");
        }

        private void button2_Click(object sender, EventArgs e)
        {
            TableManager tm = new TableManager(this.dataGridView1);
            tm.AddRow("aaa", 2, 4);
            tm.AddRow("bbb", 6, 3);
            tm.AddRow("ccc", 5, 5);
        }

        private async void btn_run_Click(object sender, EventArgs e)
        {
            groupBox1.Enabled = false;

            long maxCount = long.Parse(this.txt_tcnt.Text) * 10000;
            int cores = int.Parse(this.txt_cores.Text);

            Simulator sim_old = new Simulator(maxCount, cores);
            Simulator sim_new = new Simulator(maxCount, cores);

            lbl_status.Text = "正在模拟旧抽卡机制...";
            await sim_old.Simulate(Simulator.Gacha10Ren_Normal_Old, true);
            lbl_status.Text = "正在模拟新抽卡机制...";
            await sim_new.Simulate(Simulator.Gacha10Ren_Normal_New, true);
            lbl_status.Text = "模拟完毕正在分析数据...";

            tableManager.Clear();

            AnalyzerBase[] aly = 
            [
                new GatchaExpectationAnalyzer(sim_old.Results, sim_new.Results),
                new GatchaExpectationAnalyzerEx(sim_old.Results, sim_new.Results),
                new MesuPigStoneAnalyzer(sim_old.Results, sim_new.Results),
            ];
            
            foreach(var a in aly)
            {
                await a.AnalyzeAsync();
                tableManager.AddRow(a);
            }

            lbl_status.Text = "就绪";
            groupBox1.Enabled = true;
        }
    }
}
