using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace GameGate;

public class Gate
{
	public class IntervalStat
	{
		public long Min = long.MaxValue;

		public long Max = 0L;

		public long Sum = 0L;

		public int Count = 0;

		public void Add(long v)
		{
			if (v < Min)
			{
				Min = v;
			}
			if (v > Max)
			{
				Max = v;
			}
			Sum += v;
			Count++;
		}
	}

	public class MoveSnapshot
	{
		public double Max;

		public double P98;

		public int Samples;
	}

	public class AbnormalRow
	{
		public string Ip;

		public string Name;

		public string Bucket;

		public long MinInterval;

		public long Median;

		public double Ratio;

		public int Samples;

		public double Avg20;
	}

	public class UnknownIdentStat
	{
		public int Count = 0;

		public string SampleHex = "";

		public string SampleAscii = "";

		public double FirstSec = 0.0;

		public double LastSec = 0.0;
	}

	private const long WARN_POP_INTERVAL = 60000L;

	private const int MAX_IP_SAMPLES = 200;

	private const int DOUBLE_SEND_MS = 20;

	private const long BURST_WINDOW_MS = 1000L;

	private const int FLUSH_MAX = 64;

	private const int MaxBanMinutes = 5256000;

	private const int PaceQCap = 12;

	public GateConfig cfg;

	private Action<string> logCb;

	private volatile bool running = false;

	private Socket dbSock;

	private Socket m2Sock;

	private Socket listenSock;

	private object dbSendMutex = new object();

	private object m2SendMutex = new object();

	private object sessMutex = new object();

	private Dictionary<int, Session> sessions = new Dictionary<int, Session>();

	private Dictionary<int, Session> recogMap = new Dictionary<int, Session>();

	private int nsockCounter = 1000;

	private long totalPackets = 0L;

	private long sizeDrops = 0L;

	private long attackCount = 0L;

	private long walkCount = 0L;

	private long castCount = 0L;

	public int maxPacketSize = 0;

	public bool speedGuardOn = true;

	public bool speedDetectOn = false;

	public bool cureCheck = true;

	public double detectFactor = 1.0;

	public int banThreshold = 8;

	public int banMinutes = 10;

	public double moveSpeedLimit = 50.0;

	public int manualAttackInterval = 0;

	public double manualMoveSpeed = 0.0;

	public int manualCastInterval = 0;

	public int manualBurstInterval = 0;

	public int burstStreak = 3;

	public long violationWindowMs = 10000L;

	public int maxFrameBody = 4096;

	public int maxAttackBodyLen = 64;

	public int maxAttackCmdsPerFrame = 1;

	public int maxAttacksPerSec = 20;

	public int npcTime = 100;

	public int merchantDlgTime = 0;

	public int queryBagInterval = 500;

	public int pileUpInterval = 0;

	public int newMailInterval = 1000;

	public int timeout0Ms = 10000;

	public int timeout1Ms = 15000;

	public int shopTime = 300;

	public int tradeInterval = 1000;

	public int chatInterval = 800;

	public int ccThreshold = 40;

	public int ccWindowSec = 5;

	public bool attackPosCheck = true;

	public int attackPosTolerance = 5;

	public int teleportGraceSec = 3;

	public int teleportBanStreak = 5;

	public int teleportStreakWindowSec = 30;

	public bool persistentSuspicion = true;

	public int suspicionBanAt = 50;

	public int suspicionDecaySec = 120;

	public int maxRbufBytes = 1048576;

	public int maxConnPerIp = 8;

	public int maxPktPerSec = 1000;

	public int maxBytesPerSec = 1048576;

	public Action<string, string> warnCb;

	private object warnLock = new object();

	private Dictionary<string, long> warnLastPop = new Dictionary<string, long>();

	private string warnFilePath = "";

	private Dictionary<string, List<long>> ipViolTimes = new Dictionary<string, List<long>>();

	private object ipViolLock = new object();

	public bool suspiciousCapture = true;

	public bool progressiveLimit = true;

	public bool strictSeqCheck = true;

	public bool standOffEnabled = false;

	public bool standOffSafeZone = false;

	public int standOffMinLevel = 1;

	private Dictionary<string, IntervalStat> collectStats = new Dictionary<string, IntervalStat>();

	private object collectMutex = new object();

	private double collectMaxMoveSpeed = 0.0;

	private int collectMoveSamples = 0;

	public volatile bool collectEnabled = true;

	private Dictionary<string, Dictionary<string, List<long>>> ipSamples = new Dictionary<string, Dictionary<string, List<long>>>();

	private Dictionary<string, List<double>> ipMoveSamples = new Dictionary<string, List<double>>();

	private HashSet<string> excludedIps = new HashSet<string>();

	public volatile bool autoBanAbnormal = false;

	public string autoBanDim = "ip";

	public string kickMsg = "";

	private static readonly HashSet<string> ABNORMAL_BUCKETS = new HashSet<string> { "attack", "skill" };

	private Dictionary<int, UnknownIdentStat> unknownIdents = new Dictionary<int, UnknownIdentStat>();

	private object unknownIdentLock = new object();

	private Dictionary<string, int> connPerIp = new Dictionary<string, int>();

	private object connPerIpLock = new object();

	private Dictionary<string, bool> playerCapture = new Dictionary<string, bool>();

	private object playerCaptureLock = new object();

	private Dictionary<string, List<double>> ccTracker = new Dictionary<string, List<double>>();

	private object ccLock = new object();

	private Dictionary<string, double> banList = new Dictionary<string, double>();

	private object banMutex = new object();

	private Dictionary<string, double> banChars = new Dictionary<string, double>();

	private string banFilePath;

	private HashSet<string> whitelistIps = new HashSet<string>();

	private HashSet<string> whitelistChars = new HashSet<string>();

	private static readonly Dictionary<int, string> POSITIVE_PARAM_IDENTS = new Dictionary<int, string> { { 1116, "拆分物品" } };

	public bool captureEnabled = false;

	private string captureDir;

	private object captureLock = new object();

	public string capMode = "violation";

	public int capRingN = 200;

	public int capTailN = 30;

	private long capMaxFileBytes = 5242880L;

	private long capTotalBytes = 524288000L;

	private int capKeepDays = 7;

	public bool chatCheck = true;

	private ConcurrentQueue<string[]> capQ = new ConcurrentQueue<string[]>();

	private Thread capWriterThread = null;

	private volatile bool capWriterOn = false;

	private object capRollLock = new object();

	private Dictionary<string, int> capRollSeq = new Dictionary<string, int>();

	private double lastCapSweepSec = 0.0;

	private Stopwatch sw = new Stopwatch();

	private static readonly Dictionary<int, string> IDENT_NAMES = new Dictionary<int, string>
	{
		{ 1, "I_OPEN" },
		{ 2, "I_CLOSE" },
		{ 3, "I_HB" },
		{ 4, "I_C2S" },
		{ 5, "I_REG" },
		{ 6, "I_ACK6" },
		{ 11, "I_ASSIGN" },
		{ 12, "I_DB_CLOSE" },
		{ 13, "I_HB_ACK" },
		{ 14, "I_S2C" },
		{ 15, "I_SRV" },
		{ 16, "I_NOTIFY" },
		{ 18, "I_SYSMSG" },
		{ 19, "I_SCENE" }
	};

	private static readonly Dictionary<int, string> CMD_NAMES = new Dictionary<int, string>
	{
		{ 23, "DYN(23)" },
		{ 24, "GET_ENC(24)" },
		{ 25, "PING(25)" }
	};

	private static readonly Dictionary<int, string> MSG_NAMES = new Dictionary<int, string>
	{
		{ 4003, "SM_LOGIN" },
		{ 4017, "CM_SELCHR" },
		{ 52, "ABILITY" },
		{ 900, "HERO_ABILITY" },
		{ 3011, "WALK" },
		{ 3013, "RUN" },
		{ 3014, "HIT" },
		{ 3017, "SPELL" },
		{ 3019, "LONGHIT" },
		{ 3023, "LIGHTING" },
		{ 1011, "ONRC" }
	};

	private static readonly Dictionary<int, string> ACTION_BUCKET = new Dictionary<int, string>
	{
		{ 3014, "attack" },
		{ 3002, "attack" },
		{ 3016, "attack" },
		{ 3019, "attack" },
		{ 3024, "attack" },
		{ 3018, "attack" },
		{ 3025, "skill" },
		{ 3026, "skill" },
		{ 3027, "skill" },
		{ 3028, "skill" },
		{ 3011, "walk" },
		{ 3013, "walk" },
		{ 4108, "walk" },
		{ 3017, "cast" },
		{ 3023, "cast" },
		{ 1006, "cure" },
		{ 1014, "buy" },
		{ 4426, "buy" },
		{ 1025, "trade" },
		{ 1026, "trade" },
		{ 1027, "trade" },
		{ 1028, "trade" },
		{ 1029, "trade" },
		{ 1030, "trade" },
		{ 3030, "chat" }
	};

	private static readonly HashSet<int> ATTACK_IDENTS = BuildAttackIdents();

	private static readonly HashSet<int> MELEE_SKILL_IDENTS = new HashSet<int> { 3018 };

	private static readonly HashSet<int> EXEMPT_IDENTS = new HashSet<int> { 1010, 1011 };

	private static readonly HashSet<int> KNOWN_SAFE_IDENTS = new HashSet<int>
	{
		1000, 1001, 1003, 1018, 1115, 4004, 4017, 4464, 81, 3012,
		3015, 4039
	};

	private static readonly HashSet<int> GAMEPLAY_IDENTS = new HashSet<int>
	{
		3011, 3013, 4108, 3002, 3014, 3015, 3016, 3018, 3019, 3024,
		3035, 3025, 3026, 3027, 3028, 3017, 3023, 1006, 1014, 4426,
		1025, 1026, 1027, 1028, 1029, 1030, 3030, 1000, 1001, 1003,
		3012, 1010, 1011, 81, 1115, 1116, 4464
	};

	private static readonly HashSet<string> MIN_INTERVAL_KEYS = new HashSet<string> { "attack", "skill", "walk", "cast", "cure", "buy", "trade", "chat" };

	public volatile bool[] catShow = new bool[10];

	public volatile bool[] catSave = new bool[10];

	public int logKeepDays = 15;

	public int logMaxFileMB = 10;

	private double lastCatSweepSec = 0.0;

	private ConcurrentQueue<string[]> catQ = new ConcurrentQueue<string[]>();

	private volatile bool catWriterOn = false;

	private Thread catWriterThread = null;

	private object disconnLock = new object();

	private long diagM2Frames = 0L;

	private long diagBroadcast = 0L;

	private long diagScene = 0L;

	private Dictionary<int, long> diagSceneTargets = new Dictionary<int, long>();

	private long diagUnknownM2 = 0L;

	private long diagSpdTurnHit = 0L;

	private long diagSpdTurnMiss = 0L;

	private long diagSpdMissRecog = 0L;

	private long diagSpdMissBind = 0L;

	private long diagSpdMissSpeed = 0L;

	private long diagSpdLoginSent = 0L;

	private HashSet<int> diagBroadSeen = new HashSet<int>();

	private bool diagSpdBindLogged = false;

	private bool diagSpdSpdLogged = false;

	private long diagUnknownDb = 0L;

	private Dictionary<int, long> diagUnknownM2Win = new Dictionary<int, long>();

	private Dictionary<int, long> diagUnknownDbWin = new Dictionary<int, long>();

	private Dictionary<int, long> diagIdentWin = new Dictionary<int, long>();

	private HashSet<int> diagUnknownLogged = new HashSet<int>();

	private HashSet<int> diagSceneTargetLogged = new HashSet<int>();

	private object diagLock = new object();

	public bool Running => running;

	public int SessionCount
	{
		get
		{
			lock (sessMutex)
			{
				int num = 0;
				foreach (Session value in sessions.Values)
				{
					if (!value.standing)
					{
						num++;
					}
				}
				return num;
			}
		}
	}

	private double NowSec => sw.Elapsed.TotalSeconds;

	private long NowMs => sw.ElapsedMilliseconds;

	public long NowMsVal => sw.ElapsedMilliseconds;

	private static double NowUnix => (DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;

	private void CollectInterval(string ip, string bucket, long iv)
	{
		if (!collectEnabled || iv < 20 || iv > 10000)
		{
			return;
		}
		lock (collectMutex)
		{
			if (!ipSamples.TryGetValue(ip, out var value))
			{
				value = new Dictionary<string, List<long>>();
				ipSamples[ip] = value;
			}
			if (!value.TryGetValue(bucket, out var value2))
			{
				value2 = (value[bucket] = new List<long>());
			}
			value2.Add(iv);
			if (value2.Count > 200)
			{
				value2.RemoveRange(0, value2.Count - 200);
			}
		}
	}

	private void CollectMoveSpeed(string ip, double speed)
	{
		if (!collectEnabled || speed <= 0.0 || speed > 200.0)
		{
			return;
		}
		lock (collectMutex)
		{
			if (!ipMoveSamples.TryGetValue(ip, out var value))
			{
				value = new List<double>();
				ipMoveSamples[ip] = value;
			}
			value.Add(speed);
			if (value.Count > 200)
			{
				value.RemoveRange(0, value.Count - 200);
			}
		}
	}

	private void RebuildGlobalStatsLocked()
	{
		collectStats.Clear();
		collectMaxMoveSpeed = 0.0;
		collectMoveSamples = 0;
		foreach (KeyValuePair<string, Dictionary<string, List<long>>> ipSample in ipSamples)
		{
			if (excludedIps.Contains(ipSample.Key))
			{
				continue;
			}
			foreach (KeyValuePair<string, List<long>> item in ipSample.Value)
			{
				if (!collectStats.TryGetValue(item.Key, out var value))
				{
					value = new IntervalStat();
					collectStats[item.Key] = value;
				}
				foreach (long item2 in item.Value)
				{
					value.Add(item2);
				}
			}
		}
		foreach (KeyValuePair<string, List<double>> ipMoveSample in ipMoveSamples)
		{
			if (excludedIps.Contains(ipMoveSample.Key))
			{
				continue;
			}
			foreach (double item3 in ipMoveSample.Value)
			{
				double num = item3;
				if (num > collectMaxMoveSpeed)
				{
					collectMaxMoveSpeed = num;
				}
				collectMoveSamples++;
			}
		}
	}

	public Dictionary<string, IntervalStat> GetCollectStats()
	{
		lock (collectMutex)
		{
			RebuildGlobalStatsLocked();
			return new Dictionary<string, IntervalStat>(collectStats);
		}
	}

	public double GetCollectMaxMoveSpeed()
	{
		lock (collectMutex)
		{
			RebuildGlobalStatsLocked();
			return collectMaxMoveSpeed;
		}
	}

	public int GetCollectMoveSamples()
	{
		lock (collectMutex)
		{
			RebuildGlobalStatsLocked();
			return collectMoveSamples;
		}
	}

	public MoveSnapshot GetMoveSnapshot()
	{
		lock (collectMutex)
		{
			List<double> list = new List<double>();
			foreach (KeyValuePair<string, List<double>> ipMoveSample in ipMoveSamples)
			{
				if (!excludedIps.Contains(ipMoveSample.Key))
				{
					list.AddRange(ipMoveSample.Value);
				}
			}
			MoveSnapshot moveSnapshot = new MoveSnapshot();
			moveSnapshot.Samples = list.Count;
			foreach (double item in list)
			{
				double num = item;
				if (num > moveSnapshot.Max)
				{
					moveSnapshot.Max = num;
				}
			}
			if (list.Count > 0)
			{
				list.Sort();
				int num2 = (int)Math.Ceiling((double)list.Count * 0.98) - 1;
				if (num2 < 0)
				{
					num2 = 0;
				}
				if (num2 >= list.Count)
				{
					num2 = list.Count - 1;
				}
				moveSnapshot.P98 = list[num2];
			}
			return moveSnapshot;
		}
	}

	public void ResetCollectStats()
	{
		lock (collectMutex)
		{
			collectStats.Clear();
			collectMaxMoveSpeed = 0.0;
			collectMoveSamples = 0;
			ipSamples.Clear();
			ipMoveSamples.Clear();
		}
	}

	private void PruneIpSamples(string ip)
	{
		lock (collectMutex)
		{
			ipSamples.Remove(ip);
			ipMoveSamples.Remove(ip);
		}
	}

	public void SetExcludeIp(string ip, bool exclude)
	{
		lock (collectMutex)
		{
			if (exclude)
			{
				excludedIps.Add(ip);
			}
			else
			{
				excludedIps.Remove(ip);
			}
		}
	}

	public bool IsIpExcluded(string ip)
	{
		lock (collectMutex)
		{
			return excludedIps.Contains(ip);
		}
	}

	public List<string> ListExcludedIps()
	{
		lock (collectMutex)
		{
			return new List<string>(excludedIps);
		}
	}

	public void SetExcludedIps(IEnumerable<string> ips)
	{
		lock (collectMutex)
		{
			excludedIps.Clear();
			foreach (string ip in ips)
			{
				excludedIps.Add(ip);
			}
		}
	}

	private static long MedianOf(List<long> sorted)
	{
		if (sorted.Count == 0)
		{
			return 0L;
		}
		sorted.Sort();
		int count = sorted.Count;
		return (count % 2 == 1) ? sorted[count / 2] : ((sorted[count / 2 - 1] + sorted[count / 2]) / 2);
	}

	private Dictionary<string, long> GlobalMediansLocked()
	{
		Dictionary<string, List<long>> dictionary = new Dictionary<string, List<long>>();
		foreach (KeyValuePair<string, Dictionary<string, List<long>>> ipSample in ipSamples)
		{
			if (excludedIps.Contains(ipSample.Key))
			{
				continue;
			}
			foreach (KeyValuePair<string, List<long>> item in ipSample.Value)
			{
				if (!dictionary.TryGetValue(item.Key, out var value))
				{
					value = new List<long>();
					dictionary[item.Key] = value;
				}
				value.AddRange(item.Value);
			}
		}
		Dictionary<string, long> dictionary2 = new Dictionary<string, long>();
		foreach (KeyValuePair<string, List<long>> item2 in dictionary)
		{
			dictionary2[item2.Key] = MedianOf(item2.Value);
		}
		return dictionary2;
	}

	private static double AvgLastN(List<long> lst, int n)
	{
		if (lst == null || lst.Count == 0)
		{
			return 0.0;
		}
		int num = lst.Count - n;
		if (num < 0)
		{
			num = 0;
		}
		long num2 = 0L;
		int num3 = 0;
		for (int i = num; i < lst.Count; i++)
		{
			num2 += lst[i];
			num3++;
		}
		return (num3 == 0) ? 0.0 : ((double)num2 / (double)num3);
	}

	private Dictionary<string, Dictionary<string, List<long>>> CloneIpSamplesLocked()
	{
		Dictionary<string, Dictionary<string, List<long>>> dictionary = new Dictionary<string, Dictionary<string, List<long>>>();
		foreach (KeyValuePair<string, Dictionary<string, List<long>>> ipSample in ipSamples)
		{
			Dictionary<string, List<long>> dictionary2 = new Dictionary<string, List<long>>();
			foreach (KeyValuePair<string, List<long>> item in ipSample.Value)
			{
				dictionary2[item.Key] = new List<long>(item.Value);
			}
			dictionary[ipSample.Key] = dictionary2;
		}
		return dictionary;
	}

	private static Dictionary<string, long> GlobalMediansOf(Dictionary<string, Dictionary<string, List<long>>> snapIp, HashSet<string> snapEx)
	{
		Dictionary<string, List<long>> dictionary = new Dictionary<string, List<long>>();
		foreach (KeyValuePair<string, Dictionary<string, List<long>>> item in snapIp)
		{
			if (snapEx.Contains(item.Key))
			{
				continue;
			}
			foreach (KeyValuePair<string, List<long>> item2 in item.Value)
			{
				if (!dictionary.TryGetValue(item2.Key, out var value))
				{
					value = new List<long>();
					dictionary[item2.Key] = value;
				}
				value.AddRange(item2.Value);
			}
		}
		Dictionary<string, long> dictionary2 = new Dictionary<string, long>();
		foreach (KeyValuePair<string, List<long>> item3 in dictionary)
		{
			dictionary2[item3.Key] = MedianOf(item3.Value);
		}
		return dictionary2;
	}

	public List<AbnormalRow> ScanAbnormal()
	{
		Dictionary<string, Dictionary<string, List<long>>> dictionary;
		HashSet<string> hashSet;
		lock (collectMutex)
		{
			dictionary = CloneIpSamplesLocked();
			hashSet = new HashSet<string>(excludedIps);
		}
		List<AbnormalRow> list = new List<AbnormalRow>();
		Dictionary<string, long> dictionary2 = GlobalMediansOf(dictionary, hashSet);
		foreach (KeyValuePair<string, Dictionary<string, List<long>>> item in dictionary)
		{
			string key = item.Key;
			if (hashSet.Contains(key))
			{
				continue;
			}
			foreach (KeyValuePair<string, List<long>> item2 in item.Value)
			{
				string key2 = item2.Key;
				if (!ABNORMAL_BUCKETS.Contains(key2))
				{
					continue;
				}
				List<long> value = item2.Value;
				if (!dictionary2.TryGetValue(key2, out var value2) || value2 <= 0 || value.Count < 5)
				{
					continue;
				}
				long num = long.MaxValue;
				foreach (long item3 in value)
				{
					if (item3 < num)
					{
						num = item3;
					}
				}
				if ((double)num < (double)value2 * 0.5)
				{
					AbnormalRow abnormalRow = new AbnormalRow();
					abnormalRow.Ip = key;
					abnormalRow.Name = NamesForIpLocked(key);
					abnormalRow.Bucket = key2;
					abnormalRow.MinInterval = num;
					abnormalRow.Median = value2;
					abnormalRow.Ratio = (double)num / (double)value2;
					abnormalRow.Samples = value.Count;
					abnormalRow.Avg20 = AvgLastN(value, 20);
					list.Add(abnormalRow);
				}
			}
		}
		return list;
	}

	private bool ShouldAutoBanGiven(string ip, Dictionary<string, long> medians)
	{
		if (!ipSamples.TryGetValue(ip, out var value))
		{
			return false;
		}
		if (!value.TryGetValue("attack", out var value2))
		{
			return false;
		}
		if (value2.Count < 60)
		{
			return false;
		}
		if (!medians.TryGetValue("attack", out var value3) || value3 <= 0)
		{
			return false;
		}
		int num = value2.Count - 60;
		for (int i = 0; i < 3; i++)
		{
			long num2 = 0L;
			for (int j = num + i * 20; j < num + (i + 1) * 20; j++)
			{
				num2 += value2[j];
			}
			double num3 = (double)num2 / 20.0;
			if (num3 >= (double)value3 * 0.5)
			{
				return false;
			}
		}
		return true;
	}

	private string NamesForIpLocked(string ip)
	{
		List<string> list = new List<string>();
		lock (sessMutex)
		{
			foreach (Session value in sessions.Values)
			{
				if (value.ip == ip && value.charName.Length > 0 && !list.Contains(value.charName))
				{
					list.Add(value.charName);
				}
			}
		}
		return string.Join(",", list.ToArray());
	}

	private void WriteAbnormalReport(AbnormalRow r, string action)
	{
		try
		{
			string path = Path.Combine(Util.AppDir(), "异常报告.csv");
			bool flag = File.Exists(path);
			string text = string.Format("{0},{1},{2},{3},{4},{5},{6:P0},{7},{8}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), (r.Name.Length > 0) ? r.Name : "-", r.Ip, r.Bucket, r.MinInterval, r.Median, r.Ratio, r.Samples, action);
			lock (captureLock)
			{
				if (!flag)
				{
					File.WriteAllText(path, "时间,玩家名,IP,动作桶,该IP最小间隔ms,全体中位数ms,偏差%,样本数,处理动作\n", Encoding.UTF8);
				}
				File.AppendAllText(path, text + "\n", Encoding.UTF8);
			}
		}
		catch
		{
		}
	}

	public List<string> EvaluateAbnormal(List<AbnormalRow> rows, bool doAutoBan, out List<AbnormalRow> autoBanRows)
	{
		autoBanRows = new List<AbnormalRow>();
		List<string> list = new List<string>();
		bool lockTaken = false;
		object obj = default(object);
		Dictionary<string, long> medians;
		try
		{
			Monitor.Enter(obj = collectMutex, ref lockTaken);
			medians = GlobalMediansLocked();
		}
		finally
		{
			if (lockTaken)
			{
				Monitor.Exit(obj);
			}
		}
		foreach (AbnormalRow row in rows)
		{
			bool lockTaken2 = false;
			bool flag;
			try
			{
				Monitor.Enter(obj = collectMutex, ref lockTaken2);
				flag = ShouldAutoBanGiven(row.Ip, medians);
			}
			finally
			{
				if (lockTaken2)
				{
					Monitor.Exit(obj);
				}
			}
			if (!flag)
			{
				continue;
			}
			autoBanRows.Add(row);
			if (doAutoBan)
			{
				if (row.Name.Length > 0 && IsWhitelisted(null, row.Name))
				{
					WriteAbnormalReport(row, "白名单豁免");
					list.Add($"[异常自动封] 规则=异常IP自动拉黑 角色={row.Name} IP={row.Ip} 判定=命中角色白名单 处置=豁免(只记录不封) 代码=Gate.EvaluateAbnormal 配置=Whitelist.Chars");
					continue;
				}
				BanIp(row.Ip, banMinutes);
				WriteAbnormalReport(row, "自动拉黑");
				list.Add($"[异常自动封] 规则=异常IP自动拉黑 角色={row.Name} IP={row.Ip} 桶={row.Bucket} 该IP最小间隔={row.MinInterval}ms 全体中位数={row.Median}ms 处置=拉黑+写异常报表 代码=Gate.EvaluateAbnormal 配置=AutoBanAbnormal");
			}
		}
		return list;
	}

	public void ManualBanAbnormal(AbnormalRow r)
	{
		BanIp(r.Ip, banMinutes);
		WriteAbnormalReport(r, "手动拉黑");
		Log($"[异常手动封] 规则=异常IP手动拉黑 角色={r.Name} IP={r.Ip} 桶={r.Bucket} 该IP最小间隔={r.MinInterval}ms 全体中位数={r.Median}ms 处置=拉黑+写异常报表 代码=Gate.ManualBanAbnormal");
	}

	public void ExcludeAbnormal(AbnormalRow r)
	{
		SetExcludeIp(r.Ip, exclude: true);
		WriteAbnormalReport(r, "排除统计");
		Log($"[异常排除] 规则=异常IP排除统计 角色={r.Name} IP={r.Ip} 桶={r.Bucket} 处置=排除在统计之外(不封) 代码=Gate.ExcludeAbnormal");
	}

	private void LogUnknownIdent(int ident, byte[] body)
	{
		if (ident <= 0)
		{
			return;
		}
		lock (unknownIdentLock)
		{
			if (!unknownIdents.TryGetValue(ident, out var value))
			{
				value = new UnknownIdentStat();
				value.Count = 1;
				value.FirstSec = NowSec;
				value.LastSec = NowSec;
				int num = Math.Min(body.Length, 64);
				value.SampleHex = Bin.Hex(Bin.Slice(body, 0, num));
				StringBuilder stringBuilder = new StringBuilder();
				for (int i = 0; i < num; i++)
				{
					char c = (char)body[i];
					stringBuilder.Append((c >= ' ' && c < '\u007f') ? c : '.');
				}
				value.SampleAscii = stringBuilder.ToString();
				unknownIdents[ident] = value;
			}
			else
			{
				value.Count++;
				value.LastSec = NowSec;
			}
		}
	}

	public List<string> ListUnknownIdents()
	{
		List<string> list = new List<string>();
		lock (unknownIdentLock)
		{
			foreach (KeyValuePair<int, UnknownIdentStat> unknownIdent in unknownIdents)
			{
				list.Add($"ident={unknownIdent.Key} 次数={unknownIdent.Value.Count} 首见{NowSec - unknownIdent.Value.FirstSec:0}s前 末见{NowSec - unknownIdent.Value.LastSec:0}s前 样本ASCII={unknownIdent.Value.SampleAscii}");
			}
		}
		list.Sort();
		return list;
	}

	public string BuildExportReport()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("========================================================");
		stringBuilder.AppendLine("攻速网关 数据导出");
		stringBuilder.AppendLine("导出时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
		stringBuilder.AppendLine("========================================================");
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("【一】行为采集统计(供一键校准, 已排除被排除IP)");
		stringBuilder.AppendLine("--------------------------------------------------------");
		Dictionary<string, IntervalStat> dictionary = GetCollectStats();
		string[] array = new string[9] { "attack", "skill", "cast", "cure", "buy", "trade", "chat", "npc", "merchantdlg" };
		string[] array2 = new string[8] { "攻击", "技能", "施法", "喝药/道具", "商城购买", "交易", "聊天", "NPC点击" };
		stringBuilder.AppendLine("动作桶        最小(ms)  最大(ms)  平均(ms)  样本数");
		for (int i = 0; i < array.Length; i++)
		{
			if (dictionary.TryGetValue(array[i], out var value) && value.Count > 0)
			{
				stringBuilder.AppendLine($"{array2[i],-12} {value.Min,7} {value.Max,8} {(double)value.Sum / (double)value.Count,8:0} {value.Count,8}");
			}
			else
			{
				stringBuilder.AppendLine(string.Format("{0,-12} {1,7} {2,8} {3,8} {4,8}", array2[i], "-", "-", "-", 0));
			}
		}
		double num = GetCollectMaxMoveSpeed();
		int num2 = GetCollectMoveSamples();
		stringBuilder.AppendLine();
		stringBuilder.AppendLine($"移动速度: 实测最大 {num:0.0} 格/秒, 样本 {num2} 个");
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("【二】异常检测结果(仅 attack/skill 连续动作)");
		stringBuilder.AppendLine("--------------------------------------------------------");
		List<AbnormalRow> list = ScanAbnormal();
		if (list.Count == 0)
		{
			stringBuilder.AppendLine("(无)");
		}
		else
		{
			stringBuilder.AppendLine("玩家        IP                  桶       最小(ms)  中位数(ms)  偏差   样本  20样本均");
			foreach (AbnormalRow item in list)
			{
				stringBuilder.AppendLine(string.Format("{0,-10} {1,-19} {2,-7} {3,7} {4,10} {5,6:P0} {6,6} {7,7:0}", (item.Name.Length > 0) ? item.Name : "-", item.Ip, item.Bucket, item.MinInterval, item.Median, item.Ratio, item.Samples, item.Avg20));
			}
		}
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("【三】未登记 ident(上行封包里未进检测表的动作)");
		stringBuilder.AppendLine("--------------------------------------------------------");
		List<string> list2 = new List<string>();
		lock (unknownIdentLock)
		{
			foreach (KeyValuePair<int, UnknownIdentStat> unknownIdent in unknownIdents)
			{
				list2.Add($"ident={unknownIdent.Key} 次数={unknownIdent.Value.Count} 首见{NowSec - unknownIdent.Value.FirstSec:0}s前 末见{NowSec - unknownIdent.Value.LastSec:0}s前\n    ASCII={unknownIdent.Value.SampleAscii}\n    HEX={unknownIdent.Value.SampleHex}");
			}
		}
		list2.Sort();
		if (list2.Count == 0)
		{
			stringBuilder.AppendLine("(无)");
		}
		else
		{
			foreach (string item2 in list2)
			{
				stringBuilder.AppendLine(item2);
			}
		}
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("【四】排除统计名单");
		stringBuilder.AppendLine("--------------------------------------------------------");
		List<string> list3 = ListExcludedIps();
		if (list3.Count == 0)
		{
			stringBuilder.AppendLine("(空)");
		}
		else
		{
			stringBuilder.AppendLine(string.Join(",", list3.ToArray()));
		}
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("========================================================");
		return stringBuilder.ToString();
	}

	private static HashSet<int> BuildAttackIdents()
	{
		HashSet<int> hashSet = new HashSet<int>();
		foreach (KeyValuePair<int, string> item in ACTION_BUCKET)
		{
			if (item.Value == "attack" || item.Value == "skill")
			{
				hashSet.Add(item.Key);
			}
		}
		hashSet.Add(3035);
		return hashSet;
	}

	private static bool IsGamePlayIdent(int ident, string bucket)
	{
		if (bucket != null)
		{
			return true;
		}
		return GAMEPLAY_IDENTS.Contains(ident);
	}

	public Gate(GateConfig c, Action<string> log)
	{
		cfg = c;
		logCb = log;
		banFilePath = Path.Combine(Util.AppDir(), "banlists.txt");
		warnFilePath = Path.Combine(Util.AppDir(), "warn.log");
		LoadBans();
		SyncWhitelist(c);
		moveSpeedLimit = c.MoveSpeedLimit;
		manualMoveSpeed = c.ManualMoveSpeed;
		manualCastInterval = c.ManualCastInterval;
		manualBurstInterval = c.ManualBurstInterval;
		burstStreak = c.BurstStreak;
		violationWindowMs = c.ViolationWindowMs;
		maxFrameBody = c.MaxFrameBody;
		maxAttackBodyLen = c.MaxAttackBodyLen;
		maxAttackCmdsPerFrame = c.MaxAttackCmdsPerFrame;
		maxAttacksPerSec = c.MaxAttacksPerSec;
		npcTime = c.NpcTime;
		merchantDlgTime = c.MerchantDlgTime;
		queryBagInterval = c.QueryBagInterval;
		pileUpInterval = c.PileUpInterval;
		newMailInterval = c.NewMailInterval;
		timeout0Ms = c.Timeout0;
		timeout1Ms = c.Timeout1;
		shopTime = c.ShopTime;
		tradeInterval = c.TradeInterval;
		chatInterval = c.ChatInterval;
		ccThreshold = c.CcThreshold;
		ccWindowSec = c.CcWindowSec;
		attackPosCheck = c.AttackPosCheck;
		attackPosTolerance = c.AttackPosTolerance;
		teleportGraceSec = c.TeleportGraceSec;
		teleportBanStreak = c.TeleportBanStreak;
		teleportStreakWindowSec = c.TeleportStreakWindowSec;
		persistentSuspicion = c.PersistentSuspicion;
		suspicionBanAt = c.SuspicionBanAt;
		suspicionDecaySec = c.SuspicionDecaySec;
		maxRbufBytes = c.MaxRbufBytes;
		maxConnPerIp = c.MaxConnPerIp;
		maxPktPerSec = c.MaxPktPerSec;
		maxBytesPerSec = c.MaxBytesPerSec;
		suspiciousCapture = c.SuspiciousCapture;
		chatCheck = c.ChatCheck;
		capMode = ((c.CapMode == null) ? "violation" : c.CapMode.Trim().ToLowerInvariant());
		if (capMode != "violation" && capMode != "all" && capMode != "off")
		{
			capMode = "violation";
		}
		capRingN = ((c.CapRingFrames > 20) ? Math.Min(c.CapRingFrames, 2000) : 20);
		capTailN = ((c.CapTailFrames >= 0) ? Math.Min(c.CapTailFrames, 500) : 30);
		capMaxFileBytes = (long)Math.Max(1, c.CapMaxFileMB) * 1024L * 1024;
		capTotalBytes = (long)Math.Max(1, c.CapTotalMB) * 1024L * 1024;
		capKeepDays = Math.Max(0, c.CapKeepDays);
		progressiveLimit = c.ProgressiveLimit;
		strictSeqCheck = c.StrictSeqCheck;
		collectEnabled = c.AutoCollect;
		autoBanAbnormal = c.AutoBanAbnormal;
		autoBanDim = (string.IsNullOrEmpty(c.AutoBanDim) ? "ip" : c.AutoBanDim.Trim().ToLowerInvariant());
		if (autoBanDim != "char")
		{
			autoBanDim = "ip";
		}
		standOffEnabled = c.StandOff;
		standOffSafeZone = c.StandOffSafeZone;
		standOffMinLevel = c.StandOffMinLevel;
		kickMsg = c.KickMsg;
		if (!string.IsNullOrEmpty(c.ExcludeIps))
		{
			string[] array = c.ExcludeIps.Split(',');
			foreach (string text in array)
			{
				string text2 = text.Trim();
				if (text2.Length > 0)
				{
					excludedIps.Add(text2);
				}
			}
		}
		captureDir = Path.Combine(Util.AppDir(), "packet_capture");
		sw.Start();
	}

	public void ApplyLogCat(bool[] show, bool[] save, int keepDays, int maxMB)
	{
		if (show != null && show.Length == 10)
		{
			for (int i = 0; i < 10; i++)
			{
				catShow[i] = show[i];
			}
		}
		if (save != null && save.Length == 10)
		{
			for (int i = 0; i < 10; i++)
			{
				catSave[i] = save[i];
			}
		}
		if (keepDays >= 0)
		{
			logKeepDays = keepDays;
		}
		if (maxMB >= 1)
		{
			logMaxFileMB = maxMB;
		}
	}

	private static string Who(Session s)
	{
		if (s == null)
		{
			return "角色=(未知) IP=(未知) nSock=0";
		}
		return "角色=" + (string.IsNullOrEmpty(s.charName) ? "(未进游戏)" : s.charName) + " IP=" + s.ip + " nSock=" + s.nSock;
	}

	private void Log(string msg)
	{
		if (!string.IsNullOrEmpty(msg))
		{
			int num = LogCat.Classify(msg);
			if (catSave[num])
			{
				EnqCat(num, msg);
			}
			if (catShow[num])
			{
				logCb(msg);
			}
		}
	}

	private void Warn(string type, string msg)
	{
		string text = string.Format("[{0}] [{1}] {2}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), type, msg);
		lock (warnLock)
		{
			LogFiles.RotateIfNeeded(warnFilePath);
			try
			{
				File.AppendAllText(warnFilePath, text + "\r\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			}
			catch
			{
			}
			long nowMs = NowMs;
			if (warnCb != null && (!warnLastPop.TryGetValue(type, out var value) || nowMs - value >= 60000))
			{
				warnLastPop[type] = nowMs;
				try
				{
					warnCb(type, msg);
				}
				catch
				{
				}
			}
		}
		try
		{
			Log("⚠ 告警 [" + type + "] " + msg + " 处置=已写warn.log+弹窗提醒 代码=Gate.Warn");
		}
		catch
		{
		}
	}

	public List<Session> ListSessions()
	{
		lock (sessMutex)
		{
			return new List<Session>(sessions.Values);
		}
	}

	public void ApplyTimeout1ToLive()
	{
		int receiveTimeout = ((timeout1Ms > 0) ? timeout1Ms : 0);
		foreach (Session item in ListSessions())
		{
			try
			{
				item.sock.ReceiveTimeout = receiveTimeout;
			}
			catch
			{
			}
		}
	}

	private void EnqCap(string absDir, string fileName, string line)
	{
		capQ.Enqueue(new string[3]
		{
			absDir ?? "",
			fileName ?? "cap.txt",
			line ?? ""
		});
	}

	private void EnqCat(int cat, string line)
	{
		if (catWriterThread != null)
		{
			catQ.Enqueue(new string[2]
			{
				cat.ToString(),
				line
			});
		}
	}

	private void StartCatWriter()
	{
		if (catWriterThread == null)
		{
			catWriterOn = true;
			Thread thread = new Thread(CatWriterLoop);
			thread.IsBackground = true;
			thread.Start();
			catWriterThread = thread;
		}
	}

	private void StopCatWriter()
	{
		catWriterOn = false;
	}

	private void CatWriterLoop()
	{
		while (catWriterOn)
		{
			int num = 0;
			string[] result;
			while (catQ.TryDequeue(out result))
			{
				WriteCatItem(result[0], result[1]);
				num++;
				if (num >= 300)
				{
					num = 0;
					Thread.Sleep(1);
				}
			}
			if (NowSec - lastCatSweepSec > 600.0)
			{
				lastCatSweepSec = NowSec;
				SweepCatLog();
			}
			if (catQ.IsEmpty)
			{
				Thread.Sleep(150);
			}
		}
		catWriterThread = null;
	}

	private void WriteCatItem(string catStr, string line)
	{
		if (!int.TryParse(catStr, out var result) || result < 0 || result >= 10)
		{
			return;
		}
		try
		{
			string text = Path.Combine(Path.Combine(Util.AppDir(), "日志"), LogCat.Folders[result]);
			Directory.CreateDirectory(text);
			string text2 = DateTime.Now.ToString("yyyyMMdd");
			long num = (long)Math.Max(1, logMaxFileMB) * 1024L * 1024;
			string text3 = LogCat.Folders[result] + "_" + text2;
			string text4 = Path.Combine(text, text3 + ".log");
			for (int i = 2; i <= 99; i++)
			{
				FileInfo fileInfo = new FileInfo(text4);
				if (!fileInfo.Exists || fileInfo.Length < num)
				{
					break;
				}
				text4 = Path.Combine(text, text3 + "_" + i + ".log");
			}
			File.AppendAllText(text4, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + "\r\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		}
		catch
		{
		}
	}

	private void SweepCatLog()
	{
		try
		{
			int num = logKeepDays;
			if (num <= 0)
			{
				return;
			}
			string path = Path.Combine(Util.AppDir(), "日志");
			if (!Directory.Exists(path))
			{
				return;
			}
			DateTime dateTime = DateTime.Now.Date.AddDays(-(num - 1));
			string[] files = Directory.GetFiles(path, "*.log", SearchOption.AllDirectories);
			for (int i = 0; i < files.Length; i++)
			{
				try
				{
					string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(files[i]);
					for (int j = 0; j < 10; j++)
					{
						string text = LogCat.Folders[j] + "_";
						if (fileNameWithoutExtension.Length > text.Length && fileNameWithoutExtension.IndexOf(text, StringComparison.Ordinal) == 0)
						{
							string text2 = fileNameWithoutExtension.Substring(text.Length);
							if (text2.Length >= 8 && DateTime.TryParseExact(text2.Substring(0, 8), "yyyyMMdd", null, DateTimeStyles.None, out var result) && result < dateTime)
							{
								File.Delete(files[i]);
							}
							break;
						}
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}

	private void StartCapWriter()
	{
		if (capWriterThread == null)
		{
			capWriterOn = true;
			Thread thread = new Thread(CapWriterLoop);
			thread.IsBackground = true;
			thread.Start();
			capWriterThread = thread;
		}
	}

	private void CapWriterLoop()
	{
		while (capWriterOn)
		{
			int num = 0;
			string[] result;
			while (capQ.TryDequeue(out result))
			{
				WriteCapItem(result[0], result[1], result[2]);
				num++;
				if (num >= 300)
				{
					num = 0;
					Thread.Sleep(1);
				}
			}
			double nowSec = NowSec;
			if (nowSec - lastCapSweepSec > 600.0)
			{
				lastCapSweepSec = nowSec;
				SweepCapture();
				SweepDisconnLog();
			}
			if (capQ.IsEmpty)
			{
				Thread.Sleep(150);
			}
		}
		capWriterThread = null;
	}

	private void WriteCapItem(string absDir, string fileName, string line)
	{
		try
		{
			try
			{
				Directory.CreateDirectory(absDir);
			}
			catch
			{
				return;
			}
			string text = Path.Combine(absDir, fileName);
			lock (capRollLock)
			{
				try
				{
					FileInfo fileInfo = new FileInfo(text);
					if (fileInfo.Exists && fileInfo.Length >= capMaxFileBytes)
					{
						if (!capRollSeq.TryGetValue(text, out var value))
						{
							value = 0;
						}
						value++;
						capRollSeq[text] = value;
						text = Path.Combine(absDir, Path.GetFileNameWithoutExtension(fileName) + "_" + value + Path.GetExtension(fileName));
					}
					File.AppendAllText(text, line, Encoding.UTF8);
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}

	private void LogDisconn(Session sess, string kind, string src, string why, string code)
	{
		if (sess == null)
		{
			return;
		}
		try
		{
			if (!cfg.DisconnLog)
			{
				return;
			}
			long num = ((sess.connStartMs > 0) ? ((NowMs - sess.connStartMs) / 1000) : 0);
			object obj;
			switch (kind)
			{
			default:
				obj = "仅记录不断开";
				break;
			case "踢下线":
			case "封禁":
			case "顶号":
			case "正常退出":
				obj = "断开连接";
				break;
			}
			string text = (string)obj;
			string text2 = string.Format("[{0}] [断开] 类型={1} 原因={2} 来源={3} 角色={4} IP={5} nSock={6} 在线={7}s 处置={8} 代码={9}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), kind, why, src, (sess.charName.Length > 0) ? sess.charName : "(未进游戏)", sess.ip, sess.nSock, num, text, code);
			lock (disconnLock)
			{
				string path = Util.AppDir();
				string text3 = DateTime.Now.ToString("yyyyMMdd");
				long num2 = (long)Math.Max(1, cfg.DisconnLogMaxMB) * 1024L * 1024;
				string text4 = Path.Combine(path, "disconnect_" + text3 + ".log");
				for (int i = 2; i <= 99; i++)
				{
					FileInfo fileInfo = new FileInfo(text4);
					if (!fileInfo.Exists || fileInfo.Length < num2)
					{
						break;
					}
					text4 = Path.Combine(path, "disconnect_" + text3 + "_" + i + ".log");
				}
				File.AppendAllText(text4, text2 + "\r\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			}
			Log(text2);
		}
		catch
		{
		}
	}

	private void SweepDisconnLog()
	{
		try
		{
			int disconnLogKeepDays = cfg.DisconnLogKeepDays;
			if (disconnLogKeepDays <= 0)
			{
				return;
			}
			DateTime dateTime = DateTime.Now.Date.AddDays(-(disconnLogKeepDays - 1));
			string[] files = Directory.GetFiles(Util.AppDir(), "disconnect_*.log");
			for (int i = 0; i < files.Length; i++)
			{
				try
				{
					string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(files[i]);
					if (fileNameWithoutExtension.Length >= 19 && DateTime.TryParseExact(fileNameWithoutExtension.Substring(11, 8), "yyyyMMdd", null, DateTimeStyles.None, out var result) && result < dateTime)
					{
						File.Delete(files[i]);
						Log("[断开日志清理] 规则=断开日志保留" + disconnLogKeepDays + "天 处置=删除过期文件 " + Path.GetFileName(files[i]) + " 代码=Gate.SweepDisconnLog 配置=DisconnLogKeepDays");
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}

	private void SweepCapture()
	{
		try
		{
			if (!Directory.Exists(captureDir))
			{
				return;
			}
			long num = 0L;
			List<FileInfo> list = new List<FileInfo>();
			string[] files = Directory.GetFiles(captureDir, "*", SearchOption.AllDirectories);
			foreach (string fileName in files)
			{
				try
				{
					list.Add(new FileInfo(fileName));
				}
				catch
				{
				}
			}
			List<FileInfo> list2 = new List<FileInfo>();
			DateTime dateTime = DateTime.Now.AddDays(-capKeepDays);
			foreach (FileInfo item in list)
			{
				num += item.Length;
				if (capKeepDays > 0 && item.LastWriteTime < dateTime)
				{
					try
					{
						long length = item.Length;
						item.Delete();
						num -= length;
						Log("[抓包清理] 过期删除 " + item.Name);
					}
					catch
					{
						list2.Add(item);
					}
				}
				else
				{
					list2.Add(item);
				}
			}
			if (num <= capTotalBytes)
			{
				return;
			}
			list2.Sort((FileInfo a, FileInfo b) => a.LastWriteTime.CompareTo(b.LastWriteTime));
			foreach (FileInfo item2 in list2)
			{
				if (num <= capTotalBytes)
				{
					break;
				}
				try
				{
					long length = item2.Length;
					item2.Delete();
					num -= length;
					Log("[抓包清理] 容量回收 " + item2.Name);
				}
				catch
				{
					break;
				}
			}
		}
		catch
		{
		}
	}

	private void MigrateLegacyCapture()
	{
		try
		{
			Directory.CreateDirectory(captureDir);
			string path = Path.Combine(captureDir, ".migrated_v2");
			if (File.Exists(path))
			{
				return;
			}
			string text = DateTime.Now.ToString("yyyyMMdd_HHmmss");
			string[] array = new string[2] { "suspicious", "banned" };
			foreach (string text2 in array)
			{
				string text3 = Path.Combine(captureDir, text2);
				if (Directory.Exists(text3))
				{
					try
					{
						Directory.Move(text3, Path.Combine(captureDir, "archive_旧格式_" + text + "_" + text2));
						Log("[抓包v2] 已归档旧录像目录: " + text2);
					}
					catch
					{
					}
				}
			}
			File.WriteAllText(path, "capture v2 snapshot mode\r\n", Encoding.UTF8);
		}
		catch
		{
		}
	}

	private void PushRing(Session sess, string stream, byte[] data, string note)
	{
		if (sess == null || data == null || data.Length > 4096)
		{
			return;
		}
		lock (sess.capRingLock)
		{
			sess.capRing.Add(new object[4] { NowMs, stream, data, note });
			while (sess.capRing.Count > capRingN)
			{
				sess.capRing.RemoveAt(0);
			}
		}
	}

	private static string BuildCapLine(string tag, Session sess, string stream, byte[] data, string note)
	{
		string text = DateTime.Now.ToString("HH:mm:ss") + "." + DateTime.Now.Millisecond.ToString("D3");
		return string.Format("[{0}] {1} nSock={2} len={3} {4}\n{5}\n\n", text, ((tag.Length > 0) ? (tag + " ") : "") + stream, sess.nSock, data.Length, note, Bin.Hex(data));
	}

	private void SessionFrame(Session sess, string stream, byte[] data, string note)
	{
		bool flag = IsPlayerCaptured(sess.charName);
		if (capMode == "off" && !captureEnabled && !flag)
		{
			return;
		}
		try
		{
			PushRing(sess, stream, data, note);
			SnapFeed(sess, stream, data, note);
			if (flag || captureEnabled)
			{
				string line = BuildCapLine("", sess, stream, data, note);
				if (flag)
				{
					EnqCap(Path.Combine(Util.AppDir(), "玩家日志"), SanitizeFileName(sess.charName) + ".txt", line);
				}
				if (captureEnabled)
				{
					EnqCap(captureDir, stream + ".txt", line);
				}
			}
		}
		catch
		{
		}
	}

	private void ViolationSnapshot(Session sess, string reason)
	{
		try
		{
			if (!suspiciousCapture || capMode == "off")
			{
				return;
			}
			FlushSnapPend(sess);
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine("========================================================");
			stringBuilder.AppendLine("[快照] 时间=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " nSock=" + sess.nSock + " IP=" + sess.ip + " 角色=" + ((sess.charName.Length > 0) ? sess.charName : "(未命名)") + " 阶段=" + (sess.onM2 ? "游戏中" : "登录中"));
			stringBuilder.AppendLine("[原因] " + reason);
			stringBuilder.AppendLine("[前置缓冲] 共" + sess.capRing.Count + "帧(上限" + capRingN + ")");
			List<object[]> list;
			lock (sess.capRingLock)
			{
				list = new List<object[]>(sess.capRing);
			}
			long nowMs = NowMs;
			foreach (object[] item in list)
			{
				long num = (long)item[0];
				string text = DateTime.Now.AddMilliseconds(num - nowMs).ToString("HH:mm:ss.fff");
				byte[] array = (byte[])item[2];
				stringBuilder.AppendLine(string.Format("[前置 {0}] {1} len={2} {3}\n{4}", text, item[1], array.Length, (item[3] == null) ? "" : item[3].ToString(), Bin.Hex(array)));
			}
			sess.snapSb = stringBuilder;
			sess.snapReason = reason;
			sess.snapHasBack = true;
			sess.snapTailLeft = Math.Min(capTailN, 500);
			if (capTailN <= 0)
			{
				FinalizeSnap(sess);
			}
		}
		catch
		{
		}
	}

	private void SnapFeed(Session sess, string stream, byte[] data, string note)
	{
		if (sess.snapSb == null || !sess.snapHasBack)
		{
			return;
		}
		try
		{
			if (data != null && data.Length <= 8192)
			{
				string text = DateTime.Now.ToString("HH:mm:ss") + "." + DateTime.Now.Millisecond.ToString("D3");
				sess.snapSb.AppendLine(string.Format("[补录{0}] [{1}] {2} len={3} {4}\n{5}", sess.snapTailLeft, text, stream, data.Length, (note == null) ? "" : note, Bin.Hex(data)));
			}
			if (--sess.snapTailLeft <= 0)
			{
				FinalizeSnap(sess);
			}
		}
		catch
		{
		}
	}

	private void FinalizeSnap(Session sess)
	{
		if (sess.snapSb == null)
		{
			return;
		}
		string line;
		try
		{
			line = sess.snapSb.ToString() + "\r\n";
		}
		finally
		{
			sess.snapSb = null;
			sess.snapTailLeft = 0;
			sess.snapHasBack = false;
		}
		try
		{
			string text = DateTime.Now.ToString("MMdd");
			string text2 = sess.ip.Replace('.', '_') + ((sess.charName.Length > 0) ? ("_" + SanitizeFileName(sess.charName)) : "") + "_" + DateTime.Now.ToString("HHmmss") + ".txt";
			EnqCap(Path.Combine(captureDir, "violations\\" + text), text2, line);
			Log("[违规快照] 规则=违规取证快照 角色=" + ((sess.charName.Length > 0) ? sess.charName : "(未进游戏)") + " IP=" + sess.ip + " nSock=" + sess.nSock + " 触发原因=" + ((sess.snapReason == null) ? "?" : sess.snapReason) + " 处置=证据已归档 文件=packet_capture\\violations\\" + text + "\\" + text2 + " 代码=Gate.FinalizeSnap/Gate.ViolationSnapshot");
		}
		catch
		{
		}
	}

	private void FlushSnapPend(Session sess)
	{
		if (sess != null && sess.snapSb != null)
		{
			FinalizeSnap(sess);
		}
	}

	private void FlushOutQ(Session sess)
	{
		if (sess == null)
		{
			return;
		}
		for (int i = 0; i < 64; i++)
		{
			byte[] item;
			try
			{
				if (!sess.outQ.TryTake(out item))
				{
					break;
				}
			}
			catch
			{
				break;
			}
			bool flag;
			try
			{
				lock (sess.sendLock)
				{
					flag = SendAll(sess.sock, item);
				}
			}
			catch
			{
				flag = false;
			}
			if (!flag)
			{
				break;
			}
		}
	}

	private void SendKickMsg(Session sess, string why)
	{
		if (sess == null)
		{
			return;
		}
		FlushOutQ(sess);
		string s = (string.IsNullOrEmpty(kickMsg) ? ("检测到违规操作: " + why) : kickMsg.Replace("{reason}", why));
		try
		{
			byte[] bytes = Util.Gbk().GetBytes(s);
			byte[] array = new byte[12 + bytes.Length + 1];
			Bin.WriteU32(array, 0, 0u);
			Bin.WriteU16(array, 4, 100);
			Bin.WriteU16(array, 6, 14591);
			Bin.WriteU16(array, 8, 0);
			Bin.WriteU16(array, 10, 1);
			Buffer.BlockCopy(bytes, 0, array, 12, bytes.Length);
			byte[] data = WrapDown(sess, array);
			lock (sess.sendLock)
			{
				try
				{
					SendAll(sess.sock, data);
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}

	public void KickNow(Session sess, string why)
	{
		sess.noStandoff = true;
		sess.disconnKind = "踢下线";
		sess.disconnSrc = "网关";
		sess.disconnReason = why;
		Log("[踢下线] 规则=处罚性踢下线 " + Who(sess) + " 原因=" + why + " 处置=断开连接(不拉黑) 代码=Gate.KickNow");
		AuditLog.Write("踢人", "nSock=" + sess.nSock + " IP=" + sess.ip + " 角色=" + sess.charName + " 原因=" + why);
		SendKickMsg(sess, why);
		FlushSnapPend(sess);
		try
		{
			sess.sock.Close();
		}
		catch
		{
		}
	}

	private void Capture(string stream, int nSock, byte[] data, string note)
	{
		if (!captureEnabled)
		{
			return;
		}
		try
		{
			string text = DateTime.Now.ToString("HH:mm:ss") + "." + DateTime.Now.Millisecond.ToString("D3");
			string line = $"[{text}] nSock={nSock} len={data.Length} {note}\n{Bin.Hex(data)}\n\n";
			EnqCap(captureDir, stream + ".txt", line);
		}
		catch
		{
		}
	}

	private void CaptureFrame(string stream, byte[] data, int nSockHint)
	{
		string note = "";
		int num = 0;
		if (data.Length >= 16 && Bin.ReadU32(data, 0) == 866827127)
		{
			uint num2 = Bin.ReadU32(data, 4);
			num = (int)((num2 <= int.MaxValue) ? num2 : 0);
			int num3 = Bin.ReadU16(data, 8);
			int num4 = Bin.ReadU16(data, 10);
			int num5 = Bin.ReadU16(data, 12);
			int num6 = Bin.ReadU16(data, 14);
			if (!IDENT_NAMES.TryGetValue(num5, out var value))
			{
				value = num5.ToString();
			}
			note = $"ident={value}({num5}) g={num3} u={num4} len={num6}";
		}
		else if (data.Length >= 12 && Bin.ReadU32(data, 0) == 4282711876u)
		{
			int num7 = data[5];
			int num8 = Bin.ReadU16(data, 6);
			int num9 = Bin.ReadI32(data, 8);
			int key = ((data.Length >= 18) ? Bin.ReadI16(data, 16) : (-1));
			if (!CMD_NAMES.TryGetValue(num7, out var value2))
			{
				value2 = num7.ToString();
			}
			if (!MSG_NAMES.TryGetValue(key, out var value3))
			{
				value3 = key.ToString();
			}
			note = $"cmd={value2}({num7}) dataLen={num8} dataIndex={num9} msgid={value3}";
		}
		Session session = null;
		if (num > 0)
		{
			session = FindSession(num);
		}
		if (session != null)
		{
			SessionFrame(session, "int_" + stream, data, note);
		}
		else
		{
			Capture(stream, nSockHint, data, note);
		}
	}

	private void CapturePlayerInternal(string stream, byte[] data)
	{
		try
		{
			if (data.Length < 16 || Bin.ReadU32(data, 0) != 866827127)
			{
				return;
			}
			int num = (int)Bin.ReadU32(data, 4);
			if (num > 0)
			{
				Session session = FindSession(num);
				if (session != null)
				{
					SessionFrame(session, "int_" + stream, data, "");
				}
			}
		}
		catch
		{
		}
	}

	private void CaptureClientFrame(Session sess, string stream, byte[] data, string note)
	{
		SessionFrame(sess, stream, data, note);
	}

	public void SetCapture(bool enabled)
	{
		captureEnabled = enabled;
		if (captureEnabled)
		{
			try
			{
				Directory.CreateDirectory(captureDir);
				Log("全量抓包调试已开启(受单文件/总量限额约束), 目录: " + captureDir);
				return;
			}
			catch
			{
				captureEnabled = false;
				Log("抓包开启失败");
				return;
			}
		}
		Log("全量抓包已关闭(违规快照模式继续生效)");
	}

	private bool IsBanned(string ip)
	{
		if (IsWhitelisted(ip, null))
		{
			return false;
		}
		lock (banMutex)
		{
			if (!banList.TryGetValue(ip, out var value))
			{
				return false;
			}
			if (NowUnix < value)
			{
				return true;
			}
			banList.Remove(ip);
			return false;
		}
	}

	private static int ClampBanMinutes(int minutes)
	{
		if (minutes <= 0)
		{
			return minutes;
		}
		return (minutes > 5256000) ? 5256000 : minutes;
	}

	private void BanIp(string ip, int minutes, string why = "违规被封禁")
	{
		minutes = ClampBanMinutes(minutes);
		if (IsWhitelisted(ip, null))
		{
			Log("[自动封] 规则=自动拉黑(BanIp) IP=" + ip + " 判定=命中白名单 处置=豁免(只记录不封) 代码=Gate.BanIp 配置=Whitelist.AdminIps");
			return;
		}
		bool lockTaken = false;
		object obj = default(object);
		try
		{
			Monitor.Enter(obj = banMutex, ref lockTaken);
			banList[ip.ToLowerInvariant()] = NowUnix + (double)minutes * 60.0;
		}
		finally
		{
			if (lockTaken)
			{
				Monitor.Exit(obj);
			}
		}
		SaveBans();
		bool lockTaken2 = false;
		try
		{
			Monitor.Enter(obj = sessMutex, ref lockTaken2);
			foreach (Session item in new List<Session>(sessions.Values))
			{
				if (string.Equals(item.ip, ip, StringComparison.OrdinalIgnoreCase))
				{
					KickSessionDirect(item, why);
				}
			}
		}
		finally
		{
			if (lockTaken2)
			{
				Monitor.Exit(obj);
			}
		}
		Log("[自动封] 规则=检测达标拉黑(BanIp) IP=" + ip + " 时长=" + minutes + "分钟 原因=" + why + " 处置=拉黑+踢下线+封包快照 名单文件=banlists.txt 代码=Gate.BanIp 配置=BanMinutes");
		AuditLog.Write("封禁(自动)", "IP=" + ip + " " + minutes + "分钟 原因=" + why);
	}

	public void ManualBanIp(string ip, int minutes)
	{
		ManualBan("ip", ip, minutes, "手动封禁");
	}

	public void UnbanIp(string ip)
	{
		Unban("ip", ip);
	}

	public List<string> ListBannedIps()
	{
		return ListBans("ip");
	}

	public void ManualBan(string dim, string value, int minutes, string why)
	{
		minutes = ClampBanMinutes(minutes);
		value = value.Trim();
		if (value.Length == 0)
		{
			Log("[" + dim + "封禁] 规则=封禁名单写入 判定=值为空 处置=放弃(未写入) 代码=Gate.ManualBan");
			return;
		}
		double value2 = NowUnix + (double)minutes * 60.0;
		if (minutes <= 0)
		{
			value2 = NowUnix + 315360000.0;
		}
		dim = dim.ToLowerInvariant();
		string key = value.ToLowerInvariant();
		bool lockTaken = false;
		object obj = default(object);
		try
		{
			Monitor.Enter(obj = banMutex, ref lockTaken);
			if (dim == "char")
			{
				banChars[key] = value2;
			}
			else
			{
				dim = "ip";
				banList[key] = value2;
			}
		}
		finally
		{
			if (lockTaken)
			{
				Monitor.Exit(obj);
			}
		}
		SaveBans();
		Log("[" + dim + "封禁] 规则=封禁名单写入 目标=" + value + " 时长=" + ((minutes <= 0) ? "永久" : (minutes + "分钟")) + ((why.Length > 0) ? (" 原因:" + why) : "") + " 处置=踢下线+写入banlists.txt 代码=Gate.ManualBan");
		AuditLog.Write("封禁(手动)", dim + "=" + value + ((minutes <= 0) ? " 永久" : (" " + minutes + "分钟")) + ((why.Length > 0) ? (" 原因=" + why) : ""));
		bool lockTaken2 = false;
		try
		{
			Monitor.Enter(obj = sessMutex, ref lockTaken2);
			foreach (Session item in new List<Session>(sessions.Values))
			{
				if ((dim == "ip") ? string.Equals(item.ip, value, StringComparison.OrdinalIgnoreCase) : string.Equals(item.charName, value, StringComparison.OrdinalIgnoreCase))
				{
					KickSessionDirect(item, (minutes <= 0) ? "您已被管理员封禁" : ("您已被管理员封禁 " + minutes + " 分钟"));
				}
			}
		}
		finally
		{
			if (lockTaken2)
			{
				Monitor.Exit(obj);
			}
		}
	}

	private void AutoBan(Session sess, int minutes, string why = "违规被封禁")
	{
		if (sess != null)
		{
			if (sess.charName.Length > 0 && IsWhitelisted(null, sess.charName))
			{
				Log("[自动封] 规则=自动封号豁免 " + Who(sess) + " 判定=命中角色白名单 处置=豁免(只记录不封) 代码=Gate.AutoBan 配置=Whitelist.Chars");
			}
			else if (autoBanDim == "char" && sess.charName.Length > 0)
			{
				ManualBan("char", sess.charName, minutes, why);
			}
			else
			{
				BanIp(sess.ip, minutes, why);
			}
		}
	}

	public void Unban(string dim, string value)
	{
		value = value.Trim();
		if (value.Length == 0)
		{
			return;
		}
		dim = dim.ToLowerInvariant();
		string key = value.ToLowerInvariant();
		lock (banMutex)
		{
			if (dim == "char")
			{
				banChars.Remove(key);
			}
			else
			{
				banList.Remove(key);
			}
		}
		SaveBans();
		Log("[" + dim + "解封] 规则=封禁名单移除 目标=" + value + " 处置=已解封 代码=Gate.Unban");
		AuditLog.Write("解封", dim + "=" + value);
	}

	public List<string> ListBans(string dim)
	{
		dim = dim.ToLowerInvariant();
		Dictionary<string, double> dictionary = ((dim == "char") ? banChars : banList);
		List<string> list = new List<string>();
		lock (banMutex)
		{
			foreach (KeyValuePair<string, double> item in dictionary)
			{
				if (NowUnix < item.Value)
				{
					long num = (long)(item.Value - NowUnix);
					if (num >= 315360000)
					{
						list.Add(item.Key + "  (永久)");
						continue;
					}
					list.Add(item.Key + "  (剩余 " + num + " 秒)");
				}
			}
		}
		return list;
	}

	private void KickSessionDirect(Session s, string why)
	{
		s.noStandoff = true;
		s.disconnKind = "封禁";
		s.disconnSrc = "网关";
		s.disconnReason = why;
		SendKickMsg(s, why);
		FlushSnapPend(s);
		ViolationSnapshot(s, "[" + why + "]");
		FinalizeSnap(s);
		try
		{
			s.sock.Close();
		}
		catch
		{
		}
	}

	private static HashSet<string> SplitCfg(string s)
	{
		HashSet<string> hashSet = new HashSet<string>();
		if (string.IsNullOrEmpty(s))
		{
			return hashSet;
		}
		string[] array = s.Split(',');
		foreach (string text in array)
		{
			string text2 = text.Trim().ToLowerInvariant();
			if (text2.Length > 0)
			{
				hashSet.Add(text2);
			}
		}
		return hashSet;
	}

	public void SyncWhitelist(GateConfig c)
	{
		whitelistIps = SplitCfg(c.AdminIps);
		whitelistChars = SplitCfg(c.WhitelistChars);
	}

	public bool IsWhitelisted(string ip, string charName)
	{
		if (ip != null)
		{
			string text = ip.Trim().ToLowerInvariant();
			if (text.Length > 0 && whitelistIps.Contains(text))
			{
				return true;
			}
		}
		if (charName != null)
		{
			string text2 = charName.Trim().ToLowerInvariant();
			if (text2.Length > 0 && whitelistChars.Contains(text2))
			{
				return true;
			}
		}
		return false;
	}

	private void LoadBans()
	{
		try
		{
			if (!File.Exists(banFilePath))
			{
				return;
			}
			string[] array = File.ReadAllLines(banFilePath, Encoding.UTF8);
			foreach (string text in array)
			{
				if (text.Length == 0 || text[0] == '#')
				{
					continue;
				}
				string[] array2 = text.Split('\t');
				if (array2.Length < 3)
				{
					continue;
				}
				string text2 = array2[0].Trim().ToLowerInvariant();
				string text3 = array2[1].Trim().ToLowerInvariant();
				if (text3.Length != 0 && double.TryParse(array2[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
				{
					if (text2 == "ip")
					{
						banList[text3] = result;
					}
					else if (text2 == "char")
					{
						banChars[text3] = result;
					}
				}
			}
			Log("已加载封禁名单: IP=" + banList.Count + " 角色=" + banChars.Count);
		}
		catch (Exception ex)
		{
			Log("加载封禁名单失败: " + ex.Message);
		}
	}

	private void SaveBans()
	{
		try
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine("# 封禁名单: 维度<ip|char>\t值\t到期时间戳(秒)");
			lock (banMutex)
			{
				foreach (KeyValuePair<string, double> ban in banList)
				{
					stringBuilder.AppendLine("ip\t" + ban.Key + "\t" + ban.Value.ToString("F0", CultureInfo.InvariantCulture));
				}
				foreach (KeyValuePair<string, double> banChar in banChars)
				{
					stringBuilder.AppendLine("char\t" + banChar.Key + "\t" + banChar.Value.ToString("F0", CultureInfo.InvariantCulture));
				}
			}
			File.WriteAllText(banFilePath, stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		}
		catch
		{
		}
	}

	private void CheckIdentityBan(Session sess)
	{
		if (sess == null || sess.charName.Length == 0 || IsWhitelisted(null, sess.charName))
		{
			return;
		}
		string key = sess.charName.ToLowerInvariant();
		bool flag = false;
		lock (banMutex)
		{
			if (banChars.TryGetValue(key, out var value))
			{
				if (NowUnix < value)
				{
					flag = true;
				}
				else
				{
					banChars.Remove(key);
				}
			}
		}
		if (flag)
		{
			Log("[身份封禁] 规则=角色登录命中封禁名单 " + Who(sess) + " 处置=提示并断开 代码=Gate.CheckIdentityBan 名单文件=banlists.txt");
			KickSessionDirect(sess, "您已被管理员封禁");
		}
	}

	private bool CheckPositiveCount(Session sess, int ident, byte[] body)
	{
		if (!POSITIVE_PARAM_IDENTS.ContainsKey(ident))
		{
			return true;
		}
		int num = ((body.Length >= 8) ? Bin.ReadI16(body, 6) : 0);
		if (num > 0)
		{
			return true;
		}
		Log("[丢包] 规则=数量类消息正数校验 项=" + POSITIVE_PARAM_IDENTS[ident] + " " + Who(sess) + " ident=" + ident + " 实际数量=" + num + " 要求=param>0 处置=丢包+提示客户端 代码=Gate.CheckPositiveCount");
		SendKickMsg(sess, "非法 " + POSITIVE_PARAM_IDENTS[ident] + " 数量");
		return false;
	}

	public void StartPlayerCapture(string name)
	{
		if (!string.IsNullOrEmpty(name))
		{
			lock (playerCaptureLock)
			{
				playerCapture[name] = true;
			}
			Log("开始截取玩家封包: " + name + " → 玩家日志/" + SanitizeFileName(name) + ".txt");
		}
	}

	public void StopPlayerCapture(string name)
	{
		if (!string.IsNullOrEmpty(name))
		{
			lock (playerCaptureLock)
			{
				playerCapture.Remove(name);
			}
			Log("停止截取玩家封包: " + name);
		}
	}

	public bool IsPlayerCaptured(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		lock (playerCaptureLock)
		{
			return playerCapture.ContainsKey(name);
		}
	}

	public List<string> ListPlayerCaptures()
	{
		lock (playerCaptureLock)
		{
			return new List<string>(playerCapture.Keys);
		}
	}

	private static string SanitizeFileName(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return "unnamed";
		}
		string text = name;
		char[] array = new char[9] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };
		char[] array2 = array;
		foreach (char oldChar in array2)
		{
			text = text.Replace(oldChar, '_');
		}
		return text;
	}

	private void StoreAbility(Session sess, byte[] payload)
	{
		if (payload.Length < 32)
		{
			return;
		}
		int num = Bin.ReadI16(payload, 4);
		if (num != 52 && num != 900)
		{
			return;
		}
		try
		{
			sess.attSpeed = Bin.ReadI16(payload, 30);
		}
		catch
		{
		}
		try
		{
			sess.rawQuick = Bin.ReadU16(payload, 16);
			sess.rawMf = Bin.ReadI16(payload, 18);
			sess.rawMsf = Bin.ReadI16(payload, 20);
			sess.rawAsf = Bin.ReadI16(payload, 30);
		}
		catch
		{
		}
	}

	public Session FindSessionByName(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return null;
		}
		lock (sessMutex)
		{
			foreach (Session value in sessions.Values)
			{
				if (value.charName == name)
				{
					return value;
				}
			}
		}
		return null;
	}

	private void BindRecog(Session sess, int recog)
	{
		if (sess == null || recog <= 0)
		{
			return;
		}
		lock (sessMutex)
		{
			if (sess.recogId > 0 && sess.recogId != recog && recogMap.TryGetValue(sess.recogId, out var value) && object.ReferenceEquals(value, sess))
			{
				recogMap.Remove(sess.recogId);
			}
			recogMap[recog] = sess;
			sess.recogId = recog;
		}
		CheckIdentityBan(sess);
	}

	private Session FindByRecog(int recog)
	{
		if (recog <= 0)
		{
			return null;
		}
		lock (sessMutex)
		{
			if (recogMap.TryGetValue(recog, out var value))
			{
				return value;
			}
		}
		return null;
	}

	private void CaptureSpeed(Session sess, byte[] payload)
	{
		if (sess != null && payload.Length >= 32)
		{
			int num = Bin.ReadI16(payload, 4);
			if (num == 52 || num == 900)
			{
				sess.spdQuick = Bin.ReadI16(payload, 16);
				sess.spdMf = Bin.ReadI16(payload, 18);
				sess.spdMsf = Bin.ReadI16(payload, 20);
				sess.spdAsf = Bin.ReadI16(payload, 30);
			}
		}
	}

	private void MaybeSpeedNotify(Session observer, byte[] payload)
	{
		if (observer == null || payload.Length < 12 || observer.standing || Bin.ReadI16(payload, 4) != 10)
		{
			return;
		}
		int num = Bin.ReadI32(payload, 0);
		if (num <= 0)
		{
			Interlocked.Increment(ref diagSpdMissRecog);
			return;
		}
		Session session = FindByRecog(num);
		object obj = default(object);
		if (session == null || session == observer)
		{
			Interlocked.Increment(ref diagSpdMissBind);
			if (diagSpdBindLogged)
			{
				return;
			}
			bool lockTaken = false;
			try
			{
				Monitor.Enter(obj = diagLock, ref lockTaken);
				if (!diagSpdBindLogged)
				{
					diagSpdBindLogged = true;
				}
				return;
			}
			finally
			{
				if (lockTaken)
				{
					Monitor.Exit(obj);
				}
			}
		}
		if (session.spdMf == 0 && session.spdMsf == 0 && session.spdAsf == 0)
		{
			Interlocked.Increment(ref diagSpdMissSpeed);
			if (diagSpdSpdLogged)
			{
				return;
			}
			bool lockTaken2 = false;
			try
			{
				Monitor.Enter(obj = diagLock, ref lockTaken2);
				if (!diagSpdSpdLogged)
				{
					diagSpdSpdLogged = true;
				}
				return;
			}
			finally
			{
				if (lockTaken2)
				{
					Monitor.Exit(obj);
				}
			}
		}
		byte[] array = new byte[20];
		Bin.WriteI32(array, 0, num);
		Bin.WriteU16(array, 4, 10053);
		Bin.WriteU16(array, 12, session.spdQuick);
		Bin.WriteU16(array, 14, session.spdMf);
		Bin.WriteU16(array, 16, session.spdMsf);
		Bin.WriteU16(array, 18, session.spdAsf);
		ClientSend(observer, WrapDown(observer, array));
		Interlocked.Increment(ref diagSpdTurnHit);
	}

	public void BroadcastSpeedAfterSave()
	{
		if (!speedGuardOn)
		{
			return;
		}
		List<Session> list;
		lock (sessMutex)
		{
			list = new List<Session>(sessions.Values);
		}
		List<Session> list2 = new List<Session>();
		foreach (Session item in list)
		{
			if (item == null || !item.onM2 || item.standing)
			{
				continue;
			}
			list2.Add(item);
			if (cfg.AtkX > 1.0 && cfg.AttackMs > 0 && cfg.AtkMsPerPoint > 0.0)
			{
				int num = cfg.AttackMs - (int)((double)item.rawAsf * cfg.AtkMsPerPoint);
				if (num < cfg.AtkCapMs)
				{
					num = cfg.AtkCapMs;
				}
				if (num < 1)
				{
					num = 1;
				}
				if (num > 2000)
				{
					num = 2000;
				}
				item.finalAtkMs = num;
				item.spdAsf = num;
			}
			else
			{
				item.spdAsf = 0;
				item.finalAtkMs = cfg.AttackMs;
			}
			if (cfg.WalkX > 1.0 && cfg.MoveMs > 0 && cfg.MoveMsPerPoint > 0.0)
			{
				int num = cfg.MoveMs - (int)((double)item.rawMf * cfg.MoveMsPerPoint);
				if (num < cfg.MoveCapMs)
				{
					num = cfg.MoveCapMs;
				}
				if (num < 50)
				{
					num = 50;
				}
				if (num > 1000)
				{
					num = 1000;
				}
				item.walkStepMs = num;
				item.spdMf = num;
			}
			else
			{
				item.spdMf = 0;
				item.walkStepMs = cfg.MoveMs;
			}
			if (cfg.CastX > 1.0 && cfg.CastMs > 0 && cfg.CastMsPerPoint > 0.0)
			{
				int num = cfg.CastMs - (int)((double)item.rawMsf * cfg.CastMsPerPoint);
				if (num < cfg.CastCapMs)
				{
					num = cfg.CastCapMs;
				}
				if (num < 1)
				{
					num = 1;
				}
				if (num > 2000)
				{
					num = 2000;
				}
				item.finalCastMs = num;
				item.spdMsf = num;
			}
			else
			{
				item.spdMsf = 0;
				item.finalCastMs = cfg.CastMs;
			}
		}
		int num2 = 0;
		foreach (Session item2 in list2)
		{
			if (item2.recogId <= 0)
			{
				continue;
			}
			byte[] array = new byte[20];
			Bin.WriteI32(array, 0, item2.recogId);
			Bin.WriteU16(array, 4, 10053);
			Bin.WriteU16(array, 12, item2.spdQuick);
			Bin.WriteU16(array, 14, item2.spdMf);
			Bin.WriteU16(array, 16, item2.spdMsf);
			Bin.WriteU16(array, 18, item2.spdAsf);
			foreach (Session item3 in list)
			{
				if (item3 != null && !item3.standing)
				{
					if (item3 == item2)
					{
						ClientSend(item3, WrapDown(item3, array));
					}
					else if (item2.mapName.Length != 0 && item3.mapName.Length != 0 && !(item3.mapName != item2.mapName))
					{
						ClientSend(item3, WrapDown(item3, array));
					}
				}
			}
			num2++;
		}
	}

	private bool SendAll(Socket s, byte[] data)
	{
		int num;
		for (int i = 0; i < data.Length; i += num)
		{
			num = s.Send(data, i, data.Length - i, SocketFlags.None);
			if (num <= 0)
			{
				return false;
			}
		}
		return true;
	}

	private bool DbSend(byte[] data)
	{
		CaptureFrame("db_up", data, 0);
		CapturePlayerInternal("db_up", data);
		lock (dbSendMutex)
		{
			if (dbSock != null)
			{
				try
				{
					return SendAll(dbSock, data);
				}
				catch
				{
					return false;
				}
			}
		}
		return false;
	}

	private bool M2Send(byte[] data)
	{
		CaptureFrame("m2_up", data, 0);
		CapturePlayerInternal("m2_up", data);
		lock (m2SendMutex)
		{
			if (m2Sock != null)
			{
				try
				{
					return SendAll(m2Sock, data);
				}
				catch
				{
					return false;
				}
			}
		}
		return false;
	}

	private bool ClientSend(Session sess, byte[] data)
	{
		if (sess.standing)
		{
			return false;
		}
		if (data.Length >= 18)
		{
			int num = Bin.ReadU16(data, 16);
			string text = "";
			if (data.Length > 24 && data.Length <= 256)
			{
				int num2 = data.Length - 24;
				for (int i = 0; i < num2; i++)
				{
					if (data[24 + i] == 0)
					{
						num2 = i;
						break;
					}
				}
				if (num2 > 0)
				{
					try
					{
						text = Util.Gbk().GetString(data, 24, num2).Replace("\r", " ")
							.Replace("\n", " ");
					}
					catch
					{
					}
				}
			}
			sess.lastDownMsg = "SM" + num + ((text.Length > 0) ? ("「" + text + "」") : "");
			sess.lastDownMsgMs = NowMs;
		}
		CaptureClientFrame(sess, "cli_down", data, "");
		byte[] item = data;
		if (cfg.OpenNewTigerGate && sess.isTiger)
		{
			item = Encoding.ASCII.GetBytes(TigerCodec.Encode(data, sess.tigerKeyOffset));
		}
		try
		{
			lock (sess.sendLock)
			{
				sess.diagSent++;
				bool flag = sess.outQ.TryAdd(item);
				if (!flag)
				{
					Log("[丢包] 规则=下行队列满(4096) " + Who(sess) + " 处置=丢弃该下行帧 代码=Gate.ClientSend");
				}
				return flag;
			}
		}
		catch
		{
			return false;
		}
	}

	private void ClientWriterLoop(Session sess)
	{
		try
		{
			foreach (byte[] item in sess.outQ.GetConsumingEnumerable())
			{
				bool flag;
				try
				{
					lock (sess.sendLock)
					{
						flag = SendAll(sess.sock, item);
					}
				}
				catch
				{
					flag = false;
				}
				if (!flag)
				{
					break;
				}
			}
		}
		catch
		{
		}
		try
		{
			sess.sock.Close();
		}
		catch
		{
		}
	}

	private byte[] IFrame(int nSock, int g, int u, int ident, byte[] payload)
	{
		byte[] array = new byte[16];
		Bin.WriteU32(array, 0, 866827127u);
		Bin.WriteU32(array, 4, (uint)nSock);
		Bin.WriteU16(array, 8, g);
		Bin.WriteU16(array, 10, u);
		Bin.WriteU16(array, 12, ident);
		Bin.WriteU16(array, 14, payload.Length);
		return Bin.Concat(array, payload);
	}

	private byte[] IFrame(int nSock, int g, int u, int ident)
	{
		return IFrame(nSock, g, u, ident, new byte[0]);
	}

	private byte[] WrapDown(Session sess, byte[] body)
	{
		byte[] array = new byte[12];
		lock (sess.sendLock)
		{
			Bin.WriteU32(array, 0, 4282711876u);
			array[4] = 0;
			array[5] = 23;
			Bin.WriteU16(array, 6, body.Length);
			Bin.WriteU32(array, 8, (uint)sess.dlIndex);
			sess.dlIndex++;
		}
		return Bin.Concat(array, body);
	}

	private Socket ConnectTo(string host, int port)
	{
		return ConnectTo(host, port, quiet: false);
	}

	private Socket ConnectTo(string host, int port, bool quiet)
	{
		try
		{
			Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
			socket.NoDelay = true;
			socket.SendTimeout = 5000;
			IAsyncResult asyncResult = socket.BeginConnect(host, port, null, null);
			if (!asyncResult.AsyncWaitHandle.WaitOne(5000, exitContext: false))
			{
				socket.Close();
				if (!quiet)
				{
					Log("连接 " + host + ":" + port + " 失败: 超时");
				}
				return null;
			}
			socket.EndConnect(asyncResult);
			return socket;
		}
		catch (Exception ex)
		{
			if (!quiet)
			{
				Log("连接 " + host + ":" + port + " 失败: " + ex.Message);
			}
			return null;
		}
	}

	private byte[] BoostAbility(byte[] payload, Session sess)
	{
		if (!speedGuardOn)
		{
			return payload;
		}
		if (payload.Length < 12)
		{
			return payload;
		}
		int num = Bin.ReadI16(payload, 4);
		if (num != 52 && num != 900)
		{
			return payload;
		}
		int num2 = payload.Length - 12;
		byte[] array = new byte[num2];
		Array.Copy(payload, 12, array, 0, num2);
		if (array.Length < 20)
		{
			return payload;
		}
		bool flag = false;
		if (cfg.AtkX > 1.0 && cfg.AttackMs > 0 && cfg.AtkMsPerPoint > 0.0)
		{
			int num3 = cfg.AttackMs - (int)((double)Bin.ReadI16(array, 18) * cfg.AtkMsPerPoint);
			if (num3 < cfg.AtkCapMs)
			{
				num3 = cfg.AtkCapMs;
			}
			if (num3 < 1)
			{
				num3 = 1;
			}
			if (num3 > 2000)
			{
				num3 = 2000;
			}
			Bin.WriteU16(array, 18, num3);
			if (sess != null)
			{
				sess.finalAtkMs = num3;
			}
			flag = true;
		}
		else if (sess != null)
		{
			Bin.WriteU16(array, 18, 0);
			sess.spdAsf = 0;
			sess.finalAtkMs = cfg.AttackMs;
			flag = true;
		}
		if (cfg.WalkX > 1.0 && cfg.MoveMs > 0 && cfg.MoveMsPerPoint > 0.0)
		{
			int num3 = cfg.MoveMs - (int)((double)Bin.ReadI16(array, 6) * cfg.MoveMsPerPoint);
			if (num3 < cfg.MoveCapMs)
			{
				num3 = cfg.MoveCapMs;
			}
			if (num3 < 50)
			{
				num3 = 50;
			}
			if (num3 > 1000)
			{
				num3 = 1000;
			}
			Bin.WriteU16(array, 6, num3);
			if (sess != null)
			{
				sess.walkStepMs = num3;
			}
			flag = true;
		}
		else if (sess != null)
		{
			Bin.WriteU16(array, 6, 0);
			sess.spdMf = 0;
			sess.walkStepMs = cfg.MoveMs;
			flag = true;
		}
		if (cfg.CastX > 1.0 && cfg.CastMs > 0 && cfg.CastMsPerPoint > 0.0)
		{
			int num3 = cfg.CastMs - (int)((double)Bin.ReadI16(array, 8) * cfg.CastMsPerPoint);
			if (num3 < cfg.CastCapMs)
			{
				num3 = cfg.CastCapMs;
			}
			if (num3 < 1)
			{
				num3 = 1;
			}
			if (num3 > 2000)
			{
				num3 = 2000;
			}
			Bin.WriteU16(array, 8, num3);
			if (sess != null)
			{
				sess.finalCastMs = num3;
			}
			flag = true;
		}
		else if (sess != null)
		{
			Bin.WriteU16(array, 8, 0);
			sess.spdMsf = 0;
			sess.finalCastMs = cfg.CastMs;
			flag = true;
		}
		if (flag)
		{
			Array.Copy(array, 0, payload, 12, num2);
		}
		return payload;
	}

	private static int DetectIntervalForCfg(GateConfig cfg, double detectFactor, string bucket, int attackMsOverride = 0, int castMsOverride = 0)
	{
		int attackMs = ((attackMsOverride > 0) ? attackMsOverride : cfg.AttackMs);
		int castMs = ((castMsOverride > 0) ? castMsOverride : cfg.CastMs);
		return NativeApi.VG_DetectInterval(NativeApi.SessionToken, attackMs, castMs, cfg.CureInterval, cfg.ShopTime, cfg.TradeInterval, cfg.ChatInterval, cfg.SkillInterval, detectFactor, bucket, cfg.DetectRatioPercent);
	}

	private int DetectIntervalFor(string bucket)
	{
		return DetectIntervalForCfg(cfg, detectFactor, bucket);
	}

	public int DetectIntervalForSession(Session sess, string bucket)
	{
		if (bucket == "attack" && sess != null && sess.finalAtkMs > 0)
		{
			return DetectIntervalForCfg(cfg, detectFactor, bucket, sess.finalAtkMs);
		}
		if (bucket == "cast" && sess != null && sess.finalCastMs > 0)
		{
			return DetectIntervalForCfg(cfg, detectFactor, bucket, 0, sess.finalCastMs);
		}
		return DetectIntervalFor(bucket);
	}

	private void MarkMoveExemption(Session sess, byte[] payload)
	{
		if (payload.Length < 6)
		{
			return;
		}
		int num = Bin.ReadI16(payload, 4);
		switch (num)
		{
		case 54:
			sess.mapChanged = true;
			break;
		default:
			if (num != 807)
			{
				break;
			}
			goto case 633;
		case 633:
		case 634:
		case 801:
			sess.teleportGraceUntil = NowSec + (double)teleportGraceSec;
			sess.teleportStreak = 0;
			sess.moveHistory.Clear();
			break;
		}
	}

	private void CaptureMapName(Session sess, byte[] payload)
	{
		if (sess == null || payload == null || payload.Length <= 12)
		{
			return;
		}
		int num = Bin.ReadI16(payload, 4);
		if (num != 51 && num != 634)
		{
			return;
		}
		string text = Util.Gbk().GetString(payload, 12, payload.Length - 12);
		int num2 = text.IndexOf('\0');
		if (num2 >= 0)
		{
			text = text.Substring(0, num2);
		}
		if (num == 634)
		{
			int num3 = text.IndexOf('/');
			if (num3 >= 0)
			{
				text = text.Substring(0, num3);
			}
		}
		text = text.Trim();
		if (text.Length > 0)
		{
			sess.mapName = text;
		}
	}

	private void NotifyMapSpeed(Session sess, byte[] outP)
	{
		if (sess == null || sess.standing || outP == null || outP.Length < 6)
		{
			return;
		}
		int num = Bin.ReadI16(outP, 4);
		if ((num != 52 && num != 900) || sess.recogId <= 0 || (sess.spdSent && sess.spdQuick == sess.spdSentQuick && sess.spdMf == sess.spdSentMf && sess.spdMsf == sess.spdSentMsf && sess.spdAsf == sess.spdSentAsf))
		{
			return;
		}
		byte[] array = new byte[20];
		Bin.WriteI32(array, 0, sess.recogId);
		Bin.WriteU16(array, 4, 10053);
		Bin.WriteU16(array, 12, sess.spdQuick);
		Bin.WriteU16(array, 14, sess.spdMf);
		Bin.WriteU16(array, 16, sess.spdMsf);
		Bin.WriteU16(array, 18, sess.spdAsf);
		List<Session> list;
		lock (sessMutex)
		{
			list = new List<Session>(sessions.Values);
		}
		foreach (Session item in list)
		{
			if (item != null && item.onM2 && !item.standing)
			{
				if (item == sess)
				{
					ClientSend(sess, WrapDown(sess, array));
				}
				else if (sess.mapName.Length != 0 && item.mapName.Length != 0 && !(item.mapName != sess.mapName))
				{
					ClientSend(item, WrapDown(item, array));
				}
			}
		}
		sess.spdSent = true;
		sess.spdSentQuick = sess.spdQuick;
		sess.spdSentMf = sess.spdMf;
		sess.spdSentMsf = sess.spdMsf;
		sess.spdSentAsf = sess.spdAsf;
	}

	private void NotifySelfSpeedOnLogin(Session sess, byte[] payload)
	{
		if (sess != null && !sess.standing && payload != null && payload.Length >= 6 && Bin.ReadI16(payload, 4) == 50 && sess.recogId > 0 && (sess.spdMf != 0 || sess.spdMsf != 0 || sess.spdAsf != 0))
		{
			byte[] array = new byte[20];
			Bin.WriteI32(array, 0, sess.recogId);
			Bin.WriteU16(array, 4, 10053);
			Bin.WriteU16(array, 12, sess.spdQuick);
			Bin.WriteU16(array, 14, sess.spdMf);
			Bin.WriteU16(array, 16, sess.spdMsf);
			Bin.WriteU16(array, 18, sess.spdAsf);
			ClientSend(sess, WrapDown(sess, array));
			Interlocked.Increment(ref diagSpdLoginSent);
		}
	}

	private Tuple<double, int, bool> CheckMoveSpeed(Session sess, int x, int y)
	{
		double nowSec = NowSec;
		List<MovePoint> moveHistory = sess.moveHistory;
		bool item = false;
		if (moveHistory.Count > 0)
		{
			MovePoint movePoint = moveHistory[moveHistory.Count - 1];
			int num = Math.Abs(x - movePoint.X);
			int num2 = Math.Abs(y - movePoint.Y);
			if (sess.mapChanged)
			{
				moveHistory.Clear();
				sess.mapChanged = false;
				sess.teleportStreak = 0;
			}
			else if (nowSec < sess.teleportGraceUntil)
			{
				moveHistory.Clear();
				sess.teleportGraceUntil = 0.0;
				sess.teleportStreak = 0;
			}
			else if (num > 50 || num2 > 50)
			{
				double val = nowSec - movePoint.Ts;
				double num3 = (double)(num + num2) / Math.Max(val, 0.05);
				if (num3 > 60.0)
				{
					item = true;
				}
				moveHistory.Clear();
			}
		}
		moveHistory.Add(new MovePoint(x, y, nowSec));
		while (moveHistory.Count > 0 && moveHistory[0].Ts < nowSec - 5.0)
		{
			moveHistory.RemoveAt(0);
		}
		int num4 = 0;
		for (int i = 1; i < moveHistory.Count; i++)
		{
			num4 += Math.Abs(moveHistory[i].X - moveHistory[i - 1].X) + Math.Abs(moveHistory[i].Y - moveHistory[i - 1].Y);
		}
		double num5 = Math.Max(nowSec - moveHistory[0].Ts, 0.2);
		return new Tuple<double, int, bool>((double)num4 / num5, num4, item);
	}

	private bool CheckTeleportOnly(Session sess, int x, int y)
	{
		double nowSec = NowSec;
		List<MovePoint> moveHistory = sess.moveHistory;
		bool result = false;
		if (moveHistory.Count > 0)
		{
			MovePoint movePoint = moveHistory[moveHistory.Count - 1];
			int num = Math.Abs(x - movePoint.X);
			int num2 = Math.Abs(y - movePoint.Y);
			if (sess.mapChanged)
			{
				moveHistory.Clear();
				sess.mapChanged = false;
				sess.teleportStreak = 0;
			}
			else if (nowSec < sess.teleportGraceUntil)
			{
				moveHistory.Clear();
				sess.teleportGraceUntil = 0.0;
				sess.teleportStreak = 0;
			}
			else if (num > 50 || num2 > 50)
			{
				double val = nowSec - movePoint.Ts;
				double num3 = (double)(num + num2) / Math.Max(val, 0.05);
				if (num3 > 60.0)
				{
					result = true;
				}
				moveHistory.Clear();
			}
		}
		moveHistory.Add(new MovePoint(x, y, nowSec));
		return result;
	}

	private bool PaceMove(Session sess, byte[] body)
	{
		lock (sess.paceLock)
		{
			long nowMs = NowMs;
			int num = ((sess.walkStepMs > 0) ? sess.walkStepMs : cfg.MovePaceMinMs);
			if (num <= 0)
			{
				return true;
			}
			if (sess.paceQ.Count == 0 && nowMs - sess.lastPacedMoveMs >= num)
			{
				sess.lastPacedMoveMs = nowMs;
				return true;
			}
			if (sess.paceQ.Count >= 12)
			{
				sess.paceDrops++;
				return false;
			}
			sess.paceQ.Enqueue(body);
			return false;
		}
	}

	private void QueueAttackDuplicate(Session sess, byte[] body)
	{
		double num = (double)cfg.DoubleAttackPer100 / 100.0;
		if (num <= 0.0)
		{
			return;
		}
		lock (sess.dupLock)
		{
			if (sess.dupPending.Count > 0)
			{
				return;
			}
			sess.dupAcc += num;
			if (sess.dupAcc >= 1.0)
			{
				sess.dupAcc -= 1.0;
				long num2 = NowMs + cfg.DoubleAttackDelayMS;
				long num3 = sess.lastDupSentMs + cfg.DoubleAttackBeatMS;
				if (num3 > num2)
				{
					num2 = num3;
				}
				if (num2 - NowMs > cfg.DoubleAttackBeatMS * 2)
				{
					sess.lastDupSentMs = NowMs;
					return;
				}
				sess.lastDupSentMs = num2;
				sess.dupPending.Add(new object[2] { body, num2 });
			}
		}
	}

	private void PacerFlushLoop()
	{
		object obj = default(object);
		while (running)
		{
			Thread.Sleep(10);
			bool lockTaken = false;
			List<Session> list;
			try
			{
				Monitor.Enter(obj = sessMutex, ref lockTaken);
				list = new List<Session>(sessions.Values);
			}
			finally
			{
				if (lockTaken)
				{
					Monitor.Exit(obj);
				}
			}
			foreach (Session item in list)
			{
				if (item.dupPending.Count > 0)
				{
					List<object[]> list2 = null;
					bool lockTaken2 = false;
					try
					{
						Monitor.Enter(obj = item.dupLock, ref lockTaken2);
						for (int num = item.dupPending.Count - 1; num >= 0; num--)
						{
							if (NowMs >= (long)item.dupPending[num][1])
							{
								if (NowMs - item.lastAttackArrivalMs > cfg.DoubleAttackBeatMS / 2)
								{
									item.dupPending.RemoveAt(num);
									Log("[复制] 规则=双倍攻击复制-停手作废 sock=" + item.nSock + " IP=" + item.ip + " 角色=" + ((item.charName.Length > 0) ? item.charName : "(未进游戏)") + " 距最后真实攻击=" + (NowMs - item.lastAttackArrivalMs) + "ms 处置=作废本次补发 代码=Gate.PacerFlushLoop 配置=DoubleAttack*");
								}
								else
								{
									if (list2 == null)
									{
										list2 = new List<object[]>();
									}
									list2.Add(item.dupPending[num]);
									item.dupPending.RemoveAt(num);
								}
							}
						}
					}
					finally
					{
						if (lockTaken2)
						{
							Monitor.Exit(obj);
						}
					}
					if (list2 != null && item.opened && item.onM2)
					{
						foreach (object[] item2 in list2)
						{
							Log("[复制] 规则=双倍攻击复制-补发落刀 sock=" + item.nSock + " IP=" + item.ip + " 角色=" + ((item.charName.Length > 0) ? item.charName : "(未进游戏)") + " 距最后真实攻击=" + (NowMs - item.lastAttackArrivalMs) + "ms 处置=已补发给M2 代码=Gate.PacerFlushLoop 配置=DoubleAttack*");
							M2Send(IFrame(item.nSock, item.m2g, item.m2u, 4, (byte[])item2[0]));
						}
					}
				}
				int num2 = ((item.walkStepMs > 0) ? item.walkStepMs : cfg.MovePaceMinMs);
				if (num2 <= 0 || item.paceQ.Count == 0)
				{
					continue;
				}
				byte[] payload = null;
				bool flag = false;
				bool lockTaken3 = false;
				try
				{
					Monitor.Enter(obj = item.paceLock, ref lockTaken3);
					if (item.paceQ.Count > 0 && NowMs - item.lastPacedMoveMs >= num2)
					{
						payload = item.paceQ.Dequeue();
						item.lastPacedMoveMs = NowMs;
						flag = true;
					}
				}
				finally
				{
					if (lockTaken3)
					{
						Monitor.Exit(obj);
					}
				}
				if (flag && item.opened && item.onM2)
				{
					M2Send(IFrame(item.nSock, item.m2g, item.m2u, 4, payload));
				}
			}
		}
	}

	private bool AddSuspicion(Session sess, double amount)
	{
		if (!persistentSuspicion)
		{
			return false;
		}
		long nowMs = NowMs;
		if (sess.lastSuspicionDecayMs == 0)
		{
			sess.lastSuspicionDecayMs = nowMs;
		}
		double num = (double)(nowMs - sess.lastSuspicionDecayMs) / 1000.0;
		if (suspicionDecaySec > 0 && num >= 1.0)
		{
			double y = num / (double)suspicionDecaySec;
			sess.suspicion *= Math.Pow(0.5, y);
			sess.lastSuspicionDecayMs = nowMs;
		}
		sess.suspicion += amount;
		if (sess.suspicion >= (double)suspicionBanAt)
		{
			sess.suspicion = 0.0;
			AutoBan(sess, banMinutes);
			Log("[持久可疑度] 规则=跨时间窗口累计可疑度 " + Who(sess) + " 阈值=" + suspicionBanAt + " 处置=达标拉黑" + banMinutes + "分钟 代码=Gate.AddSuspicion 配置=SuspicionBanAt/SuspicionDecaySec");
			return true;
		}
		return false;
	}

	private bool RecordSkillDrop(Session sess)
	{
		long nowMs = NowMs;
		sess.skillDropTimes.Add(nowMs);
		long cutoff = nowMs - (long)cfg.SkillDropWindowSec * 1000L;
		sess.skillDropTimes.RemoveAll((long t) => t < cutoff);
		int count = sess.skillDropTimes.Count;
		if (count > cfg.SkillDropBanCount)
		{
			sess.skillDropTimes.Clear();
			AutoBan(sess, banMinutes, "技能连发丢包超标");
			Log("[技能兜底封] 规则=技能连发丢包兜底 " + Who(sess) + " 窗口=" + cfg.SkillDropWindowSec + "秒 实际丢包=" + count + "次 阈值=" + cfg.SkillDropBanCount + " 处置=拉黑" + banMinutes + "分钟 代码=Gate.RecordSkillDrop 配置=SkillDropBanCount/SkillDropWindowSec");
			return true;
		}
		return false;
	}

	private bool RecordViolation(Session sess, string label, int weight)
	{
		if (AddSuspicion(sess, weight))
		{
			return true;
		}
		long nowMs = NowMs;
		for (int i = 0; i < weight; i++)
		{
			sess.violationTimes.Add(nowMs);
		}
		sess.violationTotal += weight;
		long cutoff = nowMs - violationWindowMs;
		sess.violationTimes.RemoveAll((long t) => t < cutoff);
		int count = sess.violationTimes.Count;
		Log(string.Format("{0} 计数={1}/{2} {3} 权重={4} 本次在线累计={5} 处置={6} 代码=Gate.RecordViolation 配置=BanThreshold/ViolationWindowMs", label, count, banThreshold, Who(sess), weight, sess.violationTotal, (count >= banThreshold) ? "达标→拉黑" : "记账(未达阈值, 继续观察)"));
		string text = label;
		int num = text.IndexOf(']');
		if (num >= 0)
		{
			text = text.Substring(0, num + 1);
		}
		sess.lastViolStr = DateTime.Now.ToString("HH:mm:ss") + text;
		lock (ipViolLock)
		{
			List<long> value = null;
			if (!ipViolTimes.TryGetValue(sess.ip, out value))
			{
				value = new List<long>();
				ipViolTimes[sess.ip] = value;
			}
			value.Add(nowMs);
			value.RemoveAll((long t) => t < cutoff);
			if (value.Count >= banThreshold)
			{
				Warn("IP频繁违规", "IP=" + sess.ip + " 角色=" + sess.charName + " 窗口内违规" + value.Count + "次≥" + banThreshold);
				ipViolTimes[sess.ip] = new List<long>();
			}
		}
		return count >= banThreshold;
	}

	private void ResetViolCounters(Session sess)
	{
		if (sess != null)
		{
			try
			{
				sess.violationTimes.Clear();
			}
			catch
			{
			}
			sess.violationTotal = 0;
			sess.lastViolStr = "";
			sess.level = 0;
			sess.inSafeZone = false;
		}
	}

	private bool OnMoveSpeedViolation(Session sess, double speed)
	{
		return RecordViolation(sess, $"[移动加速] 规则=移速超限 实际速度={speed:0.0}格/秒 上限={moveSpeedLimit:0.0}格/秒 代码=Gate.OnMoveSpeedViolation 配置=MoveSpeedLimit", 1);
	}

	private bool OnTeleportViolation(Session sess)
	{
		double nowSec = NowSec;
		if (nowSec - sess.lastTeleportStreakSec > (double)teleportStreakWindowSec)
		{
			sess.teleportStreak = 0;
		}
		sess.lastTeleportStreakSec = nowSec;
		sess.teleportStreak++;
		bool flag = sess.teleportStreak >= teleportBanStreak;
		Log(string.Format("[瞬移] 规则=同地图坐标突变(瞬移) {0} 连续次数={1}/{2} 判定={3} 处置={4} 代码=Gate.OnTeleportViolation 配置=TeleportBanStreak/TeleportGraceSec", Who(sess), sess.teleportStreak, teleportBanStreak, flag ? "连续超限" : "计数中", flag ? "踢下线(不拉黑)" : "仅记录"));
		if (sess.teleportStreak >= teleportBanStreak)
		{
			sess.teleportStreak = 0;
			return true;
		}
		return false;
	}

	private int ScanAttackCount(byte[] body)
	{
		int num = 0;
		for (int i = 4; i + 1 < body.Length; i += 2)
		{
			if (ATTACK_IDENTS.Contains(Bin.ReadI16(body, i)))
			{
				num++;
			}
		}
		return num;
	}

	private int CurrentViolations(Session sess)
	{
		long cutoff = NowMs - violationWindowMs;
		sess.violationTimes.RemoveAll((long t) => t < cutoff);
		return sess.violationTimes.Count;
	}

	private bool CheckByteRate(Session sess, int nbytes)
	{
		if (maxBytesPerSec <= 0)
		{
			return true;
		}
		long nowMs = NowMs;
		if (sess.rateSecStart == 0 || nowMs - sess.rateSecStart >= 1000)
		{
			sess.rateSecStart = nowMs;
			sess.rateBytes = 0L;
			sess.ratePkts = 0;
		}
		sess.rateBytes += nbytes;
		if (sess.rateBytes > maxBytesPerSec)
		{
			sess.noStandoff = true;
			sess.disconnKind = "踢下线";
			sess.disconnSrc = "网关";
			sess.disconnReason = "发送流量超限 " + sess.rateBytes + "B/s > " + maxBytesPerSec + "B/s";
			ViolationSnapshot(sess, "[流量超限] " + sess.rateBytes + "B/s > " + maxBytesPerSec);
			Log("[流量超限] 规则=每秒字节数上限 " + Who(sess) + " 实际=" + sess.rateBytes + "B/s 上限=" + maxBytesPerSec + "B/s 处置=断开 代码=Gate.CheckByteRate 配置=MaxBytesPerSec");
			SendKickMsg(sess, "发送流量超限");
			return false;
		}
		return true;
	}

	private bool CheckPktRate(Session sess)
	{
		if (maxPktPerSec <= 0)
		{
			return true;
		}
		long nowMs = NowMs;
		if (sess.rateSecStart == 0 || nowMs - sess.rateSecStart >= 1000)
		{
			sess.rateSecStart = nowMs;
			sess.ratePkts = 0;
			sess.rateBytes = 0L;
		}
		sess.ratePkts++;
		if (sess.ratePkts > maxPktPerSec)
		{
			sess.noStandoff = true;
			sess.disconnKind = "踢下线";
			sess.disconnSrc = "网关";
			sess.disconnReason = "包发送频率超限 " + sess.ratePkts + "包/s > " + maxPktPerSec + "包/s";
			ViolationSnapshot(sess, "[包频超限] " + sess.ratePkts + "包/s > " + maxPktPerSec);
			Log("[包频超限] 规则=每秒包数上限 " + Who(sess) + " 实际=" + sess.ratePkts + "包/s 上限=" + maxPktPerSec + "包/s 处置=断开 代码=Gate.CheckPktRate 配置=MaxPktPerSec");
			Warn("包频刷屏", "nSock=" + sess.nSock + " IP=" + sess.ip + " " + sess.ratePkts + "包/s > " + maxPktPerSec);
			SendKickMsg(sess, "包发送频率超限");
			return false;
		}
		return true;
	}

	private void SendActFail(Session sess, byte[] body, string bucket)
	{
		try
		{
			byte[] array = new byte[12];
			Bin.WriteI32(array, 0, sess.recogId);
			Bin.WriteU16(array, 4, 630);
			if (body != null && body.Length >= 12 && !(bucket == "cast"))
			{
				Bin.WriteI32(array, 0, Bin.ReadI32(body, 0));
				Bin.WriteU16(array, 6, Bin.ReadU16(body, 6));
				Bin.WriteU16(array, 10, Bin.ReadU16(body, 10));
			}
			ClientSend(sess, WrapDown(sess, array));
		}
		catch
		{
		}
	}

	private bool CheckPacket(Session sess, string bucket, byte[] body, int ident)
	{
		int num = body.Length;
		if (maxPacketSize > 0 && num > maxPacketSize)
		{
			Interlocked.Increment(ref sizeDrops);
			Log("[大小过滤] 规则=单包body上限 " + Who(sess) + " 实际长度=" + num + " 上限=" + maxPacketSize + " 处置=丢包 代码=Gate.CheckPacket 配置=网络设置-包大小上限");
			return false;
		}
		if (!string.IsNullOrEmpty(bucket) && MIN_INTERVAL_KEYS.Contains(bucket))
		{
			long nowMs = NowMs;
			long value = 0L;
			sess.collectLast.TryGetValue(bucket, out value);
			if (value > 0)
			{
				long num2 = nowMs - value;
				if (num2 >= 20 && num2 < 10000)
				{
					CollectInterval(sess.ip, bucket, num2);
				}
			}
			sess.collectLast[bucket] = nowMs;
			switch (bucket)
			{
			case "attack":
				Interlocked.Increment(ref attackCount);
				break;
			case "walk":
				Interlocked.Increment(ref walkCount);
				break;
			case "cast":
				Interlocked.Increment(ref castCount);
				break;
			}
			int num3;
			switch (bucket)
			{
			default:
				num3 = ((bucket == "trade") ? 1 : 0);
				break;
			case "attack":
			case "skill":
			case "buy":
				num3 = 1;
				break;
			}
			bool flag = (byte)num3 != 0;
			int num4;
			switch (bucket)
			{
			case "chat":
				num4 = (chatCheck ? 1 : 0);
				break;
			default:
				num4 = 0;
				break;
			case "buy":
			case "cure":
			case "trade":
				num4 = 1;
				break;
			}
			bool flag2 = (byte)num4 != 0;
			if (flag || (bucket == "cast" && speedDetectOn) || (bucket == "cure" && cureCheck) || (bucket == "chat" && chatCheck))
			{
				int num5 = DetectIntervalForSession(sess, bucket);
				if (num5 > 0)
				{
					long nowMs2 = NowMs;
					long value2 = 0L;
					string key = bucket;
					if (bucket == "skill")
					{
						sess.lastSkillAction.TryGetValue(ident, out value2);
						key = "skill#" + ident;
					}
					else
					{
						value2 = sess.lastAction[bucket];
					}
					if (value2 > 0)
					{
						long num6 = nowMs2 - value2;
						switch (bucket)
						{
						case "attack":
						case "cast":
						case "skill":
							if (num6 < 20)
							{
								break;
							}
							goto default;
						default:
						{
							bool value3 = false;
							sess.lastIvBelow.TryGetValue(key, out value3);
							if (num6 < num5 && value3)
							{
								string text = string.Format("[速度检测] 规则=动作间隔下限 桶={0} ident={1} 实际间隔={2}ms 阈值={3}ms 代码=Gate.CheckPacket/DetectIntervalForSession 配置=速度设置里 {0} 桶间隔", bucket, ident, num6, num5);
								if (flag2)
								{
									Log("[丢包] " + text + ((bucket == "skill") ? " 处置=丢包+已回SM_ACT_FAIL解锁客户端" : " 处置=丢包(不封, 仅轻桶限速)"));
									return false;
								}
								if (bucket == "skill")
								{
									SendActFail(sess, body, bucket);
									if (RecordSkillDrop(sess))
									{
										return false;
									}
									Log("[丢包] " + text + ((bucket == "skill") ? " 处置=丢包+已回SM_ACT_FAIL解锁客户端" : " 处置=丢包(不封, 仅轻桶限速)"));
									return false;
								}
								int weight = 1;
								if (bucket == "attack")
								{
									long num7 = ((manualBurstInterval > 0) ? manualBurstInterval : (num5 * 9 / 10));
									if (num7 < 20)
									{
										num7 = 20L;
									}
									int num8 = ((burstStreak > 0) ? burstStreak : 3);
									if (num6 < num7)
									{
										long bnow = NowMs;
										sess.attackBurstTimes.Add(bnow);
										sess.attackBurstTimes.RemoveAll((long t) => bnow - t > 1000);
										if (sess.attackBurstTimes.Count >= num8)
										{
											sess.attackBurstTimes.Clear();
											weight = 5;
											Log("[爆发] 规则=攒包爆发(攻击间隔连续低于爆发线) " + Who(sess) + " 连续=" + num8 + "次 爆发线=" + num7 + "ms 判定=攒包爆发 处置=丢包+计违规(权重5, 直接达封禁阈值) 代码=Gate.CheckPacket 配置=BurstStreak/ManualBurstInterval");
										}
									}
								}
								if (RecordViolation(sess, text, weight))
								{
									SendActFail(sess, body, bucket);
									AutoBan(sess, banMinutes);
									return false;
								}
								Log("[假630] 规则=检速命中未丢包 " + Who(sess) + " 桶=" + bucket + " ident=" + ident + " 实际间隔=" + num6 + "ms 阈值=" + num5 + "ms 处置=跳过假630(包已发M2,由M2回真实629/630) 代码=Gate.CheckPacket 配置=速度设置里 " + bucket + " 桶间隔");
							}
							else if (num6 < num5)
							{
								Log("[速度检测] 规则=动作间隔下限(连续2帧判据, 孤立短帧首帧放过) " + Who(sess) + " 桶=" + bucket + " ident=" + ident + " 实际间隔=" + num6 + "ms 阈值=" + num5 + "ms 处置=转发+不记违规 代码=Gate.CheckPacket 配置=BanThreshold/ViolationWindowMs");
							}
							if (bucket == "skill")
							{
								sess.lastSkillAction[ident] = nowMs2;
							}
							else
							{
								sess.lastAction[bucket] = nowMs2;
							}
							sess.lastIvBelow[key] = num6 < num5;
							break;
						}
						}
					}
					else
					{
						if (bucket == "skill")
						{
							sess.lastSkillAction[ident] = nowMs2;
						}
						else
						{
							sess.lastAction[bucket] = nowMs2;
						}
						sess.lastIvBelow[key] = false;
					}
				}
			}
		}
		return true;
	}

	public bool Start()
	{
		if (running)
		{
			return false;
		}
		Log("正在启动...");
		dbSock = ConnectTo(cfg.DbHost, cfg.DbPort, quiet: true);
		if (dbSock == null)
		{
			Log("DB 连接失败(" + cfg.DbHost + ":" + cfg.DbPort + "), 后台自动重连中...");
		}
		else
		{
			DbSend(IFrame(cfg.GatePort, 0, 0, 5));
			Log("DB 注册成功");
		}
		m2Sock = ConnectTo(cfg.M2Host, cfg.M2Port, quiet: true);
		if (m2Sock == null)
		{
			Log("M2 连接失败(" + cfg.M2Host + ":" + cfg.M2Port + "), 后台自动重连中...");
		}
		else
		{
			M2Send(IFrame(0, 1, 0, 5));
			Log("M2 注册成功");
		}
		try
		{
			listenSock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
			listenSock.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, optionValue: true);
			listenSock.Bind(new IPEndPoint(IPAddress.Any, cfg.GatePort));
			listenSock.Listen(64);
		}
		catch (Exception ex)
		{
			Log("监听失败: " + ex.Message);
			CloseBackend(ref dbSock);
			CloseBackend(ref m2Sock);
			return false;
		}
		running = true;
		MigrateLegacyCapture();
		SweepCapture();
		SweepDisconnLog();
		SweepCatLog();
		StartCapWriter();
		StartCatWriter();
		StartThread(AcceptLoop);
		StartThread(DbReader);
		StartThread(M2Reader);
		StartThread(DbHeartbeat);
		StartThread(M2Heartbeat);
		StartThread(AbnormalScanner);
		StartThread(PacerFlushLoop);
		if (cfg.DiagLog)
		{
			StartThread(DiagLoop);
			Log("[诊断] 已开启: 每15秒汇报 M2帧量/未知帧/每会话下行与积压");
		}
		Log("监听端口 " + cfg.GatePort);
		return true;
	}

	private void AbnormalScanner()
	{
		while (running)
		{
			try
			{
				Thread.Sleep(10000);
				if (!collectEnabled || !autoBanAbnormal)
				{
					continue;
				}
				List<AbnormalRow> rows = ScanAbnormal();
				List<AbnormalRow> autoBanRows;
				List<string> list = EvaluateAbnormal(rows, doAutoBan: true, out autoBanRows);
				foreach (string item in list)
				{
					Log(item);
				}
			}
			catch
			{
			}
		}
	}

	private void StartThread(Action a)
	{
		Thread thread = new Thread((ThreadStart)delegate
		{
			a();
		});
		thread.IsBackground = true;
		thread.Start();
	}

	public void Stop()
	{
		if (!running)
		{
			return;
		}
		running = false;
		capWriterOn = false;
		StopCatWriter();
		Socket[] array = new Socket[3] { listenSock, dbSock, m2Sock };
		Socket[] array2 = array;
		foreach (Socket socket in array2)
		{
			if (socket != null)
			{
				try
				{
					socket.Close();
				}
				catch
				{
				}
			}
		}
		lock (sessMutex)
		{
			foreach (Session item in new List<Session>(sessions.Values))
			{
				try
				{
					item.outQ.CompleteAdding();
				}
				catch
				{
				}
				try
				{
					item.sock.Close();
				}
				catch
				{
				}
			}
			sessions.Clear();
		}
		Log("网关已停止");
	}

	private bool CheckCC(string ip)
	{
		if (ccThreshold <= 0 || ccWindowSec <= 0)
		{
			return false;
		}
		double now = NowSec;
		lock (ccLock)
		{
			if (!ccTracker.TryGetValue(ip, out var value))
			{
				value = new List<double>();
				ccTracker[ip] = value;
			}
			value.RemoveAll((double t) => now - t > (double)ccWindowSec);
			value.Add(now);
			if (value.Count > ccThreshold)
			{
				Log("[CC攻击] 规则=同IP高频建连 IP=" + ip + " 窗口=" + ccWindowSec + "秒 实际建连=" + value.Count + "次 阈值=" + ccThreshold + " 处置=拉黑IP 代码=Gate.CheckCC 配置=CcThreshold/CcWindowSec");
				return true;
			}
		}
		return false;
	}

	private bool AcquireConnSlot(string ip)
	{
		if (maxConnPerIp <= 0)
		{
			return true;
		}
		lock (connPerIpLock)
		{
			connPerIp.TryGetValue(ip, out var value);
			if (value >= maxConnPerIp)
			{
				return false;
			}
			connPerIp[ip] = value + 1;
			return true;
		}
	}

	private void ReleaseConnSlot(string ip)
	{
		if (maxConnPerIp <= 0)
		{
			return;
		}
		lock (connPerIpLock)
		{
			if (connPerIp.TryGetValue(ip, out var value))
			{
				if (value <= 1)
				{
					connPerIp.Remove(ip);
				}
				else
				{
					connPerIp[ip] = value - 1;
				}
			}
		}
	}

	private void AcceptLoop()
	{
		while (running)
		{
			Socket socket;
			try
			{
				socket = listenSock.Accept();
			}
			catch
			{
				break;
			}
			try
			{
				socket.NoDelay = true;
			}
			catch
			{
			}
			IPEndPoint iPEndPoint = (IPEndPoint)socket.RemoteEndPoint;
			string text = iPEndPoint.Address.ToString();
			if (IsBanned(text))
			{
				Log("[连接拒绝] 规则=黑名单IP连接拦截 IP=" + text + " 处置=关闭连接 代码=Gate.AcceptLoop/IsBanned 名单文件=banlists.txt");
				try
				{
					socket.Close();
				}
				catch
				{
				}
				continue;
			}
			if (CheckCC(text))
			{
				BanIp(text, banMinutes, "检测到CC攻击(同IP高频建连)");
				try
				{
					socket.Close();
				}
				catch
				{
				}
				continue;
			}
			if (!AcquireConnSlot(text))
			{
				Log("[连接拒绝] 规则=单IP连接数上限 IP=" + text + " 上限=" + maxConnPerIp + " 处置=关闭连接 代码=Gate.AcceptLoop/AcquireConnSlot 配置=MaxConnPerIp");
				try
				{
					socket.Close();
				}
				catch
				{
				}
				continue;
			}
			nsockCounter++;
			int num = nsockCounter;
			Session session = new Session(num, socket, text, iPEndPoint.Port);
			session.connStartMs = NowMs;
			try
			{
				socket.SendTimeout = 3000;
			}
			catch
			{
			}
			lock (sessMutex)
			{
				sessions[num] = session;
			}
			Session captured = session;
			Thread thread = new Thread((ThreadStart)delegate
			{
				ClientWriterLoop(captured);
			});
			thread.IsBackground = true;
			thread.Start();
			Thread thread2 = new Thread((ThreadStart)delegate
			{
				ClientThread(captured);
			});
			thread2.IsBackground = true;
			thread2.Start();
		}
	}

	private string DescribeFirstPacket(int nSock, byte[] buf, int n)
	{
		try
		{
			int num = Math.Min(n, 48);
			StringBuilder stringBuilder = new StringBuilder();
			for (int i = 0; i < num; i++)
			{
				stringBuilder.Append(buf[i].ToString("X2") + " ");
			}
			string text = stringBuilder.ToString().Trim();
			string text2 = "nSock=" + nSock + " ";
			if (n >= 12 && Bin.ReadU32(buf, 0) == 4282711876u)
			{
				int num2 = buf[5];
				int num3 = Bin.ReadU16(buf, 6);
				int num4 = Bin.ReadI32(buf, 8);
				string text3 = num2 switch
				{
					24 => "CONNECT(登录器握手,首包)", 
					23 => "DATA(数据帧)", 
					25 => "PING(心跳)", 
					29 => "DISCONNECT(客户端主动断开)", 
					_ => "标记cmd=" + num2, 
				};
				return text2 + "手机客户端 " + text3 + " Seq=" + num4 + " 载荷=" + num3 + "字节 | HEX=" + text;
			}
			int num5 = 0;
			for (int i = 0; i < num; i++)
			{
				if (buf[i] >= 32 && buf[i] < 127)
				{
					num5++;
				}
			}
			if (num > 0 && num5 * 10 >= num * 8)
			{
				return text2 + "文本协议(疑似Tiger加密串,需开OpenNewTigerGate) | HEX=" + text;
			}
			return text2 + "未知协议 | HEX=" + text;
		}
		catch
		{
			return "nSock=" + nSock + " 首包解析失败";
		}
	}

	private void ClientThread(Session sess)
	{
		try
		{
			sess.sock.ReceiveTimeout = ((timeout1Ms > 0) ? timeout1Ms : 0);
		}
		catch
		{
		}
		byte[] array = new byte[65536];
		int num = 0;
		while (running)
		{
			byte[] array2 = new byte[8192];
			int num2;
			try
			{
				num2 = sess.sock.Receive(array2);
			}
			catch (SocketException ex)
			{
				if (sess.disconnReason.Length == 0)
				{
					sess.disconnKind = "异常断开";
					sess.disconnSrc = "客户端";
					if (ex.SocketErrorCode == SocketError.TimedOut)
					{
						SendKickMsg(sess, "长时间无操作, 连接已断开");
						sess.disconnReason = "长时间无数据超时(" + timeout1Ms + "ms)";
					}
					else
					{
						sess.disconnReason = string.Concat("网络异常(套接字错误=", ex.SocketErrorCode, ")");
					}
				}
				break;
			}
			catch
			{
				if (sess.disconnReason.Length == 0)
				{
					sess.disconnKind = "异常断开";
					sess.disconnSrc = "客户端";
					sess.disconnReason = "接收异常(未知错误)";
				}
				break;
			}
			if (num2 <= 0)
			{
				if (sess.disconnReason.Length == 0)
				{
					sess.disconnKind = "异常断开";
					sess.disconnSrc = "客户端";
					sess.disconnReason = "客户端主动关闭连接(FIN: 玩家退出游戏/切角色/关客户端)";
				}
				break;
			}
			if (!sess.diagLogged && num2 > 0)
			{
				sess.diagLogged = true;
			}
			if (cfg.OpenNewTigerGate)
			{
				if (num + num2 > array.Length)
				{
					Array.Resize(ref array, Math.Max(array.Length * 2, num + num2 + 4096));
				}
				Buffer.BlockCopy(array2, 0, array, num, num2);
				num += num2;
				int num3;
				while ((num3 = TigerCodec.FindLHSuffix(array, 0, num)) >= 0)
				{
					string tigerData = Encoding.ASCII.GetString(array, 0, num3);
					byte[] array3;
					try
					{
						array3 = TigerCodec.Decode(tigerData, sess.tigerKeyOffset);
					}
					catch
					{
						break;
					}
					sess.isTiger = true;
					sess.tigerKeyOffset = ((sess.sessionId <= 0) ? 1u : ((uint)sess.sessionId));
					int num4 = num3 + 3;
					int num5 = num - num4;
					byte[] array4 = new byte[array3.Length + num5];
					Buffer.BlockCopy(array3, 0, array4, 0, array3.Length);
					if (num5 > 0)
					{
						Buffer.BlockCopy(array, num4, array4, array3.Length, num5);
					}
					array = array4;
					num = array3.Length + num5;
				}
				if (num > 0)
				{
					byte[] array5 = new byte[num];
					Buffer.BlockCopy(array, 0, array5, 0, num);
					sess.rbuf.AddRange(array5);
				}
				num = 0;
			}
			else if (num2 > 0)
			{
				byte[] array6 = new byte[num2];
				Buffer.BlockCopy(array2, 0, array6, 0, num2);
				sess.rbuf.AddRange(array6);
			}
			sess.lastRecvMs = NowMs;
			if (maxRbufBytes > 0 && sess.rbuf.Count > maxRbufBytes)
			{
				sess.noStandoff = true;
				sess.disconnKind = "异常断开";
				sess.disconnSrc = "网关";
				sess.disconnReason = "接收缓冲超限(疑似灌包) rbuf=" + sess.rbuf.Count + " > " + maxRbufBytes;
				ViolationSnapshot(sess, "[缓冲超限] rbuf=" + sess.rbuf.Count + " > " + maxRbufBytes);
				Log("[缓冲超限] 规则=单连接接收缓冲上限 " + Who(sess) + " 实际缓冲=" + sess.rbuf.Count + "字节 上限=" + maxRbufBytes + " 判定=疑似灌包 处置=断开 代码=Gate.ClientThread 配置=MaxRbufBytes");
				break;
			}
			if (!CheckByteRate(sess, num2) || !ParseClientBuffer(sess))
			{
				break;
			}
			if (sess.rbuf.Count > 0)
			{
				if (sess.halfStartMs == 0)
				{
					sess.halfStartMs = NowMs;
				}
				else if (timeout0Ms > 0 && NowMs - sess.halfStartMs > timeout0Ms)
				{
					sess.disconnKind = "异常断开";
					sess.disconnSrc = "网关";
					sess.disconnReason = "半包超时(不完整帧>" + timeout0Ms + "ms 残留" + sess.rbuf.Count + "字节)";
					Log("[半包超时] 规则=不完整帧超时 " + Who(sess) + " 已等待>" + timeout0Ms + "ms 残留字节=" + sess.rbuf.Count + " 处置=断开 代码=Gate.ClientThread 配置=Timeout0");
					break;
				}
			}
			else
			{
				sess.halfStartMs = 0L;
			}
		}
		CleanupClient(sess);
	}

	private bool ParseClientBuffer(Session sess)
	{
		while (running)
		{
			if (sess.rbuf.Count < 12)
			{
				return true;
			}
			uint num = Bin.ReadU32(sess.rbuf, 0);
			int cmd = sess.rbuf[5];
			int num2 = Bin.ReadU16(sess.rbuf, 6);
			int dataIndex = Bin.ReadI32(sess.rbuf, 8);
			if (num != 4282711876u)
			{
				Log("[协议异常] 规则=客户端帧签名不匹配 " + Who(sess) + " 期望签名=0xFF44FF44 处置=清空接收缓冲(不断开) 代码=Gate.ParseClientBuffer");
				sess.rbuf.Clear();
				return true;
			}
			int num3 = 12 + num2;
			if (sess.rbuf.Count < num3)
			{
				return true;
			}
			byte[] array = sess.rbuf.GetRange(0, num3).ToArray();
			byte[] body = Bin.Slice(array, 12, num2);
			CaptureClientFrame(sess, "cli_up", array, "");
			sess.rbuf.RemoveRange(0, num3);
			if (!CheckPktRate(sess))
			{
				return false;
			}
			OnClientMsg(sess, cmd, dataIndex, body);
		}
		return true;
	}

	private void OnClientMsg(Session sess, int cmd, int dataIndex, byte[] body)
	{
		Interlocked.Increment(ref totalPackets);
		switch (cmd)
		{
		case 24:
			sess.sessionId = dataIndex;
			if (!sess.opened)
			{
				OpenSession(sess);
			}
			break;
		case 23:
		{
			int num = ((body.Length >= 6) ? Bin.ReadI16(body, 4) : (-1));
			string text = (EXEMPT_IDENTS.Contains(num) ? null : ((!ACTION_BUCKET.ContainsKey(num)) ? null : ACTION_BUCKET[num]));
			if (text == null && num > 0 && !EXEMPT_IDENTS.Contains(num) && !KNOWN_SAFE_IDENTS.Contains(num))
			{
				LogUnknownIdent(num, body);
			}
			if (sess.measureAttack && (text == "attack" || text == "skill"))
			{
				long nowMs = NowMs;
				if (sess.measureStartTs == 0)
				{
					sess.measureStartTs = nowMs;
				}
				sess.measureStopTs = nowMs;
				sess.measureHits++;
				if (sess.measureLastTs > 0)
				{
					long num2 = nowMs - sess.measureLastTs;
					if (num2 > 0 && num2 < 10000)
					{
						sess.measureIntervals.Add(num2);
					}
				}
				sess.measureLastTs = nowMs;
			}
			else if (sess.measureCast && text == "cast")
			{
				long nowMs2 = NowMs;
				if (sess.measureStartTs == 0)
				{
					sess.measureStartTs = nowMs2;
				}
				sess.measureStopTs = nowMs2;
				sess.measureHits++;
				if (sess.measureLastTs > 0)
				{
					long num2 = nowMs2 - sess.measureLastTs;
					if (num2 > 0 && num2 < 10000)
					{
						sess.measureIntervals.Add(num2);
					}
				}
				sess.measureLastTs = nowMs2;
			}
			if (num == 1010)
			{
				long nowMs3 = NowMs;
				if (sess.lastNpc > 0)
				{
					long num3 = nowMs3 - sess.lastNpc;
					if (num3 >= 20 && num3 < 10000)
					{
						CollectInterval(sess.ip, "npc", num3);
					}
					if (npcTime > 0 && num3 < npcTime)
					{
						Log("[丢包] 规则=NPC点击间隔 " + Who(sess) + " 实际间隔=" + num3 + "ms 阈值=" + npcTime + "ms 处置=丢包(不封) 代码=Gate.OnClientMsg 配置=NpcTime");
						break;
					}
				}
				sess.lastNpc = nowMs3;
			}
			if (num == 1011)
			{
				long nowMs4 = NowMs;
				if (sess.lastMerchantDlg > 0)
				{
					long num4 = nowMs4 - sess.lastMerchantDlg;
					if (num4 >= 20 && num4 < 10000)
					{
						CollectInterval(sess.ip, "merchantdlg", num4);
					}
					if (merchantDlgTime > 0 && num4 < merchantDlgTime)
					{
						Log("[丢包] 规则=商人对话框选择间隔 " + Who(sess) + " 实际间隔=" + num4 + "ms 阈值=" + merchantDlgTime + "ms 处置=丢包(不封) 代码=Gate.OnClientMsg 配置=MerchantDlgTime");
						break;
					}
				}
				sess.lastMerchantDlg = nowMs4;
			}
			switch (num)
			{
			case 81:
			{
				long nowMs6 = NowMs;
				if (queryBagInterval > 0 && sess.lastQueryBag > 0 && nowMs6 - sess.lastQueryBag < queryBagInterval)
				{
					Log("[丢包] 规则=查询背包连点 " + Who(sess) + " ident=81 实际间隔=" + (nowMs6 - sess.lastQueryBag) + "ms 阈值=" + queryBagInterval + "ms 处置=丢包(不封) 代码=Gate.OnClientMsg 配置=QueryBagInterval");
					return;
				}
				sess.lastQueryBag = nowMs6;
				break;
			}
			case 1115:
			{
				long nowMs7 = NowMs;
				if (pileUpInterval > 0 && sess.lastPileUp > 0 && nowMs7 - sess.lastPileUp < pileUpInterval)
				{
					Log("[丢包] 规则=堆叠物品连点 " + Who(sess) + " ident=1115 实际间隔=" + (nowMs7 - sess.lastPileUp) + "ms 阈值=" + pileUpInterval + "ms 处置=丢包(不封) 代码=Gate.OnClientMsg 配置=PileUpInterval");
					return;
				}
				sess.lastPileUp = nowMs7;
				break;
			}
			case 4464:
			{
				long nowMs5 = NowMs;
				if (newMailInterval > 0 && sess.lastNewMail > 0 && nowMs5 - sess.lastNewMail < newMailInterval)
				{
					Log("[丢包] 规则=新邮件连点 " + Who(sess) + " ident=4464 实际间隔=" + (nowMs5 - sess.lastNewMail) + "ms 阈值=" + newMailInterval + "ms 处置=丢包(不封) 代码=Gate.OnClientMsg 配置=NewMailInterval");
					return;
				}
				sess.lastNewMail = nowMs5;
				break;
			}
			case 1116:
				if (!CheckPositiveCount(sess, num, body))
				{
					return;
				}
				break;
			}
			if ((num == 3030 || num == 1011 || num == 1014) && body.Length <= 6)
			{
				ViolationSnapshot(sess, "[空body] ident=" + num + " len=" + body.Length);
				Log("[空body] 规则=必带数据消息体为空 " + Who(sess) + " ident=" + num + " 实际body长度=" + body.Length + " 处置=丢包 代码=Gate.OnClientMsg(空body剔除) 适用ident=3030/1011/1014");
				break;
			}
			if (maxFrameBody > 0 && body.Length > maxFrameBody)
			{
				ViolationSnapshot(sess, "[超大帧] len=" + body.Length + " > " + maxFrameBody);
				Log("[超大帧] 规则=单帧body硬上限 " + Who(sess) + " ident=" + num + " 实际长度=" + body.Length + " 上限=" + maxFrameBody + " 处置=丢包+计违规(权重5) 代码=Gate.OnClientMsg/封堵1 配置=MaxFrameBody");
				Warn("超大帧刷屏", "nSock=" + sess.nSock + " IP=" + sess.ip + " len=" + body.Length + " > " + maxFrameBody);
				if (RecordViolation(sess, $"[超大帧] 规则=单帧body硬上限 实际长度={body.Length} 上限={maxFrameBody} 代码=Gate.OnClientMsg/封堵1 配置=MaxFrameBody", 5))
				{
					AutoBan(sess, banMinutes, "发送超大帧");
				}
				break;
			}
			int num5 = 0;
			if (text != null)
			{
				num5 = ScanAttackCount(body);
			}
			if (num5 > 0)
			{
				long nowMs8 = NowMs;
				for (int i = 0; i < num5; i++)
				{
					sess.attackTimes.Add(nowMs8);
				}
				long cutoffMs = nowMs8 - 1000;
				sess.attackTimes.RemoveAll((long t) => t < cutoffMs);
				int count = sess.attackTimes.Count;
				if (maxAttacksPerSec > 0 && count > maxAttacksPerSec)
				{
					ViolationSnapshot(sess, "[攻击频率] " + count + "条/秒 > " + maxAttacksPerSec);
					if (RecordViolation(sess, $"[攻击频率] 规则=每秒攻击令牌桶 实际={count}条/秒 上限={maxAttacksPerSec} 代码=Gate.OnClientMsg/封堵3 配置=MaxAttacksPerSec", count - maxAttacksPerSec))
					{
						BanIp(sess.ip, banMinutes);
					}
					break;
				}
			}
			if (text == "attack" || text == "skill")
			{
				if (maxAttackBodyLen > 0 && body.Length > maxAttackBodyLen)
				{
					ViolationSnapshot(sess, "[攻击帧超长] len=" + body.Length + " > " + maxAttackBodyLen);
					if (RecordViolation(sess, $"[攻击帧超长] 规则=攻击/技能帧体长上限 实际长度={body.Length} 上限={maxAttackBodyLen} 代码=Gate.OnClientMsg/封堵4 配置=MaxAttackBodyLen", Math.Max(1, (body.Length - maxAttackBodyLen) / 16)))
					{
						BanIp(sess.ip, banMinutes);
					}
					break;
				}
				if (num5 > maxAttackCmdsPerFrame)
				{
					ViolationSnapshot(sess, "[塞包] 单帧攻击指令" + num5 + "条 > " + maxAttackCmdsPerFrame);
					if (RecordViolation(sess, $"[塞包] 规则=单帧攻击指令条数上限 实际={num5}条 上限={maxAttackCmdsPerFrame} 代码=Gate.OnClientMsg/封堵4 配置=MaxAttackCmdsPerFrame", num5 - maxAttackCmdsPerFrame))
					{
						BanIp(sess.ip, banMinutes, "单帧塞入过多攻击指令");
					}
					break;
				}
			}
			if (attackPosCheck && (text == "attack" || MELEE_SKILL_IDENTS.Contains(num)) && body.Length >= 8 && sess.moveHistory.Count > 0)
			{
				MovePoint movePoint = sess.moveHistory[sess.moveHistory.Count - 1];
				if (NowSec - movePoint.Ts < 10.0)
				{
					int num6 = Bin.ReadI32(body, 0);
					int num7 = Bin.ReadI16(body, 6);
					int num8 = Math.Abs(num6 - movePoint.X);
					int num9 = Math.Abs(num7 - movePoint.Y);
					if (sess.mapChanged || NowSec < sess.teleportGraceUntil || num8 > 50 || num9 > 50)
					{
						sess.mapChanged = false;
						sess.teleportGraceUntil = 0.0;
						sess.moveHistory.Clear();
						sess.moveHistory.Add(new MovePoint(num6, num7, NowSec));
					}
					else if (num8 > attackPosTolerance || num9 > attackPosTolerance)
					{
						ViolationSnapshot(sess, $"[隔空攻击] 攻击({num6},{num7}) 距最近移动({movePoint.X},{movePoint.Y}) 差({num8},{num9})");
						if (RecordViolation(sess, $"[隔空攻击] 规则=攻击坐标偏离最近移动 攻击坐标=({num6},{num7}) 最近移动坐标=({movePoint.X},{movePoint.Y}) 偏差=({num8},{num9})格 容差={attackPosTolerance}格 代码=Gate.OnClientMsg(攻击位置校验) 配置=AttackPosTolerance", 3))
						{
							BanIp(sess.ip, banMinutes);
						}
						break;
					}
				}
			}
			if (strictSeqCheck)
			{
				if (sess.lastDataIndex >= 0 && dataIndex <= sess.lastDataIndex)
				{
					ViolationSnapshot(sess, "[序列回退/重复] dataIndex " + dataIndex + " <= " + sess.lastDataIndex);
					if (RecordViolation(sess, $"[序列回退/重复] 规则=dataIndex严格递增 本包={dataIndex} 上一包={sess.lastDataIndex} 判定=回退或重放 代码=Gate.OnClientMsg/封堵5 配置=StrictSeqCheck", 2))
					{
						BanIp(sess.ip, banMinutes, "序列号回退/重复");
						break;
					}
				}
				sess.lastDataIndex = dataIndex;
			}
			if ((num == 3011 || num == 3013 || num == 4108) && body.Length >= 12)
			{
				Interlocked.Increment(ref sess.diagMoveUp);
				int x = Bin.ReadI32(body, 0);
				int y = Bin.ReadI16(body, 6);
				if (CheckTeleportOnly(sess, x, y) && OnTeleportViolation(sess))
				{
					ViolationSnapshot(sess, "[瞬移连续超限] " + teleportBanStreak + "次大跳变 → 踢下线(不拉黑)");
					FinalizeSnap(sess);
					KickNow(sess, "瞬移连续超限");
					break;
				}
			}
			if (num == 4017 && body.Length >= 13)
			{
				int num10 = body.Length - 12;
				byte[] array = new byte[num10];
				Array.Copy(body, 12, array, 0, num10);
				int num11 = -1;
				for (int i = 0; i < array.Length; i++)
				{
					if (array[i] == 0)
					{
						num11 = i;
						break;
					}
				}
				if (num11 >= 0)
				{
					byte[] array2 = new byte[num11];
					Array.Copy(array, 0, array2, 0, num11);
					array = array2;
				}
				if (array.Length > 0)
				{
					try
					{
						string charName = Util.Gbk().GetString(array);
						ResetViolCounters(sess);
						sess.atCharSelect = false;
						sess.exitRequested = false;
						sess.exitToLogin = false;
						sess.softClosed = false;
						sess.charName = charName;
						sess.onlineStartMs = NowMs;
						Log("玩家 " + sess.nSock + " 角色名: " + sess.charName);
						CheckIdentityBan(sess);
					}
					catch
					{
					}
				}
			}
			switch (num)
			{
			case 4039:
				sess.exitRequested = true;
				sess.exitToLogin = true;
				sess.exitWhy = "选角色界面点返回登录(CM_SELCHR_EXIT=4039)";
				Log("[退出] nSock=" + sess.nSock + " 客户端主动返回登录界面(等 DB 回 4039)");
				break;
			case 1009:
				sess.exitRequested = true;
				sess.exitWhy = "游戏内小退回选人界面(CM_SOFTCLOSE=1009)";
				break;
			}
			if (num == 1009)
			{
				Log("[小退] nSock=" + sess.nSock + " 角色=" + ((sess.charName.Length > 0) ? sess.charName : "(未进游戏)") + " → 退回选人界面");
				sess.charName = "";
				sess.atCharSelect = true;
				sess.spdQuick = 0;
				sess.spdMf = 0;
				sess.spdMsf = 0;
				sess.spdAsf = 0;
				sess.spdSent = false;
				ResetViolCounters(sess);
				sess.onlineStartMs = 0L;
				sess.softClosed = true;
				sess.exitToLogin = false;
				bool lockTaken = false;
				object obj2 = default(object);
				try
				{
					Monitor.Enter(obj2 = sess.paceLock, ref lockTaken);
					sess.paceQ.Clear();
				}
				finally
				{
					if (lockTaken)
					{
						Monitor.Exit(obj2);
					}
				}
				bool lockTaken2 = false;
				try
				{
					Monitor.Enter(obj2 = sess.dupLock, ref lockTaken2);
					sess.dupPending.Clear();
				}
				finally
				{
					if (lockTaken2)
					{
						Monitor.Exit(obj2);
					}
				}
			}
			if (sess.softClosed && IsGamePlayIdent(num, text))
			{
				Log("[小退残包] 规则=小退后残留的游戏内包不再转发 " + Who(sess) + " ident=" + num + " bucket=" + ((text != null) ? text : "-") + " 处置=丢弃(不转发DB/M2) 代码=Gate.OnClientMsg/小退闸门");
			}
			else if (CheckPacket(sess, text, body, num) && ((cfg.MovePaceMinMs <= 0 && (cfg.MoveMs <= 0 || sess.walkStepMs <= 0)) || !sess.onM2 || (num != 3011 && num != 3013 && num != 4108) || body.Length < 12 || PaceMove(sess, body)))
			{
				if (sess.onM2)
				{
					M2Send(IFrame(sess.nSock, sess.m2g, sess.m2u, 4, body));
				}
				else
				{
					DbSend(IFrame(sess.nSock, 0, 0, 4, body));
				}
			}
			break;
		}
		}
	}

	private void OpenSession(Session sess)
	{
		sess.opened = true;
		byte[] bytes = Encoding.ASCII.GetBytes(sess.ip);
		byte[] b = new byte[1];
		byte[] payload = Bin.Concat(bytes, b);
		DbSend(IFrame(sess.nSock, sess.sessionId, 0, 1, payload));
		byte[] array = new byte[12];
		Bin.WriteI32(array, 0, 0);
		Bin.WriteU16(array, 4, 4003);
		Bin.WriteU16(array, 6, 0);
		Bin.WriteU16(array, 8, 0);
		Bin.WriteU16(array, 10, 0);
		ClientSend(sess, WrapDown(sess, array));
	}

	private void CleanupClient(Session sess)
	{
		if (standOffEnabled && sess.onM2 && !sess.noStandoff && !sess.standing)
		{
			bool flag = !standOffSafeZone || sess.inSafeZone;
			bool flag2 = sess.level <= 0 || sess.level >= standOffMinLevel;
			if (flag && flag2)
			{
				EnterStandoff(sess);
				return;
			}
			if (sess.disconnReason.Length == 0)
			{
				sess.disconnReason = "客户端断开(未满足离线站街扩展条件, 按正常下线)";
			}
			sess.disconnKind = "未触发站街";
			Log("客户端断开 → 未满足离线站街条件(安全区限制=" + ((!standOffSafeZone) ? "不限制" : (sess.inSafeZone ? "是" : "否")) + " 等级=" + sess.level + "/" + standOffMinLevel + ") 按正常下线 nSock=" + sess.nSock + " 角色=" + sess.charName);
		}
		ReleaseConnSlot(sess.ip);
		bool lockTaken = false;
		object obj = default(object);
		try
		{
			Monitor.Enter(obj = sess.paceLock, ref lockTaken);
			sess.paceQ.Clear();
		}
		finally
		{
			if (lockTaken)
			{
				Monitor.Exit(obj);
			}
		}
		bool lockTaken2 = false;
		try
		{
			Monitor.Enter(obj = sess.dupLock, ref lockTaken2);
			sess.dupPending.Clear();
		}
		finally
		{
			if (lockTaken2)
			{
				Monitor.Exit(obj);
			}
		}
		try
		{
			sess.outQ.CompleteAdding();
		}
		catch
		{
		}
		bool flag3 = false;
		bool lockTaken3 = false;
		try
		{
			Monitor.Enter(obj = sessMutex, ref lockTaken3);
			sessions.Remove(sess.nSock);
			if (sess.recogId > 0 && recogMap.TryGetValue(sess.recogId, out var value) && object.ReferenceEquals(value, sess))
			{
				recogMap.Remove(sess.recogId);
			}
			flag3 = true;
			foreach (Session value2 in sessions.Values)
			{
				if (value2.ip == sess.ip)
				{
					flag3 = false;
					break;
				}
			}
		}
		finally
		{
			if (lockTaken3)
			{
				Monitor.Exit(obj);
			}
		}
		if (flag3)
		{
			PruneIpSamples(sess.ip);
		}
		DbSend(IFrame(sess.nSock, 0, 0, 2));
		if (sess.onM2)
		{
			M2Send(IFrame(sess.nSock, sess.m2g, sess.m2u, 2));
		}
		try
		{
			sess.sock.Close();
		}
		catch
		{
		}
		if (sess.disconnReason.Length == 0)
		{
			sess.disconnKind = "异常断开";
			sess.disconnSrc = "客户端";
			sess.disconnReason = "未标记断开(客户端主动退出或链路中断)";
		}
		LogDisconn(sess, sess.disconnKind, sess.disconnSrc, sess.disconnReason, "Gate.CleanupClient");
		Log("客户端断开 nSock=" + sess.nSock);
	}

	private void CaptureStandoffSignals(Session sess, byte[] payload)
	{
		if (sess != null && payload != null && payload.Length >= 12)
		{
			int num = Bin.ReadI16(payload, 4);
			if (num == 52 || num == 900)
			{
				sess.level = Bin.ReadI16(payload, 12);
			}
			else if (num == 2821 && payload.Length >= 10 && Bin.ReadI16(payload, 6) == 6)
			{
				sess.inSafeZone = Bin.ReadI16(payload, 8) == 1;
			}
		}
	}

	private void EnterStandoff(Session sess)
	{
		sess.standing = true;
		ReleaseConnSlot(sess.ip);
		bool lockTaken = false;
		object obj = default(object);
		try
		{
			Monitor.Enter(obj = sess.paceLock, ref lockTaken);
			sess.paceQ.Clear();
		}
		finally
		{
			if (lockTaken)
			{
				Monitor.Exit(obj);
			}
		}
		bool lockTaken2 = false;
		try
		{
			Monitor.Enter(obj = sess.dupLock, ref lockTaken2);
			sess.dupPending.Clear();
		}
		finally
		{
			if (lockTaken2)
			{
				Monitor.Exit(obj);
			}
		}
		try
		{
			sess.outQ.CompleteAdding();
		}
		catch
		{
		}
		if (!sess.inSafeZone)
		{
			byte[] array = new byte[12];
			Bin.WriteU16(array, 4, 4633);
			M2Send(IFrame(sess.nSock, sess.m2g, sess.m2u, 4, array));
		}
		else
		{
			Log("客户端断开 → 离线站街: 玩家已在安全区, 跳过回城指令 nSock=" + sess.nSock + " 角色=" + sess.charName);
		}
		try
		{
			sess.sock.Close();
		}
		catch
		{
		}
		if (sess.disconnReason.Length == 0)
		{
			sess.disconnReason = "客户端断开(转为离线站街, 角色未真正下线)";
		}
		sess.disconnKind = "站街";
		if (sess.disconnSrc.Length == 0)
		{
			sess.disconnSrc = "客户端";
		}
		LogDisconn(sess, sess.disconnKind, sess.disconnSrc, sess.disconnReason, "Gate.EnterStandoff");
		Log("客户端断开 → 进入离线站街 nSock=" + sess.nSock + " 角色=" + sess.charName);
	}

	private void TerminateStandoff(Session sess, string why)
	{
		if (sess == null)
		{
			return;
		}
		bool standing = sess.standing;
		sess.standing = false;
		lock (sessMutex)
		{
			sessions.Remove(sess.nSock);
			if (sess.recogId > 0 && recogMap.TryGetValue(sess.recogId, out var value) && object.ReferenceEquals(value, sess))
			{
				recogMap.Remove(sess.recogId);
			}
		}
		if (standing)
		{
			if (sess.onM2)
			{
				M2Send(IFrame(sess.nSock, sess.m2g, sess.m2u, 2));
			}
			DbSend(IFrame(sess.nSock, 0, 0, 2));
			try
			{
				sess.outQ.CompleteAdding();
			}
			catch
			{
			}
			try
			{
				sess.sock.Close();
			}
			catch
			{
			}
			if (sess.disconnReason.Length == 0)
			{
				sess.disconnReason = "站街会话终结: " + why;
			}
			LogDisconn(sess, "踢下线", "网关", sess.disconnReason, "Gate.TerminateStandoff");
			Log("站街角色终结 nSock=" + sess.nSock + " 角色=" + sess.charName + " 原因=" + why);
		}
	}

	private void TerminateAllStandoff(string why)
	{
		List<Session> list = new List<Session>();
		lock (sessMutex)
		{
			foreach (Session value in sessions.Values)
			{
				if (value.standing)
				{
					list.Add(value);
				}
			}
		}
		foreach (Session item in list)
		{
			TerminateStandoff(item, why);
		}
	}

	private void DbReader()
	{
		while (running)
		{
			if (dbSock == null)
			{
				Thread.Sleep(3000);
				Socket socket = ConnectTo(cfg.DbHost, cfg.DbPort, quiet: true);
				if (socket == null)
				{
					continue;
				}
				lock (sessMutex)
				{
					dbSock = socket;
				}
				try
				{
					DbSend(IFrame(cfg.GatePort, 0, 0, 5));
					Log("DB 已连接(已重新注册)");
				}
				catch
				{
				}
			}
			List<byte> list = new List<byte>();
			bool flag = false;
			while (running && !flag)
			{
				byte[] array = new byte[65536];
				int num;
				try
				{
					num = dbSock.Receive(array);
				}
				catch
				{
					flag = true;
					break;
				}
				if (num <= 0)
				{
					flag = true;
					break;
				}
				for (int i = 0; i < num; i++)
				{
					list.Add(array[i]);
				}
				try
				{
					ProcessFrames(list, "db");
				}
				catch (Exception ex)
				{
					Log("[ProcessFrames/db 异常] " + ex.Message);
				}
			}
			if (!running)
			{
				break;
			}
			CloseBackend(ref dbSock);
			Log("DB 连接断开, 3秒后自动重连...");
		}
	}

	private void M2Reader()
	{
		while (running)
		{
			if (m2Sock == null)
			{
				Thread.Sleep(3000);
				Socket socket = ConnectTo(cfg.M2Host, cfg.M2Port, quiet: true);
				if (socket == null)
				{
					continue;
				}
				lock (sessMutex)
				{
					m2Sock = socket;
				}
				try
				{
					M2Send(IFrame(0, 1, 0, 5));
					Log("M2 已连接(已重新注册)");
					TerminateAllStandoff("M2重启");
				}
				catch
				{
				}
			}
			List<byte> list = new List<byte>();
			bool flag = false;
			while (running && !flag)
			{
				byte[] array = new byte[65536];
				int num;
				try
				{
					num = m2Sock.Receive(array);
				}
				catch
				{
					flag = true;
					break;
				}
				if (num <= 0)
				{
					flag = true;
					break;
				}
				for (int i = 0; i < num; i++)
				{
					list.Add(array[i]);
				}
				try
				{
					ProcessFrames(list, "m2");
				}
				catch (Exception ex)
				{
					Log("[ProcessFrames/m2 异常] " + ex.Message);
				}
			}
			if (!running)
			{
				break;
			}
			CloseBackend(ref m2Sock);
			Log("M2 连接断开, 3秒后自动重连...");
		}
	}

	private void CloseBackend(ref Socket sock)
	{
		lock (sessMutex)
		{
			if (sock != null)
			{
				try
				{
					sock.Close();
				}
				catch
				{
				}
				sock = null;
			}
		}
	}

	private void ProcessFrames(List<byte> buf, string source)
	{
		while (running && buf.Count >= 16)
		{
			uint num = Bin.ReadU32(buf, 0);
			uint num2 = Bin.ReadU32(buf, 4);
			int g = Bin.ReadU16(buf, 8);
			int u = Bin.ReadU16(buf, 10);
			int ident = Bin.ReadU16(buf, 12);
			int num3 = Bin.ReadU16(buf, 14);
			if (num != 866827127)
			{
				int num4 = -1;
				for (int i = 1; i + 4 <= buf.Count; i++)
				{
					if (Bin.ReadU32(buf, i) == 866827127)
					{
						num4 = i;
						break;
					}
				}
				if (num4 <= 0)
				{
					int num5 = ((buf.Count > 3) ? 3 : buf.Count);
					Log("内部帧签名错误(缓冲内无完整签名, 保留尾部 " + num5 + " 字节等待重同步)");
					buf.RemoveRange(0, buf.Count - num5);
					break;
				}
				Log("内部帧签名错误(丢弃 " + num4 + " 字节后重新对齐)");
				buf.RemoveRange(0, num4);
			}
			else if (num3 > 60000)
			{
				Log("内部帧长度异常 ln=" + num3 + ", 丢弃该帧头");
				buf.RemoveRange(0, 16);
			}
			else
			{
				int num6 = 16 + num3;
				if (buf.Count < num6)
				{
					break;
				}
				byte[] array = buf.GetRange(0, num6).ToArray();
				byte[] payload = Bin.Slice(array, 16, num3);
				buf.RemoveRange(0, num6);
				CaptureFrame((source == "db") ? "db_down" : "m2_down", array, (int)num2);
				CapturePlayerInternal((source == "db") ? "db_down" : "m2_down", array);
				if (source == "db")
				{
					OnDbFrame((int)num2, g, u, ident, payload);
				}
				else
				{
					OnM2Frame((int)num2, g, u, ident, payload);
				}
			}
		}
	}

	private Session FindSession(int nSock)
	{
		lock (sessMutex)
		{
			sessions.TryGetValue(nSock, out var value);
			return value;
		}
	}

	private Session FindByUserIndex(int ui)
	{
		if (ui <= 0)
		{
			return null;
		}
		lock (sessMutex)
		{
			foreach (Session value in sessions.Values)
			{
				if (!value.onM2 || (value.m2g != ui && ((value.m2u << 16) | (value.m2g & 0xFFFF)) != ui))
				{
					continue;
				}
				return value;
			}
		}
		return null;
	}

	private void BroadcastToClients(byte[] payload)
	{
		object obj = default(object);
		if (payload != null && payload.Length >= 6)
		{
			int item = Bin.ReadI16(payload, 4);
			bool lockTaken = false;
			try
			{
				Monitor.Enter(obj = diagLock, ref lockTaken);
				if (!diagBroadSeen.Contains(item))
				{
					diagBroadSeen.Add(item);
				}
			}
			finally
			{
				if (lockTaken)
				{
					Monitor.Exit(obj);
				}
			}
		}
		bool lockTaken2 = false;
		List<Session> list;
		try
		{
			Monitor.Enter(obj = sessMutex, ref lockTaken2);
			list = new List<Session>();
			foreach (Session value in sessions.Values)
			{
				if (value.onM2 && !value.standing)
				{
					list.Add(value);
				}
			}
		}
		finally
		{
			if (lockTaken2)
			{
				Monitor.Exit(obj);
			}
		}
		foreach (Session item2 in list)
		{
			ClientSend(item2, WrapDown(item2, payload));
			MaybeSpeedNotify(item2, payload);
		}
	}

	private void OnDbFrame(int nSock, int g, int u, int ident, byte[] payload)
	{
		if (ident == 13 || ident == 15)
		{
			return;
		}
		switch (ident)
		{
		case 11:
		{
			Session session = FindSession(nSock);
			if (session != null && session.onM2)
			{
				session.onM2 = false;
				session.m2g = 0;
				session.m2u = 0;
				Log("玩家 " + nSock + " 回到登录状态(DB ASSIGN), 已复位 on_m2");
			}
			return;
		}
		case 12:
		{
			Session session = FindSession(nSock);
			if (session == null)
			{
				return;
			}
			if (session.exitRequested)
			{
				session.disconnKind = "正常退出";
				session.disconnSrc = "客户端";
				session.disconnReason = "客户端主动退出: " + session.exitWhy + "; DB 下发 ident=12 属正常收尾";
				FlushOutQ(session);
				if (!session.exitToLogin)
				{
					session.exitRequested = false;
					session.atCharSelect = true;
					session.onM2 = false;
					session.m2g = 0;
					session.m2u = 0;
					Log("小退收尾 nSock=" + nSock + " (DB ident=12 已冲刷下行队列) 保留连接: 客户端仍在选人界面, 可继续选角色进游戏");
					return;
				}
				Log("客户端主动退出 nSock=" + nSock + " (DB ident=12 为正常收尾), 已冲刷下行队列");
				try
				{
					session.sock.Close();
					return;
				}
				catch
				{
					return;
				}
			}
			if (session.standing)
			{
				TerminateStandoff(session, "DB顶号/关闭(I_DB_CLOSE)");
				return;
			}
			session.noStandoff = true;
			string text = "踢下线";
			string text2 = ((payload == null || payload.Length == 0) ? "(空)" : ((payload.Length > 32) ? (Bin.Hex(Bin.Slice(payload, 0, 32)) + "...") : Bin.Hex(payload)));
			string text3 = (session.onM2 ? "游戏中" : ((session.charName.Length > 0) ? "已选角色未进游戏" : (session.atCharSelect ? "选人界面" : "未登录")));
			string text4 = ((session.onlineStartMs > 0) ? ((NowMs - session.onlineStartMs) / 1000 + "s") : "-");
			string text5 = ((session.lastDownMsgMs > 0 && NowMs - session.lastDownMsgMs <= 5000) ? session.lastDownMsg : "(5秒内无下行)");
			string text6 = " 帧(nSock/g/u)=" + nSock + "/" + g + "/" + u + " 阶段=" + text3 + " 距选角色=" + text4 + " 人物ID=" + session.recogId + " 临终消息=" + text5;
			string text7 = "DB下发关闭会话(ident=12) 原因由DB决定 payload=" + text2 + text6;
			List<Session> list = ListSessions();
			int num = 0;
			for (int i = 0; i < list.Count; i++)
			{
				Session session2 = list[i];
				if (session2 != null && session2 != session)
				{
					if (session2.ip == session.ip)
					{
						num++;
					}
					if (!session2.onM2 && session2.charName.Length == 0)
					{
						text = "顶号";
						text7 = "同账号在别处登录(疑似顶号): 新会话 nSock=" + session2.nSock + " IP=" + session2.ip + " 已连上未进游戏; DB下发关闭会话 payload=" + text2 + text6;
						break;
					}
				}
			}
			if (text == "踢下线")
			{
				text7 = text7 + " 同IP会话数=" + num;
			}
			session.disconnKind = text;
			session.disconnSrc = "DB";
			session.disconnReason = text7;
			Log("DB 关闭会话 nSock=" + nSock + " (ident=12) 判定=" + text + " 阶段=" + text3 + " 距选角色=" + text4 + " 临终消息=" + text5 + " 同IP会话数=" + num);
			SendKickMsg(session, "账号在其他位置登录或被服务器强制下线");
			try
			{
				session.sock.Close();
				return;
			}
			catch
			{
				return;
			}
		}
		case 16:
			DbSend(IFrame(nSock, g, 0, 6));
			return;
		case 14:
		{
			if (nSock == 0)
			{
				BroadcastToClients(payload);
				return;
			}
			Session session = FindSession(nSock);
			if (session != null && !session.standing)
			{
				MarkMoveExemption(session, payload);
				CaptureMapName(session, payload);
				StoreAbility(session, payload);
				CaptureStandoffSignals(session, payload);
				byte[] array = BoostAbility(payload, session);
				if (array.Length >= 32)
				{
					session.attSpeed = Bin.ReadI16(array, 30);
				}
				CaptureSpeed(session, array);
				ClientSend(session, WrapDown(session, array));
				NotifyMapSpeed(session, array);
			}
			return;
		}
		}
		lock (diagLock)
		{
			diagUnknownDb++;
			if (!diagUnknownDbWin.ContainsKey(ident))
			{
				diagUnknownDbWin[ident] = 0L;
			}
			diagUnknownDbWin[ident]++;
			if (!diagUnknownLogged.Contains(ident))
			{
				diagUnknownLogged.Add(ident);
				Log("[DB未知帧] ident=" + ident + " nSock=" + nSock + " len=" + payload.Length + " ← 首次出现, 已计入[诊断]统计(该帧被丢弃!)");
			}
		}
	}

	private void OnM2Frame(int nSock, int g, int u, int ident, byte[] payload)
	{
		Interlocked.Increment(ref diagM2Frames);
		bool lockTaken = false;
		object obj = default(object);
		try
		{
			Monitor.Enter(obj = diagLock, ref lockTaken);
			if (diagIdentWin.ContainsKey(ident))
			{
				diagIdentWin[ident]++;
			}
			else
			{
				diagIdentWin[ident] = 1L;
			}
		}
		finally
		{
			if (lockTaken)
			{
				Monitor.Exit(obj);
			}
		}
		if (ident == 13 || ident == 15)
		{
			return;
		}
		switch (ident)
		{
		case 11:
		{
			Session session2 = FindSession(nSock);
			if (session2 != null)
			{
				session2.onM2 = true;
				session2.m2g = g;
				session2.m2u = u;
			}
			return;
		}
		case 14:
		{
			if (nSock == 0)
			{
				Interlocked.Increment(ref diagBroadcast);
				if (payload.Length >= 4)
				{
					Session session5 = FindByUserIndex(Bin.ReadI32(payload, 0));
					if (session5 != null)
					{
						CaptureStandoffSignals(session5, payload);
					}
				}
				BroadcastToClients(payload);
				return;
			}
			Session session2 = FindSession(nSock);
			if (session2 != null && !session2.standing && payload.Length >= 6)
			{
				if (Bin.ReadI16(payload, 4) == 50)
				{
					BindRecog(session2, Bin.ReadI32(payload, 0));
				}
				MarkMoveExemption(session2, payload);
				CaptureMapName(session2, payload);
				StoreAbility(session2, payload);
				CaptureStandoffSignals(session2, payload);
				byte[] array2 = BoostAbility(payload, session2);
				if (array2.Length >= 32)
				{
					session2.attSpeed = Bin.ReadI16(array2, 30);
				}
				CaptureSpeed(session2, array2);
				ClientSend(session2, WrapDown(session2, array2));
				NotifySelfSpeedOnLogin(session2, payload);
				MaybeSpeedNotify(session2, payload);
				NotifyMapSpeed(session2, array2);
			}
			return;
		}
		case 19:
		{
			Interlocked.Increment(ref diagScene);
			int num3 = 0;
			List<Session> list = new List<Session>();
			if (g > 0 && g * 2 > payload.Length)
			{
				Log("[I_SCENE] g 与包长不符 g=" + g + " len=" + payload.Length + " nSock=" + nSock);
			}
			for (int i = 0; i < g; i++)
			{
				if (num3 + 2 > payload.Length)
				{
					break;
				}
				int nSock2 = Bin.ReadU16(payload, num3);
				num3 += 2;
				Session session3 = FindSession(nSock2);
				if (session3 != null && !session3.standing)
				{
					list.Add(session3);
				}
			}
			if (g > 0)
			{
				byte[] array = Bin.Slice(payload, num3, payload.Length - num3);
				{
					foreach (Session item in list)
					{
						if (array.Length >= 12)
						{
							int num4 = Bin.ReadI16(array, 4);
							if (num4 == 50)
							{
								BindRecog(item, Bin.ReadI32(array, 0));
							}
							else if (num4 == 52 || num4 == 900)
							{
								CaptureSpeed(item, array);
							}
							CaptureStandoffSignals(item, array);
						}
						MarkMoveExemption(item, array);
						CaptureMapName(item, array);
						ClientSend(item, WrapDown(item, array));
						NotifySelfSpeedOnLogin(item, array);
						MaybeSpeedNotify(item, array);
						NotifyMapSpeed(item, array);
					}
					return;
				}
			}
			if (nSock != 0)
			{
				Session session4 = FindSession(nSock);
				if (session4 != null && !session4.standing)
				{
					ClientSend(session4, WrapDown(session4, payload));
				}
			}
			else
			{
				BroadcastToClients(payload);
			}
			return;
		}
		case 24:
			Interlocked.Increment(ref diagBroadcast);
			BroadcastToClients(payload);
			return;
		case 18:
		{
			Interlocked.Increment(ref diagBroadcast);
			int num = ((payload.Length >= 4) ? Bin.ReadI32(payload, 0) : 0);
			if (num != 0)
			{
				Session session = FindByUserIndex(num);
				if (session == null && num > 0)
				{
					session = FindSession(num);
				}
				if (session != null)
				{
					CaptureStandoffSignals(session, payload);
					if (session.standing)
					{
						if (payload.Length >= 6)
						{
							int num2 = Bin.ReadI16(payload, 4);
							if (num2 == 4040 || num2 == 10024)
							{
								TerminateStandoff(session, "踢人信封(" + num2 + ")");
							}
						}
						return;
					}
					if (payload.Length >= 6)
					{
						switch (Bin.ReadI16(payload, 4))
						{
						case 4040:
							session.disconnKind = "顶号";
							session.disconnSrc = "M2";
							session.disconnReason = "M2踢人信封 SM_OUTOFCONNECTION_KICKOUT(4040) 被其他用户踢下线";
							break;
						case 10024:
							session.disconnKind = "踢下线";
							session.disconnSrc = "M2";
							session.disconnReason = "M2踢人信封 SM_KICKOUT(10024) 管理员踢下线";
							break;
						}
					}
					ClientSend(session, WrapDown(session, payload));
				}
				else
				{
					Log("[I_SYSMSG 目标不在线] recog=" + num + " len=" + payload.Length + ", 丢弃(不广播)");
				}
			}
			else
			{
				BroadcastToClients(payload);
			}
			return;
		}
		}
		bool lockTaken2 = false;
		try
		{
			Monitor.Enter(obj = diagLock, ref lockTaken2);
			diagUnknownM2++;
			if (!diagUnknownM2Win.ContainsKey(ident))
			{
				diagUnknownM2Win[ident] = 0L;
			}
			diagUnknownM2Win[ident]++;
			if (!diagUnknownLogged.Contains(ident))
			{
				diagUnknownLogged.Add(ident);
				Log("[M2未知帧] ident=" + ident + " nSock=" + nSock + " g=" + g + " u=" + u + " len=" + payload.Length + " ← 首次出现, 已计入[诊断]统计(该帧被丢弃!)");
			}
		}
		finally
		{
			if (lockTaken2)
			{
				Monitor.Exit(obj);
			}
		}
	}

	private void DbHeartbeat()
	{
		while (running)
		{
			Thread.Sleep(10000);
			DbSend(IFrame(cfg.GatePort, 0, 0, 3));
		}
	}

	private void M2Heartbeat()
	{
		while (running)
		{
			Thread.Sleep(5000);
			M2Send(IFrame(0, 0, 0, 3));
		}
	}

	private void DiagLoop()
	{
		object obj = default(object);
		while (running)
		{
			Thread.Sleep(15000);
			if (!running)
			{
				break;
			}
			try
			{
				long num = Interlocked.Exchange(ref diagM2Frames, 0L);
				long num2 = Interlocked.Exchange(ref diagBroadcast, 0L);
				long num3 = Interlocked.Exchange(ref diagScene, 0L);
				string text = "";
				bool lockTaken = false;
				long num5;
				long num6;
				try
				{
					Monitor.Enter(obj = diagLock, ref lockTaken);
					if (diagIdentWin.Count > 0)
					{
						List<KeyValuePair<int, long>> list = new List<KeyValuePair<int, long>>(diagIdentWin);
						list.Sort((KeyValuePair<int, long> a, KeyValuePair<int, long> b) => b.Value.CompareTo(a.Value));
						List<string> list2 = new List<string>();
						for (int num4 = 0; num4 < list.Count && num4 < 6; num4++)
						{
							list2.Add(list[num4].Key + "×" + list[num4].Value);
						}
						text = " 构成[" + string.Join(",", list2.ToArray()) + "]";
						diagIdentWin.Clear();
					}
					num5 = diagUnknownM2;
					diagUnknownM2 = 0L;
					num6 = diagUnknownDb;
					diagUnknownDb = 0L;
					if (diagUnknownM2Win.Count > 0)
					{
						List<string> list3 = new List<string>();
						foreach (KeyValuePair<int, long> item in diagUnknownM2Win)
						{
							list3.Add(item.Key + "×" + item.Value);
						}
						text = text + " 未知(ident: " + string.Join(",", list3.ToArray()) + ")";
						diagUnknownM2Win.Clear();
					}
					diagUnknownDbWin.Clear();
				}
				finally
				{
					if (lockTaken)
					{
						Monitor.Exit(obj);
					}
				}
				long num7 = Interlocked.Exchange(ref diagSpdTurnHit, 0L);
				long num8 = Interlocked.Exchange(ref diagSpdTurnMiss, 0L);
				long num9 = Interlocked.Exchange(ref diagSpdMissRecog, 0L);
				long num10 = Interlocked.Exchange(ref diagSpdMissBind, 0L);
				long num11 = Interlocked.Exchange(ref diagSpdMissSpeed, 0L);
				long num12 = Interlocked.Exchange(ref diagSpdLoginSent, 0L);
				string text2 = ((num7 > 0 || num8 > 0 || num9 > 0 || num10 > 0 || num11 > 0 || num12 > 0) ? (" 速度: 命中=" + num7 + " 未命中=" + num8 + "[RECOG=" + num9 + "/未绑定=" + num10 + "/无速度=" + num11 + "] 登入补发=" + num12) : "");
				string text3 = "";
				bool lockTaken2 = false;
				try
				{
					Monitor.Enter(obj = sessMutex, ref lockTaken2);
					foreach (Session value in sessions.Values)
					{
						long num13 = Interlocked.Exchange(ref value.diagSent, 0L);
						long num14 = Interlocked.Exchange(ref value.diagMoveUp, 0L);
						int num15 = 0;
						try
						{
							num15 = value.outQ.Count;
						}
						catch
						{
						}
						object obj3 = text3;
						text3 = string.Concat(obj3, " | ", value.nSock, value.onM2 ? "(游)" : "(登)", " 下行=", num13, "帧 上行移动=", num14, " 积压=", num15);
					}
				}
				finally
				{
					if (lockTaken2)
					{
						Monitor.Exit(obj);
					}
				}
				Log("[诊断] 15s: M2帧=" + num + " 广播=" + num2 + " 场景=" + num3 + " 未知M2=" + num5 + text + " 未知DB=" + num6 + text2 + text3);
			}
			catch
			{
			}
		}
	}
}
