using System.Globalization;
using System.Windows.Forms;

namespace GameGate;

public class DetectForm : CfgForm
{
	private CheckBox detectChk;

	private CheckBox cureChk;

	private TextBox factorBox;

	private TextBox thresholdBox;

	private TextBox minutesBox;

	private TextBox npcBox;

	private TextBox merchantDlgBox;

	private TextBox shopBox;

	private TextBox tradeBox;

	private TextBox chatBox;

	private TextBox skillBox;

	private TextBox skillDropBox;

	private TextBox cureBox;

	private TextBox kickMsgBox;

	private ComboBox dimBox;

	public DetectForm(MainForm o, GateConfig c)
	{
		owner = o;
		cfg = c;
		InitForm("超速检测 / IP拉黑", 560, 410);
		TabControl tabControl = MakeTabs(340);
		TabPage tabPage = new TabPage("基本");
		tabControl.TabPages.Add(tabPage);
		detectChk = new CheckBox();
		detectChk.Text = "施法检测(点√生效)";
		detectChk.SetBounds(15, 15, 200, 22);
		detectChk.CheckedChanged += base.OnChange;
		tabPage.Controls.Add(detectChk);
		Label value = MakeHint("只控制施法(cast)桶; 不勾=施法不检测", 220, 15, 300);
		tabPage.Controls.Add(value);
		Label value2 = MakeLabel("判定倍率:", 15, 50, 130);
		tabPage.Controls.Add(value2);
		factorBox = new TextBox();
		factorBox.SetBounds(150, 48, 60, 22);
		factorBox.TextChanged += base.OnChange;
		tabPage.Controls.Add(factorBox);
		Label value3 = MakeHint("越小越严(1.0最严); 影响攻击/技能/施法/喝药等全部间隔阈值", 15, 74, 520, 34);
		tabPage.Controls.Add(value3);
		Label value4 = MakeLabel("连续违规次数:", 15, 115, 130);
		tabPage.Controls.Add(value4);
		thresholdBox = new TextBox();
		thresholdBox.SetBounds(150, 113, 60, 22);
		thresholdBox.TextChanged += base.OnChange;
		tabPage.Controls.Add(thresholdBox);
		Label value5 = MakeHint("时间窗口内累计违规达此次数→拉黑(持久可疑度另算)", 220, 115, 300);
		tabPage.Controls.Add(value5);
		Label value6 = MakeLabel("拉黑分钟:", 15, 150, 130);
		tabPage.Controls.Add(value6);
		minutesBox = new TextBox();
		minutesBox.SetBounds(150, 148, 60, 22);
		minutesBox.TextChanged += base.OnChange;
		tabPage.Controls.Add(minutesBox);
		Label value7 = MakeHint("封禁时长; 所有检测共用", 220, 150, 220);
		tabPage.Controls.Add(value7);
		Label value8 = MakeLabel("断开提示词:", 15, 185, 130);
		tabPage.Controls.Add(value8);
		kickMsgBox = new TextBox();
		kickMsgBox.SetBounds(150, 183, 280, 22);
		kickMsgBox.TextChanged += base.OnChange;
		tabPage.Controls.Add(kickMsgBox);
		Label value9 = MakeHint("踢人/封禁前发给玩家的系统消息; 可含{reason}(自动替换为断开原因); 留空=自动提示原因", 15, 209, 520, 34);
		tabPage.Controls.Add(value9);
		Label value10 = MakeLabel("自动封号维度:", 15, 250, 130);
		tabPage.Controls.Add(value10);
		dimBox = new ComboBox();
		dimBox.SetBounds(150, 248, 120, 22);
		dimBox.DropDownStyle = ComboBoxStyle.DropDownList;
		dimBox.Items.Add("按IP");
		dimBox.Items.Add("按角色名");
		dimBox.SelectedIndexChanged += base.OnChange;
		tabPage.Controls.Add(dimBox);
		Label value11 = MakeHint("默认按IP; NAT/虚拟机/代理共用IP时改'按角色名'只封外挂本人", 15, 274, 520, 34);
		tabPage.Controls.Add(value11);
		TabPage tabPage2 = new TabPage("交互");
		tabControl.TabPages.Add(tabPage2);
		Label value12 = MakeLabel("NPC点击间隔(ms):", 15, 15, 130);
		tabPage2.Controls.Add(value12);
		npcBox = new TextBox();
		npcBox.SetBounds(150, 13, 60, 22);
		npcBox.TextChanged += base.OnChange;
		tabPage2.Controls.Add(npcBox);
		Label value13 = MakeHint("只丢包不封; 0=关闭; 填小=放行更快点击", 220, 15, 300);
		tabPage2.Controls.Add(value13);
		Label value14 = MakeLabel("面板call调用间隔(ms):", 15, 50, 130);
		tabPage2.Controls.Add(value14);
		merchantDlgBox = new TextBox();
		merchantDlgBox.SetBounds(150, 48, 60, 22);
		merchantDlgBox.TextChanged += base.OnChange;
		tabPage2.Controls.Add(merchantDlgBox);
		Label value15 = MakeHint("只丢包不封; 0=关闭; 填小=放行更快选择", 220, 50, 260);
		tabPage2.Controls.Add(value15);
		Label value16 = MakeLabel("商城购买(ms):", 15, 85, 130);
		tabPage2.Controls.Add(value16);
		shopBox = new TextBox();
		shopBox.SetBounds(150, 83, 60, 22);
		shopBox.TextChanged += base.OnChange;
		tabPage2.Controls.Add(shopBox);
		Label value17 = MakeHint("只丢包不封; 填小=放行更快购买", 220, 85, 260);
		tabPage2.Controls.Add(value17);
		Label value18 = MakeLabel("交易间隔(ms):", 15, 120, 130);
		tabPage2.Controls.Add(value18);
		tradeBox = new TextBox();
		tradeBox.SetBounds(150, 118, 60, 22);
		tradeBox.TextChanged += base.OnChange;
		tabPage2.Controls.Add(tradeBox);
		Label value19 = MakeHint("只丢包不封; 填小=放行更快交易", 220, 120, 260);
		tabPage2.Controls.Add(value19);
		Label value20 = MakeLabel("聊天间隔(ms):", 15, 155, 130);
		tabPage2.Controls.Add(value20);
		chatBox = new TextBox();
		chatBox.SetBounds(150, 153, 60, 22);
		chatBox.TextChanged += base.OnChange;
		tabPage2.Controls.Add(chatBox);
		Label value21 = MakeHint("只丢包不封; 填小=放行更快聊天", 220, 155, 260);
		tabPage2.Controls.Add(value21);
		TabPage tabPage3 = new TabPage("技能");
		tabControl.TabPages.Add(tabPage3);
		Label value22 = MakeLabel("技能间隔(ms):", 15, 15, 130);
		tabPage3.Controls.Add(value22);
		skillBox = new TextBox();
		skillBox.SetBounds(150, 13, 60, 22);
		skillBox.TextChanged += base.OnChange;
		tabPage3.Controls.Add(skillBox);
		Label value23 = MakeHint("固定间隔防连点, 与攻速新公式无关; 超速先丢包, 超兜底封次数才封", 220, 15, 390);
		tabPage3.Controls.Add(value23);
		Label value24 = MakeLabel("技能兜底封(次/分):", 15, 50, 130);
		tabPage3.Controls.Add(value24);
		skillDropBox = new TextBox();
		skillDropBox.SetBounds(150, 48, 60, 22);
		skillDropBox.TextChanged += base.OnChange;
		tabPage3.Controls.Add(skillDropBox);
		Label value25 = MakeHint("统计窗口内技能丢包超过此次数→IP拉黑", 220, 50, 280);
		tabPage3.Controls.Add(value25);
		TabPage tabPage4 = new TabPage("治疗");
		tabControl.TabPages.Add(tabPage4);
		cureChk = new CheckBox();
		cureChk.Text = "治疗/喝药检测(点√生效)";
		cureChk.SetBounds(15, 15, 220, 22);
		cureChk.CheckedChanged += base.OnChange;
		tabPage4.Controls.Add(cureChk);
		Label value26 = MakeHint("控制喝药/传送石/道具(1006)桶; 不勾=完全不检测不丢包", 235, 15, 290);
		tabPage4.Controls.Add(value26);
		Label value27 = MakeLabel("治疗间隔(ms):", 15, 50, 130);
		tabPage4.Controls.Add(value27);
		cureBox = new TextBox();
		cureBox.SetBounds(150, 48, 60, 22);
		cureBox.TextChanged += base.OnChange;
		tabPage4.Controls.Add(cureBox);
		Label value28 = MakeHint("阈值=该值÷判定倍率; 超速只丢包不封不拉黑; 填小=放行更快喝药", 220, 50, 310);
		tabPage4.Controls.Add(value28);
		AddSaveClose(150, 260, 360);
		LoadFromCfg();
		UpdateHints();
	}

	protected override void LoadFromCfg()
	{
		loading = true;
		detectChk.Checked = cfg.SpeedDetect;
		factorBox.Text = cfg.DetectFactor.ToString(CultureInfo.InvariantCulture);
		thresholdBox.Text = cfg.BanThreshold.ToString();
		minutesBox.Text = cfg.BanMinutes.ToString();
		npcBox.Text = cfg.NpcTime.ToString();
		merchantDlgBox.Text = cfg.MerchantDlgTime.ToString();
		shopBox.Text = cfg.ShopTime.ToString();
		tradeBox.Text = cfg.TradeInterval.ToString();
		chatBox.Text = cfg.ChatInterval.ToString();
		skillBox.Text = cfg.SkillInterval.ToString();
		skillDropBox.Text = cfg.SkillDropBanCount.ToString();
		cureChk.Checked = cfg.CureCheck;
		cureBox.Text = cfg.CureInterval.ToString();
		kickMsgBox.Text = cfg.KickMsg;
		dimBox.SelectedIndex = ((cfg.AutoBanDim == "char") ? 1 : 0);
		loading = false;
	}

	protected override void ReadToCfg()
	{
		cfg.SpeedDetect = detectChk.Checked;
		cfg.DetectFactor = Util.ParseDouble(factorBox.Text, 1.0);
		cfg.BanThreshold = Util.ParseInt(thresholdBox.Text, 8);
		cfg.BanMinutes = Util.ParseInt(minutesBox.Text, 10);
		cfg.NpcTime = Util.ParseInt(npcBox.Text, 100);
		cfg.MerchantDlgTime = Util.ParseInt(merchantDlgBox.Text, 0);
		cfg.ShopTime = Util.ParseInt(shopBox.Text, 300);
		cfg.TradeInterval = Util.ParseInt(tradeBox.Text, 1000);
		cfg.ChatInterval = Util.ParseInt(chatBox.Text, 300);
		cfg.SkillInterval = Util.ParseInt(skillBox.Text, 1000);
		cfg.SkillDropBanCount = Util.ParseInt(skillDropBox.Text, 3);
		cfg.CureCheck = cureChk.Checked;
		cfg.CureInterval = Util.ParseInt(cureBox.Text, 500);
		cfg.KickMsg = kickMsgBox.Text.Trim();
		cfg.AutoBanDim = ((dimBox.SelectedIndex == 1) ? "char" : "ip");
	}

	protected override void UpdateHints()
	{
	}
}
