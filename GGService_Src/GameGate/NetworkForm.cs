using System;
using System.Drawing;
using System.Windows.Forms;

namespace GameGate;

public class NetworkForm : Form
{
	private MainForm owner;

	private GateConfig cfg;

	private TextBox portBox;

	private TextBox dbHostBox;

	private TextBox dbPortBox;

	private TextBox m2HostBox;

	private TextBox m2PortBox;

	public NetworkForm(MainForm o, GateConfig c)
	{
		owner = o;
		cfg = c;
		Text = "网络设置";
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.StartPosition = FormStartPosition.CenterScreen;
		base.ClientSize = new Size(540, 190);
		AddRow("监听端口:", 20, 30, out portBox, 70, 0);
		AddRow("DB地址:", 20, 65, out dbHostBox, 120, 1);
		AddRow("M2地址:", 20, 100, out m2HostBox, 120, 2);
		AddHint("网关对外监听端口(客户端连这里)", 20, 30);
		AddHint("数据库服务器, 一般本机127.0.0.1", 20, 65);
		AddHint("M2游戏服务器, 一般本机127.0.0.1", 20, 100);
		Button button = new Button();
		button.Text = "保存并重启网关";
		button.SetBounds(90, 145, 140, 30);
		EventHandler value = delegate
		{
			ReadToCfg();
			try
			{
				cfg.Save();
			}
			catch (Exception ex)
			{
				MessageBox.Show(this, "保存失败: " + ex.Message, "错误");
				return;
			}
			owner.RestartGate();
			MessageBox.Show(this, "配置已保存, 网关已重启", "提示");
		};
		button.Click += value;
		base.Controls.Add(button);
		Button button2 = new Button();
		button2.Text = "关闭";
		button2.SetBounds(250, 145, 90, 30);
		button2.Click += delegate
		{
			Close();
		};
		base.Controls.Add(button2);
		portBox.Text = cfg.GatePort.ToString();
		dbHostBox.Text = cfg.DbHost;
		dbPortBox.Text = cfg.DbPort.ToString();
		m2HostBox.Text = cfg.M2Host;
		m2PortBox.Text = cfg.M2Port.ToString();
	}

	private void AddHint(string text, int x, int y)
	{
		Label label = new Label();
		label.Text = text;
		label.ForeColor = Color.Red;
		label.BackColor = Color.Transparent;
		label.Font = new Font("宋体", 8.5f);
		label.SetBounds(320, y, 210, 22);
		base.Controls.Add(label);
	}

	private void AddRow(string label, int x, int y, out TextBox box, int boxWidth, int whichPort)
	{
		Label label2 = new Label();
		label2.Text = label;
		label2.AutoSize = true;
		label2.SetBounds(x, y, 80, 22);
		base.Controls.Add(label2);
		box = new TextBox();
		box.SetBounds(x + 80, y, boxWidth, 22);
		base.Controls.Add(box);
		switch (whichPort)
		{
		case 1:
		{
			Label label3 = new Label();
			label3.Text = ":";
			label3.AutoSize = true;
			label3.SetBounds(x + 80 + boxWidth + 8, y, 12, 22);
			base.Controls.Add(label3);
			dbPortBox = new TextBox();
			dbPortBox.SetBounds(x + 80 + boxWidth + 22, y, 60, 22);
			base.Controls.Add(dbPortBox);
			break;
		}
		case 2:
		{
			Label label3 = new Label();
			label3.Text = ":";
			label3.AutoSize = true;
			label3.SetBounds(x + 80 + boxWidth + 8, y, 12, 22);
			base.Controls.Add(label3);
			m2PortBox = new TextBox();
			m2PortBox.SetBounds(x + 80 + boxWidth + 22, y, 60, 22);
			base.Controls.Add(m2PortBox);
			break;
		}
		}
	}

	private void ReadToCfg()
	{
		cfg.GatePort = Util.ParseInt(portBox.Text, 7100);
		cfg.DbHost = dbHostBox.Text.Trim();
		cfg.DbPort = Util.ParseInt(dbPortBox.Text, 5100);
		cfg.M2Host = m2HostBox.Text.Trim();
		cfg.M2Port = Util.ParseInt(m2PortBox.Text, 5000);
	}
}
