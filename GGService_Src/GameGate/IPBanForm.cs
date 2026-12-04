using System;
using System.Drawing;
using System.Windows.Forms;

namespace GameGate;

public class IPBanForm : Form
{
	private Gate gate;

	private ComboBox dimBox;

	private TextBox valBox;

	private NumericUpDown minutesBox;

	private ListBox list;

	public IPBanForm(Gate g)
	{
		gate = g;
		Text = "封禁管理 (IP / 角色)";
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.StartPosition = FormStartPosition.CenterScreen;
		base.ClientSize = new Size(500, 430);
		Label label = new Label();
		label.Text = "封禁对象:";
		label.AutoSize = true;
		label.SetBounds(15, 18, 60, 22);
		base.Controls.Add(label);
		valBox = new TextBox();
		valBox.SetBounds(75, 16, 130, 22);
		base.Controls.Add(valBox);
		Label label2 = new Label();
		label2.Text = "维度:";
		label2.AutoSize = true;
		label2.SetBounds(215, 18, 40, 22);
		base.Controls.Add(label2);
		dimBox = new ComboBox();
		dimBox.SetBounds(255, 14, 80, 22);
		dimBox.DropDownStyle = ComboBoxStyle.DropDownList;
		dimBox.Items.AddRange(new object[2] { "IP", "角色" });
		dimBox.SelectedIndex = 0;
		ComboBox comboBox = dimBox;
		EventHandler value = delegate
		{
			RefreshList();
		};
		comboBox.SelectedIndexChanged += value;
		base.Controls.Add(dimBox);
		Label label3 = new Label();
		label3.Text = "分钟(0=永久):";
		label3.AutoSize = true;
		label3.SetBounds(345, 18, 90, 22);
		base.Controls.Add(label3);
		minutesBox = new NumericUpDown();
		minutesBox.SetBounds(442, 16, 45, 22);
		minutesBox.Minimum = 0m;
		minutesBox.Maximum = 1000000m;
		minutesBox.Value = 10m;
		base.Controls.Add(minutesBox);
		Button button = new Button();
		button.Text = "封禁";
		button.SetBounds(60, 48, 130, 28);
		button.Click += delegate
		{
			string text = valBox.Text.Trim();
			if (text.Length == 0)
			{
				MessageBox.Show(this, "请输入要封禁的 " + dimBox.Text, "提示");
			}
			else
			{
				gate.ManualBan(CurDim(), text, (int)minutesBox.Value, "手动封禁");
				RefreshList();
			}
		};
		base.Controls.Add(button);
		Button button2 = new Button();
		button2.Text = "解封选中";
		button2.SetBounds(200, 48, 130, 28);
		button2.Click += delegate
		{
			if (list.SelectedItem == null)
			{
				MessageBox.Show(this, "请先在列表里选中要解封的项", "提示");
			}
			else
			{
				string text = list.SelectedItem.ToString();
				int num = text.IndexOf(' ');
				string value2 = ((num > 0) ? text.Substring(0, num) : text);
				gate.Unban(CurDim(), value2);
				RefreshList();
			}
		};
		base.Controls.Add(button2);
		Button button3 = new Button();
		button3.Text = "刷新";
		button3.SetBounds(340, 48, 130, 28);
		button3.Click += delegate
		{
			RefreshList();
		};
		base.Controls.Add(button3);
		list = new ListBox();
		list.SetBounds(15, 90, 470, 275);
		base.Controls.Add(list);
		Button button4 = new Button();
		button4.Text = "关闭";
		button4.SetBounds(185, 380, 130, 28);
		button4.Click += delegate
		{
			Close();
		};
		base.Controls.Add(button4);
		RefreshList();
	}

	private string CurDim()
	{
		return (dimBox.SelectedIndex == 1) ? "char" : "ip";
	}

	private void RefreshList()
	{
		list.Items.Clear();
		foreach (string item in gate.ListBans(CurDim()))
		{
			list.Items.Add(item);
		}
	}
}
