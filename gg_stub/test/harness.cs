using System;
using System.Text;
using System.Runtime.InteropServices;

class T {
    [DllImport("gg.dll", CallingConvention=CallingConvention.Cdecl, CharSet=CharSet.Ansi)]
    static extern int VG_Verify(string appDir, StringBuilder errBuf, int errBufLen, byte[] tokenOut, int tokenOutLen);
    [DllImport("gg.dll", CallingConvention=CallingConvention.Cdecl, CharSet=CharSet.Ansi)]
    static extern int VG_VerifySecondary(byte[] body, int bodyLen, StringBuilder errBuf, int errBufLen, byte[] tokenOut, int tokenOutLen, out int endTimeOut);
    [DllImport("gg.dll", CallingConvention=CallingConvention.Cdecl, CharSet=CharSet.Ansi)]
    static extern int VG_BuildRequestCode(string appDir, int gatePort, StringBuilder outBuf, int outCap, StringBuilder ipOut, int ipOutLen, StringBuilder errBuf, int errBufLen);
    [DllImport("gg.dll", CallingConvention=CallingConvention.Cdecl, CharSet=CharSet.Ansi)]
    static extern int VG_TigerEncode(byte[] token, byte[] data, int len, int keyOffset, StringBuilder outBuf, int cap);
    [DllImport("gg.dll", CallingConvention=CallingConvention.Cdecl, CharSet=CharSet.Ansi)]
    static extern int VG_TigerDecode(byte[] token, string tigerData, int keyOffset, byte[] outBuf, int cap);
    [DllImport("gg.dll", CallingConvention=CallingConvention.Cdecl)]
    static extern int VG_TigerFindLHSuffix(byte[] token, byte[] data, int offset, int len);
    [DllImport("gg.dll", CallingConvention=CallingConvention.Cdecl)]
    static extern double VG_EffectiveAtk(byte[] token, double ui);
    [DllImport("gg.dll", CallingConvention=CallingConvention.Cdecl)]
    static extern double VG_EffectiveWalk(byte[] token, double ui);
    [DllImport("gg.dll", CallingConvention=CallingConvention.Cdecl, CharSet=CharSet.Ansi)]
    static extern int VG_AbilityField(byte[] token, string key, out int outOffset, out int outFmt);
    [DllImport("gg.dll", CallingConvention=CallingConvention.Cdecl, CharSet=CharSet.Ansi)]
    static extern int VG_DetectInterval(byte[] token, int attackMs, int castMs, double cureInterval, double shopTime, double tradeInterval, double chatInterval, double skillInterval, double detectFactor, string bucket, int detectRatioPercent);

    static int fails = 0;
    static void Check(string name, bool ok, string detail) {
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name + "  " + detail);
        if (!ok) fails++;
    }

    static void Main() {
        byte[] tok = new byte[32];
        var err = new StringBuilder(256);
        int r = VG_Verify(@"C:\Users\Administrator\Desktop\tl\mud2.0\GateServer\GameGate", err, 256, tok, tok.Length);
        string ts = Encoding.ASCII.GetString(tok, 0, 8);
        Check("VG_Verify", r == 1 && ts == "RATSTUB!", "ret=" + r + " token=" + ts + " err='" + err + "'");

        byte[] tok2 = new byte[32];
        var err2 = new StringBuilder(256);
        int end;
        r = VG_VerifySecondary(new byte[16], 16, err2, 256, tok2, 32, out end);
        Check("VG_VerifySecondary", r == 1 && Encoding.ASCII.GetString(tok2,0,8) == "RATSTUB!" && end == 315360000, "ret=" + r + " end=" + end);

        var rc = new StringBuilder(256);
        var ip = new StringBuilder(64);
        var err3 = new StringBuilder(256);
        r = VG_BuildRequestCode(@"C:\x", 7000, rc, 256, ip, 64, err3, 256);
        Check("VG_BuildRequestCode", r == 1 && rc.ToString().StartsWith("RAT-STUB-") && ip.ToString() == "127.0.0.1", "ret=" + r + " code=" + rc + " ip=" + ip);

        byte[] data = Encoding.ASCII.GetBytes("hello-abc");
        var enc = new StringBuilder(256);
        r = VG_TigerEncode(tok, data, data.Length, 0, enc, 256);
        byte[] dec = new byte[256];
        int dn = VG_TigerDecode(tok, enc.ToString(), 0, dec, 256);
        Check("VG_Tiger roundtrip", r == 15 && dn == data.Length && Encoding.ASCII.GetString(dec,0,dn) == "hello-abc", "encLen=" + r + " decLen=" + dn);

        Check("VG_TigerFindLHSuffix", VG_TigerFindLHSuffix(tok, data, 0, data.Length) == -1, "");
        Check("VG_EffectiveAtk", VG_EffectiveAtk(tok, 123.5) == 123.5, "");
        Check("VG_EffectiveWalk", VG_EffectiveWalk(tok, 42.25) == 42.25, "");
        int off, fmt;
        Check("VG_AbilityField", VG_AbilityField(tok, "atk", out off, out fmt) == 0 && off == 0 && fmt == 0, "");
        int di = VG_DetectInterval(tok, 800, 1110, 500.0, 300.0, 1000.0, 300.0, 1000.0, 1.0, "attack", 75);
        int dc = VG_DetectInterval(tok, 800, 1110, 500.0, 300.0, 1000.0, 300.0, 1000.0, 1.0, "cast", 75);
        int dw = VG_DetectInterval(tok, 800, 1110, 500.0, 300.0, 1000.0, 300.0, 1000.0, 1.0, "walk", 75);
        int dm = VG_DetectInterval(tok, 800, 1110, 500.0, 300.0, 1000.0, 300.0, 1000.0, 1.0, "chat", 1);
        Check("VG_DetectInterval", di == 600 && dc == 833 && dw == 0 && dm == 20, "attack=" + di + " cast=" + dc + " walk=" + dw + " chat1%=" + dm);

        Console.WriteLine(fails == 0 ? "ALL GREEN" : (fails + " FAILED"));
        Environment.Exit(fails == 0 ? 0 : 1);
    }
}
