using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace GameGate;

public static class Program
{
	[STAThread]
	private static void Main()
	{
		Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
		Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
		{
			try
			{
				File.WriteAllText(Path.Combine(Util.AppDir(), "error.log"), e.Exception.ToString());
			}
			catch
			{
			}
		};
		AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
		{
			try
			{
				File.WriteAllText(Path.Combine(Util.AppDir(), "error.log"), (e.ExceptionObject == null) ? "null" : e.ExceptionObject.ToString());
			}
			catch
			{
			}
		};
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		if (!Licenser.Verify(out var error))
		{
			if (!AuthGate.Run(error, out var endTime))
			{
				return;
			}
			AuthGate.InstallExpireTimer(endTime);
		}
		Application.Run(new MainForm());
	}
}
