using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace GameGate;

public class IniFile
{
	private Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public IniFile(string path)
	{
		if (File.Exists(path))
		{
			string text = null;
			byte[] bytes = File.ReadAllBytes(path);
			try
			{
				text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(bytes);
			}
			catch
			{
				text = Util.Gbk().GetString(bytes);
			}
			Parse(text);
		}
	}

	private void Parse(string content)
	{
		string[] array = content.Split('\n');
		string text = "";
		string[] array2 = array;
		foreach (string text2 in array2)
		{
			string text3 = text2.Trim();
			if (text3.Length == 0 || text3[0] == ';' || text3[0] == '#')
			{
				continue;
			}
			if (text3[0] == '[' && text3[text3.Length - 1] == ']')
			{
				text = text3.Substring(1, text3.Length - 2).Trim().ToLower();
				continue;
			}
			int num = text3.IndexOf('=');
			if (num >= 0)
			{
				string text4 = text3.Substring(0, num).Trim();
				string value = text3.Substring(num + 1).Trim();
				map[text + "." + text4.ToLower()] = value;
			}
		}
	}

	public string Get(string key, string def)
	{
		string value;
		return map.TryGetValue("server." + key.ToLower(), out value) ? value : def;
	}

	public int GetInt(string key, int def)
	{
		string text = Get(key, null);
		if (text != null && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		return def;
	}

	public double GetDouble(string key, double def)
	{
		string text = Get(key, null);
		if (text != null && double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		return def;
	}

	public bool GetBool(string key, bool def)
	{
		string text = Get(key, null);
		if (text == null)
		{
			return def;
		}
		text = text.Trim().ToLower();
		int result;
		switch (text)
		{
		default:
			result = ((text == "on") ? 1 : 0);
			break;
		case "1":
		case "true":
		case "yes":
			result = 1;
			break;
		}
		return (byte)result != 0;
	}

	public string GetIn(string section, string key, string def)
	{
		string value;
		return map.TryGetValue(section.ToLower() + "." + key.ToLower(), out value) ? value : def;
	}

	public int GetIntIn(string section, string key, int def)
	{
		string text = GetIn(section, key, null);
		if (text != null && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		return def;
	}

	public double GetDoubleIn(string section, string key, double def)
	{
		string text = GetIn(section, key, null);
		if (text != null && double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		return def;
	}
}
