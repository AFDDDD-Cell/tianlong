using System;
using System.Security.Cryptography;
using System.Text;

#if UNLOCKED

namespace GameGate;

/// <summary>
/// 解锁版用的托管实现。只在 /define:UNLOCKED 时参与编译。
///
/// 为什么需要它：gg.dll 里 VG_DetectInterval 是整个加速检测的“检速线”来源。
/// 用假 token 调它只会返回 0，而 Gate.CheckPacket 里是
///
///     int num5 = DetectIntervalForSession(sess, bucket);
///     if (num5 > 0) { ... 比对动作间隔 ... }
///
/// 也就是一旦返回 0，整段检测被跳过——网关看起来在跑，实际什么都不查。
/// 所以这里按配置把检速线复算出来，语义与爆发线.txt 的说明一致：
///
///     最终攻速 800ms  →  检速线 = 800 × 75% = 600ms  →  爆发线 = 600 × 90% = 540ms
///
/// 其中 75% 就是 MirGate.ini 的 DetectRatioPercent，90% 由 Gate.CheckPacket 自己算
/// （num5 * 9 / 10），不需要在这里处理。
/// </summary>
public static class UnlockMath
{
	private static byte[] cachedToken;

	/// <summary>
	/// 本机推导的 8 字节会话 token。gg.dll 原来由 VG_Verify 下发，这里用机器名派生，
	/// 同一台机器每次启动都一致，换机器会变。
	/// </summary>
	public static byte[] SessionToken()
	{
		if (cachedToken != null) return cachedToken;

		string seed = "GameGate/" + Environment.MachineName + "/" + Environment.UserName;
		byte[] hash;
		using (SHA256 sha = SHA256.Create())
		{
			hash = sha.ComputeHash(Encoding.UTF8.GetBytes(seed));
		}
		byte[] tok = new byte[8];
		Array.Copy(hash, 0, tok, 0, 8);
		cachedToken = tok;
		return tok;
	}

	/// <summary>
	/// 复算某个动作桶的检速线（毫秒下限）。
	/// 返回 0 表示该桶不做间隔限制。
	/// </summary>
	public static int DetectInterval(
		int attackMs,
		int castMs,
		double cureInterval,
		double shopTime,
		double tradeInterval,
		double chatInterval,
		double skillInterval,
		double detectFactor,
		string bucket,
		int detectRatioPercent)
	{
		double baseMs;
		switch ((bucket ?? string.Empty).Trim().ToLowerInvariant())
		{
			case "attack":
				baseMs = attackMs;
				break;
			case "cast":
				baseMs = castMs;
				break;
			case "cure":
				baseMs = cureInterval;
				break;
			case "trade":
				baseMs = tradeInterval;
				break;
			case "chat":
				baseMs = chatInterval;
				break;
			case "skill":
				baseMs = skillInterval;
				break;
			case "buy":
				baseMs = shopTime;
				break;
			default:
				// walk / npc / 未知桶：不设间隔下限。
				// 走路走的是 CheckMoveSpeed（格/秒）+ MovePaceMinMs + walkStepMs 那一路，
				// 不靠这个函数。
				return 0;
		}

		if (baseMs <= 0.0) return 0;

		double ratio = (detectRatioPercent > 0) ? (detectRatioPercent / 100.0) : 0.75;
		if (detectFactor > 0.0) ratio *= detectFactor;

		double v = baseMs * ratio;
		if (v < 1.0) v = 1.0;
		if (v > 60000.0) v = 60000.0;
		return (int)Math.Round(v);
	}
}

#endif
