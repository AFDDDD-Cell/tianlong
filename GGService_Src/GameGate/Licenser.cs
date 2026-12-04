using System.Text;

namespace GameGate;

public static class Licenser
{
	public static bool Verify(out string error)
	{
		StringBuilder stringBuilder = new StringBuilder(512);
		byte[] array = new byte[8];
		if (NativeApi.VG_Verify(Util.AppDir(), stringBuilder, stringBuilder.Capacity, array, array.Length) != 0)
		{
			NativeApi.SessionToken = array;
			error = "";
			return true;
		}
		NativeApi.SessionToken = null;
		error = stringBuilder.ToString();
		if (string.IsNullOrEmpty(error))
		{
			error = "验证失败";
		}
		return false;
	}
}
