using System;
using System.Collections.Generic;
using System.Text;

namespace GameGate;

public static class Bin
{
	public static ushort ReadU16(byte[] b, int off)
	{
		return (ushort)(b[off] | (b[off + 1] << 8));
	}

	public static short ReadI16(byte[] b, int off)
	{
		return (short)(b[off] | (b[off + 1] << 8));
	}

	public static uint ReadU32(byte[] b, int off)
	{
		return (uint)(b[off] | (b[off + 1] << 8) | (b[off + 2] << 16) | (b[off + 3] << 24));
	}

	public static int ReadI32(byte[] b, int off)
	{
		return (int)ReadU32(b, off);
	}

	public static ushort ReadU16(List<byte> b, int off)
	{
		return (ushort)(b[off] | (b[off + 1] << 8));
	}

	public static short ReadI16(List<byte> b, int off)
	{
		return (short)(b[off] | (b[off + 1] << 8));
	}

	public static uint ReadU32(List<byte> b, int off)
	{
		return (uint)(b[off] | (b[off + 1] << 8) | (b[off + 2] << 16) | (b[off + 3] << 24));
	}

	public static int ReadI32(List<byte> b, int off)
	{
		return (int)ReadU32(b, off);
	}

	public static void WriteU16(byte[] b, int off, int v)
	{
		b[off] = (byte)(v & 0xFF);
		b[off + 1] = (byte)((v >> 8) & 0xFF);
	}

	public static void WriteU32(byte[] b, int off, uint v)
	{
		b[off] = (byte)(v & 0xFF);
		b[off + 1] = (byte)((v >> 8) & 0xFF);
		b[off + 2] = (byte)((v >> 16) & 0xFF);
		b[off + 3] = (byte)((v >> 24) & 0xFF);
	}

	public static void WriteI32(byte[] b, int off, int v)
	{
		WriteU32(b, off, (uint)v);
	}

	public static byte[] Concat(byte[] a, byte[] b)
	{
		byte[] array = new byte[a.Length + b.Length];
		Buffer.BlockCopy(a, 0, array, 0, a.Length);
		Buffer.BlockCopy(b, 0, array, a.Length, b.Length);
		return array;
	}

	public static byte[] Slice(byte[] src, int off, int len)
	{
		byte[] array = new byte[len];
		Buffer.BlockCopy(src, off, array, 0, len);
		return array;
	}

	public static string Hex(byte[] b)
	{
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < b.Length; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(' ');
			}
			stringBuilder.Append(b[i].ToString("X2"));
		}
		return stringBuilder.ToString();
	}
}
