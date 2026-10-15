using System;
using System.Collections.Generic;
using System.Text;
using HollowLaws.Sim.Core;

namespace HollowLaws.Sim.State
{
    /// <summary>Thrown when a snapshot or message cannot be read (truncated, wrong version, other content).</summary>
    public sealed class StateException : Exception
    {
        public StateException(string message) : base(message) { }
    }

    /// <summary>
    /// Reads what <see cref="StateWriter"/> wrote. Strings are interned through a <see cref="StringPool"/>, so applying a
    /// snapshot whose ids the pool already knows does not allocate. Reuse one reader; call <see cref="Begin"/> per message.
    /// </summary>
    public sealed class StateReader
    {
        private byte[] _buf = Array.Empty<byte>();
        private int _pos, _end;
        private readonly List<string> _table = new List<string>();
        public StringPool Pool { get; }

        public StateReader(StringPool? pool = null) { Pool = pool ?? new StringPool(); }

        public void Begin(byte[] buffer, int offset, int count)
        {
            _buf = buffer;
            _pos = offset;
            _end = offset + count;
            _table.Clear();
        }

        public void Begin(ArraySegment<byte> seg) => Begin(seg.Array!, seg.Offset, seg.Count);

        public int Remaining => _end - _pos;
        public int Position => _pos;

        private void Need(int n)
        {
            if (_pos + n > _end) throw new StateException("message truncated");
        }

        public byte Byte() { Need(1); return _buf[_pos++]; }
        public bool Bool() => Byte() != 0;

        public ulong VarU()
        {
            ulong v = 0;
            for (int shift = 0; shift < 64; shift += 7)
            {
                byte b = Byte();
                v |= (ulong)(b & 0x7F) << shift;
                if (b < 0x80) return v;
            }
            throw new StateException("bad varint");
        }

        public long VarI()
        {
            ulong u = VarU();
            return (long)(u >> 1) ^ -(long)(u & 1);
        }

        public int Int() => checked((int)VarI());
        public int Count(int max = 1 << 16)
        {
            ulong n = VarU();
            if (n > (ulong)max) throw new StateException("count out of range");
            return (int)n;
        }

        public ulong U64()
        {
            Need(8);
            ulong v = 0;
            for (int i = 0; i < 8; i++) v |= (ulong)_buf[_pos++] << (8 * i);
            return v;
        }

        public float Float()
        {
            Need(4);
            int u = _buf[_pos] | (_buf[_pos + 1] << 8) | (_buf[_pos + 2] << 16) | (_buf[_pos + 3] << 24);
            _pos += 4;
            return BitConverter.Int32BitsToSingle(u);
        }

        public Vec2 Vec() { float x = Float(), y = Float(); return new Vec2(x, y, Int()); }

        public string? Str()
        {
            ulong tag = VarU();
            if (tag == 0) return null;
            if (tag >= 2)
            {
                ulong idx = tag - 2;
                if (idx >= (ulong)_table.Count) throw new StateException("bad string index");
                return _table[(int)idx];
            }
            int n = Count(1 << 20);
            Need(n);
            var s = Pool.Get(_buf, _pos, n);
            _pos += n;
            _table.Add(s);
            return s;
        }

        public string StrNotNull() => Str() ?? throw new StateException("unexpected null string");

        public void Skip(int n) { Need(n); _pos += n; }
    }

    /// <summary>
    /// Interns UTF-8 strings without allocating when the string is already known (ids of rooms, doors, Laws, players).
    /// Bounded: past <see cref="MaxEntries"/> new strings are returned without being remembered.
    /// </summary>
    public sealed class StringPool
    {
        public const int MaxEntries = 8192;
        private readonly Dictionary<ulong, List<string>> _byHash = new Dictionary<ulong, List<string>>();
        private int _count;

        public void Add(string s)
        {
            var bytes = Encoding.UTF8.GetBytes(s);
            Find(bytes, 0, bytes.Length, s);
        }

        public string Get(byte[] buf, int offset, int count) => Find(buf, offset, count, null);

        private string Find(byte[] buf, int offset, int count, string? known)
        {
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < count; i++) { h ^= buf[offset + i]; h *= 1099511628211UL; }
            if (_byHash.TryGetValue(h, out var list))
                foreach (var s in list)
                    if (SameUtf8(s, buf, offset, count)) return s;
            var made = known ?? Encoding.UTF8.GetString(buf, offset, count);
            if (_count >= MaxEntries) return made;
            if (list == null) _byHash[h] = list = new List<string>(1);
            list.Add(made);
            _count++;
            return made;
        }

        private static bool SameUtf8(string s, byte[] buf, int offset, int count)
        {
            // ids are ASCII; anything else falls back to a full comparison
            if (s.Length == count)
            {
                bool ascii = true;
                for (int i = 0; i < count; i++)
                {
                    char c = s[i];
                    if (c >= 0x80) { ascii = false; break; }
                    if (buf[offset + i] != c) return false;
                }
                if (ascii) return true;
            }
            if (Encoding.UTF8.GetByteCount(s) != count) return false;
            var tmp = Encoding.UTF8.GetBytes(s);
            for (int i = 0; i < count; i++) if (tmp[i] != buf[offset + i]) return false;
            return true;
        }
    }
}
