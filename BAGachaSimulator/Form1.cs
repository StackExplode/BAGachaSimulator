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
            var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            this.Text += $" v{version?.Major}.{version?.Minor}.{version?.Build}";
            this.Text += " - 谣言止于科学";
            tableManager = new TableManager(this.dataGridView1);
            plotter = new Plotter(this.formsPlot1);
            tableManager.RowAnalyzeButtonClick += TableManager_RowAnalyzeButtonClick;
            cmb_analyze.BindEnum<AnalyzeType>();
            cmb_analyze.SelectedIndexChanged += Cmb_analyze_SelectedIndexChanged;

        }

        private void Cmb_analyze_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (stage is not null && cmb_analyze.SelectedIndex > -1)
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
                analyzer.DrawPlot(plotter, ref currentPlotObj);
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

        string fname_old, fname_new;
        async Task PerformSim(int type)
        {
            GachaFunc fun1 = null, fun2 = null;
            bool istwo = false;
            if (type == 1 || type == 2)
            {
                fun1 = Simulator.Gacha10Ren_Normal_Old;
                fun2 = Simulator.Gacha10Ren_Normal_New;
            }
            else if (type == 3 || type == 4)
            {
                fun1 = Simulator.Gacha10Ren_Fes_Old;
                fun2 = Simulator.Gacha10Ren_Fes_New;
            }

            if (type == 1 || type == 3)
                istwo = false;
            else if (type == 2 || type == 4)
                istwo = true;

            if (type < 5)
            {
                lbl_status.Text = "正在模拟旧抽卡机制...";
                await sim_old.Simulate(fun1!, istwo);
                lbl_status.Text = "正在模拟新抽卡机制...";
                await sim_new.Simulate(fun2!, istwo);
            }
            else if (type == 5)
            {
                throw new NotImplementedException("该功能仍在研发中");
            }
            else if (type == 6)
            {
                if (fname_new is null || fname_old is null)
                {
                    throw new Exception("你必须先导入数据！");
                }
                lbl_status.Text = "正在导入旧抽卡机制数据...";
                await sim_old.ImportFromFile(fname_old);
                lbl_status.Text = "正在导入新抽卡机制数据...";
                await sim_new.ImportFromFile(fname_new);
                if (sim_old.Results.Length != sim_new.Results.Length)
                {
                    throw new Exception("导入的新旧机制数据长度不一致！分析结果将失去意义。");
                }
            }
        }


        AnalyzeStage stage;
        Simulator sim_old, sim_new;
        private async void btn_run_Click(object sender, EventArgs e)
        {
            try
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

                int t = 0;
                if (chk_import.Checked)
                    t = 6;
                else
                {
                    foreach (var c in panel1.Controls)
                    {
                        if (c is RadioButton rb && rb.Checked)
                        {
                            t = int.Parse(rb.Tag.ToString()!);
                            break;
                        }
                    }
                }
                await PerformSim(t);

                lbl_status.Text = "正在分析数据...";

                if (chk_stage.Checked)
                {
                    throw new NotImplementedException("该功能尚未实现！");
                }
                else
                    stage = new AnalyzeStage(tableManager, sim_old.Results, sim_new.Results, cores);

                stage.InitAnalyzers();
                await stage.Analyze();
                cmb_analyze.ForceSelectIndex(0);
                GC.Collect();
            }
            catch (Exception ex)
            {
                //ToDO
            }
            finally
            {
                lbl_status.Text = "就绪";
                groupBox1.Enabled = cmb_analyze.Enabled = true;
            }
        }

        private void radioButton5_CheckedChanged(object sender, EventArgs e)
        {
            cmb_script.Enabled = radioButton5.Checked;
        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            cmb_stage.Enabled = chk_stage.Checked;
        }

        private void chk_import_CheckedChanged(object sender, EventArgs e)
        {
            txt_tcnt.Enabled = !chk_import.Checked;
            linkLabel1.Enabled = chk_import.Checked;
            lbl_import.Enabled = chk_import.Checked;
            panel1.Enabled = !chk_import.Checked;
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "CSV文件|*.csv|所有文件|*.*";
            ofd.Multiselect = false;
            ofd.Title = "选择旧抽卡机制数据文件";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                fname_old = ofd.FileName;
            }
            ofd.Title = "选择新抽卡机制数据文件";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                fname_new = ofd.FileName;
            }
            lbl_import.Text = "已选择导入文件，等待开始分析";
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if(sim_new is null || sim_old is null || sim_new.Results.Length == 0 || sim_old.Results.Length == 0)
            {
                MessageBox.Show("没有数据可以导出，请先运行模拟！");
                return;
            }
            long total_len = sim_new.Results.Length * 2 * sizeof(GachaResult);
        }
    }
}
