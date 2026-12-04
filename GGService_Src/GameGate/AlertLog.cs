using System;
using System.IO;
using System.Text;

namespace GameGate;

public static class AlertLog
{
	private static object alLock = new object();

	public static void Write(string type, string msg)
	{
		try
		{
			string text = string.Format("[{0}] [{1}] {2}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), type, msg);
			string path = Path.Combine(Util.AppDir(), "warn.log");
			lock (alLock)
			{
				LogFiles.RotateIfNeeded(path);
				File.AppendAllText(path, text + "\r\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			}
		}
		catch
		{
		}
	}
}
