using System;using System.Text;using System.Runtime.InteropServices;
class TC{
 [DllImport("gg.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Ansi)]
 static extern int VG_TigerEncode(byte[] t,byte[] d,int n,uint o,StringBuilder b,int c);
 static void Main(){var sb=new StringBuilder(256);var d=Encoding.ASCII.GetBytes("hello-abc");int r=VG_TigerEncode(new byte[8],d,d.Length,0,sb,256);Console.WriteLine(r+" "+sb);}
}
