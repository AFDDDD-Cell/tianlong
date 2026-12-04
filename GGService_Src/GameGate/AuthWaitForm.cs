using System;
using System.Drawing;
using System.Windows.Forms;

namespace GameGate;

internal class AuthWaitForm : Form
{
	private readonly Label statusLbl;

	private readonly Label copyLbl;

	private readonly Label infoLbl;

	private readonly TextBox codeBox;

	private readonly Button btnCopy;

	private readonly int port;

	private readonly string firstError;

	private readonly DateTime deadline;

	private bool codeApplied;

	public AuthWaitForm(int port, string firstError, int waitSeconds)
	{
		AuthWaitForm authWaitForm = this;
		this.port = port;
		this.firstError = firstError;
		deadline = DateTime.Now.AddSeconds(waitSeconds);
		Text = "战神引擎 - 二级授权";
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.StartPosition = FormStartPosition.CenterScreen;
		base.ClientSize = new Size(600, 384);
		Font = new Font("宋体", 9f);
		Label label = new Label();
		label.SetBounds(12, 10, 576, 34);
		label.Font = new Font("宋体", 9f);
		label.Text = "一级验证服务器连接失败，已切换到二级授权。\r\n请把下面的申请码复制后发给管理员，管理员下发授权后本窗口会自动关闭。";
		base.Controls.Add(label);
		infoLbl = new Label();
		infoLbl.SetBounds(12, 48, 576, 20);
		infoLbl.ForeColor = Color.Gray;
		infoLbl.Text = "正在生成申请码，请稍候…（正在探测本机公网 IP）";
		base.Controls.Add(infoLbl);
		codeBox = new TextBox();
		codeBox.SetBounds(12, 72, 576, 230);
		codeBox.Multiline = true;
		codeBox.ReadOnly = true;
		codeBox.WordWrap = true;
		codeBox.ScrollBars = ScrollBars.Vertical;
		codeBox.Font = new Font("Consolas", 9f);
		codeBox.Text = "";
		codeBox.BackColor = Color.White;
		base.Controls.Add(codeBox);
		btnCopy = new Button();
		btnCopy.Text = "复制申请码";
		btnCopy.SetBounds(12, 312, 110, 28);
		btnCopy.Font = new Font("宋体", 9f);
		btnCopy.Enabled = false;
		base.Controls.Add(btnCopy);
		statusLbl = new Label();
		statusLbl.SetBounds(132, 312, 456, 20);
		statusLbl.Text = "";
		base.Controls.Add(statusLbl);
		copyLbl = new Label();
		copyLbl.SetBounds(12, 342, 576, 18);
		copyLbl.ForeColor = Color.Gray;
		copyLbl.Font = new Font("宋体", 8.5f);
		copyLbl.Text = "注: 等待超时、或关闭本窗口，程序将直接退出。";
		base.Controls.Add(copyLbl);
		Button button = btnCopy;
		EventHandler value = delegate
		{
			try
			{
				if (codeBox.Text.Length == 0)
				{
					MessageBox.Show(this, "没有可复制的申请码", "提示");
				}
				else
				{
					Clipboard.SetText(codeBox.Text);
					copyLbl.ForeColor = Color.Green;
					copyLbl.Text = "申请码已复制到剪贴板，请发给管理员。";
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show(this, "复制失败: " + ex.Message, "错误");
			}
		};
		button.Click += value;
		Timer tick = new Timer();
		tick.Interval = 250;
		tick.Tick += delegate
		{
			if (!authWaitForm.codeApplied && AuthGate.CodeReady)
			{
				authWaitForm.codeApplied = true;
				string requestCode = AuthGate.RequestCode;
				string requestErr = AuthGate.RequestErr;
				string requestIp = AuthGate.RequestIp;
				if (requestCode != null && requestCode.Length > 0)
				{
					authWaitForm.codeBox.Text = requestCode;
					authWaitForm.btnCopy.Enabled = true;
					authWaitForm.infoLbl.ForeColor = Color.Black;
					authWaitForm.infoLbl.Text = "本机(公网): " + requestIp + ":" + port + "     一级失败原因: " + ((firstError == null) ? "" : firstError);
				}
				else
				{
					authWaitForm.infoLbl.ForeColor = Color.Red;
					authWaitForm.infoLbl.Text = "申请码生成失败: " + (string.IsNullOrEmpty(requestErr) ? "未知原因" : requestErr);
				}
			}
			if (AuthGate.Authorized)
			{
				try
				{
					tick.Stop();
				}
				catch
				{
				}
				authWaitForm.statusLbl.Text = "授权成功，正在启动网关…";
				authWaitForm.Close();
			}
			else
			{
				double totalSeconds = (authWaitForm.deadline - DateTime.Now).TotalSeconds;
				if (totalSeconds <= 0.0)
				{
					try
					{
						tick.Stop();
					}
					catch
					{
					}
					authWaitForm.statusLbl.Text = "等待超时，程序即将退出。";
					authWaitForm.Close();
				}
				else
				{
					int num = (int)totalSeconds;
					string statusText = AuthGate.StatusText;
					authWaitForm.statusLbl.Text = (string.IsNullOrEmpty(statusText) ? "" : (statusText + "   ")) + "剩余 " + (num / 60).ToString("00") + ":" + (num % 60).ToString("00");
				}
			}
		};
		tick.Start();
		base.FormClosing += delegate
		{
			try
			{
				AuthGate.RequestCancel();
			}
			catch
			{
			}
		};
	}
}
