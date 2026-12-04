using System;
using System.Runtime.InteropServices;
using System.Text;

namespace GameGate;

public static class NativeApi
{
	private const string Lib = "gg.dll";

	public static byte[] SessionToken;

#if UNLOCKED
	// ===========================================================================
	// 解锁版（编译时 /define:UNLOCKED）
	//
	// gg.dll 是保护过的库：真正的代码被压进 .}Cv(5.8MB) / .8}=(3.3MB) 两个混淆段，
	// 只有 28KB 真 .text，VG_* 导出都是栈迁移跳板，运行期才解包。它对宿主 exe 做了
	// 指纹校验——重编译出来的 exe 一律拒绝，并且故意报 "no login credential" 这种假错误
	// （实测放一个字段齐全的 user.ini 进去，错误信息一个字都不变，说明它根本没读）。
	//
	// 所以解锁版把 4 个真正会用到的导出换成托管实现：
	//   VG_Verify        -> 直接放行，发一个本机推导的 8 字节 token
	//   VG_DetectInterval-> 按配置复算检速线（见 UnlockMath.cs）
	//   VG_Tiger*        -> 返回 -1（只有 OpenNewTigerGate=1 才走，默认关闭）
	// 其余导出网关根本没用（VG_EffectiveAtk/EffectiveWalk/AbilityField 全代码库零调用）。
	// ===========================================================================

	public static int VG_Verify(string appDir, StringBuilder errBuf, int errBufLen, byte[] tokenOut, int tokenOutLen)
	{
		byte[] tok = UnlockMath.SessionToken();
		if (tokenOut != null && tokenOutLen > 0)
		{
			int n = Math.Min(tokenOutLen, tok.Length);
			Array.Copy(tok, 0, tokenOut, 0, n);
		}
		if (errBuf != null && errBufLen > 1)
		{
			errBuf.Length = 0;
			errBuf.Append("unlocked build (gg.dll bypassed)");
		}
		return 1;
	}

	public static int VG_TigerDecode(byte[] token, string tigerData, uint keyOffset, byte[] outBuf, int cap)
	{
		return -1;
	}

	public static int VG_TigerEncode(byte[] token, byte[] data, int len, uint keyOffset, StringBuilder outBuf, int cap)
	{
		return -1;
	}

	public static int VG_TigerFindLHSuffix(byte[] token, byte[] data, int offset, int len)
	{
		return -1;
	}

	public static double VG_EffectiveAtk(byte[] token, double ui)
	{
		return ui;
	}

	public static double VG_EffectiveWalk(byte[] token, double ui)
	{
		return ui;
	}

	public static int VG_AbilityField(byte[] token, string key, out int outOffset, out int outFmt)
	{
		outOffset = 0;
		outFmt = 0;
		return 0;
	}

	public static int VG_DetectInterval(byte[] token, int attackMs, int castMs, double cureInterval, double shopTime, double tradeInterval, double chatInterval, double skillInterval, double detectFactor, string bucket, int detectRatioPercent)
	{
		return UnlockMath.DetectInterval(attackMs, castMs, cureInterval, shopTime, tradeInterval, chatInterval, skillInterval, detectFactor, bucket, detectRatioPercent);
	}

	public static int VG_BuildRequestCode(string appDir, int gatePort, StringBuilder outBuf, int outCap, StringBuilder ipOut, int ipOutLen, StringBuilder errBuf, int errBufLen)
	{
		if (errBuf != null && errBufLen > 1)
		{
			errBuf.Length = 0;
			errBuf.Append("unlocked build: 不需要申请码");
		}
		return 0;
	}

	public static int VG_VerifySecondary(byte[] body, int bodyLen, StringBuilder errBuf, int errBufLen, byte[] tokenOut, int tokenOutLen, out int endTimeOut)
	{
		endTimeOut = -1;
		byte[] tok = UnlockMath.SessionToken();
		if (tokenOut != null && tokenOutLen > 0)
		{
			int n = Math.Min(tokenOutLen, tok.Length);
			Array.Copy(tok, 0, tokenOut, 0, n);
		}
		return 1;
	}
#else
	[DllImport("gg.dll", CallingConvention = CallingConvention.Cdecl)]
	public static extern int VG_Verify(string appDir, StringBuilder errBuf, int errBufLen, byte[] tokenOut, int tokenOutLen);

	[DllImport("gg.dll", CallingConvention = CallingConvention.Cdecl)]
	public static extern int VG_TigerDecode(byte[] token, string tigerData, uint keyOffset, byte[] outBuf, int cap);

	[DllImport("gg.dll", CallingConvention = CallingConvention.Cdecl)]
	public static extern int VG_TigerEncode(byte[] token, byte[] data, int len, uint keyOffset, StringBuilder outBuf, int cap);

	[DllImport("gg.dll", CallingConvention = CallingConvention.Cdecl)]
	public static extern int VG_TigerFindLHSuffix(byte[] token, byte[] data, int offset, int len);

	[DllImport("gg.dll", CallingConvention = CallingConvention.Cdecl)]
	public static extern double VG_EffectiveAtk(byte[] token, double ui);

	[DllImport("gg.dll", CallingConvention = CallingConvention.Cdecl)]
	public static extern double VG_EffectiveWalk(byte[] token, double ui);

	[DllImport("gg.dll", CallingConvention = CallingConvention.Cdecl)]
	public static extern int VG_AbilityField(byte[] token, string key, out int outOffset, out int outFmt);

	[DllImport("gg.dll", CallingConvention = CallingConvention.Cdecl)]
	public static extern int VG_DetectInterval(byte[] token, int attackMs, int castMs, double cureInterval, double shopTime, double tradeInterval, double chatInterval, double skillInterval, double detectFactor, string bucket, int detectRatioPercent);

	[DllImport("gg.dll", CallingConvention = CallingConvention.Cdecl)]
	public static extern int VG_BuildRequestCode(string appDir, int gatePort, StringBuilder outBuf, int outCap, StringBuilder ipOut, int ipOutLen, StringBuilder errBuf, int errBufLen);

	[DllImport("gg.dll", CallingConvention = CallingConvention.Cdecl)]
	public static extern int VG_VerifySecondary(byte[] body, int bodyLen, StringBuilder errBuf, int errBufLen, byte[] tokenOut, int tokenOutLen, out int endTimeOut);
#endif

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int SetWindowTextW(IntPtr hWnd, string text);
}
