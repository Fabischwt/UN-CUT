using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// UN//CUT – flow: three acts that unlock the desk step by step, a task checklist instead of shifting hints,
// bundled notifications, breaking-news banners, a summary after every research and the evidence file.
namespace Uncut
{
    public class FlowTask
    {
        public string text, station;
        public bool done, optional;
        public FlowTask(string text, bool done, string station, bool optional = false) { this.text = text; this.done = done; this.station = station; this.optional = optional; }
    }

    public partial class UncutGame
    {
        static readonly string[] ACT_NAMES = { "", "Sichten", "Recherchieren", "Entscheiden" };
        static readonly string[] ACT_LINES =
        {
            "",
            "Was zeigt der Clip wirklich – und was nicht?",
            "Drei Rechercheaktionen, wenig Zeit. Finde heraus, was der Ausschnitt weglässt.",
            "Was ist belegt? Entscheide, was die Redaktion veröffentlicht."
        };

        bool videoPlayedOnce, markDrawnOnce, checklistExpanded = true;
        VisualElement sticky, stickyBody, titleCard, breakingLayer;
        Label stickyHead, stickyProgress, evidenceButtonLabel;
        readonly HashSet<string> seenEvidence = new HashSet<string>();
        readonly List<FeedItem> pendingNotifications = new List<FeedItem>();
        IVisualElementScheduledItem notifyFlush;
        bool titleCardOpen;
        float holdUntil;

        void ResetFlow()
        {
            videoPlayedOnce = markDrawnOnce = false;
            checklistExpanded = true;
            seenEvidence.Clear();
            seenEvidence.Add("viral");
            pendingNotifications.Clear();
            notifyFlush?.Pause();
            titleCardOpen = false;
            titleCard?.RemoveFromHierarchy();
            titleCard = null;
            breakingLayer?.Clear();
        }

        // ======================================================================
        // Acts and unlocking
        // ======================================================================
        bool StationUnlocked(string station) => UncutProgression.StationUnlocked(gameState, station);

        string LockReason(string station) =>
            deadline && !published ? "Redaktionsschluss – jetzt zählt nur noch der Bericht."
            : station == "publish" ? "Der Bericht kommt in Akt 3 – erst recherchieren."
            : "Erst in Akt 2: Sieh dir zuerst den Clip an und sichere eine Spur.";

        bool ReadyForReport() => UncutProgression.ReadyForReport(gameState, C.progression);

        void CheckActProgress()
        {
            if (currentScreen != "game") return;
            int next = UncutProgression.AutomaticAct(gameState);
            if (next != act) AdvanceAct(next, next == 2 ? 1400 : actions == 0 && !deadline ? 2600 : 0);
        }

        void AdvanceAct(int to, int delayMs = 0)
        {
            if (!UncutProgression.TryAdvanceAct(gameState, to)) return;
            NarrativeEvent("act-" + to);
            if (delayMs <= 0) ShowTitleCard();
            else rootEl.schedule.Execute(() => { if (currentScreen == "game" && act == to) ShowTitleCard(); }).StartingIn(delayMs);
        }

        void ShowTitleCard()
        {
            titleCard?.RemoveFromHierarchy();
            titleCardOpen = true;
            titleCard = Div(stage, "title-card");
            var band = Div(titleCard, "title-band");
            Txt(band, $"AKT {act} VON 3", "title-act f-mono");
            Txt(band, ACT_NAMES[act], "title-name f-serif-bold");
            string line = act == 2 && ResearchBudget != UncutGameState.InitialActionCount
                ? $"{ResearchBudget} Rechercheaktionen, wenig Zeit. Finde heraus, was der Ausschnitt weglässt."
                : ACT_LINES[act];
            Txt(band, line, "title-line");
            int left = DEADLINE - minutes;
            Txt(band, deadline ? "Redaktionsschluss ist erreicht." : $"Noch {left} Minuten bis Redaktionsschluss · {C.deadlineLabel} Uhr", "title-time f-mono");
            var unlocked = STEPS.Where(StationUnlocked).Select(s => STATION_NAMES[s]).ToList();
            Txt(band, "Freigeschaltet: " + string.Join(" · ", unlocked), "title-unlocked f-mono");
            Txt(band, "Klicken zum Fortfahren", "title-hint f-mono");
            var card = titleCard;
            OnClick(card, () => CloseTitleCard(card), "click");
            card.schedule.Execute(() => card.AddToClassList("in")).StartingIn(20);
            card.schedule.Execute(() => CloseTitleCard(card)).StartingIn(3600);
            PlayTone("stamp", 0.7f);
            HoldNotifications(4f);
            fontsDirty = true;
        }

        void CloseTitleCard(VisualElement card)
        {
            if (card == null || card.parent == null) return;
            card.RemoveFromClassList("in");
            card.schedule.Execute(() => card.RemoveFromHierarchy()).StartingIn(400);
            if (card == titleCard) { titleCard = null; titleCardOpen = false; }
            HoldNotifications(0.6f);
            // At the start of act 3 the typewriter is the obvious next stop.
            if (act == 3 && !published && currentScreen == "game" && (!atStation || tab != "publish") && deadline) SetTab("publish");
        }

        // ======================================================================
        // Checklist (the sticky note)
        // ======================================================================
        List<FlowTask> Tasks()
        {
            var list = new List<FlowTask>();
            if (act == 1)
            {
                list.Add(new FlowTask("Clip am Monitor abspielen", videoPlayedOnce || videoClues.Count > 0, "video"));
                list.Add(new FlowTask("Pausieren und einen Rahmen um die entscheidende Stelle ziehen", markDrawnOnce || videoClues.Count > 0, "video"));
                list.Add(new FlowTask("„Moment sichern“ – die erste Spur", videoClues.Count > 0, "video"));
            }
            else if (act == 2)
            {
                list.Add(new FlowTask($"Recherchieren am Laptop ({ResearchBudget - actions} / {ResearchBudget} Aktionen)",
                    actions == 0 || researched.Count >= C.progression.researchForEarlyReport, "research"));
                string connectTask = C.progression.connectionsForEarlyReport <= 1
                    ? "Zwei Beweise an der Pinnwand verbinden"
                    : $"{C.progression.connectionsForEarlyReport} Verbindungen an der Pinnwand bestätigen";
                list.Add(new FlowTask(connectTask, connections.Count >= C.progression.connectionsForEarlyReport,
                    "board", C.progression.connectionsForEarlyReport == 0));
                list.Add(new FlowTask("Ablauf in den Akten ordnen", timelineCorrect, "timeline", true));
                list.Add(new FlowTask("Weitere Spuren im längeren Clip sichern", videoClues.Count >= 2, "video", true));
            }
            else
            {
                bool proofs = report.Count > 0 && C.claims.Where(c => report.ContainsKey(c.id) && c.truth != "hedge").All(c => !string.IsNullOrEmpty(report[c.id]));
                list.Add(new FlowTask("Aussagen für den Bericht auswählen", report.Count > 0, "publish"));
                list.Add(new FlowTask("Jede Aussage mit einem Beleg versehen", proofs, "publish"));
                list.Add(new FlowTask("Veröffentlichen – oder bewusst aufschieben", published, "publish"));
            }
            return list;
        }

        static FlowTask NextTask(List<FlowTask> tasks) =>
            tasks.FirstOrDefault(t => !t.done && !t.optional) ?? tasks.FirstOrDefault(t => !t.done);

        void BuildSticky()
        {
            sticky = hud != null ? hud.Q<VisualElement>("hud-sticky") : null;
            if (sticky == null)
            {
                Debug.LogError("[UI] UI_MainHud.uxml is missing hud-sticky.", this);
                return;
            }
            sticky.pickingMode = PickingMode.Position; // klickbar trotz ignorierendem hud
            Rot(sticky, -1f);
            Div(sticky, "sticky-tape");
            var head = OnClick(Div(sticky, "sticky-head"), () => { checklistExpanded = !checklistExpanded; RenderChecklist(); }, "paper");
            stickyHead = Txt(head, "", "sticky-label f-mono");
            stickyProgress = Txt(head, "", "sticky-progress f-mono");
            stickyBody = Div(sticky, "sticky-body");
        }

        FlowTask RenderChecklist()
        {
            if (sticky == null || C == null) return null;
            var tasks = Tasks();
            int done = tasks.Count(t => t.done);
            stickyHead.text = $"AKT {act} · {ACT_NAMES[act].ToUpperInvariant()}";
            stickyProgress.text = $"{done}/{tasks.Count} ✓  {(checklistExpanded ? "▴" : "▾")}";
            stickyBody.Clear();
            var next = NextTask(tasks);
            var visible = checklistExpanded ? tasks : next != null ? new List<FlowTask> { next } : new List<FlowTask>();
            foreach (var task in visible)
            {
                var t = task;
                var row = OnClick(Div(stickyBody, "task" + (t.done ? " done" : "") + (t == next ? " next" : "") + (t.optional ? " optional" : "")), () =>
                {
                    if (t.station != null && StationUnlocked(t.station) && !(atStation && tab == t.station)) SetTab(t.station);
                }, null);
                Txt(row, t.done ? "☑" : "☐", "task-box");
                Txt(row, t.text + (t.optional ? " (optional)" : ""), "task-text f-hand");
                if (!t.done && t.station != null && !(atStation && tab == t.station)) Txt(row, "→ " + STATION_NAMES[t.station], "task-go f-hand");
            }
            if (act == 2 && checklistExpanded)
            {
                bool ready = ReadyForReport();
                var go = Btn(stickyBody, ready ? "Weiter zu Akt 3 · Bericht →" : $"Akt 3 öffnet nach {C.progression.researchForEarlyReport} Recherchen und {C.progression.connectionsForEarlyReport} {(C.progression.connectionsForEarlyReport == 1 ? "Verbindung" : "Verbindungen")}", () =>
                {
                    if (!ReadyForReport()) return;
                    AdvanceAct(3);
                    RenderHeader();
                }, "sticky-next f-hand" + (ready ? " ready" : ""), ready ? "click" : null);
            }
            if (published && checklistExpanded) Txt(stickyBody, "Bericht veröffentlicht – sieh dir die Reaktionen an.", "task-text f-hand");
            fontsDirty = true;
            return next;
        }

        // ======================================================================
        // Notifications: bundled, held back during cut-scenes and mini-games
        // ======================================================================
        void HoldNotifications(float seconds) => holdUntil = Mathf.Max(holdUntil, Time.realtimeSinceStartup + seconds);

        bool NotificationsHeld() => titleCardOpen || (dialogOpen && !phoneOpen) || Time.realtimeSinceStartup < holdUntil;

        void QueueNotification(FeedItem item)
        {
            pendingNotifications.Add(item);
            unread++;
            UpdatePhoneBadge();
            if (notifyFlush == null || !notifyFlush.isActive)
                notifyFlush = rootEl.schedule.Execute(FlushNotifications).StartingIn(1200);
        }

        void FlushNotifications()
        {
            if (rootEl == null || rootEl.panel == null) { pendingNotifications.Clear(); notifyFlush = null; return; }
            if (pendingNotifications.Count == 0 || currentScreen != "game") { pendingNotifications.Clear(); return; }
            if (phoneOpen) { pendingNotifications.Clear(); return; }
            if (NotificationsHeld()) { notifyFlush = rootEl.schedule.Execute(FlushNotifications).StartingIn(600); return; }
            var items = pendingNotifications.ToList();
            pendingNotifications.Clear();
            bool kimOnly = items.All(i => i.avatar == "kim");
            PlayTone(kimOnly ? "notify" : "buzz", 0.5f);
            if (items.Count == 1) { ShowNotification(items[0]); return; }
            var last = items[items.Count - 1];
            var senders = items.Select(i => i.who).Distinct().ToList();
            ShowNotification(new FeedItem
            {
                who = string.Join(", ", senders.Take(3)) + (senders.Count > 3 ? " …" : ""),
                avatar = last.avatar,
                time = last.time,
                tag = $"{items.Count} neue Nachrichten",
                text = $"{last.who}: {last.text}"
            });
        }

        // ======================================================================
        // Breaking news for the fixed clock events
        // ======================================================================
        void ShowBreaking(ClockEvent ev)
        {
            if (breakingLayer == null) return;
            breakingLayer.Clear();
            var parts = ev.toast.Split(new[] { " · " }, 2, StringSplitOptions.None);
            var banner = Div(breakingLayer, "breaking" + (ev.deadline ? " deadline" : ""));
            Txt(banner, ev.deadline ? "REDAKTIONSSCHLUSS" : "EILMELDUNG", "breaking-label f-mono f-bold");
            Txt(banner, parts[0], "breaking-time f-mono f-bold");
            Txt(banner, parts.Length > 1 ? parts[1] : ev.toast, "breaking-text f-serif-bold");
            void Show()
            {
                banner.AddToClassList("in");
                PlayTone(ev.deadline ? "alert" : "notify", 0.6f);
                banner.schedule.Execute(() => banner.RemoveFromClassList("in")).StartingIn(4200);
                banner.schedule.Execute(() => banner.RemoveFromHierarchy()).StartingIn(4700);
            }
            if (titleCardOpen || (dialogOpen && minigameOpen)) banner.schedule.Execute(Show).StartingIn(2500);
            else banner.schedule.Execute(Show).StartingIn(60);
            HoldNotifications(2f);
            fontsDirty = true;
        }

        // ======================================================================
        // Summary after each research action
        // ======================================================================
        void ShowActionSummary(ResearchAction action, List<string> newEvidence, int minutesBefore, IReadOnlyList<ClockEvent> events)
        {
            if (currentScreen != "game" || published) return;
            CloseDialog();
            dialogOpen = true;
            var backdrop = Div(modalRoot, "modal-backdrop");
            var card = Div(backdrop, "summary-card");
            Rot(card, -0.5f);
            card.schedule.Execute(() => card.AddToClassList("in")).StartingIn(20);
            Txt(card, "NEU IN DEINER AKTE", "eyebrow f-mono");
            Txt(card, action.title, "summary-title f-serif-bold");
            var list = Div(card, "summary-list");
            foreach (var id in newEvidence)
            {
                var ev = Ev(id);
                var row = Div(list, "summary-item");
                Txt(row, ev.icon, "summary-icon");
                var col = Div(row, "col summary-col");
                Txt(col, ev.title, "f-semi");
                Txt(col, ev.description, "summary-desc");
            }
            if (newEvidence.Count == 0) Txt(list, "Keine neuen Beweise – die Hinweise hattest du schon.", "summary-desc");
            var time = Div(card, "summary-time");
            Txt(time, $"+{minutes - minutesBefore} Min", "summary-cost f-mono f-bold");
            Txt(time, $"{ClockLabel(minutesBefore)} → {ClockLabel()} Uhr · noch {DEADLINE - minutes} Min bis Schluss", "f-mono");
            foreach (var e in events) Txt(card, "⚠ " + e.toast, "summary-warn f-semi");
            var actionsRow = Div(card, "summary-actions");
            Btn(actionsRow, "Weiter", CloseDialog, "btn outline");
            if (StationUnlocked("board") && newEvidence.Count > 0)
                Btn(actionsRow, "Zur Pinnwand →", () => { CloseDialog(); SetTab("board"); }, "btn primary f-bold", null);
            PlayTone("paper", 0.5f);
        }

        // ======================================================================
        // Evidence file
        // ======================================================================
        void RefreshEvidenceButton()
        {
            if (evidenceButtonLabel == null) return;
            int fresh = evidence.Count(e => !seenEvidence.Contains(e));
            evidenceButtonLabel.text = fresh > 0 ? $"{evidence.Count} · +{fresh} neu" : evidence.Count.ToString();
            evidenceButtonLabel.EnableInClassList("fresh", fresh > 0);
        }

        void OpenEvidenceFile()
        {
            if (currentScreen != "game") return;
            CloseDialog();
            dialogOpen = true;
            var backdrop = Div(modalRoot, "modal-backdrop");
            backdrop.RegisterCallback<PointerDownEvent>(e => { if (e.target == backdrop) { CloseDialog(); RenderHeader(); } });
            var panel = Div(backdrop, "minigame evidence-file");
            panel.schedule.Execute(() => panel.AddToClassList("in")).StartingIn(20);
            var head = Div(panel, "network-head");
            var titles = Div(head, "col");
            Txt(titles, $"BEWEIS-AKTE · {evidence.Count} EINTRÄGE", "eyebrow f-mono");
            Txt(titles, "Was du bisher weißt", "minigame-title f-serif-bold");
            Btn(head, "✕", () => { CloseDialog(); RenderHeader(); }, "icon-button");
            var cols = Div(panel, "file-columns");
            foreach (var group in C.groups)
            {
                var col = Div(cols, "file-column");
                Txt(col, group.title.ToUpperInvariant(), "file-group f-mono");
                var held = group.ids.Where(evidence.Contains).ToList();
                if (held.Count == 0) Txt(col, "Noch nichts", "summary-desc");
                foreach (var id in held)
                {
                    var ev = Ev(id);
                    bool fresh = !seenEvidence.Contains(id);
                    var card = Div(col, "file-card" + (fresh ? " fresh" : ""));
                    var top = Div(card, "row");
                    Txt(top, ev.icon, "summary-icon");
                    Txt(top, ev.type.ToUpperInvariant(), "file-type f-mono");
                    if (fresh) Txt(top, "NEU", "file-new f-mono f-bold");
                    Txt(card, ev.title, "f-semi");
                    Txt(card, ev.description, "summary-desc");
                }
            }
            foreach (var e in evidence) seenEvidence.Add(e);
            PlayTone("paper", 0.6f);
        }

        // ======================================================================
        // Time preview for research
        // ======================================================================
        void TimePreview(VisualElement parent, int cost)
        {
            int after = Math.Min(DEADLINE, minutes + cost);
            var row = Div(parent, "time-preview");
            Txt(row, $"danach {ClockLabel(after)} Uhr", "f-mono");
            foreach (var ev in C.clockEvents.Where(e => e.at > minutes && e.at <= after))
                Txt(row, "⚠ " + ev.toast.Split(new[] { " · " }, 2, StringSplitOptions.None).Last(), "time-warn f-semi");
        }
    }
}

