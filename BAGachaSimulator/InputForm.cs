using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BAGachaSimulator;

public partial class InputForm : Form
{
    public InputForm()
    {
        InitializeComponent();
    }

    private void button2_Click(object sender, EventArgs e)
    {
        this.Close();
    }

    string[]? values = null;
    private void button1_Click(object sender, EventArgs e)
    {
        values = textBox1.Text.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        this.Close();
    }

    public static string[]? Show(string title, string message,params string[] defaultValue)
    {
        using (InputForm form = new InputForm())
        {
            form.Text = title + "(一行一个参数)";
            form.label1.Text = message;
            if(defaultValue is not null && defaultValue.Length > 0)
                form.textBox1.Text = string.Join("\r\n", defaultValue);
            form.ShowDialog();
            return form.values;
        }
    }
}
