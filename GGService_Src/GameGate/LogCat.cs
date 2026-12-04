using System;

namespace GameGate;

public static class LogCat
{
	public const int ViolDetect = 0;

	public const int Punish = 1;

	public const int Disconn = 2;

	public const int PlayerIn = 3;

	public const int ServerConn = 4;

	public const int Guard = 5;

	public const int Diag = 6;

	public const int Capture = 7;

	public const int Warn = 8;

	public const int Other = 9;

	public const int COUNT = 10;

	public const string ROOT = "日志";

	public static readonly string[] Ids = new string[10] { "ViolDetect", "Punish", "Disconn", "PlayerIn", "ServerConn", "Guard", "Diag", "Capture", "Warn", "Other" };

	public static readonly string[] Names = new string[10] { "违规检测(丢包/加速/瞬移/复制)", "处罚封禁(踢下线/封IP/封角色)", "连接断开(掉线/顶号/站街终结)", "玩家进出(进游戏/小退/退出)", "服务器连接(DB/M2/监听/启停)", "拦截防护(拒绝/CC/超限/异常)", "协议诊断(未知帧/诊断汇报)", "抓包取证(全量抓包/玩家截取)", "严重告警(弹窗+warn.log)", "其它(启动/名单/配置/清理)" };

	public static readonly string[] Folders = new string[10] { "01_违规检测", "02_处罚封禁", "03_连接断开", "04_玩家进出", "05_服务器连接", "06_拦截防护", "07_协议诊断", "08_抓包取证", "09_严重告警", "10_其它" };

	public static readonly bool[] DefShow = new bool[10] { false, true, true, true, true, true, true, true, true, true };

	public static readonly string[][] Keys = new string[10][]
	{
		new string[18]
		{
			"[丢包]", "[速度检测]", "[移动加速]", "[瞬移]", "[爆发]", "[隔空攻击]", "[复制]", "[假630]", "[序列回退/重复]", "[攻击频率]",
			"[塞包]", "[攻击帧超长]", "[超大帧]", "[空body]", "[大小过滤]", "[持久可疑度]", "[技能兜底封]", " 计数="
		},
		new string[9] { "[踢下线]", "[身份封禁]", "封禁]", "解封]", "[自动封]", "[违规快照]", "[异常自动封]", "[异常手动封]", "[异常排除]" },
		new string[4] { "[断开", "客户端断开", "站街角色终结", "DB 关闭会话" },
		new string[6] { "[退出]", "[小退]", "客户端主动退出", "回到登录状态", "角色名:", "[小退残包]" },
		new string[14]
		{
			"DB 已连接", "DB 连接失败", "DB 连接断开", "DB 注册成功", "M2 已连接", "M2 连接失败", "M2 连接断开", "M2 注册成功", "ProcessFrames", "监听端口",
			"监听失败", "网关已停止", "正在启动", "连接 "
		},
		new string[9] { "[连接拒绝]", "[CC攻击]", "[流量超限]", "[包频超限]", "[缓冲超限]", "[半包超时]", "[协议异常]", "内部帧签名错误", "内部帧长度异常" },
		new string[5] { "[诊断]", "[DB未知帧]", "[M2未知帧]", "[I_SCENE]", "[I_SYSMSG" },
		new string[2] { "抓包", "截取玩家封包" },
		new string[1] { "⚠ 告警" },
		new string[0]
	};

	public static int Classify(string msg)
	{
		if (string.IsNullOrEmpty(msg))
		{
			return 9;
		}
		for (int i = 0; i < 10; i++)
		{
			string[] array = Keys[i];
			for (int j = 0; j < array.Length; j++)
			{
				if (array[j].Length > 0 && msg.IndexOf(array[j], StringComparison.Ordinal) >= 0)
				{
					return i;
				}
			}
		}
		return 9;
	}
}
