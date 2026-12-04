using System.Windows.Forms;

namespace GameGate;

public class HardeningForm : CfgForm
{
	private TextBox maxFrameBox;

	private TextBox maxAttackLenBox;

	private TextBox maxAttackCmdsBox;

	private TextBox maxAttacksSecBox;

	private TextBox timeout0Box;

	private TextBox timeout1Box;

	private TextBox maxRbufBox;

	private TextBox maxConnIpBox;

	private TextBox violationWindowBox;

	private TextBox maxPktSecBox;

	private TextBox maxBytesSecBox;

	private TextBox ccBox;

	private TextBox ccWinBox;

	private CheckBox suspiciousChk;

	private CheckBox progressiveChk;

	private CheckBox strictSeqChk;

	private CheckBox attackPosChk;

	private CheckBox persistentChk;

	private TextBox attackPosTolBox;

	private TextBox teleportGraceBox;

	private TextBox teleportStreakBox;

	private TextBox teleportWindowBox;

	private TextBox suspicionBanAtBox;

	private TextBox suspicionDecayBox;

	private TextBox skillDropWindowBox;

	public HardeningForm(MainForm o, GateConfig c)
	{
		owner = o;
		cfg = c;
		InitForm("网关封堵/连接加固", 600, 350);
		TabControl tabControl = MakeTabs(275);
		TabPage tabPage = new TabPage("封包");
		tabControl.TabPages.Add(tabPage);
		Label value = MakeLabel("单帧上限:", 15, 15, 130);
		tabPage.Controls.Add(value);
		maxFrameBox = new TextBox();
		maxFrameBox.SetBounds(150, 13, 70, 22);
		maxFrameBox.TextChanged += base.OnChange;
		tabPage.Controls.Add(maxFrameBox);
		Label value2 = MakeHint("单帧body硬上限, 超过丢并记违规(权重5)", 230, 15, 320);
		tabPage.Controls.Add(value2);
		Label value3 = MakeLabel("攻击帧长:", 15, 50, 130);
		tabPage.Controls.Add(value3);
		maxAttackLenBox = new TextBox();
		maxAttackLenBox.SetBounds(150, 48, 70, 22);
		maxAttackLenBox.TextChanged += base.OnChange;
		tabPage.Controls.Add(maxAttackLenBox);
		Label value4 = MakeHint("攻击/技能帧合理长度, 超过视为塞包", 230, 50, 300);
		tabPage.Controls.Add(value4);
		Label value5 = MakeLabel("单帧攻击指令:", 15, 85, 130);
		tabPage.Controls.Add(value5);
		maxAttackCmdsBox = new TextBox();
		maxAttackCmdsBox.SetBounds(150, 83, 70, 22);
		maxAttackCmdsBox.TextChanged += base.OnChange;
		tabPage.Controls.Add(maxAttackCmdsBox);
		Label value6 = MakeHint("单帧内允许的攻击指令数, 超过=塞包封", 230, 85, 300);
		tabPage.Controls.Add(value6);
		Label value7 = MakeLabel("每秒攻击:", 15, 120, 130);
		tabPage.Controls.Add(value7);
		maxAttacksSecBox = new TextBox();
		maxAttacksSecBox.SetBounds(150, 118, 70, 22);
		maxAttacksSecBox.TextChanged += base.OnChange;
		tabPage.Controls.Add(maxAttacksSecBox);
		Label value8 = MakeHint("每秒攻击指令令牌桶, 超过记违规", 230, 120, 300);
		tabPage.Controls.Add(value8);
		TabPage tabPage2 = new TabPage("连接");
		tabControl.TabPages.Add(tabPage2);
		Label value9 = MakeLabel("半包超时ms:", 15, 15, 130);
		tabPage2.Controls.Add(value9);
		timeout0Box = new TextBox();
		timeout0Box.SetBounds(150, 13, 70, 22);
		timeout0Box.TextChanged += base.OnChange;
		tabPage2.Controls.Add(timeout0Box);
		Label value10 = MakeHint("不完整帧多久没收齐即断开", 230, 15, 260);
		tabPage2.Controls.Add(value10);
		Label value11 = MakeLabel("无数据超时ms:", 15, 50, 130);
		tabPage2.Controls.Add(value11);
		timeout1Box = new TextBox();
		timeout1Box.SetBounds(150, 48, 70, 22);
		timeout1Box.TextChanged += base.OnChange;
		tabPage2.Controls.Add(timeout1Box);
		Label value12 = MakeHint("连接多久无数据即断开 (-1=不断开)", 230, 50, 300);
		tabPage2.Controls.Add(value12);
		Label value13 = MakeLabel("单IP连接数:", 15, 85, 130);
		tabPage2.Controls.Add(value13);
		maxConnIpBox = new TextBox();
		maxConnIpBox.SetBounds(150, 83, 70, 22);
		maxConnIpBox.TextChanged += base.OnChange;
		tabPage2.Controls.Add(maxConnIpBox);
		Label value14 = MakeHint("0=不限制; 超过拒绝连接", 230, 85, 260);
		tabPage2.Controls.Add(value14);
		Label value15 = MakeLabel("缓冲上限KB:", 15, 120, 130);
		tabPage2.Controls.Add(value15);
		maxRbufBox = new TextBox();
		maxRbufBox.SetBounds(150, 118, 70, 22);
		maxRbufBox.TextChanged += base.OnChange;
		tabPage2.Controls.Add(maxRbufBox);
		Label value16 = MakeHint("单连接接收缓冲上限, 超过断开", 230, 120, 260);
		tabPage2.Controls.Add(value16);
		TabPage tabPage3 = new TabPage("限流");
		tabControl.TabPages.Add(tabPage3);
		Label value17 = MakeLabel("违规窗口ms:", 15, 15, 130);
		tabPage3.Controls.Add(value17);
		violationWindowBox = new TextBox();
		violationWindowBox.SetBounds(150, 13, 70, 22);
		violationWindowBox.TextChanged += base.OnChange;
		tabPage3.Controls.Add(violationWindowBox);
		Label value18 = MakeHint("违规累计的时间窗口, 窗口内达次数即封", 230, 15, 300);
		tabPage3.Controls.Add(value18);
		Label value19 = MakeLabel("包/秒:", 15, 50, 130);
		tabPage3.Controls.Add(value19);
		maxPktSecBox = new TextBox();
		maxPktSecBox.SetBounds(150, 48, 70, 22);
		maxPktSecBox.TextChanged += base.OnChange;
		tabPage3.Controls.Add(maxPktSecBox);
		Label value20 = MakeHint("0=不限制; 超过断开不封", 230, 50, 260);
		tabPage3.Controls.Add(value20);
		Label value21 = MakeLabel("字节/秒:", 15, 85, 130);
		tabPage3.Controls.Add(value21);
		maxBytesSecBox = new TextBox();
		maxBytesSecBox.SetBounds(150, 83, 70, 22);
		maxBytesSecBox.TextChanged += base.OnChange;
		tabPage3.Controls.Add(maxBytesSecBox);
		Label value22 = MakeHint("0=不限制; 超过断开不封", 230, 85, 260);
		tabPage3.Controls.Add(value22);
		TabPage tabPage4 = new TabPage("CC/检查");
		tabControl.TabPages.Add(tabPage4);
		Label value23 = MakeLabel("CC连接阈值:", 15, 15, 130);
		tabPage4.Controls.Add(value23);
		ccBox = new TextBox();
		ccBox.SetBounds(150, 13, 70, 22);
		ccBox.TextChanged += base.OnChange;
		tabPage4.Controls.Add(ccBox);
		Label value24 = MakeHint("同IP短时间高频建连超过即封", 230, 15, 260);
		tabPage4.Controls.Add(value24);
		Label value25 = MakeLabel("CC窗口(秒):", 15, 50, 130);
		tabPage4.Controls.Add(value25);
		ccWinBox = new TextBox();
		ccWinBox.SetBounds(150, 48, 70, 22);
		ccWinBox.TextChanged += base.OnChange;
		tabPage4.Controls.Add(ccWinBox);
		Label value26 = MakeHint("CC统计时间窗口", 230, 50, 260);
		tabPage4.Controls.Add(value26);
		suspiciousChk = new CheckBox();
		suspiciousChk.Text = "可疑包抓包";
		suspiciousChk.SetBounds(15, 85, 110, 22);
		suspiciousChk.CheckedChanged += base.OnChange;
		tabPage4.Controls.Add(suspiciousChk);
		Label value27 = MakeHint("违规时自动抓取前后封包快照(非常驻录像)", 130, 85, 220);
		tabPage4.Controls.Add(value27);
		progressiveChk = new CheckBox();
		progressiveChk.Text = "渐进限速";
		progressiveChk.SetBounds(15, 112, 90, 22);
		progressiveChk.CheckedChanged += base.OnChange;
		tabPage4.Controls.Add(progressiveChk);
		Label value28 = MakeHint("先限速丢帧再拉黑", 110, 112, 220);
		tabPage4.Controls.Add(value28);
		strictSeqChk = new CheckBox();
		strictSeqChk.Text = "序列校验";
		strictSeqChk.SetBounds(15, 139, 90, 22);
		strictSeqChk.CheckedChanged += base.OnChange;
		tabPage4.Controls.Add(strictSeqChk);
		Label value29 = MakeHint("防封包重放/乱序伪造", 110, 139, 220);
		tabPage4.Controls.Add(value29);
		TabPage tabPage5 = new TabPage("高级");
		tabControl.TabPages.Add(tabPage5);
		attackPosChk = new CheckBox();
		attackPosChk.Text = "攻击位置校验";
		attackPosChk.SetBounds(15, 15, 110, 22);
		attackPosChk.CheckedChanged += base.OnChange;
		tabPage5.Controls.Add(attackPosChk);
		Label value30 = MakeHint("攻击坐标与最近移动坐标偏差超容差→判隔空攻击", 130, 15, 400);
		tabPage5.Controls.Add(value30);
		Label value31 = MakeLabel("攻击坐标容差(格):", 15, 45, 130);
		tabPage5.Controls.Add(value31);
		attackPosTolBox = new TextBox();
		attackPosTolBox.SetBounds(150, 43, 60, 22);
		attackPosTolBox.TextChanged += base.OnChange;
		tabPage5.Controls.Add(attackPosTolBox);
		Label value32 = MakeHint("填大=更宽松; 5~50格中等偏差才算隔空攻击", 220, 45, 350);
		tabPage5.Controls.Add(value32);
		Label value33 = MakeLabel("传送豁免窗口(秒):", 15, 75, 130);
		tabPage5.Controls.Add(value33);
		teleportGraceBox = new TextBox();
		teleportGraceBox.SetBounds(150, 73, 60, 22);
		teleportGraceBox.TextChanged += base.OnChange;
		tabPage5.Controls.Add(teleportGraceBox);
		Label value34 = MakeHint("正常传送后坐标跳变豁免, 防随机传送石误判", 220, 75, 350);
		tabPage5.Controls.Add(value34);
		Label value35 = MakeLabel("连续瞬移封禁次数:", 15, 105, 130);
		tabPage5.Controls.Add(value35);
		teleportStreakBox = new TextBox();
		teleportStreakBox.SetBounds(150, 103, 60, 22);
		teleportStreakBox.TextChanged += base.OnChange;
		tabPage5.Controls.Add(teleportStreakBox);
		Label value36 = MakeHint("同图坐标突变连续N次才封(温和防误封)", 220, 105, 350);
		tabPage5.Controls.Add(value36);
		Label value37 = MakeLabel("瞬移计数窗口(秒):", 15, 135, 130);
		tabPage5.Controls.Add(value37);
		teleportWindowBox = new TextBox();
		teleportWindowBox.SetBounds(150, 133, 60, 22);
		teleportWindowBox.TextChanged += base.OnChange;
		tabPage5.Controls.Add(teleportWindowBox);
		Label value38 = MakeHint("两次瞬移间隔超过此窗口则重新计数", 220, 135, 350);
		tabPage5.Controls.Add(value38);
		persistentChk = new CheckBox();
		persistentChk.Text = "持久可疑度";
		persistentChk.SetBounds(15, 165, 110, 22);
		persistentChk.CheckedChanged += base.OnChange;
		tabPage5.Controls.Add(persistentChk);
		Label value39 = MakeHint("跨时间窗口累计可疑度(缓慢衰减), 专治分散违规", 130, 165, 400);
		tabPage5.Controls.Add(value39);
		Label value40 = MakeLabel("可疑度封禁阈值:", 15, 195, 130);
		tabPage5.Controls.Add(value40);
		suspicionBanAtBox = new TextBox();
		suspicionBanAtBox.SetBounds(150, 193, 60, 22);
		suspicionBanAtBox.TextChanged += base.OnChange;
		tabPage5.Controls.Add(suspicionBanAtBox);
		Label value41 = MakeHint("累计可疑度达到此值封禁", 220, 195, 300);
		tabPage5.Controls.Add(value41);
		Label value42 = MakeLabel("可疑度半衰期(秒):", 15, 225, 130);
		tabPage5.Controls.Add(value42);
		suspicionDecayBox = new TextBox();
		suspicionDecayBox.SetBounds(150, 223, 60, 22);
		suspicionDecayBox.TextChanged += base.OnChange;
		tabPage5.Controls.Add(suspicionDecayBox);
		Label value43 = MakeHint("可疑度每过这么久减半(时间越短衰减越快)", 220, 225, 350);
		tabPage5.Controls.Add(value43);
		Label value44 = MakeLabel("技能兜底封窗口(秒):", 15, 255, 140);
		tabPage5.Controls.Add(value44);
		skillDropWindowBox = new TextBox();
		skillDropWindowBox.SetBounds(150, 253, 60, 22);
		skillDropWindowBox.TextChanged += base.OnChange;
		tabPage5.Controls.Add(skillDropWindowBox);
		Label value45 = MakeHint("统计窗口内技能丢包超兜底封次数才封", 220, 255, 350);
		tabPage5.Controls.Add(value45);
		AddSaveClose(160, 280, 300);
		LoadFromCfg();
	}

	protected override void LoadFromCfg()
	{
		loading = true;
		maxFrameBox.Text = cfg.MaxFrameBody.ToString();
		maxAttackLenBox.Text = cfg.MaxAttackBodyLen.ToString();
		maxAttackCmdsBox.Text = cfg.MaxAttackCmdsPerFrame.ToString();
		maxAttacksSecBox.Text = cfg.MaxAttacksPerSec.ToString();
		timeout0Box.Text = cfg.Timeout0.ToString();
		timeout1Box.Text = cfg.Timeout1.ToString();
		maxRbufBox.Text = (cfg.MaxRbufBytes / 1024).ToString();
		maxConnIpBox.Text = cfg.MaxConnPerIp.ToString();
		violationWindowBox.Text = cfg.ViolationWindowMs.ToString();
		maxPktSecBox.Text = cfg.MaxPktPerSec.ToString();
		maxBytesSecBox.Text = cfg.MaxBytesPerSec.ToString();
		ccBox.Text = cfg.CcThreshold.ToString();
		ccWinBox.Text = cfg.CcWindowSec.ToString();
		suspiciousChk.Checked = cfg.SuspiciousCapture;
		progressiveChk.Checked = cfg.ProgressiveLimit;
		strictSeqChk.Checked = cfg.StrictSeqCheck;
		attackPosChk.Checked = cfg.AttackPosCheck;
		attackPosTolBox.Text = cfg.AttackPosTolerance.ToString();
		teleportGraceBox.Text = cfg.TeleportGraceSec.ToString();
		teleportStreakBox.Text = cfg.TeleportBanStreak.ToString();
		teleportWindowBox.Text = cfg.TeleportStreakWindowSec.ToString();
		persistentChk.Checked = cfg.PersistentSuspicion;
		suspicionBanAtBox.Text = cfg.SuspicionBanAt.ToString();
		suspicionDecayBox.Text = cfg.SuspicionDecaySec.ToString();
		skillDropWindowBox.Text = cfg.SkillDropWindowSec.ToString();
		loading = false;
	}

	protected override void ReadToCfg()
	{
		cfg.MaxFrameBody = Util.ParseInt(maxFrameBox.Text, 4096);
		cfg.MaxAttackBodyLen = Util.ParseInt(maxAttackLenBox.Text, 64);
		cfg.MaxAttackCmdsPerFrame = Util.ParseInt(maxAttackCmdsBox.Text, 1);
		cfg.MaxAttacksPerSec = Util.ParseInt(maxAttacksSecBox.Text, 20);
		cfg.Timeout0 = Util.ParseInt(timeout0Box.Text, 10000);
		cfg.Timeout1 = Util.ParseInt(timeout1Box.Text, 15000);
		cfg.MaxRbufBytes = Util.ParseInt(maxRbufBox.Text, 1024) * 1024;
		cfg.MaxConnPerIp = Util.ParseInt(maxConnIpBox.Text, 8);
		cfg.ViolationWindowMs = Util.ParseInt(violationWindowBox.Text, 10000);
		cfg.MaxPktPerSec = Util.ParseInt(maxPktSecBox.Text, 1000);
		cfg.MaxBytesPerSec = Util.ParseInt(maxBytesSecBox.Text, 1048576);
		cfg.CcThreshold = Util.ParseInt(ccBox.Text, 40);
		cfg.CcWindowSec = Util.ParseInt(ccWinBox.Text, 5);
		cfg.SuspiciousCapture = suspiciousChk.Checked;
		cfg.ProgressiveLimit = progressiveChk.Checked;
		cfg.StrictSeqCheck = strictSeqChk.Checked;
		cfg.AttackPosCheck = attackPosChk.Checked;
		cfg.AttackPosTolerance = Util.ParseInt(attackPosTolBox.Text, 5);
		cfg.TeleportGraceSec = Util.ParseInt(teleportGraceBox.Text, 3);
		cfg.TeleportBanStreak = Util.ParseInt(teleportStreakBox.Text, 5);
		cfg.TeleportStreakWindowSec = Util.ParseInt(teleportWindowBox.Text, 30);
		cfg.PersistentSuspicion = persistentChk.Checked;
		cfg.SuspicionBanAt = Util.ParseInt(suspicionBanAtBox.Text, 50);
		cfg.SuspicionDecaySec = Util.ParseInt(suspicionDecayBox.Text, 120);
		cfg.SkillDropWindowSec = Util.ParseInt(skillDropWindowBox.Text, 60);
	}
}
