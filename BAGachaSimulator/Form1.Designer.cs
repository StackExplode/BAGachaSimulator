namespace BAGachaSimulator
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            button1 = new Button();
            formsPlot1 = new ScottPlot.WinForms.FormsPlot();
            button2 = new Button();
            dataGridView1 = new DataGridView();
            richTextBox1 = new RichTextBox();
            groupBox1 = new GroupBox();
            chk_stage = new CheckBox();
            panel1 = new Panel();
            radioButton1 = new RadioButton();
            radioButton2 = new RadioButton();
            radioButton3 = new RadioButton();
            radioButton5 = new RadioButton();
            radioButton4 = new RadioButton();
            cmb_script = new ComboBox();
            lbl_import = new Label();
            linkLabel1 = new LinkLabel();
            chk_import = new CheckBox();
            cmb_stage = new ComboBox();
            button3 = new Button();
            txt_cores = new TextBox();
            txt_tcnt = new TextBox();
            label3 = new Label();
            label4 = new Label();
            label2 = new Label();
            btn_run = new Button();
            lbl_status = new Label();
            label5 = new Label();
            label1 = new Label();
            cmb_analyze = new ComboBox();
            label6 = new Label();
            ((System.ComponentModel.ISupportInitialize)dataGridView1).BeginInit();
            groupBox1.SuspendLayout();
            panel1.SuspendLayout();
            SuspendLayout();
            // 
            // button1
            // 
            button1.Location = new Point(693, 206);
            button1.Name = "button1";
            button1.Size = new Size(75, 23);
            button1.TabIndex = 0;
            button1.Text = "button1";
            button1.UseVisualStyleBackColor = true;
            button1.Visible = false;
            button1.Click += button1_Click;
            // 
            // formsPlot1
            // 
            formsPlot1.Location = new Point(610, 12);
            formsPlot1.Name = "formsPlot1";
            formsPlot1.Size = new Size(642, 483);
            formsPlot1.TabIndex = 1;
            // 
            // button2
            // 
            button2.Location = new Point(779, 298);
            button2.Name = "button2";
            button2.Size = new Size(75, 23);
            button2.TabIndex = 3;
            button2.Text = "button2";
            button2.UseVisualStyleBackColor = true;
            button2.Visible = false;
            button2.Click += button2_Click;
            // 
            // dataGridView1
            // 
            dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView1.Location = new Point(12, 178);
            dataGridView1.Name = "dataGridView1";
            dataGridView1.Size = new Size(592, 604);
            dataGridView1.TabIndex = 4;
            // 
            // richTextBox1
            // 
            richTextBox1.Location = new Point(610, 518);
            richTextBox1.Name = "richTextBox1";
            richTextBox1.ReadOnly = true;
            richTextBox1.Size = new Size(642, 281);
            richTextBox1.TabIndex = 5;
            richTextBox1.Text = "";
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(chk_stage);
            groupBox1.Controls.Add(panel1);
            groupBox1.Controls.Add(lbl_import);
            groupBox1.Controls.Add(linkLabel1);
            groupBox1.Controls.Add(chk_import);
            groupBox1.Controls.Add(cmb_stage);
            groupBox1.Controls.Add(button3);
            groupBox1.Controls.Add(txt_cores);
            groupBox1.Controls.Add(txt_tcnt);
            groupBox1.Controls.Add(label3);
            groupBox1.Controls.Add(label4);
            groupBox1.Controls.Add(label2);
            groupBox1.Controls.Add(btn_run);
            groupBox1.Location = new Point(12, 12);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(592, 129);
            groupBox1.TabIndex = 6;
            groupBox1.TabStop = false;
            groupBox1.Text = "参数/操作";
            // 
            // chk_stage
            // 
            chk_stage.AutoSize = true;
            chk_stage.Location = new Point(187, 102);
            chk_stage.Name = "chk_stage";
            chk_stage.Size = new Size(87, 21);
            chk_stage.TabIndex = 12;
            chk_stage.Text = "覆盖分析：";
            chk_stage.UseVisualStyleBackColor = true;
            chk_stage.CheckedChanged += checkBox1_CheckedChanged;
            // 
            // panel1
            // 
            panel1.BackColor = Color.Transparent;
            panel1.Controls.Add(radioButton1);
            panel1.Controls.Add(radioButton2);
            panel1.Controls.Add(radioButton3);
            panel1.Controls.Add(radioButton5);
            panel1.Controls.Add(radioButton4);
            panel1.Controls.Add(cmb_script);
            panel1.Location = new Point(182, 9);
            panel1.Name = "panel1";
            panel1.Size = new Size(274, 88);
            panel1.TabIndex = 9;
            // 
            // radioButton1
            // 
            radioButton1.AutoSize = true;
            radioButton1.Location = new Point(5, 5);
            radioButton1.Name = "radioButton1";
            radioButton1.Size = new Size(86, 21);
            radioButton1.TabIndex = 7;
            radioButton1.Tag = "1";
            radioButton1.Text = "单目标普池";
            radioButton1.UseVisualStyleBackColor = true;
            // 
            // radioButton2
            // 
            radioButton2.AutoSize = true;
            radioButton2.Checked = true;
            radioButton2.Location = new Point(104, 5);
            radioButton2.Name = "radioButton2";
            radioButton2.Size = new Size(86, 21);
            radioButton2.TabIndex = 7;
            radioButton2.TabStop = true;
            radioButton2.Tag = "2";
            radioButton2.Text = "双目标普池";
            radioButton2.UseVisualStyleBackColor = true;
            // 
            // radioButton3
            // 
            radioButton3.AutoSize = true;
            radioButton3.Location = new Point(5, 32);
            radioButton3.Name = "radioButton3";
            radioButton3.Size = new Size(93, 21);
            radioButton3.TabIndex = 7;
            radioButton3.Tag = "3";
            radioButton3.Text = "单目标Fes池";
            radioButton3.UseVisualStyleBackColor = true;
            // 
            // radioButton5
            // 
            radioButton5.AutoSize = true;
            radioButton5.Location = new Point(5, 60);
            radioButton5.Name = "radioButton5";
            radioButton5.Size = new Size(86, 21);
            radioButton5.TabIndex = 7;
            radioButton5.Tag = "5";
            radioButton5.Text = "外部脚本：";
            radioButton5.UseVisualStyleBackColor = true;
            radioButton5.CheckedChanged += radioButton5_CheckedChanged;
            // 
            // radioButton4
            // 
            radioButton4.AutoSize = true;
            radioButton4.Location = new Point(104, 32);
            radioButton4.Name = "radioButton4";
            radioButton4.Size = new Size(93, 21);
            radioButton4.TabIndex = 7;
            radioButton4.Tag = "4";
            radioButton4.Text = "双目标Fes池";
            radioButton4.UseVisualStyleBackColor = true;
            // 
            // cmb_script
            // 
            cmb_script.DropDownStyle = ComboBoxStyle.DropDownList;
            cmb_script.Enabled = false;
            cmb_script.FormattingEnabled = true;
            cmb_script.Location = new Point(97, 59);
            cmb_script.Name = "cmb_script";
            cmb_script.Size = new Size(159, 25);
            cmb_script.TabIndex = 8;
            // 
            // lbl_import
            // 
            lbl_import.AutoSize = true;
            lbl_import.Enabled = false;
            lbl_import.Location = new Point(6, 71);
            lbl_import.Name = "lbl_import";
            lbl_import.Size = new Size(116, 17);
            lbl_import.TabIndex = 11;
            lbl_import.Text = "未导入任何外部数据";
            // 
            // linkLabel1
            // 
            linkLabel1.AutoSize = true;
            linkLabel1.Enabled = false;
            linkLabel1.Location = new Point(89, 49);
            linkLabel1.Name = "linkLabel1";
            linkLabel1.Size = new Size(80, 17);
            linkLabel1.TabIndex = 10;
            linkLabel1.TabStop = true;
            linkLabel1.Text = "导入外部数据";
            linkLabel1.LinkClicked += linkLabel1_LinkClicked;
            // 
            // chk_import
            // 
            chk_import.AutoSize = true;
            chk_import.Location = new Point(6, 48);
            chk_import.Name = "chk_import";
            chk_import.Size = new Size(87, 21);
            chk_import.TabIndex = 9;
            chk_import.Text = "外部数据：";
            chk_import.UseVisualStyleBackColor = true;
            chk_import.CheckedChanged += chk_import_CheckedChanged;
            // 
            // cmb_stage
            // 
            cmb_stage.DropDownStyle = ComboBoxStyle.DropDownList;
            cmb_stage.Enabled = false;
            cmb_stage.FormattingEnabled = true;
            cmb_stage.Location = new Point(279, 100);
            cmb_stage.Name = "cmb_stage";
            cmb_stage.Size = new Size(159, 25);
            cmb_stage.TabIndex = 8;
            // 
            // button3
            // 
            button3.Location = new Point(462, 100);
            button3.Name = "button3";
            button3.Size = new Size(124, 23);
            button3.TabIndex = 6;
            button3.Text = "导出数据";
            button3.UseVisualStyleBackColor = true;
            button3.Click += button3_Click;
            // 
            // txt_cores
            // 
            txt_cores.Location = new Point(118, 100);
            txt_cores.Name = "txt_cores";
            txt_cores.Size = new Size(58, 23);
            txt_cores.TabIndex = 2;
            txt_cores.Text = "0";
            // 
            // txt_tcnt
            // 
            txt_tcnt.Location = new Point(80, 19);
            txt_tcnt.Name = "txt_tcnt";
            txt_tcnt.Size = new Size(58, 23);
            txt_tcnt.TabIndex = 2;
            txt_tcnt.Text = "50";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(144, 22);
            label3.Name = "label3";
            label3.Size = new Size(32, 17);
            label3.TabIndex = 1;
            label3.Text = "万次";
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(6, 103);
            label4.Name = "label4";
            label4.Size = new Size(116, 17);
            label4.TabIndex = 1;
            label4.Text = "并行线程(0=自动)：";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(6, 22);
            label2.Name = "label2";
            label2.Size = new Size(68, 17);
            label2.TabIndex = 1;
            label2.Text = "仿真次数：";
            // 
            // btn_run
            // 
            btn_run.BackColor = Color.Green;
            btn_run.Font = new Font("Microsoft YaHei UI", 14.25F, FontStyle.Regular, GraphicsUnit.Point, 134);
            btn_run.Location = new Point(462, 14);
            btn_run.Name = "btn_run";
            btn_run.Size = new Size(124, 80);
            btn_run.TabIndex = 0;
            btn_run.Text = "Run!";
            btn_run.UseVisualStyleBackColor = false;
            btn_run.Click += btn_run_Click;
            // 
            // lbl_status
            // 
            lbl_status.AutoSize = true;
            lbl_status.Location = new Point(86, 785);
            lbl_status.Name = "lbl_status";
            lbl_status.Size = new Size(32, 17);
            lbl_status.TabIndex = 5;
            lbl_status.Text = "就绪";
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Location = new Point(12, 785);
            label5.Name = "label5";
            label5.Size = new Size(68, 17);
            label5.TabIndex = 4;
            label5.Text = "当前状态：";
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(610, 498);
            label1.Name = "label1";
            label1.Size = new Size(44, 17);
            label1.TabIndex = 7;
            label1.Text = "分析：";
            // 
            // cmb_analyze
            // 
            cmb_analyze.DropDownStyle = ComboBoxStyle.DropDownList;
            cmb_analyze.FormattingEnabled = true;
            cmb_analyze.Location = new Point(67, 147);
            cmb_analyze.Name = "cmb_analyze";
            cmb_analyze.Size = new Size(537, 25);
            cmb_analyze.TabIndex = 8;
            // 
            // label6
            // 
            label6.AutoSize = true;
            label6.Location = new Point(12, 150);
            label6.Name = "label6";
            label6.Size = new Size(56, 17);
            label6.TabIndex = 4;
            label6.Text = "分析类：";
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1264, 811);
            Controls.Add(cmb_analyze);
            Controls.Add(lbl_status);
            Controls.Add(label1);
            Controls.Add(label5);
            Controls.Add(button2);
            Controls.Add(label6);
            Controls.Add(groupBox1);
            Controls.Add(richTextBox1);
            Controls.Add(formsPlot1);
            Controls.Add(button1);
            Controls.Add(dataGridView1);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "Form1";
            Text = "蔚蓝档案新旧抽奖系统模拟器";
            ((System.ComponentModel.ISupportInitialize)dataGridView1).EndInit();
            groupBox1.ResumeLayout(false);
            groupBox1.PerformLayout();
            panel1.ResumeLayout(false);
            panel1.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Button button1;
        private ScottPlot.WinForms.FormsPlot formsPlot1;
        private Button button2;
        private DataGridView dataGridView1;
        private RichTextBox richTextBox1;
        private GroupBox groupBox1;
        private Button btn_run;
        private Label label1;
        private TextBox txt_cores;
        private TextBox txt_tcnt;
        private Label label3;
        private Label label4;
        private Label label2;
        private Label lbl_status;
        private Label label5;
        private Button button3;
        private ComboBox cmb_analyze;
        private Label label6;
        private RadioButton radioButton4;
        private RadioButton radioButton3;
        private RadioButton radioButton2;
        private RadioButton radioButton1;
        private ComboBox cmb_script;
        private RadioButton radioButton5;
        private Label lbl_import;
        private LinkLabel linkLabel1;
        private CheckBox chk_import;
        private CheckBox chk_stage;
        private ComboBox cmb_stage;
        private Panel panel1;
    }
}
