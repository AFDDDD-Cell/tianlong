using System;
using System.Text;

namespace GameGate;

public static class TigerCodec
{
	public const byte CMD_HEARTBEAT = 29;

	public static byte[] Decode(string tigerData, uint keyOffset)
	{
		byte[] array = new byte[tigerData.Length + 4];
		int num = NativeApi.VG_TigerDecode(NativeApi.SessionToken, tigerData, keyOffset, array, array.Length);
		if (num < 0)
		{
			throw new FormatException("Tiger decode failed (code " + num + ")");
		}
		byte[] array2 = new byte[num];
		Array.Copy(array, 0, array2, 0, num);
		return array2;
	}

	public static string Encode(byte[] data, uint keyOffset)
	{
		int num = data.Length * 2 + 8;
		StringBuilder stringBuilder = new StringBuilder(num);
		int num2 = NativeApi.VG_TigerEncode(NativeApi.SessionToken, data, data.Length, keyOffset, stringBuilder, num);
		if (num2 < 0)
		{
			throw new FormatException("Tiger encode failed (code " + num2 + ")");
		}
		return stringBuilder.ToString();
	}

	public static int FindLHSuffix(byte[] data, int offset, int len)
	{
		return NativeApi.VG_TigerFindLHSuffix(NativeApi.SessionToken, data, offset, len);
	}
}
