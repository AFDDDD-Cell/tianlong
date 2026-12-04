using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace GameGate;

public class LogSettingsForm : Form
{
	private Gate gate;

	private GateConfig cfg;

	private CheckBox[] chkShow = new CheckBox[10];

	private CheckBox[] chkSave = new CheckBox[10];

	private bool building = false;

	public LogSettingsForm(Gate g, GateConfig c)
	{
		gate = g;
		cfg = c;
		Text = "日志设置";
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.StartPosition = FormStartPosition.CenterScreen;
		BackColor = Color.White;
		base.ClientSize = new Size(520, 424);
		Label label = new Label();
		label.Text = "勾「显示」= 该类日志进主窗口日志框；勾「保存」= 该类日志另存到本机文件。两栏互不干扰，勾选立即生效。";
		label.Font = new Font("宋体", 9f);
		label.SetBounds(12, 10, 496, 20);
		base.Controls.Add(label);
		Label label2 = new Label();
		label2.Text = "显示";
		label2.Font = new Font("宋体", 9f, FontStyle.Bold);
		label2.TextAlign = ContentAlignment.MiddleCenter;
		label2.SetBounds(330, 40, 48, 20);
		base.Controls.Add(label2);
		Label label3 = new Label();
		label3.Text = "保存";
		label3.Font = new Font("宋体", 9f, FontStyle.Bold);
		label3.TextAlign = ContentAlignment.MiddleCenter;
		label3.SetBounds(396, 40, 48, 20);
		base.Controls.Add(label3);
		for (int i = 0; i < 10; i++)
		{
			int idx = i;
			int num = 64 + i * 26;
			Label label4 = new Label();
			label4.Text = LogCat.Names[i];
			label4.Font = new Font("宋体", 9f);
			label4.TextAlign = ContentAlignment.MiddleLeft;
			label4.SetBounds(12, num, 308, 22);
			base.Controls.Add(label4);
			CheckBox cs = new CheckBox();
			cs.Checked = cfg.LogShow[i];
			cs.SetBounds(342, num, 20, 22);
			cs.CheckedChanged += delegate
			{
				if (!building)
				{
					OnChanged(idx, isShow: true, cs.Checked);
				}
			};
			base.Controls.Add(cs);
			chkShow[i] = cs;
			CheckBox cv = new CheckBox();
			cv.Checked = cfg.LogSave[i];
			cv.SetBounds(408, num, 20, 22);
			cv.CheckedChanged += delegate
			{
				if (!building)
				{
					OnChanged(idx, isShow: false, cv.Checked);
				}
			};
			base.Controls.Add(cv);
			chkSave[i] = cv;
		}
		int num2 = 332;
		Button button = new Button();
		button.Text = "显示全选";
		button.Font = new Font("宋体", 9f);
		button.SetBounds(12, num2, 86, 26);
		button.Click += delegate
		{
			SetAll(chkShow, val: true);
		};
		base.Controls.Add(button);
		Button button2 = new Button();
		button2.Text = "显示全清";
		button2.Font = new Font("宋体", 9f);
		button2.SetBounds(104, num2, 86, 26);
		button2.Click += delegate
		{
			SetAll(chkShow, val: false);
		};
		base.Controls.Add(button2);
		Button button3 = new Button();
		button3.Text = "保存全清";
		button3.Font = new Font("宋体", 9f);
		button3.SetBounds(196, num2, 86, 26);
		button3.Click += delegate
		{
			SetAll(chkSave, val: false);
		};
		base.Controls.Add(button3);
		Button button4 = new Button();
		button4.Text = "打开日志目录";
		button4.Font = new Font("宋体", 9f);
		button4.SetBounds(288, num2, 104, 26);
		button4.Click += delegate
		{
			try
			{
				string text = Path.Combine(Util.AppDir(), "日志");
				Directory.CreateDirectory(text);
				Process.Start("explorer.exe", text);
			}
			catch
			{
			}
		};
		base.Controls.Add(button4);
		Button button5 = new Button();
		button5.Text = "关闭";
		button5.Font = new Font("宋体", 9f);
		button5.SetBounds(416, num2, 92, 26);
		button5.Click += delegate
		{
			Close();
		};
		base.Controls.Add(button5);
		Label label5 = new Label();
		label5.Text = "保存位置: " + Path.Combine(Util.AppDir(), "日志") + "\\<分类文件夹>\\";
		label5.Font = new Font("宋体", 9f);
		label5.ForeColor = Color.DimGray;
		label5.SetBounds(12, num2 + 32, 496, 20);
		base.Controls.Add(label5);
	}

	private void SetAll(CheckBox[] arr, bool val)
	{
		building = true;
		try
		{
			for (int i = 0; i < arr.Length; i++)
			{
				arr[i].Checked = val;
				if (arr == chkShow)
				{
					cfg.LogShow[i] = val;
				}
				else
				{
					cfg.LogSave[i] = val;
				}
			}
		}
		finally
		{
			building = false;
		}
		Push();
	}

	private void OnChanged(int idx, bool isShow, bool val)
	{
		if (isShow)
		{
			cfg.LogShow[idx] = val;
		}
		else
		{
			cfg.LogSave[idx] = val;
		}
		Push();
	}

	private void Push()
	{
		if (gate != null)
		{
			gate.ApplyLogCat(cfg.LogShow, cfg.LogSave, cfg.LogKeepDays, cfg.LogMaxFileMB);
		}
		try
		{
			cfg.Save();
		}
		catch
		{
		}
	}
}
