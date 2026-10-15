using System;
using System.Collections.Generic;
using System.Text;
using HollowLaws.Sim.Core;

namespace HollowLaws.Sim.State
{
    /// <summary>
    /// Compact little-endian binary writer for snapshots and network messages. Reused between writes: after warm-up it
    /// does not allocate (CLAUDE.md: zero managed allocations per frame). Integers are LEB128 varints (zigzag for signed),
    /// floats are their exact 32 bits, strings go through a per-message table (the first time in full, then an index).
    /// </summary>
    public sealed class StateWriter
    {
        private byte[] _buf;
        private int _len;
        private readonly Dictionary<string, int> _table = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<string> _scratch = new List<string>();
        // a cached delegate: List.Sort(IComparer) wraps the comparer in a new delegate on every call
        private static readonly Comparison<string> Ordinal = string.CompareOrdinal;

        public StateWriter(int capacity = 4096) { _buf = new byte[capacity]; }

        public int Length => _len;
        /// <summary>The internal buffer; valid bytes are [0, Length).</summary>
        public byte[] Buffer => _buf;
        public ArraySegment<byte> Segment => new ArraySegment<byte>(_buf, 0, _len);

        /// <summary>Start a new message: empties the buffer and the string table.</summary>
        public void Reset()
        {
            _len = 0;
            _table.Clear();
        }

        public byte[] ToArray()
        {
            var a = new byte[_len];
            Array.Copy(_buf, a, _len);
            return a;
        }

        private void Ensure(int more)
        {
            if (_len + more <= _buf.Length) return;
            int size = _buf.Length * 2;
            while (size < _len + more) size *= 2;
            Array.Resize(ref _buf, size);
        }

        public void Byte(byte b) { Ensure(1); _buf[_len++] = b; }
        public void Bool(bool b) => Byte(b ? (byte)1 : (byte)0);

        public void Bytes(byte[] src, int offset, int count)
        {
            Ensure(count);
            System.Buffer.BlockCopy(src, offset, _buf, _len, count);
            _len += count;
        }

        public void VarU(ulong v)
        {
            Ensure(10);
            while (v >= 0x80) { _buf[_len++] = (byte)(v | 0x80); v >>= 7; }
            _buf[_len++] = (byte)v;
        }

        public void VarI(long v) => VarU((ulong)((v << 1) ^ (v >> 63)));
        public void Int(int v) => VarI(v);

        public void U64(ulong v)
        {
            Ensure(8);
            for (int i = 0; i < 8; i++) _buf[_len++] = (byte)(v >> (8 * i));
        }

        public void Float(float f)
        {
            Ensure(4);
            uint u = (uint)BitConverter.SingleToInt32Bits(f);
            _buf[_len++] = (byte)u; _buf[_len++] = (byte)(u >> 8); _buf[_len++] = (byte)(u >> 16); _buf[_len++] = (byte)(u >> 24);
        }

        public void Vec(Vec2 v) { Float(v.X); Float(v.Y); Int(v.Floor); }

        /// <summary>A string or null: 0 = null, 1 = new (length + UTF-8 follow), n+2 = table entry n.</summary>
        public void Str(string? s)
        {
            if (s == null) { VarU(0); return; }
            if (_table.TryGetValue(s, out int idx)) { VarU((ulong)idx + 2); return; }
            _table[s] = _table.Count;
            VarU(1);
            int n = Encoding.UTF8.GetByteCount(s);
            VarU((ulong)n);
            Ensure(n);
            _len += Encoding.UTF8.GetBytes(s, 0, s.Length, _buf, _len);
        }

        /// <summary>A set of ids in ordinal order (canonical: independent of the set's insertion history).</summary>
        public void SortedSet(HashSet<string> set)
        {
            _scratch.Clear();
            foreach (var s in set) _scratch.Add(s);     // struct enumerator: no allocation
            _scratch.Sort(Ordinal);
            VarU((ulong)_scratch.Count);
            foreach (var s in _scratch) Str(s);
        }

        /// <summary>Any sequence of ids in ordinal order (allocates an enumerator; prefer the HashSet overload).</summary>
        public void SortedSet(IEnumerable<string> set)
        {
            _scratch.Clear();
            foreach (var s in set) _scratch.Add(s);
            _scratch.Sort(Ordinal);
            VarU((ulong)_scratch.Count);
            foreach (var s in _scratch) Str(s);
        }

        /// <summary>A string-keyed int map in ordinal key order.</summary>
        public void SortedMap(Dictionary<string, int> map)
        {
            _scratch.Clear();
            foreach (var k in map.Keys) _scratch.Add(k);
            _scratch.Sort(Ordinal);
            VarU((ulong)_scratch.Count);
            foreach (var k in _scratch) { Str(k); Int(map[k]); }
        }

        /// <summary>A string-keyed float map in ordinal key order.</summary>
        public void SortedMap(Dictionary<string, float> map)
        {
            _scratch.Clear();
            foreach (var k in map.Keys) _scratch.Add(k);
            _scratch.Sort(Ordinal);
            VarU((ulong)_scratch.Count);
            foreach (var k in _scratch) { Str(k); Float(map[k]); }
        }

        /// <summary>Sorted keys of any string-keyed map, for callers that write their own values (reuses one list).</summary>
        public List<string> SortedKeys<T>(Dictionary<string, T> map)
        {
            _scratch.Clear();
            foreach (var k in map.Keys) _scratch.Add(k);
            _scratch.Sort(Ordinal);
            return _scratch;
        }
    }
}
