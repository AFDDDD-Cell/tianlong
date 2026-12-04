using System.IO;

namespace GameGate;

public static class LogFiles
{
	private const long MaxBytes = 10485760L;

	public static void RotateIfNeeded(string path)
	{
		try
		{
			FileInfo fileInfo = new FileInfo(path);
			if (fileInfo.Exists && fileInfo.Length > 10485760)
			{
				string text = path + ".3";
				if (File.Exists(text))
				{
					File.Delete(text);
				}
				if (File.Exists(path + ".2"))
				{
					File.Move(path + ".2", text);
				}
				if (File.Exists(path + ".1"))
				{
					File.Move(path + ".1", path + ".2");
				}
				File.Move(path, path + ".1");
			}
		}
		catch
		{
		}
	}
}
