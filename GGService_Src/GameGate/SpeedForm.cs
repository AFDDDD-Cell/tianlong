using System;
using System.Drawing;
using System.Windows.Forms;

namespace GameGate;

public class SpeedForm : CfgForm
{
	private CheckBox atkEnChk;

	private CheckBox walkEnChk;

	private CheckBox castEnChk;

	private CheckBox burstManualChk;

	private TextBox atkBaseBox;

	private TextBox atkPerBox;

	private TextBox atkCapBox;

	private TextBox walkBaseBox;

	private TextBox walkPerBox;

	private TextBox walkCapBox;

	private TextBox castBaseBox;

	private TextBox castPerBox;

	private TextBox castCapBox;

	private TextBox burstLineBox;

	private TextBox burstStreakBox;

	private TextBox ratioBox;

	private Label monitorLbl;

	public SpeedForm(MainForm o, GateConfig c)
	{
		owner = o;
		cfg = c;
		InitForm("速度设置", 600, 360);
		GroupBox groupBox = new GroupBox();
		groupBox.Text = " 速度设置 [属性合成制] 最终ms = 全局基础 − 属性×每点, 快过封顶按封顶 ";
		groupBox.SetBounds(10, 10, 580, 275);
		base.Controls.Add(groupBox);
		atkEnChk = AddEnableRow(groupBox, "攻速", 15, 22, out atkBaseBox, out atkPerBox, out atkCapBox);
		Label value = MakeHint("基础=所有玩家起步ms; 每点=个人属性1点再快几ms; 封顶=1秒最低间隔ms(100=10刀)", 15, 48, 545, 16);
		groupBox.Controls.Add(value);
		walkEnChk = AddEnableRow(groupBox, "移速", 15, 68, out walkBaseBox, out walkPerBox, out walkCapBox);
		Label value2 = MakeHint("基础=每格起步ms; 每点=体力恢复1点再快几ms; 封顶=当前服务器最快步距ms(300)", 15, 94, 545, 16);
		groupBox.Controls.Add(value2);
		castEnChk = AddEnableRow(groupBox, "施法", 15, 114, out castBaseBox, out castPerBox, out castCapBox);
		Label value3 = MakeHint("基础=每术起步ms; 每点=魔法恢复1点再快几ms; 封顶=1秒最低间隔ms(100=10次)", 15, 140, 545, 16);
		groupBox.Controls.Add(value3);
		Label value4 = MakeLabel("爆发线:", 15, 170, 70);
		groupBox.Controls.Add(value4);
		burstManualChk = new CheckBox();
		burstManualChk.Text = "手动";
		burstManualChk.SetBounds(85, 168, 55, 22);
		burstManualChk.CheckedChanged += OnManualBurstChange;
		groupBox.Controls.Add(burstManualChk);
		burstLineBox = new TextBox();
		burstLineBox.SetBounds(140, 168, 60, 22);
		burstLineBox.TextChanged += base.OnChange;
		burstLineBox.Enabled = false;
		groupBox.Controls.Add(burstLineBox);
		Label value5 = MakeLabel("连续次数:", 210, 170, 70);
		groupBox.Controls.Add(value5);
		burstStreakBox = new TextBox();
		burstStreakBox.SetBounds(280, 168, 60, 22);
		burstStreakBox.TextChanged += base.OnChange;
		groupBox.Controls.Add(burstStreakBox);
		Label value6 = MakeLabel("检速线比例:", 350, 170, 85);
		groupBox.Controls.Add(value6);
		ratioBox = new TextBox();
		ratioBox.SetBounds(435, 168, 45, 22);
		ratioBox.TextChanged += base.OnChange;
		groupBox.Controls.Add(ratioBox);
		Label value7 = MakeLabel("%", 483, 170, 15);
		groupBox.Controls.Add(value7);
		Label value8 = MakeHint("爆发线自动=该玩家检速线再打9折; 1秒内连续N次更低→重罚 | 检速线比例默认75(越小线越短=越松, 1~100)", 15, 192, 560, 16);
		groupBox.Controls.Add(value8);
		monitorLbl = new Label();
		monitorLbl.Text = "待计算";
		monitorLbl.ForeColor = Color.Cyan;
		monitorLbl.BackColor = Color.Black;
		monitorLbl.Font = new Font("宋体", 9f);
		monitorLbl.SetBounds(15, 212, 560, 48);
		monitorLbl.TextAlign = ContentAlignment.MiddleLeft;
		groupBox.Controls.Add(monitorLbl);
		AddSaveClose(160, 305, 300);
		LoadFromCfg();
		UpdateHints();
	}

	protected override void OnSaved()
	{
		owner.BroadcastSpeedAfterSave();
	}

	private CheckBox AddEnableRow(GroupBox g, string title, int x, int y, out TextBox baseBox, out TextBox perBox, out TextBox capBox)
	{
		Label value = MakeLabel(title + ":", x, y, 45);
		g.Controls.Add(value);
		CheckBox checkBox = new CheckBox();
		checkBox.Text = "启用";
		checkBox.SetBounds(x + 45, y - 2, 55, 22);
		checkBox.CheckedChanged += base.OnChange;
		g.Controls.Add(checkBox);
		Label value2 = MakeLabel("基础ms", x + 108, y, 50);
		g.Controls.Add(value2);
		baseBox = new TextBox();
		baseBox.SetBounds(x + 158, y - 2, 55, 22);
		baseBox.TextChanged += base.OnChange;
		g.Controls.Add(baseBox);
		Label value3 = MakeLabel("每点ms", x + 225, y, 55);
		g.Controls.Add(value3);
		perBox = new TextBox();
		perBox.SetBounds(x + 280, y - 2, 55, 22);
		perBox.TextChanged += base.OnChange;
		g.Controls.Add(perBox);
		Label value4 = MakeLabel("封顶ms", x + 345, y, 55);
		g.Controls.Add(value4);
		capBox = new TextBox();
		capBox.SetBounds(x + 400, y - 2, 55, 22);
		capBox.TextChanged += base.OnChange;
		g.Controls.Add(capBox);
		return checkBox;
	}

	private void OnManualBurstChange(object sender, EventArgs e)
	{
		if (!loading)
		{
			burstLineBox.Enabled = burstManualChk.Checked;
			OnChange(sender, e);
		}
	}

	protected override void LoadFromCfg()
	{
		loading = true;
		atkEnChk.Checked = cfg.AtkX > 1.0;
		atkBaseBox.Text = cfg.AttackMs.ToString();
		atkPerBox.Text = Util.FormatMult(cfg.AtkMsPerPoint);
		atkCapBox.Text = cfg.AtkCapMs.ToString();
		walkEnChk.Checked = cfg.WalkX > 1.0;
		walkBaseBox.Text = cfg.MoveMs.ToString();
		walkPerBox.Text = Util.FormatMult(cfg.MoveMsPerPoint);
		walkCapBox.Text = cfg.MoveCapMs.ToString();
		castEnChk.Checked = cfg.CastX > 1.0;
		castBaseBox.Text = cfg.CastMs.ToString();
		castPerBox.Text = Util.FormatMult(cfg.CastMsPerPoint);
		castCapBox.Text = cfg.CastCapMs.ToString();
		burstManualChk.Checked = cfg.ManualBurstInterval > 0;
		burstLineBox.Enabled = burstManualChk.Checked;
		burstStreakBox.Text = cfg.BurstStreak.ToString();
		ratioBox.Text = cfg.DetectRatioPercent.ToString();
		loading = false;
	}

	protected override void ReadToCfg()
	{
		cfg.AtkX = (atkEnChk.Checked ? 1.5 : 1.0);
		cfg.AttackMs = Util.ParseInt(atkBaseBox.Text, 900);
		cfg.AtkMsPerPoint = Util.ParseDouble(atkPerBox.Text, 1.0);
		cfg.AtkCapMs = Util.ParseInt(atkCapBox.Text, 100);
		cfg.WalkX = (walkEnChk.Checked ? 1.5 : 1.0);
		cfg.MoveMs = Util.ParseInt(walkBaseBox.Text, 600);
		cfg.MoveMsPerPoint = Util.ParseDouble(walkPerBox.Text, 1.0);
		cfg.MoveCapMs = Util.ParseInt(walkCapBox.Text, 300);
		cfg.CastX = (castEnChk.Checked ? 1.5 : 1.0);
		cfg.CastMs = Util.ParseInt(castBaseBox.Text, 800);
		cfg.CastMsPerPoint = Util.ParseDouble(castPerBox.Text, 1.0);
		cfg.CastCapMs = Util.ParseInt(castCapBox.Text, 100);
		cfg.ManualBurstInterval = (burstManualChk.Checked ? Util.ParseInt(burstLineBox.Text, 0) : 0);
		cfg.BurstStreak = Util.ParseInt(burstStreakBox.Text, 3);
		cfg.DetectRatioPercent = Util.ParseInt(ratioBox.Text, 75);
		if (cfg.DetectRatioPercent < 1)
		{
			cfg.DetectRatioPercent = 1;
		}
		if (cfg.DetectRatioPercent > 100)
		{
			cfg.DetectRatioPercent = 100;
		}
	}

	protected override void UpdateHints()
	{
		int num = (int)(Util.ParseDouble(atkPerBox.Text, 1.0) * 100.0);
		int num2 = Math.Max(Util.ParseInt(atkCapBox.Text, 100), Util.ParseInt(atkBaseBox.Text, 600) - num);
		int num3 = (int)(Util.ParseDouble(castPerBox.Text, 1.0) * 100.0);
		int num4 = Math.Max(Util.ParseInt(castCapBox.Text, 100), Util.ParseInt(castBaseBox.Text, 600) - num3);
		int num5 = (int)(Util.ParseDouble(walkPerBox.Text, 1.0) * 100.0);
		int num6 = Math.Max(Util.ParseInt(walkCapBox.Text, 300), Util.ParseInt(walkBaseBox.Text, 600) - num5);
		int num7 = Util.ParseInt(ratioBox.Text, 75);
		if (num7 < 1)
		{
			num7 = 1;
		}
		if (num7 > 100)
		{
			num7 = 100;
		}
		long num8 = Math.Max(20, num2 * num7 / 100);
		long num9 = Math.Max(20, num4 * num7 / 100);
		long num10 = ((burstManualChk.Checked && cfg.ManualBurstInterval > 0) ? cfg.ManualBurstInterval : (num8 * 9 / 10));
		if (num10 < 20)
		{
			num10 = 20L;
		}
		monitorLbl.Text = string.Format("预览(按100点属性) \n攻速[{1}] 最终≈{0}ms({2:0.0}刀/s) 检速线{3}ms\n施法[{5}] 最终≈{4}ms({6:0.0}术/s) 检速线{7}ms\n移速[{9}] 最终≈{8}ms/格\n爆发线{10}ms(连续{11}次) 检速线比例{12}%", num2, atkEnChk.Checked ? "开" : "关", 1000.0 / (double)Math.Max(1, num2), num8, num4, castEnChk.Checked ? "开" : "关", 1000.0 / (double)Math.Max(1, num4), num9, num6, walkEnChk.Checked ? "开" : "关", num10, cfg.BurstStreak, num7);
	}
}
