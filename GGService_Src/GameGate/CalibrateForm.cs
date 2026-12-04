using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace GameGate;

public class CalibrateForm : Form
{
	private const int MIN_SAMPLES = 30;

	private const double TOL = 1.02;

	private MainForm owner;

	private Gate gate;

	private GateConfig cfg;

	private ListView list;

	private ListView abnormalList;

	private CheckBox autoBanChk;

	private Label hintLbl;

	private Button toggleBtn;

	public CalibrateForm(MainForm o, Gate g, GateConfig c)
	{
		owner = o;
		gate = g;
		cfg = c;
		Text = "配置获取(一键实测校准 + 异常监测)";
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.StartPosition = FormStartPosition.CenterScreen;
		base.ClientSize = new Size(820, 700);
		Label label = new Label();
		label.Text = "后台自动采集所有在线玩家的真实行为(最小间隔/最大移速), 一键反推安全参数";
		label.ForeColor = Color.Yellow;
		label.BackColor = Color.Black;
		label.AutoSize = true;
		label.SetBounds(10, 10, 800, 22);
		base.Controls.Add(label);
		list = new ListView();
		list.View = View.Details;
		list.FullRowSelect = true;
		list.GridLines = true;
		list.SetBounds(10, 40, 800, 300);
		list.Columns.Add("参数", 170);
		list.Columns.Add("实测", 140);
		list.Columns.Add("样本", 90);
		list.Columns.Add("拟设值", 150);
		list.Columns.Add("状态", 240);
		base.Controls.Add(list);
		hintLbl = new Label();
		hintLbl.Text = "容错规则: 间隔类=实测最小÷1.02(略快于最快也不误封); 移动=P98×1.02(抗外挂污染, 略快于98%正常玩家也不误封)";
		hintLbl.ForeColor = Color.Cyan;
		hintLbl.BackColor = Color.Black;
		hintLbl.Font = new Font("宋体", 9f);
		hintLbl.SetBounds(10, 348, 800, 36);
		base.Controls.Add(hintLbl);
		Button button = new Button();
		button.Text = "一键应用并写入ini";
		button.BackColor = Color.Orange;
		button.ForeColor = Color.White;
		button.SetBounds(10, 392, 160, 34);
		EventHandler value = delegate
		{
			DoApply();
		};
		button.Click += value;
		base.Controls.Add(button);
		Button button2 = new Button();
		button2.Text = "清空统计";
		button2.SetBounds(180, 392, 100, 34);
		button2.Click += delegate
		{
			gate.ResetCollectStats();
			RefreshAll();
		};
		base.Controls.Add(button2);
		Button button3 = new Button();
		button3.Text = "刷新";
		button3.SetBounds(290, 392, 100, 34);
		button3.Click += delegate
		{
			RefreshAll();
		};
		base.Controls.Add(button3);
		Button button4 = new Button();
		button4.Text = "关闭";
		button4.SetBounds(400, 392, 100, 34);
		button4.Click += delegate
		{
			Close();
		};
		base.Controls.Add(button4);
		toggleBtn = new Button();
		toggleBtn.SetBounds(510, 392, 140, 34);
		toggleBtn.Click += delegate
		{
			ToggleCollect();
		};
		base.Controls.Add(toggleBtn);
		Label label2 = new Label();
		label2.Text = "说明: 攻击间隔用\"手动攻击间隔\"精确反推(绕过攻速上限取整误差)。样本不足30个的参数不会写入, 请让玩家多跑一会再应用。";
		label2.ForeColor = Color.Red;
		label2.BackColor = Color.Black;
		label2.Font = new Font("宋体", 9f);
		label2.SetBounds(10, 432, 800, 30);
		base.Controls.Add(label2);
		GroupBox groupBox = new GroupBox();
		groupBox.Text = " 异常监测(揪出明显快于群体水平的个体, 可拉黑/排除统计) ";
		groupBox.SetBounds(10, 468, 800, 220);
		base.Controls.Add(groupBox);
		abnormalList = new ListView();
		abnormalList.View = View.Details;
		abnormalList.FullRowSelect = true;
		abnormalList.GridLines = true;
		abnormalList.SetBounds(15, 22, 770, 130);
		abnormalList.Columns.Add("玩家", 120);
		abnormalList.Columns.Add("IP", 130);
		abnormalList.Columns.Add("动作", 80);
		abnormalList.Columns.Add("该IP最小", 90);
		abnormalList.Columns.Add("全体中位", 90);
		abnormalList.Columns.Add("偏差", 70);
		abnormalList.Columns.Add("样本", 60);
		abnormalList.Columns.Add("20样本均", 90);
		groupBox.Controls.Add(abnormalList);
		autoBanChk = new CheckBox();
		autoBanChk.Text = "自动拉黑(连续3个20样本窗口平均都低于中位数50%才封)";
		autoBanChk.SetBounds(15, 160, 420, 22);
		autoBanChk.Checked = cfg.AutoBanAbnormal;
		autoBanChk.CheckedChanged += delegate
		{
			cfg.AutoBanAbnormal = autoBanChk.Checked;
			gate.autoBanAbnormal = autoBanChk.Checked;
			try
			{
				cfg.Save();
			}
			catch
			{
			}
		};
		groupBox.Controls.Add(autoBanChk);
		Button button5 = new Button();
		button5.Text = "手动拉黑";
		button5.BackColor = Color.FromArgb(200, 92, 80);
		button5.ForeColor = Color.White;
		button5.SetBounds(440, 158, 90, 26);
		button5.Click += delegate
		{
			DoBanAbnormal();
		};
		groupBox.Controls.Add(button5);
		Button button6 = new Button();
		button6.Text = "排除统计";
		button6.SetBounds(535, 158, 90, 26);
		button6.Click += delegate
		{
			DoExcludeAbnormal();
		};
		groupBox.Controls.Add(button6);
		Button button7 = new Button();
		button7.Text = "取消排除";
		button7.SetBounds(630, 158, 90, 26);
		button7.Click += delegate
		{
			DoUnexcludeAbnormal();
		};
		groupBox.Controls.Add(button7);
		Label label3 = new Label();
		label3.Text = "红: 该IP最小间隔<全体中位数50%。异常报告→异常报告.csv, 封包→packet_capture\\suspicious\\";
		label3.ForeColor = Color.Red;
		label3.BackColor = Color.Transparent;
		label3.Font = new Font("宋体", 8.5f);
		label3.SetBounds(15, 190, 440, 22);
		groupBox.Controls.Add(label3);
		Button button8 = new Button();
		button8.Text = "未登记ident";
		button8.SetBounds(460, 186, 120, 26);
		button8.Click += delegate
		{
			ShowUnknownIdents();
		};
		groupBox.Controls.Add(button8);
		Button button9 = new Button();
		button9.Text = "导出数据";
		button9.BackColor = Color.SteelBlue;
		button9.ForeColor = Color.White;
		button9.SetBounds(585, 186, 100, 26);
		button9.Click += delegate
		{
			DoExport();
		};
		groupBox.Controls.Add(button9);
		UpdateToggleBtn();
		RefreshAll();
	}

	private void DoExport()
	{
		string contents = gate.BuildExportReport();
		string path = Util.AppDir();
		string path2 = "数据导出_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt";
		string text = Path.Combine(path, path2);
		try
		{
			File.WriteAllText(text, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
			MessageBox.Show(this, "已导出到:\r\n" + text, "导出成功");
		}
		catch (Exception ex)
		{
			MessageBox.Show(this, "导出失败: " + ex.Message, "错误");
		}
	}

	private void ShowUnknownIdents()
	{
		List<string> list = gate.ListUnknownIdents();
		if (list.Count == 0)
		{
			MessageBox.Show(this, "当前没有捕获到未登记的 ident。\r\n说明上行封包里的动作都在 ACTION_BUCKET 覆盖范围内。", "未登记ident");
			return;
		}
		string text = "以下 ident 出现在上行封包但未登记进检测表:\r\n(前64字节样本, 供判断是否漏登记的攻击/技能动作)\r\n\r\n" + string.Join("\r\n", list.ToArray());
		MessageBox.Show(this, text, "未登记ident(" + list.Count + "种)");
	}

	private void RefreshAll()
	{
		RefreshList();
		RefreshAbnormal();
	}

	private void RefreshAbnormal()
	{
		if (abnormalList == null)
		{
			return;
		}
		abnormalList.Items.Clear();
		List<Gate.AbnormalRow> list = gate.ScanAbnormal();
		foreach (Gate.AbnormalRow item in list)
		{
			ListViewItem listViewItem = new ListViewItem((item.Name.Length > 0) ? item.Name : "-");
			listViewItem.SubItems.Add(item.Ip);
			listViewItem.SubItems.Add(item.Bucket);
			listViewItem.SubItems.Add($"{item.MinInterval}ms");
			listViewItem.SubItems.Add($"{item.Median}ms");
			listViewItem.SubItems.Add($"{item.Ratio:P0}");
			listViewItem.SubItems.Add(item.Samples.ToString());
			listViewItem.SubItems.Add($"{item.Avg20:0}ms");
			listViewItem.Tag = item;
			abnormalList.Items.Add(listViewItem);
		}
		if (list.Count == 0)
		{
			ListViewItem value = new ListViewItem("(无异常)");
			abnormalList.Items.Add(value);
		}
	}

	private Gate.AbnormalRow SelectedAbnormal()
	{
		if (abnormalList.SelectedItems.Count == 0 || abnormalList.SelectedItems[0].Tag == null)
		{
			MessageBox.Show(this, "请先选中一个异常项", "提示");
			return null;
		}
		return (Gate.AbnormalRow)abnormalList.SelectedItems[0].Tag;
	}

	private void DoBanAbnormal()
	{
		Gate.AbnormalRow abnormalRow = SelectedAbnormal();
		if (abnormalRow != null && MessageBox.Show(this, $"确定拉黑 {abnormalRow.Name}({abnormalRow.Ip}) 吗?", "确认", MessageBoxButtons.YesNo) == DialogResult.Yes)
		{
			gate.ManualBanAbnormal(abnormalRow);
			RefreshAbnormal();
		}
	}

	private void DoExcludeAbnormal()
	{
		Gate.AbnormalRow abnormalRow = SelectedAbnormal();
		if (abnormalRow != null)
		{
			gate.ExcludeAbnormal(abnormalRow);
			SyncExcludeIpsToCfg();
			RefreshAll();
		}
	}

	private void DoUnexcludeAbnormal()
	{
		Gate.AbnormalRow abnormalRow = SelectedAbnormal();
		if (abnormalRow != null)
		{
			gate.SetExcludeIp(abnormalRow.Ip, exclude: false);
			SyncExcludeIpsToCfg();
			owner.AddLog($"[取消排除] {abnormalRow.Name}({abnormalRow.Ip}) 已重新计入统计");
			RefreshAll();
		}
	}

	private void SyncExcludeIpsToCfg()
	{
		List<string> list = gate.ListExcludedIps();
		cfg.ExcludeIps = string.Join(",", list.ToArray());
		try
		{
			cfg.Save();
		}
		catch
		{
		}
	}

	private void ToggleCollect()
	{
		bool flag = !gate.collectEnabled;
		gate.collectEnabled = flag;
		cfg.AutoCollect = flag;
		try
		{
			cfg.Save();
		}
		catch
		{
		}
		UpdateToggleBtn();
	}

	private void UpdateToggleBtn()
	{
		if (toggleBtn != null)
		{
			if (gate.collectEnabled)
			{
				toggleBtn.Text = "采集: 开启中(点此关闭)";
				toggleBtn.BackColor = Color.FromArgb(60, 160, 60);
				toggleBtn.ForeColor = Color.White;
			}
			else
			{
				toggleBtn.Text = "采集: 已关闭(点此开启)";
				toggleBtn.BackColor = Color.Gray;
				toggleBtn.ForeColor = Color.White;
			}
		}
	}

	private static long DivTol(long v)
	{
		return (long)Math.Round((double)v / 1.02);
	}

	private static double MulTol(double v)
	{
		return Math.Round(v * 1.02 * 10.0) / 10.0;
	}

	private void RefreshList()
	{
		list.Items.Clear();
		Dictionary<string, Gate.IntervalStat> collectStats = gate.GetCollectStats();
		Gate.MoveSnapshot moveSnapshot = gate.GetMoveSnapshot();
		double max = moveSnapshot.Max;
		int samples = moveSnapshot.Samples;
		double detectFactor = cfg.DetectFactor;
		if (detectFactor <= 0.3)
		{
			detectFactor = 0.3;
		}
		double num = Math.Max(cfg.CastX, 1.0);
		AddRow(collectStats, "攻击间隔", GetMin(collectStats, "attack"), "attack", "手动攻击间隔");
		AddRow(collectStats, "技能间隔", GetMin(collectStats, "skill"), "skill", "SkillInterval");
		AddRow(collectStats, "施法间隔", GetMin(collectStats, "cast"), "cast", "CastInterval");
		AddRow(collectStats, "喝药/道具间隔", GetMin(collectStats, "cure"), "cure", "CureInterval");
		AddRow(collectStats, "商城购买间隔", GetMin(collectStats, "buy"), "buy", "ShopTime");
		AddRow(collectStats, "交易间隔", GetMin(collectStats, "trade"), "trade", "TradeInterval");
		AddRow(collectStats, "聊天间隔", GetMin(collectStats, "chat"), "chat", "ChatInterval");
		AddRow(collectStats, "NPC点击间隔", GetMin(collectStats, "npc"), "npc", "NpcTime");
		AddRow(collectStats, "面板call调用间隔", GetMin(collectStats, "merchantdlg"), "merchantdlg", "MerchantDlgTime");
		ListViewItem listViewItem = new ListViewItem("移动速度");
		listViewItem.SubItems.Add((max > 0.0) ? $"{max:0.0} 格/秒" : "无样本");
		listViewItem.SubItems.Add(samples.ToString());
		if (moveSnapshot.P98 > 0.0 && samples >= 30)
		{
			double num2 = MulTol(moveSnapshot.P98);
			listViewItem.SubItems.Add($"{num2:0.0} 格/秒");
			listViewItem.SubItems.Add("可应用(P98抗污染)");
		}
		else
		{
			listViewItem.SubItems.Add("-");
			listViewItem.SubItems.Add((samples < 30) ? $"样本不足({samples}<{30})" : "无样本");
		}
		list.Items.Add(listViewItem);
	}

	private long GetMin(Dictionary<string, Gate.IntervalStat> stats, string key)
	{
		Gate.IntervalStat value;
		return stats.TryGetValue(key, out value) ? value.Min : 0;
	}

	private void AddRow(Dictionary<string, Gate.IntervalStat> stats, string name, long min, string key, string fieldName)
	{
		stats.TryGetValue(key, out var value);
		int num = value?.Count ?? 0;
		ListViewItem listViewItem = new ListViewItem(name);
		listViewItem.SubItems.Add((min > 0) ? $"{min}ms" : "无样本");
		listViewItem.SubItems.Add(num.ToString());
		if (min > 0 && num >= 30)
		{
			listViewItem.SubItems.Add($"{DivTol(min)}ms");
			listViewItem.SubItems.Add("可应用 → " + fieldName);
		}
		else
		{
			listViewItem.SubItems.Add("-");
			listViewItem.SubItems.Add((num < 30) ? $"样本不足({num}<{30})" : "无样本");
		}
		list.Items.Add(listViewItem);
	}

	private void DoApply()
	{
		Dictionary<string, Gate.IntervalStat> collectStats = gate.GetCollectStats();
		Gate.MoveSnapshot moveSnapshot = gate.GetMoveSnapshot();
		double factor = cfg.DetectFactor;
		if (factor <= 0.3)
		{
			factor = 0.3;
		}
		double castX = Math.Max(cfg.CastX, 1.0);
		int num = 0;
		List<string> list = new List<string>();
		long min = GetMin(collectStats, "attack");
		if (min > 0 && collectStats.ContainsKey("attack") && collectStats["attack"].Count >= 30)
		{
			cfg.ManualAttackInterval = (int)DivTol(min);
			num++;
		}
		else
		{
			list.Add("攻击");
		}
		num += ApplyIntervalField(collectStats, "skill", delegate(long v)
		{
			cfg.SkillInterval = (int)((double)DivTol(v) * factor);
		}, "技能", list);
		num += ApplyIntervalField(collectStats, "cast", delegate(long v)
		{
			cfg.CastInterval = (int)((double)DivTol(v) * castX * factor);
		}, "施法", list);
		num += ApplyIntervalField(collectStats, "cure", delegate(long v)
		{
			cfg.CureInterval = (int)((double)DivTol(v) * factor);
		}, "喝药", list);
		num += ApplyIntervalField(collectStats, "buy", delegate(long v)
		{
			cfg.ShopTime = (int)((double)DivTol(v) * factor);
		}, "购买", list);
		num += ApplyIntervalField(collectStats, "trade", delegate(long v)
		{
			cfg.TradeInterval = (int)((double)DivTol(v) * factor);
		}, "交易", list);
		num += ApplyIntervalField(collectStats, "chat", delegate(long v)
		{
			cfg.ChatInterval = (int)((double)DivTol(v) * factor);
		}, "聊天", list);
		num += ApplyIntervalField(collectStats, "npc", delegate(long v)
		{
			cfg.NpcTime = (int)DivTol(v);
		}, "NPC", list);
		num += ApplyIntervalField(collectStats, "merchantdlg", delegate(long v)
		{
			cfg.MerchantDlgTime = (int)DivTol(v);
		}, "面板call", list);
		if (moveSnapshot.P98 > 0.0 && moveSnapshot.Samples >= 30)
		{
			cfg.MoveSpeedLimit = MulTol(moveSnapshot.P98);
			cfg.WalkSpeedNum = (int)Math.Round(cfg.MoveSpeedLimit);
			num++;
		}
		else
		{
			list.Add("移动");
		}
		if (num == 0)
		{
			MessageBox.Show(this, "没有可应用的参数(样本不足或未采集到数据)。\r\n请让玩家正常攻击/移动一段时间后再试。", "提示");
			return;
		}
		cfg.SaveMeasuredBaseline();
		try
		{
			cfg.Save();
		}
		catch
		{
		}
		owner.ApplyLive();
		string text = $"已应用 {num} 项参数并写入 MirGate.ini。\r\n\"恢复默认配置\"以后会优先读这些实测基准。";
		if (list.Count > 0)
		{
			text = text + "\r\n\r\n跳过(样本不足): " + string.Join("、", list.ToArray());
		}
		MessageBox.Show(this, text, "应用完成");
		RefreshAll();
	}

	private int ApplyIntervalField(Dictionary<string, Gate.IntervalStat> stats, string key, Action<long> setter, string name, List<string> skipped)
	{
		long min = GetMin(stats, key);
		int num = (stats.ContainsKey(key) ? stats[key].Count : 0);
		if (min > 0 && num >= 30)
		{
			setter(min);
			return 1;
		}
		skipped.Add(name);
		return 0;
	}
}
