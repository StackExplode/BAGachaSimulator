using BAGachaSimulator.Analyzer;
using BAGachaSimulator.Analyzer_old;
using BAGachaSimulator.AnalyzeStates;
using ScottPlot;
using System.Runtime.CompilerServices;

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
            tableManager.RowAnalyzeButtonClick += TableManager_RowAnalyzeButtonClick;
            cmb_analyze.BindEnum<AnalyzeType>();
            cmb_analyze.SelectedIndexChanged += Cmb_analyze_SelectedIndexChanged;

        }

        private void Cmb_analyze_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if(stage is not null && cmb_analyze.SelectedIndex > -1)
            {
                cmb_analyze.Enabled = false;
                AnalyzeType type = (AnalyzeType)cmb_analyze.SelectedValue;
                stage.FilterDisplay(type);
                cmb_analyze.Enabled = true;
            }
        }

        object currentPlotObj = null;
        private void TableManager_RowAnalyzeButtonClick(DataGridViewRow row, object? tag)
        {
            IAnalyzer? analyzer = tag as IAnalyzer;
            if (analyzer != null)
            {
                analyzer.DrawPlot(plotter,ref currentPlotObj);   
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


        AnalyzeStage stage;
        Simulator sim_old, sim_new;
        private async void btn_run_Click(object sender, EventArgs e)
        {
            groupBox1.Enabled = cmb_analyze.Enabled = false;
            dataGridView1.Rows.Clear();

            long maxCount = long.Parse(this.txt_tcnt.Text) * 10000;
            int cores = int.Parse(this.txt_cores.Text);
            
            sim_old?.Dispose();
            sim_new?.Dispose();
            GC.Collect();

            sim_old = new Simulator(maxCount, cores);
            sim_new = new Simulator(maxCount, cores);

            
            lbl_status.Text = "正在模拟旧抽卡机制...";
            await sim_old.Simulate(Simulator.Gacha10Ren_Fes_Old, false);
            lbl_status.Text = "正在模拟新抽卡机制...";
            await sim_new.Simulate(Simulator.Gacha10Ren_Fes_New, false);
            lbl_status.Text = "模拟抽奖完毕，正在分析数据...";
            
            stage = new AnalyzeStage(tableManager, sim_old.Results, sim_new.Results, cores);
            stage.InitAnalyzers();
            await stage.Analyze();
            cmb_analyze.ForceSelectIndex(0);

            lbl_status.Text = "就绪";
            groupBox1.Enabled = cmb_analyze.Enabled = true;
        }
    }
}
