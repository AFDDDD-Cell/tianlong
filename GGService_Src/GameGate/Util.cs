using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace GameGate;

public static class Util
{
	private static Encoding gbk;

	public static Encoding Gbk()
	{
		if (gbk == null)
		{
			try
			{
				gbk = Encoding.GetEncoding(936);
			}
			catch
			{
				gbk = Encoding.UTF8;
			}
		}
		return gbk;
	}

	public static string AppDir()
	{
		return AppDomain.CurrentDomain.BaseDirectory;
	}

	public static double ParseMult(string s, double def)
	{
		if (!double.TryParse(s.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
		{
			return def;
		}
		return Math.Max(0.1, Math.Min(result, 50.0));
	}

	public static string FormatMult(double v)
	{
		if (Math.Abs(v - Math.Round(v)) < 0.0001)
		{
			return ((int)Math.Round(v)).ToString();
		}
		string text = v.ToString("0.00", CultureInfo.InvariantCulture);
		return text.TrimEnd('0').TrimEnd('.');
	}

	public static int ParseInt(string s, int def)
	{
		if (!int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return def;
		}
		return result;
	}

	public static double ParseDouble(string s, double def)
	{
		if (!double.TryParse(s.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
		{
			return def;
		}
		return result;
	}

	public static int ClampMaxAtt(string s)
	{
		int num = ParseInt(s, 55);
		if (num < 0)
		{
			num = 0;
		}
		if (num > 55)
		{
			num = 55;
		}
		return num;
	}

	public static Image LoadImage(string name)
	{
		try
		{
			Assembly executingAssembly = Assembly.GetExecutingAssembly();
			using Stream stream = executingAssembly.GetManifestResourceStream(name);
			if (stream != null)
			{
				using (Image original = Image.FromStream(stream))
				{
					return new Bitmap(original);
				}
			}
		}
		catch
		{
		}
		string text = Path.Combine(AppDir(), name);
		if (File.Exists(text))
		{
			try
			{
				return Image.FromFile(text);
			}
			catch
			{
			}
		}
		return null;
	}
}
