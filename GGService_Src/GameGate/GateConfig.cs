using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace GameGate;

public class GateConfig
{
	public const int FIXED_MAX_ATT_SPEED = 48;

	public string IniPath;

	public int GatePort = 7100;

	public string PublicIp = "";

	public string DbHost = "127.0.0.1";

	public int DbPort = 5100;

	public string M2Host = "127.0.0.1";

	public int M2Port = 5000;

	public int Attacr = 900;

	public int Walk = 570;

	public int Cast = 1110;

	public int Cure = 500;

	public bool SpeedGuard = true;

	public double AtkX = 1.0;

	public double WalkX = 1.0;

	public double CastX = 1.0;

	public int AttackMs = 600;

	public int AtkCapMs = 100;

	public double AtkMsPerPoint = 1.0;

	public int CastMs = 600;

	public int CastCapMs = 100;

	public double CastMsPerPoint = 1.0;

	public int MoveMs = 600;

	public int MoveCapMs = 300;

	public double MoveMsPerPoint = 1.0;

	public double MoveSpeedLimit = 50.0;

	public int WalkSpeedNum = 50;

	public int ShopTime = 300;

	public int TradeInterval = 1000;

	public int ChatInterval = 300;

	public int CcThreshold = 40;

	public int CcWindowSec = 5;

	public bool AttackPosCheck = true;

	public int AttackPosTolerance = 5;

	public int MovePaceMinMs = 0;

	public bool DoubleAttackEnabled = false;

	public int DoubleAttackPer100 = 0;

	public int DoubleAttackDelayMS = 100;

	public int DoubleAttackBeatMS = 600;

	public bool DiagLog = false;

	public bool[] LogShow = new bool[10];

	public bool[] LogSave = new bool[10];

	public int LogKeepDays = 15;

	public int LogMaxFileMB = 10;

	public bool DisconnLog = true;

	public int DisconnLogMaxMB = 10;

	public int DisconnLogKeepDays = 5;

	public int TeleportGraceSec = 3;

	public int TeleportBanStreak = 5;

	public int TeleportStreakWindowSec = 30;

	public bool PersistentSuspicion = true;

	public int SuspicionBanAt = 50;

	public int SuspicionDecaySec = 120;

	public int SkillInterval = 1000;

	public int SkillDropBanCount = 30;

	public int SkillDropWindowSec = 60;

	public int CastInterval = 1110;

	public bool CureCheck = true;

	public int CureInterval = 500;

	public bool SpeedDetect = false;

	public double DetectFactor = 1.0;

	public int BanThreshold = 5;

	public int BanMinutes = 10;

	public string AutoBanDim = "ip";

	public int ManualAttackInterval = 0;

	public double ManualMoveSpeed = 0.0;

	public int ManualCastInterval = 0;

	public int ManualBurstInterval = 0;

	public int BurstStreak = 3;

	public int DetectRatioPercent = 75;

	public bool OpenNewTigerGate = false;

	public bool StandOff = false;

	public bool StandOffSafeZone = false;

	public int StandOffMinLevel = 1;

	public int MaxFrameBody = 4096;

	public int MaxAttackBodyLen = 64;

	public int MaxAttackCmdsPerFrame = 1;

	public int MaxAttacksPerSec = 20;

	public int NpcTime = 300;

	public int MerchantDlgTime = 0;

	public int QueryBagInterval = 500;

	public int PileUpInterval = 0;

	public int NewMailInterval = 1000;

	public int Timeout0 = 10000;

	public int Timeout1 = 15000;

	public int MaxRbufBytes = 1048576;

	public int MaxConnPerIp = 8;

	public int MaxPktPerSec = 1000;

	public int MaxBytesPerSec = 1048576;

	public int ViolationWindowMs = 10000;

	public string KickMsg = "";

	public bool SuspiciousCapture = true;

	public string CapMode = "violation";

	public int CapRingFrames = 200;

	public int CapTailFrames = 30;

	public int CapMaxFileMB = 5;

	public int CapTotalMB = 500;

	public int CapKeepDays = 7;

	public bool ChatCheck = true;

	public bool ProgressiveLimit = true;

	public bool StrictSeqCheck = true;

	public bool AutoCollect = true;

	public bool AutoBanAbnormal = false;

	public string ExcludeIps = "";

	public string AdminIps = "";

	public string WhitelistChars = "";

	public bool HasBaseline = false;

	public int BaseManualAttackInterval = 0;

	public int BaseSkillInterval = 0;

	public int BaseCastInterval = 0;

	public int BaseCureInterval = 0;

	public int BaseShopTime = 0;

	public int BaseTradeInterval = 0;

	public int BaseChatInterval = 0;

	public int BaseNpcTime = 0;

	public int BaseMerchantDlgTime = 0;

	public double BaseMoveSpeedLimit = 0.0;

	public GateConfig(string path)
	{
		IniPath = path;
	}

	public void ResetToDefaults()
	{
		Attacr = 900;
		Walk = 600;
		Cast = 2150;
		Cure = 500;
		SpeedGuard = true;
		AtkX = 45.0;
		WalkX = 15.0;
		CastX = 20.0;
		AttackMs = 600;
		AtkCapMs = 100;
		AtkMsPerPoint = 1.0;
		CastMs = 600;
		CastCapMs = 100;
		CastMsPerPoint = 1.0;
		MoveMs = 600;
		MoveCapMs = 300;
		MoveMsPerPoint = 1.0;
		MoveSpeedLimit = 50.0;
		WalkSpeedNum = 50;
		ShopTime = 300;
		TradeInterval = 1000;
		ChatInterval = 300;
		CcThreshold = 40;
		CcWindowSec = 5;
		AttackPosCheck = true;
		AttackPosTolerance = 5;
		TeleportGraceSec = 3;
		TeleportBanStreak = 5;
		TeleportStreakWindowSec = 30;
		PersistentSuspicion = true;
		SuspicionBanAt = 50;
		SuspicionDecaySec = 120;
		SkillInterval = 150;
		SkillDropBanCount = 30;
		SkillDropWindowSec = 60;
		CastInterval = 150;
		CureCheck = true;
		CureInterval = 400;
		SpeedDetect = true;
		DetectFactor = 1.2;
		BanThreshold = 5;
		BanMinutes = 10;
		AutoBanDim = "ip";
		ManualAttackInterval = 0;
		ManualMoveSpeed = 0.0;
		ManualCastInterval = 0;
		ManualBurstInterval = 0;
		BurstStreak = 3;
		DetectRatioPercent = 75;
		OpenNewTigerGate = false;
		StandOff = false;
		StandOffSafeZone = false;
		StandOffMinLevel = 1;
		MaxFrameBody = 4096;
		MaxAttackBodyLen = 64;
		MaxAttackCmdsPerFrame = 1;
		MaxAttacksPerSec = 20;
		NpcTime = 300;
		MerchantDlgTime = 0;
		QueryBagInterval = 500;
		PileUpInterval = 0;
		NewMailInterval = 1000;
		Timeout0 = 10000;
		Timeout1 = 15000;
		MaxRbufBytes = 1048576;
		MaxConnPerIp = 8;
		MaxPktPerSec = 1000;
		MaxBytesPerSec = 1048576;
		ViolationWindowMs = 10000;
		KickMsg = "";
		SuspiciousCapture = true;
		CapMode = "violation";
		CapRingFrames = 200;
		CapTailFrames = 30;
		CapMaxFileMB = 5;
		CapTotalMB = 500;
		CapKeepDays = 7;
		DisconnLog = true;
		DisconnLogMaxMB = 10;
		DisconnLogKeepDays = 5;
		ChatCheck = true;
		ProgressiveLimit = true;
		StrictSeqCheck = true;
		AutoCollect = true;
		if (HasBaseline)
		{
			if (BaseManualAttackInterval > 0)
			{
				ManualAttackInterval = BaseManualAttackInterval;
			}
			if (BaseSkillInterval > 0)
			{
				SkillInterval = BaseSkillInterval;
			}
			if (BaseCastInterval > 0)
			{
				CastInterval = BaseCastInterval;
			}
			if (BaseCureInterval > 0)
			{
				CureInterval = BaseCureInterval;
			}
			if (BaseShopTime > 0)
			{
				ShopTime = BaseShopTime;
			}
			if (BaseTradeInterval > 0)
			{
				TradeInterval = BaseTradeInterval;
			}
			if (BaseChatInterval > 0)
			{
				ChatInterval = BaseChatInterval;
			}
			if (BaseNpcTime > 0)
			{
				NpcTime = BaseNpcTime;
			}
			if (BaseMerchantDlgTime > 0)
			{
				MerchantDlgTime = BaseMerchantDlgTime;
			}
			if (BaseMoveSpeedLimit > 0.0)
			{
				MoveSpeedLimit = BaseMoveSpeedLimit;
				WalkSpeedNum = (int)Math.Round(BaseMoveSpeedLimit);
			}
		}
	}

	public void SaveMeasuredBaseline()
	{
		HasBaseline = true;
		BaseManualAttackInterval = ManualAttackInterval;
		BaseSkillInterval = SkillInterval;
		BaseCastInterval = CastInterval;
		BaseCureInterval = CureInterval;
		BaseShopTime = ShopTime;
		BaseTradeInterval = TradeInterval;
		BaseChatInterval = ChatInterval;
		BaseNpcTime = NpcTime;
		BaseMerchantDlgTime = MerchantDlgTime;
		BaseMoveSpeedLimit = MoveSpeedLimit;
	}

	public void Load()
	{
		IniFile iniFile = new IniFile(IniPath);
		GatePort = iniFile.GetInt("GatePort", 7100);
		PublicIp = iniFile.Get("PublicIp", "");
		DbHost = iniFile.Get("DBServerIP", "127.0.0.1");
		DbPort = iniFile.GetInt("DBServerPort", 5100);
		M2Host = iniFile.Get("M2ServerIP", "127.0.0.1");
		M2Port = iniFile.GetInt("M2ServerPort", 5000);
		Attacr = iniFile.GetInt("Attacr", 900);
		Walk = iniFile.GetInt("Walk", 570);
		Cast = iniFile.GetInt("Cast", 1110);
		Cure = iniFile.GetInt("CureTime", 500);
		SpeedGuard = iniFile.GetBool("SpeedGuard", def: true);
		SpeedDetect = iniFile.GetBool("SpeedDetect", def: false);
		DetectFactor = iniFile.GetDouble("DetectFactor", 1.0);
		BanThreshold = iniFile.GetInt("BanThreshold", 8);
		BanMinutes = iniFile.GetInt("BanMinutes", 10);
		AtkX = (double)iniFile.GetInt("AttackX", 100) / 100.0;
		WalkX = (double)iniFile.GetInt("WalkX", 100) / 100.0;
		CastX = (double)iniFile.GetInt("CastX", 100) / 100.0;
		AttackMs = iniFile.GetInt("AttackMs", 600);
		AtkCapMs = iniFile.GetInt("AtkCapMs", 100);
		AtkMsPerPoint = iniFile.GetDouble("AtkPerPointMs", 1.0);
		CastMs = iniFile.GetInt("CastMs", 600);
		CastCapMs = iniFile.GetInt("CastCapMs", 100);
		CastMsPerPoint = iniFile.GetDouble("CastPerPointMs", 1.0);
		MoveMs = iniFile.GetInt("MoveMs", 600);
		MoveCapMs = iniFile.GetInt("MoveCapMs", 300);
		MoveMsPerPoint = iniFile.GetDouble("MovePerPointMs", 1.0);
		MoveSpeedLimit = iniFile.GetDouble("MoveSpeedLimit", 50.0);
		WalkSpeedNum = iniFile.GetInt("WalkSpeedNum", 0);
		if (WalkSpeedNum > 0)
		{
			MoveSpeedLimit = WalkSpeedNum;
		}
		ShopTime = iniFile.GetInt("ShopTime", 300);
		TradeInterval = iniFile.GetInt("TradeInterval", 1000);
		ChatInterval = iniFile.GetInt("ChatInterval", 300);
		CcThreshold = iniFile.GetInt("CcThreshold", 40);
		CcWindowSec = iniFile.GetInt("CcWindowSec", 5);
		AttackPosCheck = iniFile.GetBool("AttackPosCheck", def: true);
		AttackPosTolerance = iniFile.GetInt("AttackPosTolerance", 5);
		TeleportGraceSec = iniFile.GetInt("TeleportGraceSec", 3);
		MovePaceMinMs = iniFile.GetInt("MovePaceMinMs", 0);
		DiagLog = iniFile.GetBool("DiagLog", def: false);
		for (int i = 0; i < 10; i++)
		{
			LogShow[i] = iniFile.GetBool("LogShow_" + LogCat.Ids[i], LogCat.DefShow[i]);
			LogSave[i] = iniFile.GetBool("LogSave_" + LogCat.Ids[i], def: false);
		}
		LogKeepDays = iniFile.GetInt("LogKeepDays", 15);
		LogMaxFileMB = iniFile.GetInt("LogMaxFileMB", 10);
		if (LogMaxFileMB < 1)
		{
			LogMaxFileMB = 1;
		}
		DisconnLog = iniFile.GetBool("DisconnLog", def: true);
		DisconnLogMaxMB = iniFile.GetInt("DisconnLogMaxMB", 10);
		DisconnLogKeepDays = iniFile.GetInt("DisconnLogKeepDays", 5);
		DoubleAttackEnabled = false;
		if (iniFile.Get("DoubleAttackPer100", null) != null)
		{
			DoubleAttackPer100 = iniFile.GetInt("DoubleAttackPer100", 0);
		}
		else
		{
			DoubleAttackPer100 = iniFile.GetInt("DoubleAttackPer10", 0) * 10;
		}
		if (DoubleAttackPer100 < 0)
		{
			DoubleAttackPer100 = 0;
		}
		if (DoubleAttackPer100 > 100)
		{
			DoubleAttackPer100 = 100;
		}
		DoubleAttackDelayMS = iniFile.GetInt("DoubleAttackDelayMS", 100);
		DoubleAttackBeatMS = iniFile.GetInt("DoubleAttackBeatMS", 600);
		if (DoubleAttackBeatMS < 100)
		{
			DoubleAttackBeatMS = 100;
		}
		TeleportBanStreak = iniFile.GetInt("TeleportBanStreak", 5);
		TeleportStreakWindowSec = iniFile.GetInt("TeleportStreakWindowSec", 30);
		PersistentSuspicion = iniFile.GetBool("PersistentSuspicion", def: true);
		SuspicionBanAt = iniFile.GetInt("SuspicionBanAt", 50);
		SuspicionDecaySec = iniFile.GetInt("SuspicionDecaySec", 120);
		SkillInterval = iniFile.GetInt("SkillInterval", 1000);
		SkillDropBanCount = iniFile.GetInt("SkillDropBanCount", 30);
		SkillDropWindowSec = iniFile.GetInt("SkillDropWindowSec", 60);
		CastInterval = iniFile.GetInt("CastInterval", 1110);
		CureCheck = iniFile.GetBool("CureCheck", def: true);
		CureInterval = iniFile.GetInt("CureInterval", 500);
		ManualAttackInterval = iniFile.GetInt("ManualAttackInterval", 0);
		ManualMoveSpeed = iniFile.GetDouble("ManualMoveSpeed", 0.0);
		ManualCastInterval = iniFile.GetInt("ManualCastInterval", 0);
		ManualBurstInterval = iniFile.GetInt("ManualBurstInterval", 0);
		BurstStreak = iniFile.GetInt("BurstStreak", 3);
		DetectRatioPercent = iniFile.GetInt("DetectRatioPercent", 75);
		if (DetectRatioPercent < 1)
		{
			DetectRatioPercent = 1;
		}
		if (DetectRatioPercent > 100)
		{
			DetectRatioPercent = 100;
		}
		OpenNewTigerGate = iniFile.GetBool("OpenNewTigerGate", def: false);
		StandOff = iniFile.GetBool("StandOff", def: false);
		StandOffSafeZone = iniFile.GetBool("StandOffSafeZone", def: false);
		StandOffMinLevel = iniFile.GetInt("StandOffMinLevel", 1);
		MaxFrameBody = iniFile.GetInt("MaxFrameBody", 4096);
		MaxAttackBodyLen = iniFile.GetInt("MaxAttackBodyLen", 64);
		MaxAttackCmdsPerFrame = iniFile.GetInt("MaxAttackCmdsPerFrame", 1);
		MaxAttacksPerSec = iniFile.GetInt("MaxAttacksPerSec", 20);
		NpcTime = iniFile.GetInt("NpcTime", 300);
		MerchantDlgTime = iniFile.GetInt("MerchantDlgTime", 0);
		QueryBagInterval = iniFile.GetInt("QueryBagInterval", 500);
		PileUpInterval = iniFile.GetInt("PileUpInterval", 0);
		NewMailInterval = iniFile.GetInt("NewMailInterval", 1000);
		Timeout0 = iniFile.GetInt("Timeout0", 10000);
		Timeout1 = iniFile.GetInt("Timeout1", 15000);
		MaxRbufBytes = iniFile.GetInt("MaxRbufBytes", 1048576);
		MaxConnPerIp = iniFile.GetInt("MaxConnPerIp", 8);
		MaxPktPerSec = iniFile.GetInt("MaxPktPerSec", 1000);
		MaxBytesPerSec = iniFile.GetInt("MaxBytesPerSec", 1048576);
		ViolationWindowMs = iniFile.GetInt("ViolationWindowMs", 10000);
		KickMsg = iniFile.Get("KickMsg", "");
		SuspiciousCapture = iniFile.GetBool("SuspiciousCapture", def: true);
		CapMode = (iniFile.Get("CaptureMode", "violation") ?? "").Trim().ToLowerInvariant();
		if (CapMode != "violation" && CapMode != "all" && CapMode != "off")
		{
			CapMode = "violation";
		}
		CapRingFrames = iniFile.GetInt("RingFrames", 200);
		CapTailFrames = iniFile.GetInt("TailFrames", 30);
		CapMaxFileMB = iniFile.GetInt("CapMaxFileMB", 5);
		CapTotalMB = iniFile.GetInt("CapTotalMB", 500);
		CapKeepDays = iniFile.GetInt("CapKeepDays", 7);
		ChatCheck = iniFile.GetBool("ChatCheck", def: true);
		ProgressiveLimit = iniFile.GetBool("ProgressiveLimit", def: true);
		StrictSeqCheck = iniFile.GetBool("StrictSeqCheck", def: true);
		AutoCollect = iniFile.GetBool("AutoCollect", def: true);
		AutoBanAbnormal = iniFile.GetBool("AutoBanAbnormal", def: false);
		AutoBanDim = (iniFile.Get("AutoBanDim", "ip") ?? "ip").Trim().ToLowerInvariant();
		if (AutoBanDim != "char")
		{
			AutoBanDim = "ip";
		}
		ExcludeIps = iniFile.GetIn("ExcludeIps", "List", "");
		AdminIps = iniFile.GetIn("Whitelist", "AdminIps", "");
		WhitelistChars = iniFile.GetIn("Whitelist", "Chars", "");
		HasBaseline = iniFile.GetIntIn("Baseline", "HasBaseline", 0) == 1;
		BaseManualAttackInterval = iniFile.GetIntIn("Baseline", "ManualAttackInterval", 0);
		BaseSkillInterval = iniFile.GetIntIn("Baseline", "SkillInterval", 0);
		BaseCastInterval = iniFile.GetIntIn("Baseline", "CastInterval", 0);
		BaseCureInterval = iniFile.GetIntIn("Baseline", "CureInterval", 0);
		BaseShopTime = iniFile.GetIntIn("Baseline", "ShopTime", 0);
		BaseTradeInterval = iniFile.GetIntIn("Baseline", "TradeInterval", 0);
		BaseChatInterval = iniFile.GetIntIn("Baseline", "ChatInterval", 0);
		BaseNpcTime = iniFile.GetIntIn("Baseline", "NpcTime", 0);
		BaseMerchantDlgTime = iniFile.GetIntIn("Baseline", "MerchantDlgTime", 0);
		BaseMoveSpeedLimit = iniFile.GetDoubleIn("Baseline", "MoveSpeedLimit", 0.0);
	}

	public void Save()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("[Server]");
		stringBuilder.AppendLine("GatePort = " + GatePort);
		stringBuilder.AppendLine("PublicIp = " + ((PublicIp == null) ? "" : PublicIp));
		stringBuilder.AppendLine("DBServerIP = " + DbHost);
		stringBuilder.AppendLine("DBServerPort = " + DbPort);
		stringBuilder.AppendLine("M2ServerIP = " + M2Host);
		stringBuilder.AppendLine("M2ServerPort = " + M2Port);
		stringBuilder.AppendLine("Attacr = " + Attacr);
		stringBuilder.AppendLine("Walk = " + Walk);
		stringBuilder.AppendLine("Cast = " + Cast);
		stringBuilder.AppendLine("CureTime = " + Cure);
		stringBuilder.AppendLine("SpeedGuard = " + (SpeedGuard ? 1 : 0));
		stringBuilder.AppendLine("SpeedDetect = " + (SpeedDetect ? 1 : 0));
		stringBuilder.AppendLine("DetectFactor = " + DetectFactor.ToString(CultureInfo.InvariantCulture));
		stringBuilder.AppendLine("BanThreshold = " + BanThreshold);
		stringBuilder.AppendLine("BanMinutes = " + BanMinutes);
		stringBuilder.AppendLine("AutoBanDim = " + AutoBanDim);
		stringBuilder.AppendLine("AttackX = " + (int)Math.Round(AtkX * 100.0));
		stringBuilder.AppendLine("WalkX = " + (int)Math.Round(WalkX * 100.0));
		stringBuilder.AppendLine("CastX = " + (int)Math.Round(CastX * 100.0));
		stringBuilder.AppendLine("AttackMs = " + AttackMs);
		stringBuilder.AppendLine("AtkCapMs = " + AtkCapMs);
		stringBuilder.AppendLine("AtkPerPointMs = " + AtkMsPerPoint.ToString(CultureInfo.InvariantCulture));
		stringBuilder.AppendLine("CastMs = " + CastMs);
		stringBuilder.AppendLine("CastCapMs = " + CastCapMs);
		stringBuilder.AppendLine("CastPerPointMs = " + CastMsPerPoint.ToString(CultureInfo.InvariantCulture));
		stringBuilder.AppendLine("MoveMs = " + MoveMs);
		stringBuilder.AppendLine("MoveCapMs = " + MoveCapMs);
		stringBuilder.AppendLine("MovePerPointMs = " + MoveMsPerPoint.ToString(CultureInfo.InvariantCulture));
		stringBuilder.AppendLine("MoveSpeedLimit = " + MoveSpeedLimit.ToString(CultureInfo.InvariantCulture));
		stringBuilder.AppendLine("WalkSpeedNum = " + (int)Math.Round(MoveSpeedLimit));
		stringBuilder.AppendLine("ShopTime = " + ShopTime);
		stringBuilder.AppendLine("TradeInterval = " + TradeInterval);
		stringBuilder.AppendLine("ChatInterval = " + ChatInterval);
		stringBuilder.AppendLine("CcThreshold = " + CcThreshold);
		stringBuilder.AppendLine("CcWindowSec = " + CcWindowSec);
		stringBuilder.AppendLine("AttackPosCheck = " + (AttackPosCheck ? 1 : 0));
		stringBuilder.AppendLine("AttackPosTolerance = " + AttackPosTolerance);
		stringBuilder.AppendLine("TeleportGraceSec = " + TeleportGraceSec);
		stringBuilder.AppendLine("TeleportBanStreak = " + TeleportBanStreak);
		stringBuilder.AppendLine("TeleportStreakWindowSec = " + TeleportStreakWindowSec);
		stringBuilder.AppendLine("PersistentSuspicion = " + (PersistentSuspicion ? 1 : 0));
		stringBuilder.AppendLine("SuspicionBanAt = " + SuspicionBanAt);
		stringBuilder.AppendLine("SuspicionDecaySec = " + SuspicionDecaySec);
		stringBuilder.AppendLine("SkillInterval = " + SkillInterval);
		stringBuilder.AppendLine("SkillDropBanCount = " + SkillDropBanCount);
		stringBuilder.AppendLine("SkillDropWindowSec = " + SkillDropWindowSec);
		stringBuilder.AppendLine("CastInterval = " + CastInterval);
		stringBuilder.AppendLine("CureCheck = " + (CureCheck ? 1 : 0));
		stringBuilder.AppendLine("CureInterval = " + CureInterval);
		stringBuilder.AppendLine("ManualAttackInterval = " + ManualAttackInterval);
		stringBuilder.AppendLine("ManualMoveSpeed = " + ManualMoveSpeed.ToString(CultureInfo.InvariantCulture));
		stringBuilder.AppendLine("ManualCastInterval = " + ManualCastInterval);
		stringBuilder.AppendLine("ManualBurstInterval = " + ManualBurstInterval);
		stringBuilder.AppendLine("BurstStreak = " + BurstStreak);
		stringBuilder.AppendLine("DetectRatioPercent = " + DetectRatioPercent);
		stringBuilder.AppendLine("OpenNewTigerGate = " + (OpenNewTigerGate ? 1 : 0));
		stringBuilder.AppendLine("MaxFrameBody = " + MaxFrameBody);
		stringBuilder.AppendLine("MaxAttackBodyLen = " + MaxAttackBodyLen);
		stringBuilder.AppendLine("MaxAttackCmdsPerFrame = " + MaxAttackCmdsPerFrame);
		stringBuilder.AppendLine("MaxAttacksPerSec = " + MaxAttacksPerSec);
		stringBuilder.AppendLine("NpcTime = " + NpcTime);
		stringBuilder.AppendLine("MerchantDlgTime = " + MerchantDlgTime);
		stringBuilder.AppendLine("QueryBagInterval = " + QueryBagInterval);
		stringBuilder.AppendLine("PileUpInterval = " + PileUpInterval);
		stringBuilder.AppendLine("NewMailInterval = " + NewMailInterval);
		stringBuilder.AppendLine("Timeout0 = " + Timeout0);
		stringBuilder.AppendLine("Timeout1 = " + Timeout1);
		stringBuilder.AppendLine("MaxRbufBytes = " + MaxRbufBytes);
		stringBuilder.AppendLine("MaxConnPerIp = " + MaxConnPerIp);
		stringBuilder.AppendLine("MaxPktPerSec = " + MaxPktPerSec);
		stringBuilder.AppendLine("MaxBytesPerSec = " + MaxBytesPerSec);
		stringBuilder.AppendLine("ViolationWindowMs = " + ViolationWindowMs);
		stringBuilder.AppendLine("KickMsg = " + KickMsg);
		stringBuilder.AppendLine("SuspiciousCapture = " + (SuspiciousCapture ? 1 : 0));
		stringBuilder.AppendLine("CaptureMode = " + CapMode);
		stringBuilder.AppendLine("RingFrames = " + CapRingFrames);
		stringBuilder.AppendLine("TailFrames = " + CapTailFrames);
		stringBuilder.AppendLine("CapMaxFileMB = " + CapMaxFileMB);
		stringBuilder.AppendLine("CapTotalMB = " + CapTotalMB);
		stringBuilder.AppendLine("CapKeepDays = " + CapKeepDays);
		stringBuilder.AppendLine("ChatCheck = " + (ChatCheck ? 1 : 0));
		stringBuilder.AppendLine("ProgressiveLimit = " + (ProgressiveLimit ? 1 : 0));
		stringBuilder.AppendLine("MovePaceMinMs = " + MovePaceMinMs);
		stringBuilder.AppendLine("DiagLog = " + (DiagLog ? 1 : 0));
		for (int i = 0; i < 10; i++)
		{
			stringBuilder.AppendLine("LogShow_" + LogCat.Ids[i] + " = " + (LogShow[i] ? 1 : 0));
			stringBuilder.AppendLine("LogSave_" + LogCat.Ids[i] + " = " + (LogSave[i] ? 1 : 0));
		}
		stringBuilder.AppendLine("LogKeepDays = " + LogKeepDays);
		stringBuilder.AppendLine("LogMaxFileMB = " + LogMaxFileMB);
		stringBuilder.AppendLine("DisconnLog = " + (DisconnLog ? 1 : 0));
		stringBuilder.AppendLine("DisconnLogMaxMB = " + DisconnLogMaxMB);
		stringBuilder.AppendLine("DisconnLogKeepDays = " + DisconnLogKeepDays);
		stringBuilder.AppendLine("DoubleAttackEnabled = " + (DoubleAttackEnabled ? 1 : 0));
		stringBuilder.AppendLine("DoubleAttackPer100 = " + DoubleAttackPer100);
		stringBuilder.AppendLine("DoubleAttackDelayMS = " + DoubleAttackDelayMS);
		stringBuilder.AppendLine("DoubleAttackBeatMS = " + DoubleAttackBeatMS);
		stringBuilder.AppendLine("StrictSeqCheck = " + (StrictSeqCheck ? 1 : 0));
		stringBuilder.AppendLine("AutoCollect = " + (AutoCollect ? 1 : 0));
		stringBuilder.AppendLine("AutoBanAbnormal = " + (AutoBanAbnormal ? 1 : 0));
		stringBuilder.AppendLine("StandOff = " + (StandOff ? 1 : 0));
		stringBuilder.AppendLine("StandOffSafeZone = " + (StandOffSafeZone ? 1 : 0));
		stringBuilder.AppendLine("StandOffMinLevel = " + StandOffMinLevel);
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("[ExcludeIps]");
		stringBuilder.AppendLine("List = " + ExcludeIps);
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("[Whitelist]");
		stringBuilder.AppendLine("AdminIps = " + AdminIps);
		stringBuilder.AppendLine("Chars = " + WhitelistChars);
		if (HasBaseline)
		{
			stringBuilder.AppendLine();
			stringBuilder.AppendLine("[Baseline]");
			stringBuilder.AppendLine("HasBaseline = 1");
			stringBuilder.AppendLine("ManualAttackInterval = " + BaseManualAttackInterval);
			stringBuilder.AppendLine("SkillInterval = " + BaseSkillInterval);
			stringBuilder.AppendLine("CastInterval = " + BaseCastInterval);
			stringBuilder.AppendLine("CureInterval = " + BaseCureInterval);
			stringBuilder.AppendLine("ShopTime = " + BaseShopTime);
			stringBuilder.AppendLine("TradeInterval = " + BaseTradeInterval);
			stringBuilder.AppendLine("ChatInterval = " + BaseChatInterval);
			stringBuilder.AppendLine("NpcTime = " + BaseNpcTime);
			stringBuilder.AppendLine("MerchantDlgTime = " + BaseMerchantDlgTime);
			stringBuilder.AppendLine("MoveSpeedLimit = " + BaseMoveSpeedLimit.ToString(CultureInfo.InvariantCulture));
		}
		File.WriteAllText(IniPath, stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		AuditLog.Write("改配置", "保存到 " + IniPath);
	}
}
