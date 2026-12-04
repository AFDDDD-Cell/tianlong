using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace GameGate;

public class MainForm : Form
{
	private GateConfig cfg;

	private Gate gate;

	private RichTextBox logBox;

	private Label lblPort;

	private Label lblExpiry;

	private CheckBox chkAutoStart;

	private bool isRunning = false;

	private bool updatingChk = false;

	private ConcurrentQueue<string> logQueue = new ConcurrentQueue<string>();

	private System.Windows.Forms.Timer uiTimer;

	private int dragX;

	private int dragY;

	public int MaxPacketSizeValue = 0;

	public bool CaptureEnabled = false;

	private Dictionary<string, Form> popups = new Dictionary<string, Form>();

	public void BroadcastSpeedAfterSave()
	{
		if (gate != null)
		{
			gate.BroadcastSpeedAfterSave();
		}
	}

	public MainForm()
	{
		cfg = new GateConfig(Path.Combine(Util.AppDir(), "MirGate.ini"));
		cfg.Load();
		BuildUi();
		uiTimer = new System.Windows.Forms.Timer();
		uiTimer.Interval = 100;
		uiTimer.Tick += OnTimer;
		uiTimer.Start();
		AddLog("欢迎使用战神引擎·天龙网关");
		AddLog("已加载配置: " + cfg.IniPath);
		NativeApi.SetWindowTextW(base.Handle, "战神引擎-GameGate");
		if (chkAutoStart.Checked)
		{
			StartGate();
		}
		base.FormClosed += delegate
		{
			try
			{
				ExitForReal();
			}
			catch
			{
			}
		};
	}

	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);
		NativeApi.SetWindowTextW(base.Handle, "战神引擎-GameGate");
	}

	private void BuildUi()
	{
		base.FormBorderStyle = FormBorderStyle.None;
		base.ClientSize = new Size(589, 513);
		base.StartPosition = FormStartPosition.CenterScreen;
		DoubleBuffered = true;
		Image image = Util.LoadImage("bg.png");
		if (image != null)
		{
			BackgroundImage = image;
			BackgroundImageLayout = ImageLayout.None;
		}
		else
		{
			BackColor = Color.Black;
		}
		Panel panel = new Panel();
		panel.SetBounds(0, 32, 10, 481);
		panel.BackColor = Color.FromArgb(102, 202, 234);
		base.Controls.Add(panel);
		Panel panel2 = new Panel();
		panel2.SetBounds(579, 32, 10, 481);
		panel2.BackColor = Color.FromArgb(102, 202, 234);
		base.Controls.Add(panel2);
		Panel panel3 = new Panel();
		panel3.SetBounds(0, 503, 589, 10);
		panel3.BackColor = Color.FromArgb(102, 202, 234);
		base.Controls.Add(panel3);
		Panel panel4 = new Panel();
		panel4.SetBounds(0, 0, 589, 32);
		panel4.BackColor = Color.FromArgb(102, 202, 234);
		panel4.MouseDown += TitleBar_MouseDown;
		panel4.MouseMove += TitleBar_MouseMove;
		base.Controls.Add(panel4);
		panel4.BringToFront();
		Label label = new Label();
		label.Text = "战神引擎-GameGate Ver" + Assembly.GetExecutingAssembly().GetName().Version.ToString();
		label.ForeColor = Color.Black;
		label.Font = new Font("宋体", 12f, FontStyle.Bold);
		label.BackColor = Color.FromArgb(102, 202, 234);
		label.SetBounds(0, 5, 589, 24);
		label.TextAlign = ContentAlignment.MiddleCenter;
		label.MouseDown += TitleBar_MouseDown;
		label.MouseMove += TitleBar_MouseMove;
		panel4.Controls.Add(label);
		Image image2 = Util.LoadImage("icon.png");
		if (image2 != null)
		{
			PictureBox pictureBox = new PictureBox();
			pictureBox.Image = image2;
			pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
			pictureBox.SetBounds(5, 4, 24, 24);
			pictureBox.BackColor = Color.FromArgb(102, 202, 234);
			pictureBox.MouseDown += TitleBar_MouseDown;
			pictureBox.MouseMove += TitleBar_MouseMove;
			base.Controls.Add(pictureBox);
			pictureBox.BringToFront();
		}
		Button button = new Button();
		button.Text = "—";
		button.SetBounds(457, 4, 40, 24);
		button.FlatStyle = FlatStyle.Flat;
		button.FlatAppearance.BorderSize = 1;
		button.FlatAppearance.BorderColor = Color.FromArgb(150, 150, 150);
		button.ForeColor = Color.Black;
		button.BackColor = Color.FromArgb(102, 202, 234);
		button.Font = new Font("宋体", 9f, FontStyle.Bold);
		button.Click += delegate
		{
			base.WindowState = FormWindowState.Minimized;
		};
		base.Controls.Add(button);
		Button button2 = new Button();
		button2.Text = "□";
		button2.SetBounds(501, 4, 40, 24);
		button2.FlatStyle = FlatStyle.Flat;
		button2.FlatAppearance.BorderSize = 1;
		button2.FlatAppearance.BorderColor = Color.FromArgb(150, 150, 150);
		button2.ForeColor = Color.Black;
		button2.BackColor = Color.FromArgb(102, 202, 234);
		button2.Font = new Font("宋体", 9f, FontStyle.Bold);
		button2.Enabled = false;
		button2.Click += delegate
		{
			if (base.WindowState == FormWindowState.Normal)
			{
				base.MaximizedBounds = Screen.FromHandle(base.Handle).WorkingArea;
				base.WindowState = FormWindowState.Maximized;
			}
			else
			{
				base.WindowState = FormWindowState.Normal;
			}
		};
		base.Controls.Add(button2);
		Button button3 = new Button();
		button3.Text = "×";
		button3.SetBounds(545, 4, 40, 24);
		button3.FlatStyle = FlatStyle.Flat;
		button3.FlatAppearance.BorderSize = 1;
		button3.FlatAppearance.BorderColor = Color.FromArgb(150, 150, 150);
		button3.ForeColor = Color.White;
		button3.BackColor = Color.FromArgb(200, 92, 80);
		button3.Font = new Font("宋体", 10f, FontStyle.Bold);
		button3.Click += delegate
		{
			ShutdownAndExit();
		};
		base.Controls.Add(button3);
		button.BringToFront();
		button2.BringToFront();
		button3.BringToFront();
		logBox = new RichTextBox();
		logBox.SetBounds(82, 70, 423, 288);
		logBox.BackColor = Color.Black;
		logBox.ForeColor = Color.Lime;
		logBox.ReadOnly = true;
		logBox.ScrollBars = RichTextBoxScrollBars.Vertical;
		logBox.BorderStyle = BorderStyle.None;
		logBox.Font = new Font("宋体", 9f);
		logBox.DetectUrls = false;
		base.Controls.Add(logBox);
		base.Controls.Add(MakeSettingButton("网络设置", 84, 364, delegate
		{
			TogglePopup("network", () => new NetworkForm(this, cfg));
		}));
		base.Controls.Add(MakeSettingButton("速度设置", 155, 364, delegate
		{
			TogglePopup("speed", () => new SpeedForm(this, cfg));
		}));
		base.Controls.Add(MakeSettingButton("防护设置", 226, 364, delegate
		{
			TogglePopup("protection", () => new ProtectionForm(this, cfg));
		}));
		base.Controls.Add(MakeSettingButton("超速检测", 297, 364, delegate
		{
			TogglePopup("detect", () => new DetectForm(this, cfg));
		}));
		base.Controls.Add(MakeSettingButton("封堵参数", 368, 364, delegate
		{
			TogglePopup("hardening", () => new HardeningForm(this, cfg));
		}));
		base.Controls.Add(MakeSettingButton("IP封禁", 439, 364, delegate
		{
			BtnIpBan_Click(null, EventArgs.Empty);
		}));
		base.Controls.Add(MakeSettingButton("日志设置", 118, 395, delegate
		{
			TogglePopup("logcat", () => new LogSettingsForm(gate, cfg));
		}));
		base.Controls.Add(MakeSettingButton("在线玩家", 190, 395, delegate
		{
			BtnPlayers_Click(null, EventArgs.Empty);
		}));
		base.Controls.Add(MakeSettingButton("默认配置", 262, 395, delegate
		{
			BtnDefaultConfig_Click(null, EventArgs.Empty);
		}));
		Button value = MakeSettingButton("配置获取", 334, 395, delegate
		{
			BtnCalibrate_Click(null, EventArgs.Empty);
		});
		base.Controls.Add(value);
		lblPort = new Label();
		lblPort.Text = "端口: 7100    连接数: 0    状态: 已停止";
		lblPort.ForeColor = Color.White;
		lblPort.BackColor = Color.Transparent;
		lblPort.AutoSize = true;
		lblPort.Font = new Font("宋体", 9f);
		lblPort.SetBounds(84, 446, 300, 18);
		base.Controls.Add(lblPort);
		chkAutoStart = new CheckBox();
		chkAutoStart.Text = "自动启动";
		chkAutoStart.Checked = true;
		chkAutoStart.ForeColor = Color.White;
		chkAutoStart.BackColor = Color.Transparent;
		chkAutoStart.Font = new Font("宋体", 9f);
		chkAutoStart.SetBounds(360, 443, 100, 24);
		chkAutoStart.CheckedChanged += delegate
		{
			if (!updatingChk)
			{
				if (chkAutoStart.Checked)
				{
					if (gate == null || !gate.Running)
					{
						StartGate();
					}
				}
				else
				{
					StopGate();
				}
			}
		};
		base.Controls.Add(chkAutoStart);
		lblExpiry = new Label();
		lblExpiry.Text = "到期时间：2099年12月30日";
		lblExpiry.ForeColor = Color.Lime;
		lblExpiry.BackColor = Color.Transparent;
		lblExpiry.AutoSize = true;
		lblExpiry.Font = new Font("宋体", 10f);
		lblExpiry.SetBounds(20, 484, 300, 20);
		base.Controls.Add(lblExpiry);
		Image image3 = Util.LoadImage("logo.png");
		if (image3 != null)
		{
			PictureBox pictureBox2 = new PictureBox();
			pictureBox2.Image = image3;
			pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;
			pictureBox2.BackColor = Color.Black;
			pictureBox2.SetBounds(406, 460, 163, 40);
			base.Controls.Add(pictureBox2);
		}
	}

	private void TitleBar_MouseDown(object sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left)
		{
			dragX = e.X;
			dragY = e.Y;
		}
	}

	private void TitleBar_MouseMove(object sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left)
		{
			base.Location = new Point(base.Left + e.X - dragX, base.Top + e.Y - dragY);
		}
	}

	public void AddLog(string msg)
	{
		logQueue.Enqueue(msg);
	}

	private void OnTimer(object sender, EventArgs e)
	{
		int num = 0;
		int num2 = 0;
		StringBuilder stringBuilder = new StringBuilder();
		string result;
		while (logQueue.TryDequeue(out result))
		{
			if (num >= 300)
			{
				num2++;
				continue;
			}
			stringBuilder.Append(DateTime.Now.ToString("HH:mm:ss")).Append("  ").Append(result)
				.Append('\n');
			num++;
		}
		if (num > 0)
		{
			if (num2 > 0)
			{
				stringBuilder.Append(DateTime.Now.ToString("HH:mm:ss")).Append("  ...另有 ").Append(num2)
					.Append(" 条日志因刷屏被折叠\n");
			}
			logBox.AppendText(stringBuilder.ToString());
			if (logBox.TextLength > 200000)
			{
				logBox.SelectionStart = 0;
				logBox.SelectionLength = logBox.TextLength - 100000;
				logBox.SelectedText = "";
			}
			logBox.SelectionStart = logBox.TextLength;
			logBox.ScrollToCaret();
		}
		int num3 = ((gate != null && gate.Running) ? gate.SessionCount : 0);
		lblPort.Text = string.Format("端口: {0}    连接数: {1}    状态: {2}", cfg.GatePort, num3, isRunning ? "运行中" : "已停止");
	}

	private void SetRunning(bool run)
	{
		isRunning = run;
		updatingChk = true;
		if (chkAutoStart != null)
		{
			chkAutoStart.Checked = run;
		}
		updatingChk = false;
		int num = ((gate != null && gate.Running) ? gate.SessionCount : 0);
		lblPort.Text = string.Format("端口: {0}    连接数: {1}    状态: {2}", cfg.GatePort, num, run ? "运行中" : "已停止");
	}

	public void ApplyLive()
	{
		if (gate != null)
		{
			gate.speedGuardOn = cfg.SpeedGuard;
			gate.maxPacketSize = MaxPacketSizeValue;
			gate.speedDetectOn = cfg.SpeedDetect;
			gate.cureCheck = cfg.CureCheck;
			gate.detectFactor = cfg.DetectFactor;
			gate.banThreshold = cfg.BanThreshold;
			gate.banMinutes = cfg.BanMinutes;
			gate.moveSpeedLimit = cfg.MoveSpeedLimit;
			gate.manualAttackInterval = cfg.ManualAttackInterval;
			gate.manualMoveSpeed = cfg.ManualMoveSpeed;
			gate.manualCastInterval = cfg.ManualCastInterval;
			gate.manualBurstInterval = cfg.ManualBurstInterval;
			gate.burstStreak = cfg.BurstStreak;
			gate.violationWindowMs = cfg.ViolationWindowMs;
			gate.kickMsg = cfg.KickMsg;
			gate.maxFrameBody = cfg.MaxFrameBody;
			gate.maxAttackBodyLen = cfg.MaxAttackBodyLen;
			gate.maxAttackCmdsPerFrame = cfg.MaxAttackCmdsPerFrame;
			gate.maxAttacksPerSec = cfg.MaxAttacksPerSec;
			gate.npcTime = cfg.NpcTime;
			gate.merchantDlgTime = cfg.MerchantDlgTime;
			gate.queryBagInterval = cfg.QueryBagInterval;
			gate.pileUpInterval = cfg.PileUpInterval;
			gate.newMailInterval = cfg.NewMailInterval;
			gate.timeout0Ms = cfg.Timeout0;
			gate.timeout1Ms = cfg.Timeout1;
			gate.ApplyTimeout1ToLive();
			gate.shopTime = cfg.ShopTime;
			gate.tradeInterval = cfg.TradeInterval;
			gate.chatInterval = cfg.ChatInterval;
			gate.ccThreshold = cfg.CcThreshold;
			gate.ccWindowSec = cfg.CcWindowSec;
			gate.attackPosCheck = cfg.AttackPosCheck;
			gate.attackPosTolerance = cfg.AttackPosTolerance;
			gate.teleportGraceSec = cfg.TeleportGraceSec;
			gate.teleportBanStreak = cfg.TeleportBanStreak;
			gate.teleportStreakWindowSec = cfg.TeleportStreakWindowSec;
			gate.persistentSuspicion = cfg.PersistentSuspicion;
			gate.suspicionBanAt = cfg.SuspicionBanAt;
			gate.suspicionDecaySec = cfg.SuspicionDecaySec;
			gate.maxRbufBytes = cfg.MaxRbufBytes;
			gate.maxConnPerIp = cfg.MaxConnPerIp;
			gate.maxPktPerSec = cfg.MaxPktPerSec;
			gate.maxBytesPerSec = cfg.MaxBytesPerSec;
			gate.suspiciousCapture = cfg.SuspiciousCapture;
			gate.progressiveLimit = cfg.ProgressiveLimit;
			gate.strictSeqCheck = cfg.StrictSeqCheck;
			gate.collectEnabled = cfg.AutoCollect;
			gate.autoBanAbnormal = cfg.AutoBanAbnormal;
			gate.autoBanDim = ((cfg.AutoBanDim == null) ? "ip" : cfg.AutoBanDim.Trim().ToLowerInvariant());
			if (gate.autoBanDim != "char")
			{
				gate.autoBanDim = "ip";
			}
			gate.chatCheck = cfg.ChatCheck;
			gate.standOffEnabled = cfg.StandOff;
			gate.standOffSafeZone = cfg.StandOffSafeZone;
			gate.standOffMinLevel = cfg.StandOffMinLevel;
			gate.SyncWhitelist(cfg);
			gate.capMode = ((cfg.CapMode == null) ? "violation" : cfg.CapMode.Trim().ToLowerInvariant());
			if (gate.capMode != "violation" && gate.capMode != "all" && gate.capMode != "off")
			{
				gate.capMode = "violation";
			}
			if (gate.captureEnabled != CaptureEnabled)
			{
				gate.SetCapture(CaptureEnabled);
			}
		}
	}

	public void StartGate()
	{
		if (gate != null && gate.Running)
		{
			return;
		}
		gate = new Gate(cfg, AddLog);
		gate.warnCb = delegate(string wtype, string wmsg)
		{
			try
			{
				BeginInvoke((MethodInvoker)delegate
				{
					MessageBox.Show(this, wmsg, "严重事件告警 [" + wtype + "]", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
				});
			}
			catch
			{
			}
		};
		gate.maxPacketSize = MaxPacketSizeValue;
		gate.speedGuardOn = cfg.SpeedGuard;
		gate.speedDetectOn = cfg.SpeedDetect;
		gate.cureCheck = cfg.CureCheck;
		gate.detectFactor = cfg.DetectFactor;
		gate.banThreshold = cfg.BanThreshold;
		gate.banMinutes = cfg.BanMinutes;
		gate.moveSpeedLimit = cfg.MoveSpeedLimit;
		gate.manualAttackInterval = cfg.ManualAttackInterval;
		gate.manualMoveSpeed = cfg.ManualMoveSpeed;
		gate.manualCastInterval = cfg.ManualCastInterval;
		gate.manualBurstInterval = cfg.ManualBurstInterval;
		gate.burstStreak = cfg.BurstStreak;
		gate.collectEnabled = cfg.AutoCollect;
		gate.autoBanAbnormal = cfg.AutoBanAbnormal;
		gate.SetCapture(CaptureEnabled);
		gate.ApplyLogCat(cfg.LogShow, cfg.LogSave, cfg.LogKeepDays, cfg.LogMaxFileMB);
		Thread thread = new Thread((ThreadStart)delegate
		{
			bool ok = gate.Start();
			if (base.IsHandleCreated)
			{
				BeginInvoke((Action)delegate
				{
					if (ok)
					{
						SetRunning(run: true);
					}
					else
					{
						SetRunning(run: false);
					}
				});
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	public void StopGate()
	{
		if (gate != null)
		{
			gate.Stop();
		}
		SetRunning(run: false);
	}

	private void StartExitWatchdog()
	{
		Thread thread = new Thread((ThreadStart)delegate
		{
			Thread.Sleep(3000);
			try
			{
				Process.GetCurrentProcess().Kill();
			}
			catch
			{
			}
		});
		thread.IsBackground = true;
		thread.Start();
	}

	private void ExitForReal()
	{
		StartExitWatchdog();
		Environment.Exit(0);
	}

	public void ShutdownAndExit()
	{
		StartExitWatchdog();
		try
		{
			StopGate();
		}
		catch
		{
		}
		Environment.Exit(0);
	}

	public void RestartGate()
	{
		StopGate();
		StartGate();
	}

	private void BtnPlayers_Click(object sender, EventArgs e)
	{
		if (!IsPopupOpen("players") && (gate == null || !gate.Running))
		{
			MessageBox.Show(this, "网关未启动", "提示");
			return;
		}
		TogglePopup("players", () => new PlayerListForm(this, gate, cfg));
	}

	private void BtnCalibrate_Click(object sender, EventArgs e)
	{
		if (!IsPopupOpen("calibrate") && (gate == null || !gate.Running))
		{
			MessageBox.Show(this, "网关未启动", "提示");
			return;
		}
		TogglePopup("calibrate", () => new CalibrateForm(this, gate, cfg));
	}

	private void BtnDefaultConfig_Click(object sender, EventArgs e)
	{
		if (MessageBox.Show(this, "确定恢复默认配置?\r\n(有实测基准时优先读基准, 否则读出厂默认; 网络地址不变)", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
		{
			cfg.ResetToDefaults();
			try
			{
				cfg.Save();
			}
			catch
			{
			}
			ApplyLive();
			AddLog("已恢复默认配置(有实测基准优先读基准, 否则出厂默认), 网络地址未变");
		}
	}

	private void BtnChat_Click(object sender, EventArgs e)
	{
		AddLog("聊天监控: 占位功能, 未接入");
	}

	private void BtnBanList_Click(object sender, EventArgs e)
	{
		if (!IsPopupOpen("ipban") && (gate == null || !gate.Running))
		{
			MessageBox.Show(this, "网关未启动", "提示");
			return;
		}
		TogglePopup("ipban", () => new IPBanForm(gate));
	}

	private void BtnM2_Click(object sender, EventArgs e)
	{
		AddLog("M2监控: 占位功能, 未接入");
	}

	private void BtnIpBan_Click(object sender, EventArgs e)
	{
		if (!IsPopupOpen("ipban") && (gate == null || !gate.Running))
		{
			MessageBox.Show(this, "网关未启动", "提示");
			return;
		}
		TogglePopup("ipban", () => new IPBanForm(gate));
	}

	private void BtnNetwork_Click(object sender, EventArgs e)
	{
		TogglePopup("network", () => new NetworkForm(this, cfg));
	}

	public bool IsPopupOpen(string key)
	{
		Form value;
		return popups.TryGetValue(key, out value) && value != null && !value.IsDisposed;
	}

	public void TogglePopup(string key, Func<Form> factory)
	{
		Form value = null;
		if (popups.TryGetValue(key, out value) && value != null && !value.IsDisposed)
		{
			try
			{
				value.Close();
			}
			catch
			{
			}
			popups[key] = null;
			return;
		}
		value = factory();
		if (value == null)
		{
			return;
		}
		popups[key] = value;
		Form created = value;
		value.Owner = null;
		value.FormClosed += delegate
		{
			if (popups.TryGetValue(key, out var value2) && object.ReferenceEquals(value2, created))
			{
				popups[key] = null;
			}
		};
		value.Show();
	}

	private Button MakeSettingButton(string text, int x, int y, EventHandler onClick)
	{
		Button button = new Button();
		button.Text = text;
		button.SetBounds(x, y, 64, 24);
		button.FlatStyle = FlatStyle.Flat;
		button.FlatAppearance.BorderSize = 1;
		button.FlatAppearance.BorderColor = Color.FromArgb(160, 160, 160);
		button.BackColor = Color.FromArgb(240, 240, 240);
		button.UseVisualStyleBackColor = false;
		button.ForeColor = Color.Black;
		button.Padding = new Padding(0);
		button.Font = new Font("宋体", 9f);
		button.Click += onClick;
		return button;
	}
}
