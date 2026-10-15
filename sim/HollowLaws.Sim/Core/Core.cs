using System;

namespace HollowLaws.Sim.Core
{
    /// <summary>Fixed simulation timing. The sim never reads wall-clock time.</summary>
    public static class SimTime
    {
        public const int TicksPerSecond = 20;
        public const float Dt = 1f / TicksPerSecond;
        public static int Seconds(float s) => (int)Math.Round(s * TicksPerSecond);
    }

    /// <summary>2D position in metres plus a floor index. Floors are 4 m apart.</summary>
    public struct Vec2 : IEquatable<Vec2>
    {
        public float X, Y;
        public int Floor;
        public const float FloorHeight = 4f;

        public Vec2(float x, float y, int floor = 0) { X = x; Y = y; Floor = floor; }

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y, a.Floor);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y, a.Floor);
        public static Vec2 operator *(Vec2 a, float s) => new Vec2(a.X * s, a.Y * s, a.Floor);

        public float Length => (float)Math.Sqrt(X * X + Y * Y);

        /// <summary>Distance including floor separation.</summary>
        public static float Distance(Vec2 a, Vec2 b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y, dz = (a.Floor - b.Floor) * FloorHeight;
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public Vec2 Normalized()
        {
            float l = Length;
            return l < 1e-6f ? new Vec2(1, 0, Floor) : new Vec2(X / l, Y / l, Floor);
        }

        /// <summary>Heading in radians (0 = +X / east).</summary>
        public static float Heading(Vec2 from, Vec2 to) => (float)Math.Atan2(to.Y - from.Y, to.X - from.X);

        public bool Equals(Vec2 o) => X == o.X && Y == o.Y && Floor == o.Floor;
        public override bool Equals(object obj) => obj is Vec2 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(X, Y, Floor);
        public override string ToString() => $"({X:0.0},{Y:0.0},f{Floor})";
    }

    public static class Angles
    {
        public const float Deg2Rad = (float)(Math.PI / 180.0);

        /// <summary>Smallest absolute difference between two headings, in radians.</summary>
        public static float Delta(float a, float b)
        {
            float d = (float)Math.IEEERemainder(a - b, 2 * Math.PI);
            return Math.Abs(d);
        }
    }

    /// <summary>
    /// Deterministic PCG32 random number generator. One instance per subsystem so
    /// that changing one system's random use never shifts another's sequence.
    /// </summary>
    public sealed class Rng
    {
        private ulong _state;
        private readonly ulong _inc;

        /// <summary>The generator's position in its sequence (snapshots save and restore it; the stream is set by the seed).</summary>
        public ulong State { get => _state; internal set => _state = value; }

        public Rng(ulong seed, ulong stream = 54)
        {
            _inc = (stream << 1) | 1UL;
            _state = 0;
            NextUInt();
            _state += seed;
            NextUInt();
        }

        public static Rng For(ulong matchSeed, string subsystem)
        {
            ulong h = 1469598103934665603UL; // FNV-1a
            foreach (char c in subsystem) { h ^= c; h *= 1099511628211UL; }
            return new Rng(matchSeed ^ h, h & 0xFFFF);
        }

        public uint NextUInt()
        {
            ulong old = _state;
            _state = old * 6364136223846793005UL + _inc;
            uint xorshifted = (uint)(((old >> 18) ^ old) >> 27);
            int rot = (int)(old >> 59);
            return (xorshifted >> rot) | (xorshifted << ((-rot) & 31));
        }

        /// <summary>Uniform float in [0, 1).</summary>
        public float NextFloat() => (NextUInt() >> 8) * (1f / (1 << 24));

        public float Range(float min, float max) => min + (max - min) * NextFloat();

        /// <summary>Uniform int in [0, n).</summary>
        public int Next(int n) => n <= 0 ? 0 : (int)(NextUInt() % (uint)n);
    }
}
