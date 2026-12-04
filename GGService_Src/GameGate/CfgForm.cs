using System;
using System.Drawing;
using System.Windows.Forms;

namespace GameGate;

public abstract class CfgForm : Form
{
	protected MainForm owner;

	protected GateConfig cfg;

	protected bool loading = false;

	protected void InitForm(string title, int w, int h)
	{
		Text = title;
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.StartPosition = FormStartPosition.CenterScreen;
		base.ClientSize = new Size(w, h);
	}

	protected Label MakeLabel(string text, int x, int y, int w)
	{
		Label label = new Label();
		label.Text = text;
		label.AutoSize = true;
		label.SetBounds(x, y, w, 22);
		return label;
	}

	protected Label MakeHint(string text, int x, int y, int w, int h = 22)
	{
		Label label = new Label();
		label.Text = text;
		label.ForeColor = Color.Red;
		label.BackColor = Color.Transparent;
		label.Font = new Font("宋体", 8.5f);
		label.SetBounds(x, y, w, h);
		return label;
	}

	protected void AddRow(Control parent, string label, int x, int y, out TextBox box, int boxWidth)
	{
		Label value = MakeLabel(label, x, y, 80);
		parent.Controls.Add(value);
		box = new TextBox();
		box.SetBounds(x + 80, y, boxWidth, 22);
		parent.Controls.Add(box);
	}

	protected TabControl MakeTabs(int height)
	{
		TabControl tabControl = new TabControl();
		tabControl.SetBounds(8, 6, base.ClientSize.Width - 16, height);
		tabControl.DrawMode = TabDrawMode.OwnerDrawFixed;
		tabControl.SizeMode = TabSizeMode.Fixed;
		tabControl.ItemSize = new Size(96, 26);
		tabControl.Font = new Font("宋体", 9f);
		tabControl.DrawItem += DrawTabItem;
		base.Controls.Add(tabControl);
		return tabControl;
	}

	private void DrawTabItem(object sender, DrawItemEventArgs e)
	{
		TabControl tabControl = (TabControl)sender;
		bool flag = e.Index == tabControl.SelectedIndex;
		Color color = (flag ? Color.FromArgb(0, 120, 215) : Color.White);
		Color foreColor = (flag ? Color.White : Color.Black);
		using (SolidBrush brush = new SolidBrush(color))
		{
			e.Graphics.FillRectangle(brush, e.Bounds);
		}
		using (Pen pen = new Pen(Color.FromArgb(0, 120, 215)))
		{
			e.Graphics.DrawRectangle(pen, e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1);
		}
		string text = tabControl.TabPages[e.Index].Text;
		TextRenderer.DrawText(e.Graphics, text, tabControl.Font, e.Bounds, foreColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
	}

	protected void OnChange(object sender, EventArgs e)
	{
		if (!loading)
		{
			ReadToCfg();
			owner.ApplyLive();
			UpdateHints();
		}
	}

	protected void Save()
	{
		ReadToCfg();
		try
		{
			cfg.Save();
			OnSaved();
			MessageBox.Show(this, "配置已保存到 MirGate.ini", "提示");
		}
		catch (Exception ex)
		{
			MessageBox.Show(this, "保存失败: " + ex.Message, "错误");
		}
	}

	protected virtual void OnSaved()
	{
	}

	protected void AddSaveClose(int saveX, int closeX, int y)
	{
		Button button = new Button();
		button.Text = "保存配置";
		button.SetBounds(saveX, y, 100, 30);
		button.Click += delegate
		{
			Save();
		};
		base.Controls.Add(button);
		Button button2 = new Button();
		button2.Text = "关闭";
		button2.SetBounds(closeX, y, 90, 30);
		button2.Click += delegate
		{
			Close();
		};
		base.Controls.Add(button2);
	}

	protected abstract void LoadFromCfg();

	protected abstract void ReadToCfg();

	protected virtual void UpdateHints()
	{
	}
}
