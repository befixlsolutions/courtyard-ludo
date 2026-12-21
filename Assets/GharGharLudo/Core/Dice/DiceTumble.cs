using System;
using System.Collections.Generic;

namespace GharGharLudo.Core
{
    public struct Vec3
    {
        public double X, Y, Z;
        public Vec3(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator -(Vec3 a) => new Vec3(-a.X, -a.Y, -a.Z);
        public static Vec3 operator *(Vec3 a, double k) => new Vec3(a.X * k, a.Y * k, a.Z * k);
        public static double Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static Vec3 Cross(Vec3 a, Vec3 b) => new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
        public Vec3 Normalized { get { double l = Length; return l > 1e-12 ? this * (1.0 / l) : new Vec3(0, 1, 0); } }
        public override string ToString() => $"({X:0.###}, {Y:0.###}, {Z:0.###})";
    }

    /// <summary>A rotation, stored like Unity's Quaternion (x, y, z, w) so views can copy it straight across.</summary>
    public struct Quat
    {
        public double X, Y, Z, W;
        public Quat(double x, double y, double z, double w) { X = x; Y = y; Z = z; W = w; }
        public static Quat Identity => new Quat(0, 0, 0, 1);

        public static Quat AxisAngle(Vec3 axis, double radians)
        {
            var a = axis.Normalized;
            double s = Math.Sin(radians * 0.5);
            return new Quat(a.X * s, a.Y * s, a.Z * s, Math.Cos(radians * 0.5));
        }

        public static Quat operator *(Quat a, Quat b) => new Quat(
            a.W * b.X + a.X * b.W + a.Y * b.Z - a.Z * b.Y,
            a.W * b.Y - a.X * b.Z + a.Y * b.W + a.Z * b.X,
            a.W * b.Z + a.X * b.Y - a.Y * b.X + a.Z * b.W,
            a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z);

        public Vec3 Rotate(Vec3 v)
        {
            var u = new Vec3(X, Y, Z);
            var t = Vec3.Cross(u, v) * 2.0;
            return v + t * W + Vec3.Cross(u, t);
        }

        public Quat Normalized
        {
            get { double l = Math.Sqrt(X * X + Y * Y + Z * Z + W * W); return new Quat(X / l, Y / l, Z / l, W / l); }
        }

        public static double Dot(Quat a, Quat b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W;

        public static Quat Slerp(Quat a, Quat b, double t)
        {
            double d = Dot(a, b);
            if (d < 0) { b = new Quat(-b.X, -b.Y, -b.Z, -b.W); d = -d; }
            if (d > 0.9995)
                return new Quat(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t, a.W + (b.W - a.W) * t).Normalized;
            double th = Math.Acos(d), s = Math.Sin(th);
            double wa = Math.Sin((1 - t) * th) / s, wb = Math.Sin(t * th) / s;
            return new Quat(a.X * wa + b.X * wb, a.Y * wa + b.Y * wb, a.Z * wa + b.Z * wb, a.W * wa + b.W * wb);
        }
    }

    /// <summary>
    /// A die thrown onto the table: a small rigid-body simulation (gravity, bounces on its corners, friction and rolling)
    /// run once when the die is rolled, then played back by the 2D tray and the 3D board.
    ///
    /// The rules decide the number first. The throw is simulated with its own seed, and whatever face lands up, the
    /// faces are relabelled by one of the cube's 24 symmetries (the die looks identical turned that way) so the face the
    /// rules rolled is the one on top. The motion is untouched, so the roll looks physical and the result stays fair.
    /// The same seed always gives the same throw, so every player of an online match would see the same tumble.
    ///
    /// Units: the die is 1 unit wide. Frames are sampled every <see cref="FrameTime"/> seconds, the throw travels along +X
    /// before <see cref="Yaw"/> turns it, and the die comes to rest at (0, 0.5, 0).
    /// </summary>
    public sealed class DiceTumble
    {
        public const double FrameTime = 1.0 / 60.0;

        /// <summary>Gravity in die widths per second squared: slower than real life for a big game die, so the tumble reads.</summary>
        public const double Gravity = 48;
        const double Restitution = 0.42, Friction = 0.3, Step = 1.0 / 480.0, MaxSeconds = 3.2;

        public int Value;
        public ulong Seed;
        /// <summary>Position of the die's centre in each frame (resting at (0, 0.5, 0)).</summary>
        public readonly List<Vec3> Positions = new List<Vec3>();
        /// <summary>Rotation of the die in each frame, already relabelled so <see cref="Value"/> ends on top.</summary>
        public readonly List<Quat> Rotations = new List<Quat>();
        /// <summary>When the die strikes the table, and how hard (0..1), for the clack sounds and dust puffs.</summary>
        public readonly List<double> HitTimes = new List<double>();
        public readonly List<double> HitStrengths = new List<double>();
        /// <summary>The face that physically landed on top before relabelling (for tests).</summary>
        public int PhysicalTop;
        /// <summary>How far the die travelled across the table, start to rest.</summary>
        public double Travel;

        public double Duration => (Positions.Count - 1) * FrameTime;
        public int FrameCount => Positions.Count;

        /// <summary>Outward normal of each face in the die's own space, matching the 3D die mesh and its atlas.</summary>
        public static Vec3 FaceNormal(int value)
        {
            switch (value)
            {
                case 1: return new Vec3(0, 1, 0);
                case 6: return new Vec3(0, -1, 0);
                case 2: return new Vec3(0, 0, 1);
                case 5: return new Vec3(0, 0, -1);
                case 3: return new Vec3(1, 0, 0);
                default: return new Vec3(-1, 0, 0);
            }
        }

        /// <summary>The face pointing most nearly straight up for a die turned by <paramref name="q"/>.</summary>
        public static int TopFace(Quat q)
        {
            int best = 1; double bestDot = -2;
            for (int v = 1; v <= 6; v++)
            {
                double d = q.Rotate(FaceNormal(v)).Y;
                if (d > bestDot) { bestDot = d; best = v; }
            }
            return best;
        }

        /// <summary>
        /// A quarter or half turn about one of the die's own axes that carries face <paramref name="from"/>'s normal onto
        /// face <paramref name="to"/>'s. Turning the die's labels this way leaves its shape exactly where it was.
        /// </summary>
        public static Quat Relabel(int from, int to)
        {
            var a = FaceNormal(from); var b = FaceNormal(to);
            double d = Vec3.Dot(a, b);
            if (d > 0.5) return Quat.Identity;
            if (d < -0.5)
            {
                // Opposite faces: half turn about an axis of the cube at right angles to both.
                var axis = Math.Abs(a.Y) > 0.5 ? new Vec3(1, 0, 0) : new Vec3(0, 1, 0);
                return Quat.AxisAngle(axis, Math.PI);
            }
            return Quat.AxisAngle(Vec3.Cross(a, b), Math.PI / 2);
        }

        /// <summary>Simulates a throw for a value the rules already rolled. Deterministic for a given seed.</summary>
        public static DiceTumble Throw(int value, ulong seed, double maxTravel = 4.2)
        {
            if (value < 1 || value > 6) throw new ArgumentOutOfRangeException(nameof(value));
            DiceTumble best = null;
            // Most throws come to rest within the travel limit; if one wanders too far, throw again with the next seed.
            for (int attempt = 0; attempt < 8; attempt++)
            {
                var t = Simulate(value, seed + (ulong)attempt * 0x9E3779B97F4A7C15UL);
                if (best == null || t.Travel < best.Travel) best = t;
                if (t.Travel <= maxTravel && t.HitTimes.Count >= 2) return t;
            }
            return best;
        }

        static DiceTumble Simulate(int value, ulong seed)
        {
            var rng = new DeterministicRandom(seed == 0 ? 1UL : seed);
            double R(double lo, double hi) => lo + (hi - lo) * rng.NextDouble();

            // Thrown from about 2.6 die widths up, moving along +X and down, spinning hard about a random axis.
            var p = new Vec3(0, R(2.2, 3.0), R(-0.4, 0.4));
            var v = new Vec3(R(5.2, 7.2), R(-3.0, -1.0), R(-0.8, 0.8));
            // A uniformly random starting turn (Shoemake's method), so no face is favoured before the throw.
            double u1 = rng.NextDouble(), u2 = R(0, Math.PI * 2), u3 = R(0, Math.PI * 2);
            var q = new Quat(Math.Sqrt(1 - u1) * Math.Sin(u2), Math.Sqrt(1 - u1) * Math.Cos(u2), Math.Sqrt(u1) * Math.Sin(u3), Math.Sqrt(u1) * Math.Cos(u3));
            var w = new Vec3(R(-7, 7), R(-8, 8), R(-20, -10));   // mostly a forward roll about -Z, so it tumbles along +X

            var tumble = new DiceTumble { Value = value, Seed = seed };
            var poss = new List<Vec3>(); var rots = new List<Quat>();
            var start = p;
            double time = 0, nextFrame = 0, still = 0, lastHit = -1;
            const double invMass = 1.0, invInertia = 6.0; // solid cube of side 1, mass 1: I = 1/6, the same about any axis
            var corners = new Vec3[8];
            for (int i = 0; i < 8; i++) corners[i] = new Vec3((i & 1) == 0 ? -0.5 : 0.5, (i & 2) == 0 ? -0.5 : 0.5, (i & 4) == 0 ? -0.5 : 0.5);

            while (time < MaxSeconds)
            {
                if (time >= nextFrame - 1e-9) { poss.Add(p); rots.Add(q); nextFrame += FrameTime; }

                v = v + new Vec3(0, -Gravity, 0) * Step;
                p = p + v * Step;
                // Integrate the spin: dq/dt = 0.5 * (0, w) * q.
                var wq = new Quat(w.X, w.Y, w.Z, 0) * q;
                q = new Quat(q.X + 0.5 * Step * wq.X, q.Y + 0.5 * Step * wq.Y, q.Z + 0.5 * Step * wq.Z, q.W + 0.5 * Step * wq.W).Normalized;

                bool touching = false;
                double impact = 0;
                for (int iter = 0; iter < 2; iter++)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        var r = q.Rotate(corners[i]);
                        double y = p.Y + r.Y;
                        if (y > 0) continue;
                        touching = true;
                        var n = new Vec3(0, 1, 0);
                        var vp = v + Vec3.Cross(w, r);
                        double vn = vp.Y;
                        if (vn < 0)
                        {
                            var rn = Vec3.Cross(r, n);
                            double k = invMass + invInertia * Vec3.Dot(Vec3.Cross(rn, r), n);
                            double e = -vn > 0.8 ? Restitution : 0.0;
                            double j = -(1 + e) * vn / k;
                            v = v + n * (j * invMass);
                            w = w + rn * (j * invInertia);
                            if (iter == 0) impact = Math.Max(impact, -vn);
                            // Friction against the sliding of this corner.
                            vp = v + Vec3.Cross(w, r);
                            var vt = vp - n * vp.Y;
                            double vtl = vt.Length;
                            if (vtl > 1e-6)
                            {
                                var tdir = vt * (1.0 / vtl);
                                var rt = Vec3.Cross(r, tdir);
                                double kt = invMass + invInertia * Vec3.Dot(Vec3.Cross(rt, r), tdir);
                                double jt = Math.Min(vtl / kt, Friction * j);
                                v = v - tdir * (jt * invMass);
                                w = w - rt * (jt * invInertia);
                            }
                        }
                        // Push the die back out of the table.
                        p = new Vec3(p.X, p.Y - y * 0.8, p.Z);
                    }
                }
                if (impact > 1.2 && time - lastHit > 0.06)
                {
                    tumble.HitTimes.Add(time);
                    tumble.HitStrengths.Add(Math.Min(1.0, impact / 8.0));
                    lastHit = time;
                }
                if (touching)
                {
                    // Rolling resistance and a little air drag so it settles like felt-on-wood rather than ice.
                    w = w * (1 - 0.5 * Step);
                    v = new Vec3(v.X * (1 - 0.4 * Step), v.Y, v.Z * (1 - 0.4 * Step));
                }
                time += Step;

                double up = q.Rotate(FaceNormal(TopFace(q))).Y;
                bool resting = touching && v.Length < 0.12 && w.Length < 0.35 && up > 0.995;
                still = resting ? still + Step : 0;
                if (still > 0.12) break;
            }

            // Ease the last few frames onto a perfectly flat face at exactly table height (in case it stopped a hair tilted).
            int top = TopFace(q);
            var flat = FlatOn(q, top);
            var rest = new Vec3(p.X, 0.5, p.Z);
            poss.Add(p); rots.Add(q);
            int settle = Math.Min(10, poss.Count - 1);
            for (int i = 0; i < settle; i++)
            {
                int f = poss.Count - settle + i;
                double u = (i + 1) / (double)settle;
                u = u * u * (3 - 2 * u);
                rots[f] = Quat.Slerp(rots[f], flat, u);
                var pp = poss[f];
                poss[f] = new Vec3(pp.X, pp.Y + (rest.Y - pp.Y) * u, pp.Z);
            }
            poss[poss.Count - 1] = rest; rots[rots.Count - 1] = flat;

            // Relabel the faces so the rolled value is on top, and move the throw so it ends at the origin.
            tumble.PhysicalTop = top;
            var relabel = Relabel(value, top);
            for (int i = 0; i < poss.Count; i++)
            {
                tumble.Positions.Add(new Vec3(poss[i].X - rest.X, poss[i].Y, poss[i].Z - rest.Z));
                tumble.Rotations.Add((rots[i] * relabel).Normalized);
            }
            tumble.Travel = Math.Sqrt((rest.X - start.X) * (rest.X - start.X) + (rest.Z - start.Z) * (rest.Z - start.Z));
            return tumble;
        }

        /// <summary>The nearest rotation to <paramref name="q"/> that sits face <paramref name="top"/> exactly flat.</summary>
        static Quat FlatOn(Quat q, int top)
        {
            var n = q.Rotate(FaceNormal(top));
            var up = new Vec3(0, 1, 0);
            var axis = Vec3.Cross(n, up);
            double s = axis.Length, c = Vec3.Dot(n, up);
            if (s < 1e-9) return q;
            var fix = Quat.AxisAngle(axis, Math.Atan2(s, c));
            return (fix * q).Normalized;
        }

        /// <summary>Linear position and rotation at time <paramref name="t"/> seconds into the throw.</summary>
        public void Sample(double t, out Vec3 pos, out Quat rot)
        {
            if (Positions.Count == 0) { pos = new Vec3(0, 0.5, 0); rot = Quat.Identity; return; }
            double f = Math.Max(0, t / FrameTime);
            int i = (int)Math.Floor(f);
            if (i >= Positions.Count - 1) { pos = Positions[Positions.Count - 1]; rot = Rotations[Rotations.Count - 1]; return; }
            double u = f - i;
            var a = Positions[i]; var b = Positions[i + 1];
            pos = new Vec3(a.X + (b.X - a.X) * u, a.Y + (b.Y - a.Y) * u, a.Z + (b.Z - a.Z) * u);
            rot = Quat.Slerp(Rotations[i], Rotations[i + 1], u);
        }

        /// <summary>
        /// The seed a view uses for a roll: taken from the match itself (how many dice have been rolled and the dice
        /// generator's state), so the same match always shows the same throw, on any device.
        /// </summary>
        public static ulong SeedFor(MatchState s)
        {
            ulong x = (s.Dice?.State ?? 1UL) ^ ((ulong)s.RollHistory.Count * 0xD1B54A32D192ED03UL);
            x ^= x >> 33; x *= 0xFF51AFD7ED558CCDUL; x ^= x >> 33;
            return x == 0 ? 1UL : x;
        }
    }
}
