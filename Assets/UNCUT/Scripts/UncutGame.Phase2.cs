using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// UN//CUT – phase 2: framing clues in the video, reverse image search, interviews, the spread network,
// an optional real-time clock and Kim as a desk figure that can be wrong.
namespace Uncut
{
    // ------------------------------------------------------------------ spread network
    public class NetworkView : VisualElement
    {
        public const int NodeCount = 64;
        readonly List<Vector2> pos = new List<Vector2>();
        readonly List<int> group = new List<int>();
        readonly List<(int a, int b)> edges = new List<(int, int)>();
        readonly int[] rank = new int[NodeCount];     // position in the spreading order
        readonly bool mini;
        float infected, corrected;
        IVisualElementScheduledItem anim;

        static readonly Vector2[] Centers = { new Vector2(0.15f, 0.36f), new Vector2(0.40f, 0.70f), new Vector2(0.63f, 0.30f), new Vector2(0.86f, 0.66f) };
        static readonly int[] Sizes = { 10, 16, 18, 20 };

        public NetworkView(CaseData c, bool mini, Func<VisualElement, string, string, Label> txt = null)
        {
            this.mini = mini;
            AddToClassList("network");
            pickingMode = PickingMode.Ignore;
            var rng = new System.Random(c.id.GetHashCode() & 0x7fffffff);
            for (int g = 0; g < 4; g++)
                for (int i = 0; i < Sizes[g]; i++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2, d = Mathf.Sqrt((float)rng.NextDouble());
                    pos.Add(Centers[g] + new Vector2(Mathf.Cos(a) * 0.1f, Mathf.Sin(a) * 0.17f) * d);
                    group.Add(g);
                }
            // Links inside each group, a few bridges between groups.
            for (int i = 0; i < NodeCount; i++)
            {
                var same = Enumerable.Range(0, NodeCount).Where(j => j != i && group[j] == group[i]).OrderBy(j => (pos[j] - pos[i]).sqrMagnitude).Take(3);
                foreach (var j in same) if (!edges.Contains((j, i))) edges.Add((i, j));
            }
            for (int g = 0; g < 3; g++)
                for (int k = 0; k < 3; k++)
                {
                    var a = Enumerable.Range(0, NodeCount).Where(j => group[j] == g).ElementAt(rng.Next(Sizes[g]));
                    var b = Enumerable.Range(0, NodeCount).Where(j => group[j] == g + 1).ElementAt(rng.Next(Sizes[g + 1]));
                    edges.Add((a, b));
                }
            // Spreading order: breadth-first from the first account.
            var adj = Enumerable.Range(0, NodeCount).Select(_ => new List<int>()).ToList();
            foreach (var (a, b) in edges) { adj[a].Add(b); adj[b].Add(a); }
            var seen = new bool[NodeCount];
            var queue = new Queue<int>();
            queue.Enqueue(0); seen[0] = true;
            int r = 0;
            while (r < NodeCount)
            {
                if (queue.Count == 0) { int next = Array.IndexOf(seen, false); seen[next] = true; queue.Enqueue(next); }
                int n = queue.Dequeue();
                rank[n] = r++;
                foreach (var m in adj[n].OrderBy(_ => rng.Next())) if (!seen[m]) { seen[m] = true; queue.Enqueue(m); }
            }
            if (!mini && txt != null && c.networkGroups != null)
                for (int g = 0; g < 4; g++)
                {
                    var l = txt(this, c.networkGroups[g], "network-label f-mono");
                    l.style.left = Length.Percent(Centers[g].x * 100);
                    l.style.top = Length.Percent(Mathf.Max(0, Centers[g].y - 0.22f) * 100);
                }
            generateVisualContent += Paint;
        }

        public void AnimateTo(int inf, int cor, int fromInf, int fromCor)
        {
            anim?.Pause();
            infected = fromInf; corrected = fromCor;
            float start = Time.realtimeSinceStartup;
            anim = schedule.Execute(() =>
            {
                float t = Mathf.Clamp01((Time.realtimeSinceStartup - start) / 1.8f);
                float e = 1 - Mathf.Pow(1 - t, 3);
                infected = Mathf.Lerp(fromInf, inf, e);
                corrected = Mathf.Lerp(fromCor, cor, Mathf.Clamp01(e * 1.2f - 0.2f));
                MarkDirtyRepaint();
                if (t >= 1) anim.Pause();
            }).Every(30);
        }

        void Paint(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            var size = contentRect.size;
            if (size.x < 10) return;
            Vector2 P(int i) => new Vector2(pos[i].x * size.x, pos[i].y * size.y);
            var red = new Color(1f, 0.43f, 0.38f); var green = new Color(0.37f, 0.83f, 0.6f); var idle = new Color(0.55f, 0.6f, 0.7f, 0.55f);
            Color NodeColor(int i) => rank[i] < corrected ? green : rank[i] < infected ? red : idle;
            foreach (var (a, b) in edges)
            {
                var ca = NodeColor(a); var cb = NodeColor(b);
                var c = ca == cb && ca != idle ? new Color(ca.r, ca.g, ca.b, 0.45f) : new Color(0.55f, 0.6f, 0.7f, 0.18f);
                p.strokeColor = c; p.lineWidth = mini ? 1 : 1.5f;
                p.BeginPath(); p.MoveTo(P(a)); p.LineTo(P(b)); p.Stroke();
            }
            for (int i = 0; i < NodeCount; i++)
            {
                float r = (mini ? 3f : 5.5f) * (rank[i] == 0 ? 1.7f : 1f);
                p.fillColor = NodeColor(i);
                p.BeginPath(); p.Arc(P(i), r, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            }
        }
    }

    // ------------------------------------------------------------------ Kim on the desk
    public class KimView : VisualElement
    {
        public string mood = "idle";
        public bool blink, mouth;

        public KimView()
        {
            AddToClassList("kim-view");
            generateVisualContent += Paint;
        }

        static void RBox(Painter2D p, Rect r, float rad, Color c)
        {
            p.fillColor = c;
            p.BeginPath();
            p.MoveTo(new Vector2(r.xMin + rad, r.yMin));
            p.ArcTo(new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), rad);
            p.ArcTo(new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax), rad);
            p.ArcTo(new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin), rad);
            p.ArcTo(new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), rad);
            p.ClosePath();
            p.Fill();
        }

        static void Dot(Painter2D p, Vector2 c, float r, Color col)
        {
            p.fillColor = col; p.BeginPath(); p.Arc(c, r, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
        }

        void Paint(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float w = contentRect.width, h = contentRect.height;
            if (w < 4) return;
            var glow = mood == "worried" ? new Color(1f, 0.6f, 0.35f) : mood == "oops" ? new Color(1f, 0.45f, 0.4f) : new Color(0.44f, 0.83f, 0.9f);
            // antenna
            p.strokeColor = new Color(0.25f, 0.3f, 0.4f); p.lineWidth = 2;
            p.BeginPath(); p.MoveTo(new Vector2(w / 2, 14)); p.LineTo(new Vector2(w / 2, 4)); p.Stroke();
            Dot(p, new Vector2(w / 2, 4), 3.2f, glow);
            // shadow, body, face screen
            RBox(p, new Rect(4, h - 8, w - 8, 8), 4, new Color(0, 0, 0, 0.3f));
            RBox(p, new Rect(2, 14, w - 4, h - 20), 10, new Color(0.13f, 0.16f, 0.22f));
            RBox(p, new Rect(7, 20, w - 14, 30), 7, new Color(0.04f, 0.09f, 0.11f));
            RBox(p, new Rect(10, h - 16, w - 20, 4), 2, new Color(glow.r, glow.g, glow.b, 0.8f));
            var l = new Vector2(w / 2 - 10, 35); var r = new Vector2(w / 2 + 10, 35);
            p.strokeColor = glow; p.lineWidth = 2.6f; p.lineCap = LineCap.Round;
            switch (mood)
            {
                case "happy":
                    foreach (var e in new[] { l, r }) { p.BeginPath(); p.Arc(e + new Vector2(0, 3), 5, Angle.Degrees(200), Angle.Degrees(340)); p.Stroke(); }
                    break;
                case "worried":
                    Dot(p, l + new Vector2(0, 2), 3.2f, glow); Dot(p, r + new Vector2(0, 2), 3.2f, glow);
                    p.BeginPath(); p.MoveTo(l + new Vector2(-5, -8)); p.LineTo(l + new Vector2(4, -5)); p.Stroke();
                    p.BeginPath(); p.MoveTo(r + new Vector2(5, -8)); p.LineTo(r + new Vector2(-4, -5)); p.Stroke();
                    break;
                case "oops":
                    Dot(p, l, 4, glow);
                    p.BeginPath(); p.MoveTo(r + new Vector2(-4, -4)); p.LineTo(r + new Vector2(3, 0)); p.LineTo(r + new Vector2(-4, 4)); p.Stroke();
                    Dot(p, new Vector2(w - 9, 24), 2.4f, new Color(0.6f, 0.85f, 1f));
                    break;
                default:
                    if (blink) { p.BeginPath(); p.MoveTo(l - new Vector2(4, 0)); p.LineTo(l + new Vector2(4, 0)); p.Stroke(); p.BeginPath(); p.MoveTo(r - new Vector2(4, 0)); p.LineTo(r + new Vector2(4, 0)); p.Stroke(); }
                    else { Dot(p, l, 4.2f, glow); Dot(p, r, 4.2f, glow); }
                    break;
            }
            if (mood == "talk" && mouth) RBox(p, new Rect(w / 2 - 6, 42, 12, 4), 2, glow);
        }
    }

    public partial class UncutGame
    {
        // ------------------------------------------------------------------ state
        Rect? markRect;
        VisualElement markLayer, markBox;
        Label markHint, liveLabel;
        bool realtimeOn;
        float realtimeAcc;
        const float SECONDS_PER_MINUTE = 7f;
        KimView kimView;
        float kimMoodUntil;
        bool kimErrorPending;
        bool minigameOpen, minigameLocked;

        void ResetPhase2()
        {
            markRect = null;
            realtimeAcc = 0;
            kimErrorPending = false;
            minigameOpen = minigameLocked = false;
            SetKimMood("idle", 0);
        }

        void UpdatePhase2()
        {
            // Optional real-time clock: the newsroom does not wait for you.
            if (realtimeOn && currentScreen == "game" && !published && !deadline && !(dialogOpen && !minigameOpen))
            {
                realtimeAcc += Time.unscaledDeltaTime;
                if (realtimeAcc >= SECONDS_PER_MINUTE)
                {
                    realtimeAcc -= SECONDS_PER_MINUTE;
                    SpendTime(1);
                    if (deadline && minigameOpen) ForceCloseMinigame();
                }
            }
            if (kimView != null && Time.time > kimMoodUntil)
            {
                string baseMood = !published && (minutes >= 33 || rumor >= 5) ? "worried" : "idle";
                if (kimView.mood != baseMood) { kimView.mood = baseMood; kimView.MarkDirtyRepaint(); }
            }
        }

        // ======================================================================
        // Framing a clue in the video
        // ======================================================================
        void BuildMarkLayer(VisualElement stageEl)
        {
            markLayer = Div(stageEl, "mark-layer");
            markLayer.pickingMode = PickingMode.Position;
            markBox = Div(markLayer, "mark-box");
            markBox.pickingMode = PickingMode.Ignore;
            markBox.style.display = DisplayStyle.None;
            markHint = Txt(markLayer, "▭ Pausieren, dann Rahmen ziehen", "mark-hint f-mono");
            markHint.pickingMode = PickingMode.Ignore;
            bool down = false, dragging = false;
            int pointerId = -1;
            Vector2 start = Vector2.zero;

            markLayer.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || down) return;
                var vr = VideoRect();
                var local = markLayer.WorldToLocal(e.position);
                if (!vr.Contains(local)) return;
                down = true; dragging = false;
                pointerId = e.pointerId;
                start = local;
                markLayer.CapturePointer(e.pointerId);
                e.StopPropagation();
            });
            markLayer.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!down || e.pointerId != pointerId || !markLayer.HasPointerCapture(e.pointerId)) return;
                var p = markLayer.WorldToLocal(e.position);
                if (!dragging && (p - start).magnitude > 6)
                {
                    dragging = true;
                    if (VideoIsPlaying)
                    {
                        videoTime = (float)vp.time;
                        vp.Pause();
                        SyncVideoUI();
                    }
                    markRect = null;
                }
                if (!dragging) return;
                var vr = VideoRect();
                var a = new Vector2(Mathf.Clamp(start.x, vr.xMin, vr.xMax), Mathf.Clamp(start.y, vr.yMin, vr.yMax));
                var b = new Vector2(Mathf.Clamp(p.x, vr.xMin, vr.xMax), Mathf.Clamp(p.y, vr.yMin, vr.yMax));
                PlaceMarkBox(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y)), false);
            });
            markLayer.RegisterCallback<PointerUpEvent>(e =>
            {
                if (!down || e.pointerId != pointerId) return;
                down = false;
                if (markLayer.HasPointerCapture(e.pointerId)) markLayer.ReleasePointer(e.pointerId);
                pointerId = -1;
                e.StopPropagation();
                if (!dragging) { ToggleVideo(); return; }
                var vr = VideoRect();
                var p = markLayer.WorldToLocal(e.position);
                var a = new Vector2(Mathf.Clamp(start.x, vr.xMin, vr.xMax), Mathf.Clamp(start.y, vr.yMin, vr.yMax));
                var b = new Vector2(Mathf.Clamp(p.x, vr.xMin, vr.xMax), Mathf.Clamp(p.y, vr.yMin, vr.yMax));
                var box = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
                var n = new Rect((box.x - vr.x) / vr.width, (box.y - vr.y) / vr.height, box.width / vr.width, box.height / vr.height);
                if (n.width < 0.03f || n.height < 0.03f) { ClearMark(); return; }
                markRect = n;
                PlaceMarkBox(box, true);
                if (!markDrawnOnce) { markDrawnOnce = true; RenderChecklist(); }
                PlayTone("pin", 0.5f);
            });
            markLayer.RegisterCallback<PointerCancelEvent>(e =>
            {
                if (!down || e.pointerId != pointerId) return;
                down = false; dragging = false;
                if (markLayer.HasPointerCapture(e.pointerId)) markLayer.ReleasePointer(e.pointerId);
                pointerId = -1;
                if (markRect == null) ClearMark();
            });
            // Restore an existing frame after the panel was rebuilt.
            void Restore(GeometryChangedEvent _)
            {
                if (markRect == null) return;
                var vr = VideoRect();
                var m = markRect.Value;
                PlaceMarkBox(new Rect(vr.x + m.x * vr.width, vr.y + m.y * vr.height, m.width * vr.width, m.height * vr.height), true);
            }
            markLayer.RegisterCallback<GeometryChangedEvent>(Restore);
        }

        // The 16:9 picture inside the (letterboxed) stage.
        Rect VideoRect()
        {
            float w = markLayer.layout.width, h = markLayer.layout.height;
            float vw = Mathf.Min(w, h * 16f / 9f), vh = vw * 9f / 16f;
            return new Rect((w - vw) / 2, (h - vh) / 2, vw, vh);
        }

        void PlaceMarkBox(Rect r, bool set)
        {
            markBox.style.display = DisplayStyle.Flex;
            markBox.style.left = r.x; markBox.style.top = r.y;
            markBox.style.width = r.width; markBox.style.height = r.height;
            markBox.EnableInClassList("set", set);
            if (markHint != null) markHint.style.display = DisplayStyle.None;
        }

        void ClearMark()
        {
            markRect = null;
            if (markBox != null) markBox.style.display = DisplayStyle.None;
            if (markHint != null) markHint.style.display = DisplayStyle.Flex;
        }

        void FlashMarkHint()
        {
            if (markHint == null) return;
            markHint.AddToClassList("flash");
            markHint.schedule.Execute(() => markHint.RemoveFromClassList("flash")).StartingIn(900);
        }

        // ======================================================================
        // Research entry: some leads open a mini-game first
        // ======================================================================
        void StartResearch(string id)
        {
            if (UncutResearch.AvailableAction(C, gameState, id) == null) return;
            if (C.reverse != null && C.reverse.researchId == id) OpenReverseSearch();
            else if (C.interviews.TryGetValue(id, out var iv)) OpenInterview(iv);
            else ConsumeAction(id);
        }

        VisualElement OpenMinigame(string cls)
        {
            CloseDialog();
            dialogOpen = true;
            minigameOpen = true;
            minigameLocked = false;
            var backdrop = Div(modalRoot, "modal-backdrop");
            var panel = Div(backdrop, "minigame " + cls);
            panel.schedule.Execute(() => panel.AddToClassList("in")).StartingIn(20);
            PlayTone("paper", 0.6f);
            return panel;
        }

        void CloseMinigame()
        {
            minigameOpen = false;
            minigameLocked = false;
            dialogOpen = false;
            modalRoot?.Clear();
        }

        void ForceCloseMinigame()
        {
            CloseMinigame();
            ShowToast("Redaktionsschluss – die Recherche ist abgebrochen.");
        }

        // ---------------------------------------------------------------- reverse image search
        VisualElement Thumb(VisualElement parent, SearchHit hit, string cls)
        {
            var frame = Div(parent, cls);
            var img = Div(frame, "thumb-image");
            var tex = Resources.Load<Texture2D>("UNCUT/" + hit.image);
            if (tex != null) img.style.backgroundImage = new StyleBackground(tex);
            if (hit.mirrored) img.style.scale = new Scale(new Vector3(-1, 1, 1));
            img.style.unityBackgroundImageTintColor = hit.tint;
            if (hit.lowRes) frame.AddToClassList("lowres");
            return frame;
        }

        void OpenReverseSearch()
        {
            var rs = C.reverse;
            var panel = OpenMinigame("reverse-search");
            Txt(panel, "BILDVERGLEICH · LAPTOP", "eyebrow accent f-mono");
            Txt(panel, rs.title, "minigame-title f-serif-bold");
            Txt(panel, rs.intro, "minigame-intro");
            var row = Div(panel, "rs-row");
            var left = Div(row, "rs-still");
            Thumb(left, new SearchHit { image = rs.stillImage }, "rs-still-image");
            Txt(left, rs.stillCaption, "rs-caption f-mono");
            var hits = Div(row, "rs-hits");
            var feedback = Txt(panel, "Wähle den Treffer, der die ursprüngliche Quelle ist.", "rs-feedback");
            var footer = Div(panel, "minigame-footer");
            var cancel = Btn(footer, "Abbrechen", CloseMinigame, "btn outline");
            var rows = new List<VisualElement>();
            foreach (var hit in rs.hits)
            {
                var h = hit;
                var card = Div(hits, "rs-hit");
                rows.Add(card);
                Thumb(card, h, "rs-thumb");
                var meta = Div(card, "rs-meta");
                Txt(meta, h.source, "f-bold");
                Txt(meta, h.date, "f-mono rs-date");
                Txt(meta, h.info, "muted");
                Btn(card, "Das ist die Quelle", () =>
                {
                    if (card.ClassListContains("wrong") || card.ClassListContains("right")) return;
                    minigameLocked = true;
                    cancel.style.display = DisplayStyle.None;
                    feedback.text = h.feedback;
                    if (!h.correct)
                    {
                        card.AddToClassList("wrong");
                        feedback.EnableInClassList("bad", true);
                        PlayTone("fail", 0.8f);
                        ShowToast($"+{rs.wrongCost} Min · Falscher Treffer.");
                        SpendTime(rs.wrongCost);
                        if (deadline) ForceCloseMinigame();
                        return;
                    }
                    card.AddToClassList("right");
                    feedback.EnableInClassList("bad", false);
                    feedback.EnableInClassList("good", true);
                    foreach (var other in rows) other.Query<Label>(className: "rs-pick").ForEach(b => b.style.display = DisplayStyle.None);
                    PlayTone("success");
                    Btn(footer, "Ergebnis übernehmen →", () => { CloseMinigame(); ConsumeAction(rs.researchId); }, "btn primary f-bold", null);
                }, "btn primary rs-pick f-bold", "click");
            }
        }

        // ---------------------------------------------------------------- interviews
        void OpenInterview(Interview iv)
        {
            var panel = OpenMinigame("interview");
            var head = Div(panel, "iv-head");
            Avatar(head, iv.person, iv.avatar, "big");
            var names = Div(head, "iv-names");
            Txt(names, "INTERVIEW · " + iv.role.ToUpperInvariant(), "eyebrow accent f-mono");
            Txt(names, iv.person, "minigame-title f-serif-bold");
            var transcript = new ScrollView(ScrollViewMode.Vertical);
            transcript.AddToClassList("iv-transcript");
            transcript.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            panel.Add(transcript);
            var choices = Div(panel, "iv-choices");
            var footer = Div(panel, "minigame-footer");
            var cancel = Btn(footer, "Abbrechen", CloseMinigame, "btn outline");

            int round = 0, leading = 0;
            var used = new HashSet<InterviewOption>();

            void Scroll() => transcript.schedule.Execute(() =>
                transcript.scrollOffset = new Vector2(0, Mathf.Max(0, transcript.contentContainer.layout.height - transcript.contentViewport.layout.height))).StartingIn(40);
            void Line(string text, string cls)
            {
                var l = Txt(transcript, text, "iv-line " + cls);
                l.AddToClassList("msg-enter");
                l.schedule.Execute(() => l.AddToClassList("msg-in")).StartingIn(20);
                Scroll();
            }

            void ShowRound()
            {
                choices.Clear();
                var r = iv.rounds[round];
                Txt(choices, r.prompt, "iv-prompt f-hand");
                foreach (var opt in r.options.Where(o => !used.Contains(o)))
                {
                    var o = opt;
                    Btn(choices, o.text, () => Ask(o), "iv-option", "click");
                }
            }

            void Ask(InterviewOption o)
            {
                minigameLocked = true;
                cancel.style.display = DisplayStyle.None;
                choices.Clear();
                Line(o.text, "question");
                choices.schedule.Execute(() =>
                {
                    Line(o.answer, "answer " + o.kind);
                    PlayTone("notify", 0.35f);
                    if (o.kind == "good")
                    {
                        round++;
                        if (round < iv.rounds.Count) choices.schedule.Execute(ShowRound).StartingIn(500);
                        else
                        {
                            Line(iv.closing, "narration");
                            PlayTone("success");
                            Btn(choices, "Notizen übernehmen →", () =>
                            {
                                CloseMinigame();
                                ConsumeAction(iv.researchId);
                                if (leading > 0) KimSay("Kleiner Hinweis zum Interview: Suggestivfragen machen Leute zu. Offene Fragen bringen mehr – und kosten weniger Zeit.");
                            }, "btn primary f-bold", null);
                        }
                        return;
                    }
                    used.Add(o);
                    int cost = o.kind == "leading" ? iv.leadingCost : iv.offCost;
                    if (o.kind == "leading") leading++;
                    ShowToast($"+{cost} Min · " + (o.kind == "leading" ? "Suggestivfrage – die Antwort hilft nicht weiter." : "Das bringt dich nicht weiter."));
                    PlayTone("fail", 0.6f);
                    SpendTime(cost);
                    if (deadline) { ForceCloseMinigame(); return; }
                    choices.schedule.Execute(ShowRound).StartingIn(400);
                }).StartingIn(650);
            }

            Line(iv.opening, "narration");
            ShowRound();
        }

        // ======================================================================
        // Spread network
        // ======================================================================
        (int infected, int corrected) NetworkCounts()
        {
            const int n = NetworkView.NodeCount;
            int inf = Mathf.Clamp(Mathf.RoundToInt(3 + minutes * 0.75f + (rumor - 1) * 5), 3, n);
            if (!published) return (inf, 0);
            switch (ending)
            {
                case "claim": return (n, 0);
                case "backfire": return (Mathf.Min(n, inf + 10), Mathf.RoundToInt(inf * 0.15f));
                case "evidence": return (inf, Mathf.RoundToInt(inf * 0.7f));
                case "cautious": return (Mathf.Min(n, inf + 4), Mathf.RoundToInt(inf * 0.35f));
                case "rushed": return (Mathf.Min(n, inf + 8), Mathf.RoundToInt(inf * 0.1f));
                default: return (Mathf.Min(n, inf + 16), 0);
            }
        }

        void OpenNetwork()
        {
            if (currentScreen != "game") return;
            CloseDialog();
            dialogOpen = true;
            var backdrop = Div(modalRoot, "modal-backdrop");
            backdrop.RegisterCallback<PointerDownEvent>(e => { if (e.target == backdrop) CloseDialog(); });
            var panel = Div(backdrop, "minigame network-dialog");
            panel.schedule.Execute(() => panel.AddToClassList("in")).StartingIn(20);
            var head = Div(panel, "network-head");
            var titles = Div(head, "col");
            Txt(titles, "STIMMUNG IM NETZ · LIVE", "eyebrow accent f-mono");
            Txt(titles, "Ausbreitung im Netz", "minigame-title f-serif-bold");
            Btn(head, "✕", CloseDialog, "icon-button");
            var (inf, cor) = NetworkCounts();
            var stats = Div(panel, "network-stats");
            Txt(stats, $"{inf} von {NetworkView.NodeCount} Konten haben die Behauptung gesehen", "stat red f-semi");
            Txt(stats, $"{cor} kennen eine belegte Einordnung", "stat green f-semi");
            var view = new NetworkView(C, false, Txt);
            view.AddToClassList("network-big");
            panel.Add(view);
            view.AnimateTo(inf, cor, 1, 0);
            string text = !published
                ? "Jeder Punkt ist ein Konto. Rot: hat die Behauptung gesehen oder geteilt. Mit jeder Minute ohne Einordnung wächst die Welle – Recherche kostet Zeit, Schweigen auch."
                : cor > inf / 2 ? "Deine Einordnung erreicht viele, aber nicht alle: Wer den ersten Post gesehen hat, sieht die Korrektur nicht automatisch."
                : cor > 0 ? "Deine Einordnung kommt an, doch die ursprüngliche Behauptung bleibt weiter verbreitet."
                : "Die Behauptung verbreitet sich ungebremst. Niemand liefert eine belegte Einordnung.";
            Txt(panel, text, "network-text");
            PlayTone("paper", 0.5f);
        }

        // ======================================================================
        // Kim
        // ======================================================================
        void BuildKim()
        {
            kimView = new KimView();
            cam.Add(kimView);
            kimView.tooltip = "Kim · Redaktions-KI (öffnet den Chat)";
            OnClick(kimView, () => SetPhoneOpen(true), "notify");
            var rng = new System.Random(5);
            kimView.schedule.Execute(() =>
            {
                bool changed = false;
                bool blink = kimView.mood == "idle" && rng.NextDouble() < 0.06;
                if (blink != kimView.blink) { kimView.blink = blink; changed = true; }
                if (kimView.mood == "talk") { kimView.mouth = !kimView.mouth; changed = true; }
                if (changed) kimView.MarkDirtyRepaint();
            }).Every(140);
        }

        void SetKimMood(string mood, float seconds)
        {
            if (kimView == null) return;
            kimView.mood = mood;
            kimMoodUntil = Time.time + seconds;
            kimView.MarkDirtyRepaint();
        }

        // Kim makes one confident but wrong assessment per case – and admits it once the evidence shows otherwise.
        void AfterEvidenceChanged()
        {
            var err = C.kimError;
            if (err == null) return;
            bool disproved = err.disproof.Any(evidence.Contains);
            if (kimErrorSaid && !kimErrorCorrected && disproved)
            {
                kimErrorCorrected = true;
                AddFeed("Kim", "kim", err.correction, false, "Korrektur");
                SetKimMood("oops", 6);
                return;
            }
            if (kimErrorSaid || kimErrorPending || disproved || videoClues.Count + researched.Count < 1) return;
            kimErrorPending = true;
            rootEl.schedule.Execute(() =>
            {
                kimErrorPending = false;
                if (published || currentScreen != "game" || err.disproof.Any(evidence.Contains)) return;
                kimErrorSaid = true;
                AddFeed("Kim", "kim", err.text, false, $"KI-Einschätzung · {err.confidence} % sicher");
            }).StartingIn(2600);
        }
    }
}
