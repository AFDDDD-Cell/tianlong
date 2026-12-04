using System;
using System.Globalization;
using System.Windows.Forms;

namespace GameGate;

public class ProtectionForm : CfgForm
{
	private CheckBox guardChk;

	private CheckBox captureChk;

	private CheckBox snapChk;

	private NumericUpDown maxSize;

	private TextBox moveSpeedBox;

	public ProtectionForm(MainForm o, GateConfig c)
	{
		owner = o;
		cfg = c;
		InitForm("防护", 480, 200);
		GroupBox groupBox = new GroupBox();
		groupBox.Text = " 防护 ";
		groupBox.SetBounds(10, 10, 460, 130);
		base.Controls.Add(groupBox);
		guardChk = new CheckBox();
		guardChk.Text = "启用属性加速";
		guardChk.SetBounds(15, 22, 140, 22);
		guardChk.CheckedChanged += base.OnChange;
		groupBox.Controls.Add(guardChk);
		captureChk = new CheckBox();
		captureChk.Text = "全量抓包(平时别开)";
		captureChk.SetBounds(180, 22, 150, 22);
		captureChk.CheckedChanged += base.OnChange;
		groupBox.Controls.Add(captureChk);
		snapChk = new CheckBox();
		snapChk.Text = "违规快照";
		snapChk.SetBounds(335, 22, 110, 22);
		snapChk.CheckedChanged += base.OnChange;
		groupBox.Controls.Add(snapChk);
		Label value = MakeHint("开=违规时自动归档前后封包; 关=抓包管线零开销", 15, 112, 430);
		groupBox.Controls.Add(value);
		Label value2 = MakeLabel("最大封包大小:", 15, 52, 130);
		groupBox.Controls.Add(value2);
		maxSize = new NumericUpDown();
		maxSize.SetBounds(145, 50, 90, 22);
		maxSize.Minimum = 0m;
		maxSize.Maximum = 65535m;
		maxSize.ValueChanged += base.OnChange;
		groupBox.Controls.Add(maxSize);
		Label value3 = MakeHint("0=不限制; 单帧body超过即丢", 250, 52, 200);
		groupBox.Controls.Add(value3);
		Label value4 = MakeLabel("移动速度上限(格/秒):", 15, 82, 130);
		groupBox.Controls.Add(value4);
		moveSpeedBox = new TextBox();
		moveSpeedBox.SetBounds(145, 80, 70, 22);
		moveSpeedBox.TextChanged += base.OnChange;
		groupBox.Controls.Add(moveSpeedBox);
		Label value5 = MakeHint("连续超速约1秒才封, 忽略起步尖峰; 越大越宽松", 225, 82, 220);
		groupBox.Controls.Add(value5);
		AddSaveClose(110, 220, 145);
		LoadFromCfg();
	}

	protected override void LoadFromCfg()
	{
		loading = true;
		guardChk.Checked = cfg.SpeedGuard;
		captureChk.Checked = owner.CaptureEnabled;
		snapChk.Checked = cfg.CapMode != "off";
		maxSize.Value = owner.MaxPacketSizeValue;
		moveSpeedBox.Text = cfg.MoveSpeedLimit.ToString(CultureInfo.InvariantCulture);
		loading = false;
	}

	protected override void ReadToCfg()
	{
		cfg.SpeedGuard = guardChk.Checked;
		owner.CaptureEnabled = captureChk.Checked;
		cfg.CapMode = (snapChk.Checked ? "violation" : "off");
		owner.MaxPacketSizeValue = (int)maxSize.Value;
		cfg.MoveSpeedLimit = Util.ParseDouble(moveSpeedBox.Text, 50.0);
		cfg.WalkSpeedNum = (int)Math.Round(cfg.MoveSpeedLimit);
	}
}
