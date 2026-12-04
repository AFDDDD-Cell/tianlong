using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;

namespace GameGate;

public class Session
{
	public int nSock;

	public Socket sock;

	public string ip;

	public int port;

	public string peer;

	public int sessionId = 0;

	public bool onM2 = false;

	public int m2g = 0;

	public int m2u = 0;

	public bool opened = false;

	public int dlIndex = 1;

	public List<byte> rbuf = new List<byte>();

	public object sendLock = new object();

	public BlockingCollection<byte[]> outQ = new BlockingCollection<byte[]>(4096);

	public Dictionary<string, long> lastAction = new Dictionary<string, long>();

	public Dictionary<int, long> lastSkillAction = new Dictionary<int, long>();

	public Dictionary<string, bool> lastIvBelow = new Dictionary<string, bool>();

	public List<long> violationTimes = new List<long>();

	public int violationTotal = 0;

	public string charName = "";

	public bool atCharSelect = false;

	public bool exitRequested = false;

	public string exitWhy = "";

	public bool softClosed = false;

	public bool exitToLogin = false;

	public string lastDownMsg = "";

	public long lastDownMsgMs = 0L;

	public int attSpeed = 0;

	public bool isTiger = false;

	public uint tigerKeyOffset = 0u;

	public bool diagLogged = false;

	public bool mapChanged = false;

	public double teleportGraceUntil = 0.0;

	public int teleportStreak = 0;

	public double lastTeleportStreakSec = 0.0;

	public List<MovePoint> moveHistory = new List<MovePoint>();

	public Queue<byte[]> paceQ = new Queue<byte[]>();

	public object paceLock = new object();

	public long lastPacedMoveMs = 0L;

	public int paceDrops = 0;

	public double dupAcc = 0.0;

	public object dupLock = new object();

	public List<object[]> dupPending = new List<object[]>();

	public long lastDupSentMs = 0L;

	public long lastAttackArrivalMs = 0L;

	public int walkStepMs = 0;

	public int recogId = 0;

	public int spdQuick = 0;

	public int spdMf = 0;

	public int spdMsf = 0;

	public int spdAsf = 0;

	public string mapName = "";

	public bool spdSent = false;

	public int spdSentQuick = 0;

	public int spdSentMf = 0;

	public int spdSentMsf = 0;

	public int spdSentAsf = 0;

	public int finalAtkMs = 0;

	public int finalCastMs = 0;

	public int rawQuick = 0;

	public int rawMf = 0;

	public int rawMsf = 0;

	public int rawAsf = 0;

	public int moveOverStreak = 0;

	public double lastMoveOverSec = 0.0;

	public List<long> attackTimes = new List<long>();

	public long lastRecvMs = 0L;

	public int lastDataIndex = -1;

	public long rateSecStart = 0L;

	public int ratePkts = 0;

	public long rateBytes = 0L;

	public long lastNpc = 0L;

	public long lastMerchantDlg = 0L;

	public long lastQueryBag = 0L;

	public long lastPileUp = 0L;

	public long lastNewMail = 0L;

	public long halfStartMs = 0L;

	public double suspicion = 0.0;

	public long lastSuspicionDecayMs = 0L;

	public long diagSent = 0L;

	public long diagMoveUp = 0L;

	public List<long> skillDropTimes = new List<long>();

	public List<long> attackBurstTimes = new List<long>();

	public bool measureAttack = false;

	public bool measureCast = false;

	public List<long> measureIntervals = new List<long>();

	public long measureLastTs = 0L;

	public long measureStartTs = 0L;

	public long measureStopTs = 0L;

	public int measureHits = 0;

	public Dictionary<string, long> collectLast = new Dictionary<string, long>();

	public string lastViolStr = "";

	public bool standing = false;

	public bool noStandoff = false;

	public bool inSafeZone = false;

	public int level = 0;

	public long connStartMs = 0L;

	public long onlineStartMs = 0L;

	public string disconnKind = "";

	public string disconnSrc = "";

	public string disconnReason = "";

	public List<object[]> capRing = new List<object[]>();

	public object capRingLock = new object();

	public StringBuilder snapSb = null;

	public string snapReason = "";

	public int snapTailLeft = 0;

	public bool snapHasBack = false;

	public Session(int ns, Socket s, string ipAddr, int p)
	{
		nSock = ns;
		sock = s;
		ip = ipAddr;
		port = p;
		peer = ipAddr + ":" + p;
		lastAction["attack"] = 0L;
		lastAction["skill"] = 0L;
		lastAction["walk"] = 0L;
		lastAction["cast"] = 0L;
		lastAction["cure"] = 0L;
		lastAction["buy"] = 0L;
		lastAction["trade"] = 0L;
		lastAction["chat"] = 0L;
	}
}
