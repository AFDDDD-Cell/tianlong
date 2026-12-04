using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace GameGate;

public static class AuthGate
{
	public const int WaitSeconds = 300;

	public const int ConnReadMs = 3000;

	public const int MaxBodyBytes = 1024;

	private const int HeaderMax = 2048;

	private const int MaxConns = 50;

	private static volatile string statusText = "";

	private static volatile string requestCode = "";

	private static volatile string requestIp = "";

	private static volatile string requestErr = "";

	private static volatile bool codeReady;

	private static volatile bool authorized;

	private static ManualResetEvent released = new ManualResetEvent(initialState: false);

	private static volatile bool cancelRequested;

	private static System.Windows.Forms.Timer expireTimer;

	private static DateTime expireAt = DateTime.MinValue;

	private static int expireSeconds = -1;

	public static string StatusText => statusText;

	public static bool Authorized => authorized;

	public static bool CodeReady => codeReady;

	public static string RequestCode => requestCode;

	public static string RequestIp => requestIp;

	public static string RequestErr => requestErr;

	public static void RequestCancel()
	{
		cancelRequested = true;
	}

	public static bool Run(string firstError, out int endTime)
	{
		endTime = -1;
		int port = 7100;
		try
		{
			GateConfig gateConfig = new GateConfig(Path.Combine(Util.AppDir(), "MirGate.ini"));
			gateConfig.Load();
			if (gateConfig.GatePort > 0 && gateConfig.GatePort < 65536)
			{
				port = gateConfig.GatePort;
			}
		}
		catch
		{
		}
		requestCode = "";
		requestIp = "";
		requestErr = "";
		codeReady = false;
		Thread thread = new Thread((ThreadStart)delegate
		{
			try
			{
				StringBuilder stringBuilder = new StringBuilder(4096);
				StringBuilder stringBuilder2 = new StringBuilder(64);
				StringBuilder stringBuilder3 = new StringBuilder(256);
				int num = NativeApi.VG_BuildRequestCode(Util.AppDir(), port, stringBuilder, stringBuilder.Capacity, stringBuilder2, stringBuilder2.Capacity, stringBuilder3, stringBuilder3.Capacity);
				if (num > 0)
				{
					requestCode = stringBuilder.ToString();
					requestIp = stringBuilder2.ToString();
				}
				else
				{
					requestErr = ((stringBuilder3.Length > 0) ? stringBuilder3.ToString() : "生成申请码失败");
				}
			}
			catch (Exception ex)
			{
				requestErr = "生成申请码异常: " + ex.Message;
			}
			finally
			{
				codeReady = true;
			}
		});
		thread.IsBackground = true;
		thread.Start();
		authorized = false;
		cancelRequested = false;
		statusText = "正在生成申请码…";
		released.Reset();
		AuthWaitForm authWaitForm = new AuthWaitForm(port, firstError, 300);
		Thread thread2 = new Thread((ThreadStart)delegate
		{
			try
			{
				ListenLoop(port);
			}
			catch (Exception ex)
			{
				statusText = "监听 " + port + " 端口失败: " + ex.Message;
				try
				{
					released.Set();
				}
				catch
				{
				}
			}
		});
		thread2.IsBackground = true;
		thread2.Start();
		authWaitForm.ShowDialog();
		try
		{
			released.WaitOne(5000);
		}
		catch
		{
		}
		try
		{
			thread2.Join(1000);
		}
		catch
		{
		}
		if (!authorized)
		{
			return false;
		}
		endTime = expireSeconds;
		return true;
	}

	private static void ListenLoop(int port)
	{
		Socket socket = null;
		try
		{
			socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
			socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, optionValue: true);
			socket.Bind(new IPEndPoint(IPAddress.Any, port));
			socket.Listen(8);
		}
		catch (Exception ex)
		{
			statusText = "无法监听 " + port + " 端口（可能被别的程序占用）: " + ex.Message;
			if (socket != null)
			{
				try
				{
					socket.Close();
				}
				catch
				{
				}
			}
			released.Set();
			return;
		}
		statusText = "等待管理员下发授权数据…";
		DateTime dateTime = DateTime.Now.AddSeconds(300.0);
		int num = 0;
		try
		{
			while (!authorized && !cancelRequested && num < 50 && DateTime.Now < dateTime)
			{
				try
				{
					if (!socket.Poll(200000, SelectMode.SelectRead))
					{
						continue;
					}
					Socket socket2 = socket.Accept();
					num++;
					string text = "?";
					try
					{
						text = socket2.RemoteEndPoint.ToString();
					}
					catch
					{
					}
					try
					{
						socket2.ReceiveTimeout = 3000;
						socket2.SendTimeout = 3000;
						if (TryReadHttpPost(socket2, out var body, out var why))
						{
							statusText = "收到 " + text + " 的授权数据(" + body.Length + " 字节)，正在校验…";
							byte[] array = new byte[8];
							StringBuilder stringBuilder = new StringBuilder(256);
							if (NativeApi.VG_VerifySecondary(body, body.Length, stringBuilder, stringBuilder.Capacity, array, array.Length, out var endTimeOut) != 0)
							{
								NativeApi.SessionToken = array;
								expireSeconds = endTimeOut;
								statusText = "授权成功";
								authorized = true;
							}
							else
							{
								statusText = "丢弃 " + text + " 的授权数据(" + ((stringBuilder.Length > 0) ? stringBuilder.ToString() : "未知原因") + ")，继续等待…";
							}
						}
						else
						{
							statusText = "丢弃 " + text + " 的无效数据(" + why + ")，继续等待…";
						}
					}
					catch (Exception ex)
					{
						statusText = "读取 " + text + " 的数据异常(" + ex.Message + ")，继续等待…";
					}
					finally
					{
						try
						{
							socket2.Close();
						}
						catch
						{
						}
					}
				}
				catch (Exception ex)
				{
					statusText = "监听异常(" + ex.Message + ")，继续等待…";
					Thread.Sleep(200);
				}
			}
		}
		finally
		{
			if (socket != null)
			{
				try
				{
					socket.Close();
				}
				catch
				{
				}
			}
			released.Set();
		}
	}

	private static bool TryReadHttpPost(Socket cli, out byte[] body, out string why)
	{
		body = null;
		why = "";
		byte[] array = new byte[3080];
		int num = 0;
		int num2 = -1;
		DateTime now = DateTime.Now;
		while (true)
		{
			bool flag = true;
			num2 = IndexOfCrlfCrlf(array, num);
			if (num2 >= 0)
			{
				break;
			}
			if (num >= 2048)
			{
				why = "请求头过长";
				return false;
			}
			if (ElapsedMs(now) > 3000.0)
			{
				why = "读请求头超时";
				return false;
			}
			int num3;
			try
			{
				num3 = cli.Receive(array, num, array.Length - num, SocketFlags.None);
			}
			catch
			{
				why = "读请求头失败/超时";
				return false;
			}
			if (num3 <= 0)
			{
				why = "连接已关闭";
				return false;
			}
			num += num3;
		}
		if (!IsPostRootRequestLine(array, num2))
		{
			why = "请求行不是 POST / HTTP/1.1";
			return false;
		}
		int num4 = ParseContentLength(array, num2);
		int num5 = num2 + 4;
		if (num4 > 1024)
		{
			why = "body 超长(" + num4 + ")";
			return false;
		}
		int num6 = num - num5;
		if (num6 < 0)
		{
			num6 = 0;
		}
		if (num4 >= 0)
		{
			while (num6 < num4)
			{
				if (ElapsedMs(now) > 3000.0)
				{
					why = "读 body 超时";
					return false;
				}
				int num3;
				try
				{
					num3 = cli.Receive(array, num, array.Length - num, SocketFlags.None);
				}
				catch
				{
					why = "读 body 失败/超时";
					return false;
				}
				if (num3 <= 0)
				{
					break;
				}
				num += num3;
				num6 = num - num5;
				if (num6 < 0)
				{
					num6 = 0;
				}
			}
			if (num6 < num4)
			{
				why = "body 不完整(" + num6 + "/" + num4 + ")";
				return false;
			}
			body = new byte[num4];
			if (num4 > 0)
			{
				Array.Copy(array, num5, body, 0, num4);
			}
			return true;
		}
		while (num6 < 1024 && ElapsedMs(now) <= 3000.0)
		{
			int num3;
			try
			{
				num3 = cli.Receive(array, num, array.Length - num, SocketFlags.None);
			}
			catch
			{
				break;
			}
			if (num3 <= 0)
			{
				break;
			}
			num += num3;
			num6 = num - num5;
		}
		if (num6 <= 0)
		{
			why = "body 为空";
			return false;
		}
		if (num6 > 1024)
		{
			num6 = 1024;
		}
		body = new byte[num6];
		Array.Copy(array, num5, body, 0, num6);
		return true;
	}

	private static double ElapsedMs(DateTime t0)
	{
		return (DateTime.Now - t0).TotalMilliseconds;
	}

	private static int IndexOfCrlfCrlf(byte[] buf, int len)
	{
		for (int i = 0; i + 3 < len; i++)
		{
			if (buf[i] == 13 && buf[i + 1] == 10 && buf[i + 2] == 13 && buf[i + 3] == 10)
			{
				return i;
			}
		}
		return -1;
	}

	private static bool IsPostRootRequestLine(byte[] buf, int headerEnd)
	{
		int i;
		for (i = 0; i + 1 < headerEnd && (buf[i] != 13 || buf[i + 1] != 10); i++)
		{
		}
		string text = Encoding.ASCII.GetString(buf, 0, i);
		return text.Equals("POST / HTTP/1.1", StringComparison.OrdinalIgnoreCase);
	}

	private static int ParseContentLength(byte[] buf, int headerEnd)
	{
		string text = Encoding.ASCII.GetString(buf, 0, headerEnd);
		string[] array = text.Split('\n');
		for (int i = 1; i < array.Length; i++)
		{
			string text2 = array[i].Replace("\r", "").Trim();
			int num = text2.IndexOf(':');
			if (num > 0 && text2.Substring(0, num).Trim().Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
			{
				if (int.TryParse(text2.Substring(num + 1).Trim(), out var result) && result >= 0)
				{
					return result;
				}
				return -1;
			}
		}
		return -1;
	}

	public static void InstallExpireTimer(int endTime)
	{
		if (endTime <= 0)
		{
			return;
		}
		if (endTime > 315360000)
		{
			endTime = 315360000;
		}
		expireAt = DateTime.Now.AddSeconds(endTime);
		expireTimer = new System.Windows.Forms.Timer();
		expireTimer.Interval = 1000;
		expireTimer.Tick += delegate
		{
			if (DateTime.Now < expireAt)
			{
				return;
			}
			try
			{
				expireTimer.Stop();
			}
			catch
			{
			}
			try
			{
				Environment.Exit(0);
			}
			catch
			{
			}
		};
		expireTimer.Start();
	}
}
