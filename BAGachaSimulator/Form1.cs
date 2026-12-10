using ScottPlot;

namespace BAGachaSimulator
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
            string font = ScottPlot.Fonts.Detect("÷–Œƒ≤‚ ‘");

            formsPlot1.Plot.Legend.FontName = font;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            double[] xs = { 1, 2, 3, 4, 5 };

            double[] ys1 = { 1, 4, 9, 16, 25 };
            double[] ys2 = { 2, 3, 5, 7, 11 };
            formsPlot1.MouseMove += (_, _) => { };

            Plotter plot = new Plotter(this.formsPlot1);
            plot.Clear();
            plot.Draw2Scatters(xs, ys1, ys2, "≤‚ ‘1", "≤‚ ‘2");
        }

        private void button2_Click(object sender, EventArgs e)
        {
            TableManager tm = new TableManager(this.dataGridView1);
            tm.AddRow("aaa", 2, 4);
            tm.AddRow("bbb", 6, 3);
            tm.AddRow("ccc", 5, 5);
        }
    }
}
