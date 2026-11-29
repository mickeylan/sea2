using System;

namespace Sea2.Engine
{
    // Engine coordinates are cells: +X right, +Y down. No renderer convention leaks in.
    public struct GridPosition : IEquatable<GridPosition>
    {
        public readonly int X;
        public readonly int Y;
        public GridPosition(int x, int y) { X = x; Y = y; }
        public bool Equals(GridPosition other) { return X == other.X && Y == other.Y; }
        public override bool Equals(object obj) { return obj is GridPosition && Equals((GridPosition)obj); }
        public override int GetHashCode() { unchecked { return (X * 397) ^ Y; } }
    }

    public enum MoveResult { InvalidInput, Blocked, Moved }

    // Game supplies terrain and dynamic occupancy independently. Delegates are
    // evaluated at query time, so occupants may change without rebuilding a map.
    public sealed class GridWorld
    {
        private readonly Func<int, int, bool> terrain;
        private readonly Func<int, int, bool> occupancy;
        public int Width { get; private set; }
        public int Height { get; private set; }

        public GridWorld(int width, int height,
            Func<int, int, bool> terrain = null, Func<int, int, bool> occupancy = null)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException("width");
            if (height <= 0) throw new ArgumentOutOfRangeException("height");
            Width = width;
            Height = height;
            this.terrain = terrain;
            this.occupancy = occupancy;
        }

        public bool Contains(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Width && y < Height;
        }

        public bool IsBlocked(int x, int y)
        {
            return !Contains(x, y)
                || (terrain != null && terrain(x, y))
                || (occupancy != null && occupancy(x, y));
        }

        public MoveResult TryStep(GridPosition from, int dx, int dy, out GridPosition result)
        {
            result = from;
            // Avoid Math.Abs(int.MinValue) overflow and reject jumps/diagonals.
            bool cardinal = (dx == 0 && (dy == -1 || dy == 1))
                || (dy == 0 && (dx == -1 || dx == 1));
            if (!cardinal || !Contains(from.X, from.Y)) return MoveResult.InvalidInput;
            int x = from.X + dx, y = from.Y + dy;
            if (IsBlocked(x, y)) return MoveResult.Blocked;
            result = new GridPosition(x, y);
            return MoveResult.Moved;
        }
    }

    // Caller decides what a step means and when to advance. No supply/day policy.
    public sealed class StepClock
    {
        public int StepsPerPeriod { get; private set; }
        public int StepInPeriod { get; private set; }
        public StepClock(int stepsPerPeriod)
        {
            if (stepsPerPeriod <= 0) throw new ArgumentOutOfRangeException("stepsPerPeriod");
            StepsPerPeriod = stepsPerPeriod;
        }
        public bool Advance()
        {
            if (++StepInPeriod < StepsPerPeriod) return false;
            StepInPeriod = 0;
            return true;
        }
        public void Reset() { StepInPeriod = 0; }
    }

    public static class GridCamera
    {
        // Cell centers span 0..size-1, edges -0.5..size-0.5. For a viewport
        // larger than the map, center the map rather than invert clamp bounds.
        public static float ClampAxis(float target, int size, float halfExtent)
        {
            if (size <= 0) throw new ArgumentOutOfRangeException("size");
            if (float.IsNaN(target) || float.IsInfinity(target))
                throw new ArgumentOutOfRangeException("target");
            if (float.IsNaN(halfExtent) || float.IsInfinity(halfExtent) || halfExtent < 0)
                throw new ArgumentOutOfRangeException("halfExtent");
            if (halfExtent >= size / 2f) return (size - 1) / 2f;
            return Math.Max(halfExtent - 0.5f, Math.Min(size - 0.5f - halfExtent, target));
        }
    }
}
