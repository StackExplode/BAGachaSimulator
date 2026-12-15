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

public partial class fm_error : Form
{
    public fm_error(string s)
    {
        InitializeComponent();
        this.textBox1.Text = s;
    }

    private void fm_error_Load(object sender, EventArgs e)
    {

    }
}
