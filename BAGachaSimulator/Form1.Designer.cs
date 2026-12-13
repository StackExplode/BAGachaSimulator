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
            formsPlot1.Size = new Size(610, 466);
            formsPlot1.TabIndex = 1;
            // 
            // button2
            // 
            button2.Location = new Point(6, 80);
            button2.Name = "button2";
            button2.Size = new Size(75, 23);
            button2.TabIndex = 3;
            button2.Text = "button2";
            button2.UseVisualStyleBackColor = true;
            button2.Click += button2_Click;
            // 
            // dataGridView1
            // 
            dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView1.Location = new Point(12, 158);
            dataGridView1.Name = "dataGridView1";
            dataGridView1.Size = new Size(592, 604);
            dataGridView1.TabIndex = 4;
            // 
            // richTextBox1
            // 
            richTextBox1.Location = new Point(610, 501);
            richTextBox1.Name = "richTextBox1";
            richTextBox1.ReadOnly = true;
            richTextBox1.Size = new Size(610, 281);
            richTextBox1.TabIndex = 5;
            richTextBox1.Text = "";
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(button3);
            groupBox1.Controls.Add(txt_cores);
            groupBox1.Controls.Add(txt_tcnt);
            groupBox1.Controls.Add(label3);
            groupBox1.Controls.Add(button2);
            groupBox1.Controls.Add(label4);
            groupBox1.Controls.Add(label2);
            groupBox1.Controls.Add(btn_run);
            groupBox1.Location = new Point(12, 12);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(592, 109);
            groupBox1.TabIndex = 6;
            groupBox1.TabStop = false;
            groupBox1.Text = "参数/操作";
            // 
            // button3
            // 
            button3.Location = new Point(87, 80);
            button3.Name = "button3";
            button3.Size = new Size(75, 23);
            button3.TabIndex = 6;
            button3.Text = "导出数据";
            button3.UseVisualStyleBackColor = true;
            // 
            // txt_cores
            // 
            txt_cores.Location = new Point(118, 48);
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
            label4.Location = new Point(6, 51);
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
            btn_run.Location = new Point(462, 19);
            btn_run.Name = "btn_run";
            btn_run.Size = new Size(124, 81);
            btn_run.TabIndex = 0;
            btn_run.Text = "Run!";
            btn_run.UseVisualStyleBackColor = true;
            btn_run.Click += btn_run_Click;
            // 
            // lbl_status
            // 
            lbl_status.AutoSize = true;
            lbl_status.Location = new Point(86, 765);
            lbl_status.Name = "lbl_status";
            lbl_status.Size = new Size(32, 17);
            lbl_status.TabIndex = 5;
            lbl_status.Text = "就绪";
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Location = new Point(12, 765);
            label5.Name = "label5";
            label5.Size = new Size(68, 17);
            label5.TabIndex = 4;
            label5.Text = "当前状态：";
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(610, 481);
            label1.Name = "label1";
            label1.Size = new Size(44, 17);
            label1.TabIndex = 7;
            label1.Text = "分析：";
            // 
            // cmb_analyze
            // 
            cmb_analyze.DropDownStyle = ComboBoxStyle.DropDownList;
            cmb_analyze.FormattingEnabled = true;
            cmb_analyze.Location = new Point(67, 127);
            cmb_analyze.Name = "cmb_analyze";
            cmb_analyze.Size = new Size(537, 25);
            cmb_analyze.TabIndex = 8;
            // 
            // label6
            // 
            label6.AutoSize = true;
            label6.Location = new Point(12, 130);
            label6.Name = "label6";
            label6.Size = new Size(56, 17);
            label6.TabIndex = 4;
            label6.Text = "分析类：";
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1232, 794);
            Controls.Add(cmb_analyze);
            Controls.Add(lbl_status);
            Controls.Add(label1);
            Controls.Add(label5);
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
    }
}
