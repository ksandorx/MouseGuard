using System;
using System.Drawing;

namespace MouseGuard
{
    // All times are milliseconds from a monotonic clock. No mouse history is saved.
    internal sealed class Motion
    {
        private int x, y, packets;
        private long last = -10000;
        internal void Add(int dx, int dy, long now)
        {
            if (dx == 0 && dy == 0) return;
            if (now - last > 85) Clear();
            last = now;
            x = Limit((long)x + dx);
            y = Limit((long)y + dy);
            packets = Math.Min(10000, packets + 1);
        }
        private static int Limit(long value) { return (int)Math.Min(8192L, Math.Max(-8192L, value)); }
        internal void Clear() { x = y = packets = 0; last = -10000; }
        internal Input Take(long now)
        {
            Input result = new Input();
            if (now - last <= 45) { result.X = x; result.Y = y; result.Count = packets; }
            Clear();
            return result;
        }
    }

    internal struct Input
    {
        internal int X, Y, Count;
    }

    internal struct Frame
    {
        internal Rectangle Desktop, Clip, Screen;
        internal Point Point;
        internal IntPtr Window;
        internal bool Suspended;
        internal bool Restricted { get { return !Clip.Contains(Desktop); } }
    }

    internal struct ActionPlan
    {
        internal bool Release;
        internal Point Move;
    }

    internal sealed class Guard
    {
        private sealed class Axis
        {
            private int startPosition, pressure, reports, intervals;
            private long since;
            internal void Reset(int pos, long now)
            {
                startPosition = pos; since = now;
                pressure = reports = intervals = 0;
            }
            internal int Check(int pos, int min, int max, int delta, int count, long now)
            {
                // A genuine edge, even on a second monitor, is never a reason to warp.
                if (pos < min + 3 || pos >= max - 3 || delta == 0 || count == 0 ||
                    Math.Abs((long)pos - startPosition) > 1 || now - since > 340 ||
                    (pressure != 0 && Math.Sign(pressure) != Math.Sign(delta)))
                {
                    Reset(pos, now);
                    return 0;
                }
                pressure += delta;
                reports += count;
                intervals++;
                if (intervals < 3 || now - since < 115 || reports < 6 || Math.Abs(pressure) < 24)
                    return 0;
                int amount = Math.Sign(pressure) * Math.Min(12, Math.Abs(pressure) / 3);
                return Math.Max(min - pos, Math.Min(max - 1 - pos, amount));
            }
        }

        private readonly Axis horizontal = new Axis(), vertical = new Axis();
        private Frame prior;
        private bool havePrior;
        private long lastTime, restrictedAt, lastRelease = -10000, lastMove = -10000;
        private int consecutive;
        internal void Reset() { havePrior = false; consecutive = 0; }
        private void ResetAxes(Frame f, long now)
        {
            horizontal.Reset(f.Point.X, now);
            vertical.Reset(f.Point.Y, now);
        }
        internal ActionPlan Evaluate(Frame f, Input data, long now, bool assist)
        {
            ActionPlan result = new ActionPlan();
            if (f.Suspended || f.Window == IntPtr.Zero || !f.Screen.Contains(f.Point))
            {
                Reset();
                return result;
            }
            bool changed = !havePrior || prior.Window != f.Window || prior.Desktop != f.Desktop ||
                prior.Clip != f.Clip || prior.Screen != f.Screen || now - lastTime > 140;
            prior = f; havePrior = true; lastTime = now;
            if (changed)
            {
                restrictedAt = now;
                ResetAxes(f, now);
                return result;
            }
            if (f.Restricted)
            {
                ResetAxes(f, now);
                // Ignore transient capture. Require a second, identical reading.
                if (now - restrictedAt >= 85 && now - lastRelease >= 250)
                {
                    result.Release = true;
                    lastRelease = now;
                }
                return result;
            }
            if (now - lastMove > 2500) consecutive = 0;
            if (!assist || now - lastMove < 450 || consecutive >= 3 || now - lastRelease < 200)
            {
                ResetAxes(f, now);
                return result;
            }
            int dx = horizontal.Check(f.Point.X, f.Screen.Left, f.Screen.Right, data.X, data.Count, now);
            int dy = vertical.Check(f.Point.Y, f.Screen.Top, f.Screen.Bottom, data.Y, data.Count, now);
            if (dx != 0 || dy != 0)
            {
                result.Move = new Point(dx, dy);
                lastMove = now;
                consecutive++;
                ResetAxes(f, now);
            }
            return result;
        }
    }
}
