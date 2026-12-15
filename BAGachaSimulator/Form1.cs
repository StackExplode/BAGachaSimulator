using BAGachaSimulator.Analyzer;
using BAGachaSimulator.Analyzer_old;
using BAGachaSimulator.AnalyzeStates;
using ScottPlot;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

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
            Scripter.BindCombobox(cmb_script, Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scripts/simulator"));
            Scripter.BindCombobox(cmb_stage, Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scripts/stage"));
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

        string? fname_old, fname_new;
        long import_len = 0;
        async Task PerformSim(int type,long maxCount,int cores)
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
                string? scriptfile = cmb_script.SelectedValue as string;
                if(string.IsNullOrEmpty(scriptfile) || !File.Exists(scriptfile))
                {
                    throw new Exception("请选择有效的脚本文件！");
                }
                Scripter scripter = new Scripter( [scriptfile], "UserSim");
                lbl_status.Text = "正在编译用户抽卡脚本...";
                scripter.CompileScript();
                sim_old = scripter.CreateObject<Simulator>("UserSimulator_Old",maxCount,cores);
                sim_new = scripter.CreateObject<Simulator>("UserSimulator_New",maxCount,cores);
                bool p = Simulator.InputParams();
                if (!p)
                    throw new TaskCanceledException("用户不肯输入参数，取消模拟！");
                lbl_status.Text = "正在模拟旧抽卡机制...";
                await sim_old.Simulate();
                lbl_status.Text = "正在模拟新抽卡机制...";
                await sim_new.Simulate();
            }
            else if (type == 6)
            {
                if (fname_new is null || fname_old is null)
                {
                    throw new Exception("你必须先导入数据！");
                }
                sim_old = new Simulator(import_len, cores);
                sim_new = new Simulator(import_len, cores);
                lbl_status.Text = "正在导入旧抽卡机制数据...";
                await sim_old.ImportFromFile(fname_old);
                lbl_status.Text = "正在导入新抽卡机制数据...";
                await sim_new.ImportFromFile(fname_new);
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

                long maxCount = long.Parse(this.txt_tcnt.Text) * 10000;
                int cores = int.Parse(this.txt_cores.Text);

                sim_old?.Dispose();
                sim_new?.Dispose();
                GC.Collect();

                if (t < 5)
                {
                    sim_old = new Simulator(maxCount, cores);
                    sim_new = new Simulator(maxCount, cores);
                }
                
                
                await PerformSim(t, maxCount, cores);

                lbl_status.Text = "正在分析数据...";

                if (chk_stage.Checked)
                {
                    string[] afiles = Directory.GetFiles("scripts/analyzer", "*.cs", SearchOption.TopDirectoryOnly);

                    string? sfile = cmb_stage.SelectedValue as string;
                    if (string.IsNullOrEmpty(sfile) || !File.Exists(sfile))
                    {
                        throw new Exception("请选择有效的脚本文件！");
                    }
                    Scripter stage_script = new Scripter([..afiles, sfile ], "UserStage");
                    stage_script.CompileScript();
                    stage = stage_script.CreateObject<AnalyzeStage>("UserAnalyzeStage");
                }
                else
                    stage = new AnalyzeStage();

                stage.InitData(tableManager, sim_old.Results, sim_new.Results, cores);

                stage.InitAnalyzers();
                await stage.Analyze();
                cmb_analyze.ForceSelectIndex(0);
                GC.Collect();
            }
            catch (Exception ex)
            {
                fm_error fm = new fm_error(ex.ToString());
                fm.ShowDialog(this);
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
            var reader = File.OpenText(fname_old);
            long len1 = long.Parse(reader.ReadLine() ?? "0");
            reader.Close();

            reader = File.OpenText(fname_new);
            long len2 = long.Parse(reader.ReadLine() ?? "0");
            reader.Close();

            if (len1 != len2)
            {
                MessageBox.Show("导入的新旧机制数据长度不一致！分析结果将失去意义！");
                fname_old = fname_new = null;
            }
            import_len = len1;

            lbl_import.Text = "已选择导入文件，等待开始分析";
        }

        private async void button3_Click(object sender, EventArgs e)
        {
            if(sim_new is null || sim_old is null || sim_new.Results.Length == 0 || sim_old.Results.Length == 0)
            {
                MessageBox.Show("没有数据可以导出，请先运行模拟！");
                return;
            }
            long total_len = sim_new.Results.Length * Unsafe.SizeOf<GachaResult>();
            string s = $"导出数据将会生成2个合计约 {total_len / 1024 / 1024} MB 的文件，每个文件{sim_new.Results.Length}条记录，是否继续？";
            var dr = MessageBox.Show(s, "导出数据", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (dr != DialogResult.Yes)
                return;
            groupBox1.Enabled = cmb_analyze.Enabled = false;
            SaveFileDialog sf = new SaveFileDialog();
            sf.Filter = "CSV文件|*.csv|所有文件|*.*";
            sf.Title = "选择旧抽卡机制数据导出文件";
            if (sf.ShowDialog() == DialogResult.OK)
            {
                lbl_status.Text = "正在导出旧机制数据...";
                await sim_old.OutportToFile(sf.FileName);
            }
            sf.Title = "选择新抽卡机制数据导出文件";
            if (sf.ShowDialog() == DialogResult.OK)
            {
                lbl_status.Text = "正在导出新机制数据...";
                await sim_new.OutportToFile(sf.FileName);
            }
            MessageBox.Show("导出完成！");
            lbl_status.Text = "就绪";
            groupBox1.Enabled = cmb_analyze.Enabled = true;
        }
    }
}
