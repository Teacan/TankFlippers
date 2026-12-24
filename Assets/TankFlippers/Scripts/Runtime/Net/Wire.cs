using System;
using System.Text;
using UnityEngine;

namespace TF
{
    /// <summary>Tiny binary writer used for all game messages.</summary>
    public class W
    {
        byte[] buf = new byte[256];
        public int Len;
        void Need(int n) { if (Len + n > buf.Length) Array.Resize(ref buf, Math.Max(buf.Length * 2, Len + n)); }

        public W B(byte v)
        {
            Need(1);
            buf[Len++] = v;
            return this;
        }

        public W Bo(bool v) => B(v ? (byte)1 : (byte)0);

        public W S(short v)
        {
            Need(2);
            buf[Len++] = (byte)v;
            buf[Len++] = (byte)(v >> 8);
            return this;
        }

        public W U16(ushort v)
        {
            Need(2);
            buf[Len++] = (byte)v;
            buf[Len++] = (byte)(v >> 8);
            return this;
        }

        public W I(int v)
        {
            Need(4);
            buf[Len++] = (byte)v;
            buf[Len++] = (byte)(v >> 8);
            buf[Len++] = (byte)(v >> 16);
            buf[Len++] = (byte)(v >> 24);
            return this;
        }

        public W L(long v)
        {
            I((int)v);
            I((int)(v >> 32));
            return this;
        }

        public W U(ulong v) => L((long)v);

        public W F(float v)
        {
            var b = BitConverter.GetBytes(v);
            Need(4);
            Buffer.BlockCopy(b, 0, buf, Len, 4);
            Len += 4;
            return this;
        }

        public W V(Vector3 v) => F(v.x).F(v.y).F(v.z);
        public W Q(Quaternion q) => F(q.x).F(q.y).F(q.z).F(q.w);

        public W Str(string s)
        {
            var b = Encoding.UTF8.GetBytes(s ?? "");
            U16((ushort)b.Length);
            Need(b.Length);
            Buffer.BlockCopy(b, 0, buf, Len, b.Length);
            Len += b.Length;
            return this;
        }

        public W Bytes(byte[] b, int len = -1)
        {
            if (len < 0) len = b?.Length ?? 0;
            I(len);
            Need(len);
            if (len > 0) Buffer.BlockCopy(b, 0, buf, Len, len);
            Len += len;
            return this;
        }

        public byte[] ToArray()
        {
            var r = new byte[Len];
            Buffer.BlockCopy(buf, 0, r, 0, Len);
            return r;
        }

        public void Clear() => Len = 0;
    }

    public class R
    {
        readonly byte[] b;
        int p;
        public R(byte[] data) { b = data; p = 0; }
        public bool More => b != null && p < b.Length;
        public byte B() => b[p++];
        public bool Bo() => b[p++] != 0;

        public short S()
        {
            short v = (short)(b[p] | (b[p + 1] << 8));
            p += 2;
            return v;
        }

        public ushort U16()
        {
            ushort v = (ushort)(b[p] | (b[p + 1] << 8));
            p += 2;
            return v;
        }

        public int I()
        {
            int v = b[p] | (b[p + 1] << 8) | (b[p + 2] << 16) | (b[p + 3] << 24);
            p += 4;
            return v;
        }

        public long L()
        {
            long lo = (uint)I();
            long hi = I();
            return lo | (hi << 32);
        }

        public ulong U() => (ulong)L();

        public float F()
        {
            float v = BitConverter.ToSingle(b, p);
            p += 4;
            return v;
        }

        public Vector3 V() => new Vector3(F(), F(), F());
        public Quaternion Q() => new Quaternion(F(), F(), F(), F());

        public string Str()
        {
            int n = U16();
            var s = Encoding.UTF8.GetString(b, p, n);
            p += n;
            return s;
        }

        public byte[] Bytes()
        {
            int n = I();
            var r = new byte[n];
            Buffer.BlockCopy(b, p, r, 0, n);
            p += n;
            return r;
        }
    }
}
