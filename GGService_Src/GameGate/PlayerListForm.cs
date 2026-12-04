using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace GameGate;

public class PlayerListForm : Form
{
	private MainForm owner;

	private Gate gate;

	private GateConfig cfg;

	private ListView list;

	private TextBox searchBox;

	private Button measureBtn;

	private Button castBtn;

	private Label measureLbl;

	private Session measureTarget = null;

	private bool measuring = false;

	private bool measuringCast = false;

	private List<Session> lastSessions = new List<Session>();

	public PlayerListForm(MainForm o, Gate g, GateConfig c)
	{
		owner = o;
		gate = g;
		cfg = c;
		Text = "在线玩家";
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.StartPosition = FormStartPosition.CenterScreen;
		base.ClientSize = new Size(1090, 500);
		Label label = new Label();
		label.Text = "搜索(角色/IP):";
		label.AutoSize = true;
		label.SetBounds(10, 14, 100, 22);
		base.Controls.Add(label);
		searchBox = new TextBox();
		searchBox.SetBounds(115, 12, 160, 22);
		base.Controls.Add(searchBox);
		Button button = new Button();
		button.Text = "搜索";
		button.SetBounds(285, 10, 60, 26);
		EventHandler value = delegate
		{
			RefreshList();
		};
		button.Click += value;
		base.Controls.Add(button);
		Button button2 = new Button();
		button2.Text = "刷新";
		button2.SetBounds(355, 10, 60, 26);
		button2.Click += delegate
		{
			RefreshList();
		};
		base.Controls.Add(button2);
		CheckBox chkStandOff = new CheckBox();
		chkStandOff.Text = "离线站街";
		chkStandOff.Checked = cfg.StandOff;
		chkStandOff.Font = new Font("宋体", 9f);
		chkStandOff.SetBounds(423, 10, 110, 22);
		chkStandOff.CheckedChanged += delegate
		{
			cfg.StandOff = chkStandOff.Checked;
			if (gate != null)
			{
				gate.standOffEnabled = chkStandOff.Checked;
			}
			try
			{
				cfg.Save();
			}
			catch
			{
			}
		};
		base.Controls.Add(chkStandOff);
		CheckBox chkStandOffSafe = new CheckBox();
		chkStandOffSafe.Text = "只在安全区站街";
		chkStandOffSafe.Checked = cfg.StandOffSafeZone;
		chkStandOffSafe.Font = new Font("宋体", 9f);
		chkStandOffSafe.SetBounds(540, 10, 130, 22);
		chkStandOffSafe.CheckedChanged += delegate
		{
			cfg.StandOffSafeZone = chkStandOffSafe.Checked;
			if (gate != null)
			{
				gate.standOffSafeZone = chkStandOffSafe.Checked;
			}
			try
			{
				cfg.Save();
			}
			catch
			{
			}
		};
		base.Controls.Add(chkStandOffSafe);
		Label label2 = new Label();
		label2.Text = "最低等级";
		label2.AutoSize = true;
		label2.Font = new Font("宋体", 9f);
		label2.SetBounds(678, 14, 60, 22);
		base.Controls.Add(label2);
		TextBox txtStandOffLv = new TextBox();
		txtStandOffLv.Text = cfg.StandOffMinLevel.ToString();
		txtStandOffLv.SetBounds(740, 10, 50, 22);
		txtStandOffLv.TextChanged += delegate
		{
			int result = 1;
			if (!int.TryParse(txtStandOffLv.Text.Trim(), out result) || result < 1)
			{
				result = 1;
			}
			cfg.StandOffMinLevel = result;
			if (gate != null)
			{
				gate.standOffMinLevel = result;
			}
			try
			{
				cfg.Save();
			}
			catch
			{
			}
		};
		base.Controls.Add(txtStandOffLv);
		list = new ListView();
		list.View = View.Details;
		list.FullRowSelect = true;
		list.GridLines = true;
		list.HideSelection = false;
		list.SetBounds(10, 42, 1070, 310);
		list.Columns.Add("nSock", 60);
		list.Columns.Add("角色", 110);
		list.Columns.Add("IP", 110);
		list.Columns.Add("端口", 55);
		list.Columns.Add("状态", 60);
		list.Columns.Add("攻速/检测", 85);
		list.Columns.Add("施法/检测", 85);
		list.Columns.Add("移速/节流", 85);
		list.Columns.Add("封禁进度", 75);
		list.Columns.Add("累计/平均", 85);
		list.Columns.Add("在线时长(秒)", 80);
		list.Columns.Add("最近违规", 130);
		list.Columns.Add("截包", 65);
		base.Controls.Add(list);
		Button button3 = new Button();
		button3.Text = "截取封包";
		button3.SetBounds(10, 360, 90, 30);
		button3.Click += delegate
		{
			StartCapture();
		};
		base.Controls.Add(button3);
		Button button4 = new Button();
		button4.Text = "停止截取";
		button4.SetBounds(110, 360, 90, 30);
		button4.Click += delegate
		{
			StopCapture();
		};
		base.Controls.Add(button4);
		measureBtn = new Button();
		measureBtn.Text = "测攻击间隔";
		measureBtn.SetBounds(230, 360, 90, 30);
		measureBtn.Click += delegate
		{
			ToggleMeasure(cast: false);
		};
		base.Controls.Add(measureBtn);
		castBtn = new Button();
		castBtn.Text = "测施法间隔";
		castBtn.SetBounds(330, 360, 90, 30);
		castBtn.Click += delegate
		{
			ToggleMeasure(cast: true);
		};
		base.Controls.Add(castBtn);
		Button button5 = new Button();
		button5.Text = "封IP";
		button5.SetBounds(10, 398, 100, 28);
		button5.Click += delegate
		{
			BanSelected("ip");
		};
		base.Controls.Add(button5);
		Button button6 = new Button();
		button6.Text = "封角色";
		button6.SetBounds(120, 398, 100, 28);
		button6.Click += delegate
		{
			BanSelected("char");
		};
		base.Controls.Add(button6);
		Button button7 = new Button();
		button7.Text = "封禁管理";
		button7.SetBounds(230, 398, 100, 28);
		button7.Click += delegate
		{
			owner.TogglePopup("ipban", () => new IPBanForm(gate));
		};
		base.Controls.Add(button7);
		Button button8 = new Button();
		button8.Text = "关闭";
		button8.SetBounds(990, 360, 90, 30);
		button8.Click += delegate
		{
			Close();
		};
		base.Controls.Add(button8);
		measureLbl = new Label();
		measureLbl.Text = "测速: 未开始";
		measureLbl.ForeColor = Color.Cyan;
		measureLbl.BackColor = Color.Black;
		measureLbl.Font = new Font("宋体", 9f);
		measureLbl.SetBounds(10, 434, 1050, 54);
		base.Controls.Add(measureLbl);
		RefreshList();
	}

	private void BanSelected(string dim)
	{
		Session session = Selected();
		if (session == null)
		{
			return;
		}
		if (dim != "ip" && session.charName.Length == 0)
		{
			MessageBox.Show(this, "该玩家尚未进入游戏(无角色名), 只能按 IP 封禁", "提示");
			return;
		}
		string value = ((dim == "ip") ? session.ip : session.charName);
		PromptMinutes(dim + " 封禁", "封禁 [" + value + "] 分钟数(0=永久):", 10, delegate(int mins)
		{
			if (mins >= 0)
			{
				gate.ManualBan(dim, value, mins, "GM快捷封禁");
				if (!base.IsDisposed)
				{
					RefreshList();
				}
			}
		});
	}

	private static void PromptMinutes(string title, string text, int defValue, Action<int> done)
	{
		Form f = new Form();
		f.Text = title;
		f.FormBorderStyle = FormBorderStyle.FixedDialog;
		f.MaximizeBox = false;
		f.MinimizeBox = false;
		f.StartPosition = FormStartPosition.CenterScreen;
		f.ClientSize = new Size(300, 140);
		Label label = new Label();
		label.Text = text;
		label.AutoSize = true;
		label.SetBounds(10, 12, 280, 22);
		NumericUpDown n = new NumericUpDown();
		n.SetBounds(10, 44, 120, 22);
		n.Minimum = 0m;
		n.Maximum = 1000000m;
		n.Value = Math.Max(0, defValue);
		Button button = new Button();
		button.Text = "确定";
		button.SetBounds(70, 90, 80, 28);
		Button button2 = new Button();
		button2.Text = "取消";
		button2.SetBounds(160, 90, 80, 28);
		button.Click += delegate
		{
			int obj = (int)n.Value;
			f.Close();
			done(obj);
		};
		button2.Click += delegate
		{
			f.Close();
			done(-1);
		};
		f.Controls.Add(label);
		f.Controls.Add(n);
		f.Controls.Add(button);
		f.Controls.Add(button2);
		f.Show();
	}

	private static string StatusText(Session s)
	{
		if (s.standing)
		{
			return "站街中";
		}
		if (s.atCharSelect)
		{
			return "未选角色";
		}
		if (s.onM2)
		{
			return "游戏中";
		}
		return s.opened ? "已连接" : "未登录";
	}

	private string SpeedCell(Session s, string bucket)
	{
		int num = ((bucket == "attack") ? s.finalAtkMs : s.finalCastMs);
		int num2 = gate.DetectIntervalForSession(s, bucket);
		return ((num > 0) ? (num + "ms") : "-") + "/" + ((num2 > 0) ? (num2 + "ms") : "-");
	}

	private string MoveCell(Session s)
	{
		int walkStepMs = s.walkStepMs;
		int num = ((s.walkStepMs > 0) ? s.walkStepMs : cfg.MovePaceMinMs);
		return ((walkStepMs > 0) ? (walkStepMs + "ms") : "-") + "/" + ((num > 0) ? (num + "ms") : "关");
	}

	private string ViolCell(Session s)
	{
		int num = 0;
		try
		{
			num = s.violationTimes.Count;
		}
		catch
		{
		}
		if (num == 0 && s.violationTotal == 0)
		{
			return "";
		}
		int num2 = ((gate != null) ? gate.banThreshold : 0);
		if (num2 <= 0 && cfg != null)
		{
			num2 = cfg.BanThreshold;
		}
		return (num2 > 0) ? (num + "/" + num2) : num.ToString();
	}

	private string TotalAvgCell(Session s)
	{
		int violationTotal = s.violationTotal;
		if (violationTotal <= 0)
		{
			return "";
		}
		long num = ((s.onlineStartMs > 0) ? ((gate.NowMsVal - s.onlineStartMs) / 1000) : 0);
		if (num <= 0)
		{
			return violationTotal.ToString();
		}
		double num2 = (double)violationTotal / (double)num;
		return violationTotal + "/" + num2.ToString("F2");
	}

	private string OnlineCell(Session s)
	{
		long num = ((s.onlineStartMs > 0) ? ((gate.NowMsVal - s.onlineStartMs) / 1000) : 0);
		return (num > 0) ? num.ToString() : "";
	}

	private static string NameCell(Session s)
	{
		if (s.atCharSelect)
		{
			return "";
		}
		return (s.charName.Length > 0) ? s.charName : "(未进游戏)";
	}

	private static void SetSub(ListViewItem it, int idx, string text)
	{
		if (idx < it.SubItems.Count && it.SubItems[idx].Text != text)
		{
			it.SubItems[idx].Text = text;
		}
	}

	private void RefreshList()
	{
		string text = searchBox.Text.Trim();
		int num = SelectedNSock();
		List<Session> list = (lastSessions = gate.ListSessions());
		this.list.BeginUpdate();
		try
		{
			this.list.Items.Clear();
			foreach (Session item in list)
			{
				if (text.Length <= 0 || item.charName.Contains(text) || item.ip.Contains(text))
				{
					ListViewItem listViewItem = new ListViewItem(item.nSock.ToString());
					listViewItem.SubItems.Add(NameCell(item));
					listViewItem.SubItems.Add(item.ip);
					listViewItem.SubItems.Add(item.port.ToString());
					listViewItem.SubItems.Add(StatusText(item));
					listViewItem.SubItems.Add(SpeedCell(item, "attack"));
					listViewItem.SubItems.Add(SpeedCell(item, "cast"));
					listViewItem.SubItems.Add(MoveCell(item));
					listViewItem.SubItems.Add(ViolCell(item));
					listViewItem.SubItems.Add(TotalAvgCell(item));
					listViewItem.SubItems.Add(OnlineCell(item));
					listViewItem.SubItems.Add(item.lastViolStr);
					listViewItem.SubItems.Add(gate.IsPlayerCaptured(item.charName) ? "★ 截取中" : "");
					listViewItem.Tag = item;
					this.list.Items.Add(listViewItem);
					if (num >= 0 && item.nSock == num)
					{
						listViewItem.Selected = true;
					}
				}
			}
		}
		finally
		{
			this.list.EndUpdate();
		}
		AutoFitColumns();
	}

	private int SelectedNSock()
	{
		if (list.SelectedItems.Count == 0)
		{
			return -1;
		}
		return (list.SelectedItems[0].Tag is Session session) ? session.nSock : (-1);
	}

	private void AutoFitColumns()
	{
		int count = list.Columns.Count;
		if (count == 0)
		{
			return;
		}
		int[] array = new int[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = TextRenderer.MeasureText(list.Columns[i].Text, list.Font).Width;
		}
		foreach (ListViewItem item in list.Items)
		{
			for (int i = 0; i < count && i < item.SubItems.Count; i++)
			{
				int num = TextRenderer.MeasureText(item.SubItems[i].Text, list.Font).Width;
				if (num > array[i])
				{
					array[i] = num;
				}
			}
		}
		for (int i = 0; i < count; i++)
		{
			int num2 = array[i] + 20;
			if (num2 < 46)
			{
				num2 = 46;
			}
			if (num2 > 240)
			{
				num2 = 240;
			}
			list.Columns[i].Width = num2;
		}
	}

	private Session Selected()
	{
		if (list.SelectedItems.Count == 0)
		{
			MessageBox.Show(this, "请先在列表里选中一名玩家", "提示");
			return null;
		}
		return (Session)list.SelectedItems[0].Tag;
	}

	private void StartCapture()
	{
		Session session = Selected();
		if (session != null)
		{
			if (session.charName.Length == 0)
			{
				MessageBox.Show(this, "该玩家尚未进入游戏(无角色名), 无法按名字截取", "提示");
				return;
			}
			gate.StartPlayerCapture(session.charName);
			RefreshList();
		}
	}

	private void StopCapture()
	{
		Session session = Selected();
		if (session != null)
		{
			if (session.charName.Length == 0)
			{
				MessageBox.Show(this, "该玩家尚未进入游戏(无角色名)", "提示");
				return;
			}
			gate.StopPlayerCapture(session.charName);
			RefreshList();
		}
	}

	private void ToggleMeasure(bool cast)
	{
		string text;
		if (measuring && measuringCast == cast)
		{
			if (measureTarget != null)
			{
				measureTarget.measureAttack = false;
				measureTarget.measureCast = false;
				CalcMeasure(measureTarget, out var mean, out var min, out var max, out var count);
				text = (cast ? "施法" : "攻击");
				string bucket = (cast ? "cast" : "attack");
				int measureHits = measureTarget.measureHits;
				if (measureHits <= 0)
				{
					measureLbl.Text = "测速结果: 未捕获到" + text + "包, 请让该玩家持续" + text;
				}
				else
				{
					StringBuilder stringBuilder = new StringBuilder();
					if (count > 0)
					{
						stringBuilder.AppendFormat("测速结果 [{0}] {1}间隔: 均值 {2:0}ms | 最小 {3}ms | 最大 {4}ms | 样本 {5}个", measureTarget.charName, text, mean, min, max, count);
						int num = gate.DetectIntervalForSession(measureTarget, bucket);
						if (num > 0)
						{
							stringBuilder.Append(" | 判定阈值").Append(num).Append("ms");
						}
						stringBuilder.Append("\n");
					}
					long num2 = measureTarget.measureStopTs - measureTarget.measureStartTs;
					string text2 = (cast ? "施法次数" : "刀次数");
					string text3 = (cast ? "次/秒" : "刀/秒");
					if (num2 > 0)
					{
						stringBuilder.AppendFormat("本次测试耗时:{0:0.0}秒 | {1}:{2}次 | 平均:{3:0.0}{4}\n", (double)num2 / 1000.0, text2, measureHits, (double)measureHits / ((double)num2 / 1000.0), text3);
					}
					else
					{
						stringBuilder.Append("本次测试耗时:数据不足(仅").Append(measureHits).Append("次动作)\n");
					}
					if (count > 0)
					{
						int num = gate.DetectIntervalForSession(measureTarget, bucket);
						if (num > 0)
						{
							string value = ((min >= num) ? ("正常(最小间隔不低于阈值" + num + "ms)") : ((min < num * 9 / 10) ? ("高度可疑! " + min + "ms 明显低于阈值" + num + "ms, 疑似变速/免冷却") : ("接近阈值(" + min + "ms<" + num + "ms), 建议重点关注")));
							stringBuilder.Append("结论: ").Append(value);
						}
					}
					measureLbl.Text = stringBuilder.ToString().TrimEnd('\n');
				}
				measureTarget.measureIntervals.Clear();
				measureTarget.measureLastTs = 0L;
				measureTarget.measureStartTs = 0L;
				measureTarget.measureStopTs = 0L;
				measureTarget.measureHits = 0;
			}
			measuring = false;
			measureBtn.Text = "测攻击间隔";
			castBtn.Text = "测施法间隔";
			measureBtn.Enabled = true;
			castBtn.Enabled = true;
			return;
		}
		Session session = Selected();
		if (session == null)
		{
			return;
		}
		if (session.charName.Length == 0)
		{
			MessageBox.Show(this, "该玩家尚未进入游戏(无角色名)", "提示");
			return;
		}
		if (measuring && measureTarget != null)
		{
			measureTarget.measureAttack = false;
			measureTarget.measureCast = false;
			measureTarget.measureIntervals.Clear();
			measureTarget.measureLastTs = 0L;
			measureTarget.measureStartTs = 0L;
			measureTarget.measureStopTs = 0L;
			measureTarget.measureHits = 0;
		}
		measureTarget = session;
		session.measureCast = cast;
		session.measureAttack = !cast;
		session.measureIntervals.Clear();
		session.measureLastTs = 0L;
		session.measureStartTs = 0L;
		session.measureStopTs = 0L;
		session.measureHits = 0;
		measuring = true;
		measuringCast = cast;
		text = (cast ? "施法" : "攻击");
		measureBtn.Text = (cast ? "测攻击间隔" : "停止测速");
		castBtn.Text = (cast ? "停止测速" : "测施法间隔");
		measureBtn.Enabled = !cast;
		castBtn.Enabled = cast;
		measureLbl.Text = "正在测速 " + session.charName + " ... (让该玩家持续" + text + ", 点\"停止测速\"看结果)";
	}

	private void CalcMeasure(Session s, out double mean, out long min, out long max, out int count)
	{
		count = s.measureIntervals.Count;
		min = long.MaxValue;
		max = 0L;
		mean = 0.0;
		if (count == 0)
		{
			min = 0L;
			return;
		}
		long num = 0L;
		foreach (long measureInterval in s.measureIntervals)
		{
			num += measureInterval;
			if (measureInterval < min)
			{
				min = measureInterval;
			}
			if (measureInterval > max)
			{
				max = measureInterval;
			}
		}
		mean = (double)num / (double)count;
	}
}
