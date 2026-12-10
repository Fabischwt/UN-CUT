using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// UN//CUT – legacy room layout data. Painter2D room rendering is disabled.
namespace Uncut
{
    public class RoomView : VisualElement
    {
        // Station objects in room coordinates (also used for hotspots and camera targets).
        public static readonly Dictionary<string, Rect> Spots = new Dictionary<string, Rect>
        {
            { "video", new Rect(440, 236, 390, 330) },
            { "research", new Rect(862, 404, 290, 210) },
            { "board", new Rect(850, 56, 530, 344) },
            { "timeline", new Rect(150, 548, 270, 92) },
            { "publish", new Rect(1160, 416, 262, 200) },
            { "phone", new Rect(724, 590, 120, 60) },
        };

        // State that changes the picture.
        public int clockMinutes = 17 * 60 + 42;  // time of day
        public int evidenceCount = 1;
        public int connectionCount;
        public int researchDone;
        public int reportLines;
        public int timelinePlaced;

        readonly HashSet<string> locked = new HashSet<string>();

        // Locked stations are dimmed in the room until their act begins.
        public void SetLocked(string id, bool isLocked)
        {
            bool changed = isLocked ? locked.Add(id) : locked.Remove(id);
            if (changed) MarkDirtyRepaint();
        }

        public RoomView()
        {
            AddToClassList("room");
            pickingMode = PickingMode.Ignore;
        }

        // 0 = bright day, 1 = night.
        public float Darkness => clockMinutes < 9 * 60
            ? Mathf.Clamp01((8 * 60 + 15 - clockMinutes) / 90f) * 0.6f
            : Mathf.Clamp01((clockMinutes - 16 * 60 - 30) / 150f);

        // ------------------------------------------------------------------ colours
        static Color H(string hex, float a = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = a;
            return c;
        }

        static readonly (int min, Color top, Color bottom)[] Sky =
        {
            (6 * 60 + 30, H("#1e2a55"), H("#d98a6a")),
            (7 * 60 + 30, H("#40609a"), H("#f2b48a")),
            (8 * 60 + 30, H("#5a8cc8"), H("#e9d3b8")),
            (11 * 60, H("#4f86c6"), H("#a8cdea")),
            (15 * 60, H("#5a8cc4"), H("#bcd6e6")),
            (17 * 60, H("#6d7fb5"), H("#f0c38c")),
            (17 * 60 + 45, H("#4a4f8c"), H("#ef9a62")),
            (18 * 60 + 15, H("#2b2d63"), H("#c4687a")),
            (18 * 60 + 45, H("#151838"), H("#5a3b66")),
            (20 * 60, H("#0b0e22"), H("#1f2240")),
        };

        (Color top, Color bottom) SkyAt(int minute)
        {
            if (minute <= Sky[0].min) return (Sky[0].top, Sky[0].bottom);
            for (int i = 1; i < Sky.Length; i++)
            {
                if (minute <= Sky[i].min)
                {
                    float t = (minute - Sky[i - 1].min) / (float)(Sky[i].min - Sky[i - 1].min);
                    return (Color.Lerp(Sky[i - 1].top, Sky[i].top, t), Color.Lerp(Sky[i - 1].bottom, Sky[i].bottom, t));
                }
            }
            return (Sky[Sky.Length - 1].top, Sky[Sky.Length - 1].bottom);
        }

        // ------------------------------------------------------------------ primitives
        static Vector2 V(float x, float y) => new Vector2(x, y);

        static void Poly(Painter2D p, Color c, params Vector2[] pts)
        {
            p.fillColor = c;
            p.BeginPath();
            p.MoveTo(pts[0]);
            for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
            p.ClosePath();
            p.Fill();
        }

        static void Box(Painter2D p, float x, float y, float w, float h, Color c) => Poly(p, c, V(x, y), V(x + w, y), V(x + w, y + h), V(x, y + h));

        static void RBox(Painter2D p, float x, float y, float w, float h, float r, Color c)
        {
            r = Mathf.Min(r, w / 2, h / 2);
            p.fillColor = c;
            p.BeginPath();
            p.MoveTo(V(x + r, y));
            p.ArcTo(V(x + w, y), V(x + w, y + h), r);
            p.ArcTo(V(x + w, y + h), V(x, y + h), r);
            p.ArcTo(V(x, y + h), V(x, y), r);
            p.ArcTo(V(x, y), V(x + w, y), r);
            p.ClosePath();
            p.Fill();
        }

        static void Circle(Painter2D p, float cx, float cy, float r, Color c)
        {
            p.fillColor = c;
            p.BeginPath();
            p.Arc(V(cx, cy), r, Angle.Degrees(0), Angle.Degrees(360));
            p.ClosePath();
            p.Fill();
        }

        static void Ellipse(Painter2D p, float cx, float cy, float rx, float ry, Color c)
        {
            var pts = new Vector2[36];
            for (int i = 0; i < pts.Length; i++)
            {
                float a = i * Mathf.PI * 2 / pts.Length;
                pts[i] = V(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry);
            }
            Poly(p, c, pts);
        }

        static void Line(Painter2D p, Vector2 a, Vector2 b, float w, Color c)
        {
            p.strokeColor = c;
            p.lineWidth = w;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(a);
            p.LineTo(b);
            p.Stroke();
        }

        static void Curve(Painter2D p, Vector2 a, Vector2 b, float sag, float w, Color c)
        {
            p.strokeColor = c;
            p.lineWidth = w;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(a);
            p.QuadraticCurveTo(V((a.x + b.x) / 2, Mathf.Max(a.y, b.y) + sag), b);
            p.Stroke();
        }

        static void LinearFill(Painter2D p, Color a, Color b, Vector2 from, Vector2 to, params Vector2[] pts)
        {
            p.fillGradient = FillGradient.MakeLinearGradient(a, b, from, to, AddressMode.Clamp);
            p.BeginPath();
            p.MoveTo(pts[0]);
            for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
            p.ClosePath();
            p.Fill();
            p.fillGradient = default;
        }

        // Soft light: stacked translucent discs (radial gradients ignore alpha in Painter2D).
        static void Glow(Painter2D p, float cx, float cy, float r, Color inner)
        {
            const int layers = 32;
            var c = inner;
            c.a = inner.a / layers * 1.8f;
            for (int i = 0; i < layers; i++)
            {
                float rr = r * (1f - i / (float)layers);
                Circle(p, cx, cy, rr, c);
            }
        }

        static void Rotated(Painter2D p, float cx, float cy, float w, float h, float deg, Color c)
        {
            float a = deg * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            Vector2 R(float x, float y) => V(cx + x * cos - y * sin, cy + x * sin + y * cos);
            Poly(p, c, R(-w / 2, -h / 2), R(w / 2, -h / 2), R(w / 2, h / 2), R(-w / 2, h / 2));
        }

        // ------------------------------------------------------------------ painting
        void Paint(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float dark = Darkness;
            var rng = new System.Random(42);
            float Rnd() => (float)rng.NextDouble();

            // --- wall
            LinearFill(p, H("#2a3247"), H("#1e2536"), V(0, 0), V(0, 560), V(0, 0), V(1440, 0), V(1440, 560), V(0, 560));
            for (int x = 0; x < 1440; x += 48) Box(p, x, 0, 1.5f, 430, H("#ffffff", 0.018f));
            Box(p, 0, 430, 1440, 130, H("#1a2030"));
            Box(p, 0, 428, 1440, 5, H("#38425a"));

            // --- window with sky and skyline
            var sky = SkyAt(clockMinutes);
            Box(p, 62, 52, 346, 346, H("#151a27"));
            LinearFill(p, sky.top, sky.bottom, V(0, 66), V(0, 384), V(76, 66), V(394, 66), V(394, 384), V(76, 384));
            float sunY = Mathf.Lerp(150, 400, Mathf.Clamp01((clockMinutes - 15 * 60) / 240f));
            if (dark < 0.85f) Glow(p, 300, sunY, 70, H("#ffe2a8", 0.55f * (1 - dark)));
            if (dark < 0.85f) Circle(p, 300, sunY, 22, H("#fff1cf", 0.85f * (1 - dark)));
            if (dark > 0.6f) Circle(p, 140, 120, 14, H("#f2efe4", (dark - 0.6f) * 2f));
            float[] bx = { 76, 112, 150, 196, 232, 268, 310, 348 };
            float[] bh = { 150, 210, 120, 250, 170, 220, 140, 190 };
            for (int i = 0; i < bx.Length; i++)
            {
                float w = i < bx.Length - 1 ? bx[i + 1] - bx[i] + 2 : 394 - bx[i];
                float top = 384 - bh[i];
                Box(p, bx[i], top, w, bh[i], Color.Lerp(H("#4a5a7a"), H("#0f1424"), 0.35f + dark * 0.65f));
                for (float wy = top + 10; wy < 376; wy += 16)
                    for (float wx = bx[i] + 6; wx < bx[i] + w - 8; wx += 12)
                        if (Rnd() < 0.25f + dark * 0.4f) Box(p, wx, wy, 5, 7, H("#ffd98a", 0.15f + dark * 0.75f));
            }
            Box(p, 228, 66, 6, 318, H("#151a27"));
            Box(p, 76, 222, 318, 6, H("#151a27"));
            Box(p, 52, 398, 366, 14, H("#39435a"));
            // plant on the sill
            RBox(p, 330, 362, 44, 38, 6, H("#9a5b3a"));
            for (int i = 0; i < 6; i++) Rotated(p, 352 + (i - 2.5f) * 7, 342 - (i % 2) * 8, 10, 46, (i - 2.5f) * 16, H(i % 2 == 0 ? "#3f7d5a" : "#2f6648"));

            // --- wall clock
            Circle(p, 540, 122, 54, H("#151a27"));
            Circle(p, 540, 122, 47, H("#ece6d8"));
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6;
                var dir = V(Mathf.Sin(a), -Mathf.Cos(a));
                Line(p, V(540, 122) + dir * 38, V(540, 122) + dir * (i % 3 == 0 ? 30 : 34), i % 3 == 0 ? 3 : 1.5f, H("#2a3247"));
            }
            float hour = (clockMinutes / 60f) % 12f, minute = clockMinutes % 60;
            float ha = hour / 12f * Mathf.PI * 2, ma = minute / 60f * Mathf.PI * 2;
            Line(p, V(540, 122), V(540, 122) + V(Mathf.Sin(ha), -Mathf.Cos(ha)) * 22, 4, H("#1e2536"));
            Line(p, V(540, 122), V(540, 122) + V(Mathf.Sin(ma), -Mathf.Cos(ma)) * 33, 2.5f, H("#1e2536"));
            Circle(p, 540, 122, 4, H("#c8483c"));

            // --- framed poster
            Box(p, 650, 60, 150, 118, H("#151a27"));
            Box(p, 658, 68, 134, 102, H("#e9e2d0"));
            Box(p, 668, 78, 114, 16, H("#2a3247"));
            for (int i = 0; i < 5; i++) Box(p, 668, 104 + i * 11, i == 4 ? 60 : 114, 4, H("#9aa1ad"));

            // --- pinboard
            Box(p, 850, 56, 530, 344, H("#5b3d27"));
            LinearFill(p, H("#b48a5c"), H("#9a7148"), V(0, 70), V(0, 386), V(864, 70), V(1366, 70), V(1366, 386), V(864, 386));
            for (int i = 0; i < 260; i++) Circle(p, 866 + Rnd() * 498, 72 + Rnd() * 312, 1 + Rnd() * 1.5f, H("#6e4e30", 0.35f));
            int notes = Mathf.Clamp(evidenceCount, 1, 12);
            var notePos = new List<Vector2>();
            for (int i = 0; i < notes; i++)
            {
                float nx = 920 + (i % 4) * 118 + (Rnd() - 0.5f) * 18;
                float ny = 120 + (i / 4) * 96 + (Rnd() - 0.5f) * 14;
                notePos.Add(V(nx, ny));
                Rotated(p, nx + 3, ny + 4, 84, 62, (Rnd() - 0.5f) * 10, H("#000000", 0.18f));
                Rotated(p, nx, ny, 84, 62, (Rnd() - 0.5f) * 10, i % 3 == 0 ? H("#f2e9d2") : i % 3 == 1 ? H("#e8eef0") : H("#f6e08a"));
                for (int l = 0; l < 3; l++) Box(p, nx - 30, ny - 12 + l * 10, l == 2 ? 36 : 60, 3, H("#7f8792", 0.6f));
            }
            for (int i = 0; i < Mathf.Min(connectionCount, notePos.Count - 1); i++)
                Curve(p, notePos[i] - V(0, 26), notePos[(i * 3 + 1) % notePos.Count] - V(0, 26), 26, 2, H("#c83a32"));
            foreach (var np in notePos) { Circle(p, np.x, np.y - 26, 5, H("#c83a32")); Circle(p, np.x - 1.5f, np.y - 27.5f, 1.6f, H("#ffffff", 0.6f)); }

            // --- darkness over the back wall
            Box(p, 0, 0, 1440, 560, H("#050816", 0.42f * dark));

            // The desk surface and front are supplied by the scene prefab.

            // --- folder stack (timeline)
            for (int i = 0; i < 4; i++)
            {
                float fy = 600 - i * 11;
                Rotated(p, 285 + (i % 2) * 6, fy, 240, 26, (i % 2 == 0 ? -1.2f : 1f), i % 2 == 0 ? H("#d6ab62") : H("#c69548"));
                Box(p, 190 + i * 24, fy - 20, 46, 9, i % 2 == 0 ? H("#d6ab62") : H("#c69548"));
            }
            for (int i = 0; i < Mathf.Min(timelinePlaced, 4); i++) Box(p, 196 + i * 24, fy0(i), 34, 3, H("#c83a32"));
            float fy0(int i) => 600 - i * 11 - 18;

            // --- coffee mug
            Ellipse(p, 445, 604, 26, 7, H("#000000", 0.2f));
            RBox(p, 420, 556, 46, 48, 6, H("#d9dde3"));
            Ellipse(p, 443, 558, 23, 6, H("#3b2416"));
            p.strokeColor = H("#d9dde3"); p.lineWidth = 6; p.BeginPath(); p.Arc(V(468, 578), 12, Angle.Degrees(-80), Angle.Degrees(80)); p.Stroke();
            Box(p, 426, 572, 34, 10, H("#c83a32"));

            // --- monitor (video)
            Ellipse(p, 635, 566, 92, 12, H("#000000", 0.25f));
            Poly(p, H("#232a36"), V(612, 500), V(658, 500), V(668, 560), V(602, 560));
            Ellipse(p, 635, 560, 80, 10, H("#2c3442"));
            RBox(p, 448, 244, 374, 270, 14, H("#151a22"));
            RBox(p, 456, 252, 358, 254, 9, H("#232b38"));
            Box(p, 466, 262, 338, 222, H("#06090c"));
            Glow(p, 635, 372, 240, H("#7fd6c4", 0.06f + 0.1f * dark));
            Circle(p, 802, 496, 3, H("#7fe3a1"));

            // --- laptop (research)
            Ellipse(p, 1010, 606, 150, 10, H("#000000", 0.22f));
            Poly(p, H("#b8bfc9"), V(905, 418), V(1115, 418), V(1120, 572), V(900, 572));
            Poly(p, H("#18283a"), V(914, 428), V(1106, 428), V(1110, 562), V(910, 562));
            Box(p, 914, 428, 192, 16, H("#2c4058"));
            for (int i = 0; i < 4; i++)
            {
                bool done = i < researchDone;
                RBox(p, 924 + (i % 2) * 92, 456 + (i / 2) * 50, 84, 40, 4, done ? H("#2f6a5d") : H("#24364c"));
                if (done) Line(p, V(940 + (i % 2) * 92, 476 + (i / 2) * 50), V(950 + (i % 2) * 92, 486 + (i / 2) * 50), 3, H("#9fe7d1"));
            }
            Glow(p, 1010, 495, 150, H("#7fb6ff", 0.05f + 0.08f * dark));
            Poly(p, H("#9aa3ae"), V(880, 572), V(1140, 572), V(1162, 600), V(858, 600));
            Box(p, 960, 588, 100, 6, H("#848d98"));

            // --- typewriter (report)
            float paperLines = Mathf.Clamp(reportLines, 0, 7);
            Rotated(p, 1290, 450, 150, 96, -1.5f, H("#f1ebdc"));
            for (int i = 0; i < paperLines; i++) Box(p, 1226, 416 + i * 9, i % 3 == 2 ? 70 : 120, 3, H("#3a3a3a", 0.7f));
            Ellipse(p, 1290, 612, 140, 12, H("#000000", 0.25f));
            RBox(p, 1180, 480, 220, 26, 10, H("#2d3a33"));
            Box(p, 1170, 488, 240, 10, H("#1b231f"));
            Circle(p, 1172, 493, 9, H("#1b231f"));
            Circle(p, 1408, 493, 9, H("#1b231f"));
            Poly(p, H("#3d4d44"), V(1176, 506), V(1404, 506), V(1420, 604), V(1160, 604));
            for (int row = 0; row < 3; row++)
                for (int k = 0; k < 10 - row; k++)
                    Circle(p, 1206 + row * 9 + k * 22, 532 + row * 22, 7, H("#e6e1d2"));
            Box(p, 1236, 590, 108, 8, H("#e6e1d2"));

            // --- phone lying on the desk
            Rotated(p, 784, 624, 104, 52, -6, H("#000000", 0.28f));
            Rotated(p, 782, 618, 100, 48, -6, H("#0f1318"));
            Rotated(p, 782, 618, 88, 38, -6, H("#1d2a35"));

            // --- desk lamp + light
            Ellipse(p, 196, 562, 60, 10, H("#000000", 0.25f));
            Ellipse(p, 196, 556, 52, 9, H("#2b3242"));
            Line(p, V(196, 552), V(150, 452), 9, H("#2b3242"));
            Line(p, V(150, 452), V(248, 372), 9, H("#2b3242"));
            Circle(p, 150, 452, 8, H("#3a4357"));
            Poly(p, H("#c8483c"), V(232, 352), V(292, 372), V(300, 418), V(222, 400));
            float lamp = 0.35f + 0.65f * dark;
            Poly(p, H("#ffd27a", 0.06f * lamp), V(226, 404), V(300, 420), V(470, 640), V(60, 640));
            Glow(p, 270, 600, 330, H("#ffcf7a", 0.22f * lamp));
            Glow(p, 264, 410, 60, H("#fff0c8", 0.6f * lamp));

            foreach (var id in locked)
                if (Spots.TryGetValue(id, out var r)) RBox(p, r.x, r.y, r.width, r.height, 14, H("#05070d", 0.55f));
        }
    }
}
