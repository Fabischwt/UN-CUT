using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using UnityEngine.Video;

// UN//CUT – game engine, ported from script.js. Story content lives in UncutData.cs, screens in UncutGame.Views.cs.
namespace Uncut
{
    public class FeedItem
    {
        public string who, avatar, text, time, tag;
        public bool mine;
    }

    public class ReportResult
    {
        public List<ReportEntry> entries = new List<ReportEntry>();
        public int? accuracy;
        public int fairness, tempo, total, backed;
        public bool exculpated;
        public string type;
        public List<string> missing = new List<string>();
    }

    [RequireComponent(typeof(UIDocument))]
    public partial class UncutGame : MonoBehaviour
    {
        int ResearchBudget => C.progression.researchActions;
        // Turn-based clock: every action costs minutes, fixed times trigger story events.
        const int DEADLINE = UncutProgression.Deadline;
        const int COST_WRONG_CONNECTION = UncutEvidenceRules.WrongConnectionCost;
        const int COST_WRONG_TIMELINE = UncutTimelineRules.WrongSequenceCost;
        const int COST_WRONG_MARK = UncutVideoInvestigation.WrongMarkCost;
        // Scoring: accuracy counts most, and a report needs this many backed facts to tell the whole story.
        const int FACT_GOAL = UncutReportEvaluator.FactGoal;
        const int KIM_TIP = 2, KIM_REVIEW = 3;
        const int KIM_CHAT_INPUT_LIMIT = 320;

        static readonly string[] STEPS = { "video", "research", "board", "timeline", "publish" };
        static readonly string[] STEP_LABELS = { "Clip prüfen", "Recherche", "Beweise verbinden", "Ablauf", "Bericht" };

        [Tooltip("Optional – sonst wird Resources/UNCUT/USS_Uncut geladen.")]
        public StyleSheet styleSheet;

        [SerializeField] OllamaDialogueAdapter ollamaDialogueAdapter;
        [SerializeField] UncutEnvironment environment;

        CaseData C;
        UncutCaseCatalog caseCatalog;

        readonly UncutGameState gameState = new UncutGameState();
        int gameSessionGeneration;
        bool kimRequestPending;

        int actions => gameState.Actions;
        IReadOnlyList<string> evidence => gameState.Evidence;
        IReadOnlyList<string> researched => gameState.Researched;
        IReadOnlyList<string[]> connections => gameState.Connections;
        int wrongStreak => gameState.WrongStreak;
        int boardStreak => gameState.BoardStreak;
        HashSet<string> kimFlags => gameState.KimFlags;
        int minutes => gameState.Minutes;
        bool deadline => gameState.Deadline;
        bool harmed => gameState.Harmed;
        Dictionary<string, string> report => gameState.Report;
        ReportResult result => gameState.Result;
        IReadOnlyDictionary<int, string> timeline => gameState.Timeline;
        bool timelineCorrect => gameState.TimelineCorrect;
        int rumor => gameState.Rumor;
        List<FeedItem> feed => gameState.Feed;
        string ending => gameState.Ending;
        bool published => gameState.Published;
        string videoVersion { get => gameState.VideoVersion; set => gameState.VideoVersion = value; }
        float videoTime { get => gameState.VideoTime; set => gameState.VideoTime = value; }
        IReadOnlyList<Clue> videoClues => gameState.VideoClues;
        int act => gameState.Act;
        bool kimErrorSaid { get => gameState.KimErrorSaid; set => gameState.KimErrorSaid = value; }
        bool kimErrorCorrected { get => gameState.KimErrorCorrected; set => gameState.KimErrorCorrected = value; }

        // ---------- coordinator and temporary interaction state ----------
        string tab = "video";
        List<string> selectedEvidence = new List<string>();
        bool hasLastConnection; bool lastSupported; string lastConnectionText;
        string proofPicker;
        bool timelineChecked;
        bool sfxOn = true, musicOn = true, ambienceOn = true;
        string pendingEvent;

        // ---------- runtime ----------
        UIDocument doc;
        VideoPlayer vp;
        RenderTexture videoRT;
        AudioSource audioSource;
        Dictionary<string, AudioClip> tones = new Dictionary<string, AudioClip>();
        UncutSynth synth;
        FontAsset fRegular, fSemi, fBold, fBlack, fMono, fSerif, fSerifBold, fHand, fType;
        bool fontsDirty;

        // ======================================================================
        // Lifecycle
        // ======================================================================
        void Awake()
        {
            doc = GetComponent<UIDocument>();
            if (ollamaDialogueAdapter == null) ollamaDialogueAdapter = GetComponent<OllamaDialogueAdapter>();
            try
            {
                sfxOn = PlayerPrefs.GetInt("uncut-sfx", 1) == 1;
                musicOn = PlayerPrefs.GetInt("uncut-music", 1) == 1;
                ambienceOn = PlayerPrefs.GetInt("uncut-ambience", 1) == 1;
                realtimeOn = PlayerPrefs.GetInt("uncut-realtime", 0) == 1;
            }
            catch { }
            AudioListener.volume = PlayerPrefs.GetFloat("uncut-master-volume", .8f);
            CreateFonts();
            CreateTones();
            CreateVideoPlayer();
        }

        void OnEnable()
        {
            // UIDocument rebuilds its tree when (re)enabled, so the UI is built here.
            BuildRoot();
            caseCatalog = UncutCaseCatalog.Load();
            LoadCase("c1");
            if (!globalNarrativeSeen) { globalNarrativeSeen = true; PlayNarrative(GlobalNarrative(), StartGame); }
        }

        void OnDisable()
        {
            gameSessionGeneration++;
            kimRequestPending = false;
            ollamaDialogueAdapter?.CancelPending();
            narrative.Stop(false);
            rootEl?.Clear();
        }

        void OnDestroy()
        {
            if (videoRT != null) { videoRT.Release(); Destroy(videoRT); }
            // Prozedurale Juice-Texturen kontrolliert freigeben (scanTex/dotTex aus BuildRoot)
            if (scanTex != null) { Destroy(scanTex); scanTex = null; }
            if (dotTex != null) { Destroy(dotTex); dotTex = null; }
            juiceLayer = null;
        }

        void Update()
        {
            if (narrative.Playing) { if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) narrative.Skip(); return; }
            HandleKeyboard();
            UpdateVideo();
            UpdatePhase2();
            if (synth != null)
            {
                synth.tension = published ? 0.2f : deadline ? 1f : minutes / (float)DEADLINE;
                synth.calm = currentScreen != "game" || published;
                synth.masterVolume = .35f * PlayerPrefs.GetFloat("uncut-ambience-volume", .5f);
                synth.musicOn = musicOn;
                synth.ambienceOn = ambienceOn;
            }
        }

        void LateUpdate()
        {
            if (fontsDirty && rootEl != null) { ApplyFonts(rootEl, fRegular); fontsDirty = false; ProtectFonts(); }
        }

        // ======================================================================
        // Fonts (Windows system fonts, like the browser version)
        // ======================================================================
        // Runtime font assets are kept for the whole editor session (DontSave): if Unity destroyed them when
        // play mode ends, the UI text cache would still point at their materials and the text would break.
        static FontAsset sRegular, sSemi, sBold, sBlack, sMono, sSerif, sSerifBold, sHand, sType;
        static readonly List<FontAsset> sAllFonts = new List<FontAsset>();

        void CreateFonts()
        {
            if (sRegular == null || sSemi == null || sBold == null || sBlack == null || sMono == null || sSerif == null || sHand == null || sType == null)
            {
                sAllFonts.Clear();
                FontAsset Make(string family, string style)
                {
                    try
                    {
                        var fa = FontAsset.CreateFontAsset(family, style, 44, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA);
                        if (fa != null) sAllFonts.Add(fa);
                        return fa;
                    }
                    catch { return null; }
                }
                var symbol = Make("Segoe UI Symbol", "Regular");
                var emoji = Make("Segoe UI Emoji", "Regular");
                var fallbacks = new List<FontAsset>();
                if (symbol != null) fallbacks.Add(symbol);
                if (emoji != null) fallbacks.Add(emoji);

                sRegular = Make("Segoe UI", "Regular") ?? Make("Arial", "Regular");
                sSemi = Make("Segoe UI", "Semibold") ?? sRegular;
                sBold = Make("Segoe UI", "Bold") ?? sRegular;
                sBlack = Make("Segoe UI", "Black") ?? sBold;
                sMono = Make("Cascadia Mono", "Regular") ?? Make("Consolas", "Regular") ?? sRegular;
                sSerif = Make("Georgia", "Regular") ?? sRegular;
                sSerifBold = Make("Georgia", "Bold") ?? sBold;
                sHand = Make("Segoe Print", "Bold") ?? sSemi;
                sType = Make("Courier New", "Bold") ?? sMono;
                foreach (var f in new[] { sRegular, sSemi, sBold, sBlack, sMono, sSerif, sSerifBold, sHand, sType })
                    if (f != null && fallbacks.Count > 0) f.fallbackFontAssetTable = new List<FontAsset>(fallbacks);
            }
            fRegular = sRegular; fSemi = sSemi; fBold = sBold; fBlack = sBlack; fMono = sMono;
            fSerif = sSerif; fSerifBold = sSerifBold; fHand = sHand; fType = sType;
            ProtectFonts();
        }

        // Marks fonts, materials and every atlas page (new pages appear while glyphs are added) as DontSave.
        static void ProtectFonts()
        {
            foreach (var f in sAllFonts)
            {
                if (f == null) continue;
                f.hideFlags = HideFlags.DontSave;
                if (f.material != null) f.material.hideFlags = HideFlags.DontSave;
                if (f.atlasTextures != null)
                    foreach (var t in f.atlasTextures) if (t != null) t.hideFlags = HideFlags.DontSave;
            }
        }

        // Each text element gets the font of its nearest ancestor that carries a font class (f-semi, f-bold, …).
        void ApplyFonts(VisualElement el, FontAsset current)
        {
            if (el.ClassListContains("f-serif-bold")) current = fSerifBold;
            else if (el.ClassListContains("f-serif")) current = fSerif;
            else if (el.ClassListContains("f-hand")) current = fHand;
            else if (el.ClassListContains("f-type")) current = fType;
            else if (el.ClassListContains("f-mono")) current = fMono;
            else if (el.ClassListContains("f-black")) current = fBlack;
            else if (el.ClassListContains("f-bold")) current = fBold;
            else if (el.ClassListContains("f-semi")) current = fSemi;
            else if (el.ClassListContains("f-regular")) current = fRegular;
            if (el is UnityEngine.UIElements.TextElement && current != null) el.style.unityFontDefinition = FontDefinition.FromSDFFont(current);
            foreach (var child in el.Children()) ApplyFonts(child, current);
        }

        // ======================================================================
        // Sound (replaces the Web Audio tones)
        // ======================================================================
        void CreateTones()
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0;
            tones = UncutSfx.Build();
            var synthGo = new GameObject("UNCUT Synth");
            synthGo.transform.SetParent(transform, false);
            synthGo.AddComponent<AudioSource>();
            synth = synthGo.AddComponent<UncutSynth>();
        }

        void PlayTone(string kind = "tick", float volume = 1f)
        {
            if (kind == "evidence" || kind == "success") SetKimMood("happy", 2.2f);
            if (!sfxOn || audioSource == null) return;
            if (tones.TryGetValue(kind, out var clip)) audioSource.PlayOneShot(clip, volume * PlayerPrefs.GetFloat("uncut-effects-volume", .55f));
        }

        void SaveAudioPrefs()
        {
            try
            {
                PlayerPrefs.SetInt("uncut-sfx", sfxOn ? 1 : 0);
                PlayerPrefs.SetInt("uncut-music", musicOn ? 1 : 0);
                PlayerPrefs.SetInt("uncut-ambience", ambienceOn ? 1 : 0);
                PlayerPrefs.SetInt("uncut-realtime", realtimeOn ? 1 : 0);
                PlayerPrefs.Save();
            }
            catch { }
        }

        // ======================================================================
        // Helpers
        // ======================================================================
        bool Has(string id) => evidence.Contains(id);
        bool StepDone(string t)
        {
            if (t == "video") return videoClues.Count > 0;
            if (t == "research") return actions == 0;
            if (t == "board") return connections.Count > 0;
            if (t == "timeline") return timelineCorrect;
            return published;
        }

        string ClockLabel() => ClockLabel(minutes);
        string ClockLabel(int mins)
        {
            int total = C.startMinute + mins;
            return $"{total / 60}:{(total % 60):00}";
        }

        static string Plural(int n, string one, string many) => n == 1 ? one : many;
        List<TimelineEvent> TimelineUnlocked() => UncutTimelineRules.Unlocked(C, gameState);
        Evidence Ev(string id) => C.evidence[id];

        // ======================================================================
        // Clock
        // ======================================================================
        void FireClockEvent(ClockEvent ev)
        {
            if (ev.deadline) { Shake(clockEl); FloatText(clockEl, "⏰ Redaktionsschluss!", "bad"); }
            AddFeed(ev.feed.who, ev.feed.avatar, ev.feed.text);
            ShowBreaking(ev);
        }

        // Advances the clock and fires every story event whose time was passed.
        IReadOnlyList<ClockEvent> SpendTime(int mins)
        {
            if (!UncutProgression.TrySpendTime(gameState, C, mins, out var events)) return Array.Empty<ClockEvent>();
            foreach (var ev in events) FireClockEvent(ev);
            if (!kimFlags.Contains("late") && minutes >= UncutProgression.LateWarningMinute && !deadline)
            {
                kimFlags.Add("late");
                KimSay($"Noch {DEADLINE - minutes} Minuten bis Redaktionsschluss. Langsam solltest du deinen Bericht bauen.");
            }
            BumpClock();
            if (deadline) { CheckActProgress(); NarrativeEvent("deadline"); }
            if (deadline && (tab != "publish" || !atStation)) SetTab("publish");
            else RenderHeader();
            return events;
        }

        // The guided path: the first open step the player can actually work on right now.
        (string tab, string text) NextStep()
        {
            if (published) return ("publish", "Bericht veröffentlicht. Sieh dir an, was deine Entscheidung auslöst.");
            if (deadline) return ("publish", C.text.deadlineObjective);
            if (!StepDone("video")) return ("video", "Spiele den Clip ab, halte im entscheidenden Moment an und klicke „Moment sichern“.");
            if (actions == ResearchBudget) return ("research", C.text.researchPrompt);
            if (tab == "research" && actions > 0 && !StepDone("board")) return ("board", $"Noch {actions} Aktion{Plural(actions, "", "en")} übrig – recherchiere weiter oder verbinde schon deine Beweise.");
            if (!StepDone("board")) return ("board", "Wähle zwei Beweise, die zusammen mehr zeigen als einzeln.");
            if (!StepDone("timeline") && TimelineUnlocked().Count >= 3) return ("timeline", "Bringe die Ereignisse in die richtige Reihenfolge.");
            if (actions > 0 && tab == "research") return ("publish", $"Noch {actions} Aktion{Plural(actions, "", "en")} übrig – nutze sie oder veröffentliche deinen Bericht.");
            if (actions > 0 && tab != "publish") return ("research", $"Du hast noch {actions} Rechercheaktion{Plural(actions, "", "en")}. Nutze sie oder geh direkt zum Bericht.");
            return ("publish", $"Baue deinen Bericht aus belegten Aussagen – und veröffentliche ihn vor {C.deadlineLabel}.");
        }

        // ======================================================================
        // Live phone feed
        // ======================================================================
        int phoneShown;
        FeedItem phoneTyping;
        IVisualElementScheduledItem phoneTimer;

        void AddFeed(string who, string avatar, string text, bool mine = false, string tag = null)
        {
            feed.Add(new FeedItem { who = who, avatar = avatar, text = text, mine = mine, time = ClockLabel(), tag = tag });
            DeliverFeed();
        }

        void DeliverFeed()
        {
            if (phoneTyping != null || phoneShown >= feed.Count) return;
            var item = feed[phoneShown];
            void Reveal()
            {
                phoneTyping = null;
                phoneShown += 1;
                RenderLivePhone(phoneShown - 1);
                if (!item.mine) OnFeedRevealed(item);
                DeliverFeed();
            }
            if (item.mine) { Reveal(); return; }
            phoneTyping = item;
            RenderLivePhone();
            long delay = Math.Min(2200, 700 + item.text.Length * 18);
            phoneTimer = rootEl.schedule.Execute(Reveal).StartingIn(delay);
        }

        void ResetLivePhone()
        {
            phoneTimer?.Pause();
            phoneTimer = null;
            phoneShown = 0;
            phoneTyping = null;
        }

        // ======================================================================
        // Deterministic game logic chooses Kim's tip; Ollama writes the chat message.
        // ======================================================================
        void KimSay(string text) => AddFeed("Kim", "kim", text);

        string KimLabel(string id) => id == "next" ? "Was soll ich jetzt tun?" : id == "tip" ? "Gib mir einen Tipp" : id == "time" ? "Wie viel Zeit bleibt?" : "Lies meinen Bericht gegen";
        int KimCost(string id) => id == "tip" ? KIM_TIP : id == "review" ? KIM_REVIEW : 0;
        string KimAnswer(string id)
        {
            switch (id)
            {
                case "time": return KimTime();
                case "next":
                    var next = NextTask(Tasks());
                    if (next == null) return $"Mein Vorschlag: {NextStep().text}";
                    string station = next.station == null ? "." : $" ({STATION_NAMES[next.station]}).";
                    return $"Mein Vorschlag: {next.text}{station}";
                default: return KimReview();
            }
        }

        string KimTime()
        {
            if (deadline) return $"Es ist {C.deadlineLabel} – Redaktionsschluss. Jetzt zählt nur noch, was du veröffentlichst.";
            int left = DEADLINE - minutes;
            int researchLeft = Math.Min(actions, left / UncutResearch.BaseCost);
            string upcoming = C.text.upcoming[minutes < 18 ? 0 : minutes < 33 ? 1 : 2];
            return $"Es ist {ClockLabel()}. Bis Redaktionsschluss bleiben {left} Minuten – das reicht noch für {researchLeft} Recherche{Plural(researchLeft, "", "n")}. {upcoming}";
        }

        // One concrete hint for the step the player is looking at, without giving away the full solution.
        string KimTip()
        {
            Func<string, bool> has = Has;
            Func<string, bool> clue = id => videoClues.Any(c => c.id == id);
            if (tab == "video") return C.tips.video(has, clue);
            if (tab == "research")
            {
                if (actions == 0) return "Du hast keine Rechercheaktionen mehr. Arbeite mit dem, was du hast.";
                return C.tips.research(id => researched.Contains(id));
            }
            if (tab == "board")
            {
                var open = C.connections.FirstOrDefault(p => Has(p.a) && Has(p.b) && !UncutEvidenceRules.AlreadyConnected(gameState, p.a, p.b));
                if (open == null) return "Ich sehe keine offensichtliche Verbindung mehr. Recherchiere weiter oder geh zum Bericht.";
                return $"Nimm „{Ev(open.a).title}“. Welche andere Karte erklärt, was diese Karte offen lässt?";
            }
            if (tab == "timeline")
            {
                var unlocked = TimelineUnlocked();
                if (unlocked.Count < 3) return C.tips.timelineMissing;
                if (timelineCorrect) return "Der Ablauf steht schon – gut gemacht.";
                var ordered = unlocked.OrderBy(e => e.order).ToList();
                int wrong = ordered.FindIndex(e => !timeline.TryGetValue(ordered.IndexOf(e), out var placed) || placed != e.id);
                return $"Feld {wrong + 1} stimmt noch nicht. {C.tips.timelineOrder}";
            }
            return report.Count > 0 ? KimReview() : C.tips.reportStart;
        }

        // Report check: says what kind of problem exists, but not which statement it is.
        string KimReview()
        {
            if (report.Count == 0) return "Dein Bericht ist noch leer. Wähle erst ein paar Aussagen aus.";
            var r = EvaluateReport();
            int Count(string verdict, bool? withProof = null) => r.entries.Count(e => e.verdict == verdict && (withProof == null || !string.IsNullOrEmpty(e.proof) == withProof));
            var notes = new List<string>();
            if (Count("false") > 0) notes.Add(C.text.falseNote);
            int wrongProof = Count("unbacked", true);
            if (wrongProof > 0) notes.Add($"Bei {wrongProof} Aussage{Plural(wrongProof, "", "n")} passt der gewählte Beleg nicht zum Inhalt.");
            int noProof = Count("unbacked", false);
            if (noProof > 0) notes.Add($"{noProof} Aussage{Plural(noProof, " hat", "n haben")} noch gar keinen Beleg.");
            bool exculpatoryHeld = C.exculpation.Any(kv => !report.ContainsKey(kv.Key) && evidence.Contains(kv.Value));
            if (exculpatoryHeld) notes.Add(C.text.exculpatoryHeld);
            else if (!r.exculpated) notes.Add(C.text.coreQuestion);
            if (r.backed < FACT_GOAL) notes.Add($"Belegte Fakten bisher: {r.backed} von {FACT_GOAL} – das Bild ist noch dünn.");
            return notes.Count > 0 ? "Ich hab gegengelesen: " + string.Join(" ", notes) : "Ich hab gegengelesen: alles belegt, nichts übertrieben. Von mir aus kann das raus.";
        }

        string KimContextSnapshot()
        {
            string phase = tab == "video" ? "Videoanalyse"
                : tab == "research" ? "Recherche"
                : tab == "board" ? "Beweise verbinden"
                : tab == "timeline" ? "Timeline"
                : "Bericht";
            string progress =
                $"Fall: {C.label}\nAkt {act}; Phase: {phase}; Aktionen übrig: {actions}; Spielzeit: {minutes} Minuten.\n" +
                $"Fortschritt: {evidence.Count} entdeckte Belege, {researched.Count} abgeschlossene Recherchen, " +
                $"{connections.Count} bestätigte Verbindungen, {timeline.Count} Timeline-Zuordnungen und {report.Count} Berichtsaussagen.";
            string discoveries = KimDialogueContext.BuildDiscoveredContext(C, evidence, researched);
            return string.IsNullOrEmpty(discoveries) ? progress : progress + "\n" + discoveries;
        }

        void AskKim(string id)
        {
            if (published || kimRequestPending) return;
            string history = KimDialogueContext.BuildConversationHistory(feed);
            AddFeed("Du", "me", KimLabel(id), true);
            if (id == "tip")
            {
                string hint = KimTip();
                string context = KimContextSnapshot();
                int tipCost = KimCost(id);
                RequestKimMessage("Gib mir einen Tipp.", context, history, hint, tipCost);
                RenderKimPrompts();
                return;
            }

            KimSay(KimAnswer(id));
            int cost = KimCost(id);
            if (cost > 0) SpendTime(cost);
            RenderKimPrompts();
        }

        void SendKimChatMessage(string message)
        {
            if (published || kimRequestPending) return;
            string userMessage = message == null ? string.Empty : message.Trim();
            if (userMessage.Length > KIM_CHAT_INPUT_LIMIT)
                userMessage = userMessage.Substring(0, KIM_CHAT_INPUT_LIMIT);
            if (string.IsNullOrWhiteSpace(userMessage)) return;

            string history = KimDialogueContext.BuildConversationHistory(feed);
            AddFeed("Du", "me", userMessage, true);
            if (KimDialogueContext.IsPaidHintRequest(userMessage))
            {
                KimSay("Für konkrete Hinweise oder die Lösung nutze bitte „Gib mir einen Tipp“. Ich kann dir aber den bisherigen Ermittlungsstand zusammenfassen.");
                RenderLivePhone();
                return;
            }

            RequestKimMessage(userMessage, KimContextSnapshot(), history, null, 0);
        }

        void RequestKimMessage(string userMessage, string context, string history, string authoritativeHint, int tipCost)
        {
            kimRequestPending = true;
            int requestGeneration = gameSessionGeneration;
            Debug.Log("[OLLAMA REQUEST] Kim requested an Ollama-generated message.");
            RenderLivePhone();

            void Complete(string generated)
            {
                if (requestGeneration != gameSessionGeneration || !kimRequestPending)
                {
                    Debug.LogWarning("[OLLAMA STALE] Ignored a response belonging to a previous game session.");
                    return;
                }
                kimRequestPending = false;
                if (string.IsNullOrWhiteSpace(generated))
                {
                    KimSay("Meine KI-Verbindung ist gerade nicht erreichbar. Versuch es erneut.");
                }
                else
                {
                    if (tipCost > 0) SpendTime(tipCost);
                    KimSay(generated);
                    Debug.Log($"[OLLAMA DISPLAYED] {generated}");
                }
                RenderKimPrompts();
                RenderLivePhone();
            }

            if (ollamaDialogueAdapter == null)
            {
                Debug.LogError("[OLLAMA ERROR] No OllamaDialogueAdapter is available on the game object.");
                Complete(null);
                return;
            }

            if (authoritativeHint != null)
                ollamaDialogueAdapter.GenerateHint(context, history, authoritativeHint, Complete);
            else
                ollamaDialogueAdapter.GenerateConversationResponse(context, history, userMessage, Complete);
        }

        // ======================================================================
        // Research
        // ======================================================================
        // Recherche-Kosten sinken ab einer Belege-Kette von 3 auf der Pinnwand (Flow-Bonus).
        int ResearchCost() => UncutResearch.Cost(gameState);

        void ConsumeAction(string id)
        {
            int cost = ResearchCost();
            int minutesBefore = minutes;
            var (action, newlyAdded, story) = UncutResearch.Complete(C, gameState, id);
            if (action == null) return;

            AddFeed(action.who, action.avatar, action.message);
            AddFeed(story.who, story.avatar, story.text);
            KimSay(action.kim);
            CheckActProgress();
            PlayTone("evidence");
            var events = SpendTime(cost);
            FloatText(actionPips, "−" + cost + " Min", "cost");
            AfterEvidenceChanged();
            if (!deadline)
            {
                RenderTab();
                ShowActionSummary(action, newlyAdded, minutesBefore, events);
            }
        }

        // ======================================================================
        // Evidence board
        // ======================================================================
        string ExplainConnection(string a, string b)
        {
            var match = UncutEvidenceRules.FindConnection(C, a, b);
            return match != null ? match.text : "Diese Hinweise ergänzen einander, reichen allein aber nicht für eine eindeutige Schlussfolgerung.";
        }

        void SelectEvidence(string id)
        {
            if (!evidence.Contains(id)) return;
            if (selectedEvidence.Contains(id)) { selectedEvidence.Remove(id); RenderTab(); return; }
            selectedEvidence.Add(id);
            if (selectedEvidence.Count < 2) { RenderTab(); return; }
            string a = selectedEvidence[0], b = selectedEvidence[1];
            var connection = UncutEvidenceRules.Connect(C, gameState, a, b);
            if (connection == ConnectionResult.Existing)
            {
                hasLastConnection = true; lastSupported = true;
                lastConnectionText = "Bereits verbunden: " + ExplainConnection(a, b);
            }
            else
            {
                bool supported = connection == ConnectionResult.Supported;
                if (supported)
                {
                    if (boardStreak == 3) FloatText(stationLayer, "🔥 Kette ×3 – Recherche kostet nur noch " + ResearchCost() + " Min!", "good");
                    else if (boardStreak > 3) FloatText(stationLayer, "🔥 Kette ×" + boardStreak + "!", "good");
                    else FloatText(stationLayer, "✓ Belegte Verbindung (Kette ×" + boardStreak + ")", "good");
                }
                else
                {
                    Shake(stationLayer);
                    FloatText(stationLayer, "✗ Falsche Verbindung (−" + COST_WRONG_CONNECTION + " Min)", "bad");
                }
                if (wrongStreak == 2) KimSay("Zweimal daneben – Raten kostet Zeit. Frag mich nach einem Tipp, wenn du feststeckst.");
                hasLastConnection = true; lastSupported = supported;
                lastConnectionText = supported ? ExplainConnection(a, b) : $"{Ev(a).title} und {Ev(b).title} sagen zusammen nichts Belastbares aus. (+{COST_WRONG_CONNECTION} Min)";
                PlayTone(supported ? "evidence" : "tick");
            }
            selectedEvidence.Clear();
            RenderHeader();
            RenderTab();
            if (hasLastConnection && !lastSupported) SpendTime(COST_WRONG_CONNECTION);
        }

        // ======================================================================
        // Timeline
        // ======================================================================
        void SetTimelineEvent(string eventId, int slotIndex)
        {
            if (!UncutTimelineRules.Place(C, gameState, eventId, slotIndex)) return;
            timelineChecked = false;
            RenderChecklist();
            RenderTab();
        }

        void ClearTimeline()
        {
            UncutTimelineRules.Clear(gameState);
            timelineChecked = false;
            RenderChecklist();
            RenderTab();
        }

        void CheckTimeline()
        {
            var status = UncutTimelineRules.Check(C, gameState);
            if (status == TimelineResult.Locked) { ShowToast("Finde zuerst weitere Ereignisse in den Ermittlungsakten."); return; }
            timelineChecked = true;
            if (status == TimelineResult.Incomplete)
            {
                RenderChecklist();
                RenderTab();
                ShowToast("Ordne erst alle freigeschalteten Ereignisse zu.");
                return;
            }
            if (timelineCorrect)
            {
                AddFeed("Maya", "maya", C.text.timelineSolved);
                ShowToast("Timeline stimmt. Die Ereigniskette ist rekonstruiert.");
                PlayTone("evidence");
            }
            else ShowToast($"+{COST_WRONG_TIMELINE} Min · {C.text.timelineWrong}");
            RenderHeader();
            RenderTab();
            if (!timelineCorrect) SpendTime(COST_WRONG_TIMELINE);
        }

        // ======================================================================
        // Report
        // ======================================================================
        void ToggleClaim(string id)
        {
            if (published || !C.claims.Any(c => c.id == id)) return;
            if (report.ContainsKey(id)) report.Remove(id);
            else report[id] = "";
            proofPicker = null;
            RenderChecklist();
            RenderTab();
            RenderKimPrompts();
        }

        void PickProof(string evidenceId)
        {
            if (published || proofPicker == null) return;
            report[proofPicker] = evidenceId;
            proofPicker = null;
            RenderChecklist();
            RenderTab();
        }

        List<string> ReportIds() => C.claims.Select(c => c.id).Where(report.ContainsKey).ToList();

        // Scores the report. Accuracy needs correct AND complete reporting; fairness asks whether the
        // report protects the accused; tempo only counts as far as the report is accurate.
        ReportResult EvaluateReport() =>
            UncutReportEvaluator.Evaluate(C, report, researched.Count, minutes, harmed);

        void Publish(string choice)
        {
            if (!UncutReportEvaluator.TryPublish(C, gameState, choice, out var outcome)) return;
            string type = ending;
            bool alarming = type == "claim" || type == "backfire";
            AddFeed(outcome.reaction.who, outcome.reaction.avatar, outcome.reaction.text);
            AddFeed(outcome.followUp.who, outcome.followUp.avatar, outcome.followUp.text);
            RenderHeader();
            RenderTab();
            PlayTone(alarming || type == "rushed" ? "alert" : "publish");
            if (result != null && result.total >= 70)
            {
                Burst(stationLayer, new Color(0.56f, 0.88f, 0.8f));
                PlayTone("success", 0.9f);
            }
            else if (alarming) Shake(stage);
            NarrativeEnding(outcome);
        }

        // ======================================================================
        // Cases & reset
        // ======================================================================
        void LoadCase(string id)
        {
            C = caseCatalog.Get(id);
            environment?.SetMonitorPoster(Resources.Load<Texture2D>("UNCUT/" + C.poster));
            RenderTopbarStatic();
            ResetGame();
        }

        void ResetGame()
        {
            narrative.Stop(false);
            narrativeEvents.Clear();
            gameSessionGeneration++;
            kimRequestPending = false;
            ollamaDialogueAdapter?.CancelPending();
            StopVideo();
            CloseDialog();
            ResetLivePhone();
            HideToast();
            gameState.Reset(ResearchBudget);
            if (kimChatInput != null) kimChatInput.value = string.Empty;
            UpdateKimChatAvailability();
            tab = "video"; selectedEvidence = new List<string>(); timelineChecked = false;
            hasLastConnection = false; proofPicker = null;
            feed.AddRange(C.feed.Select(f => new FeedItem { who = f.who, avatar = f.avatar, text = f.text, time = ClockLabel(0) }));
            pendingEvent = null;
            ResetPhase2();
            ResetFlow();
            ShowScreen("intro");
            RenderIntro();
        }

        void BeginInvestigation()
        {
            if (currentScreen == "game") return;
            ShowScreen("game");
            // The opening messages were already shown in the intro, so they appear without typing delay.
            if (phoneShown == 0) phoneShown = feed.Count;
            RenderLivePhone();
            PlayIntroTransition();
            HoldNotifications(5f);
            rootEl.schedule.Execute(() => { if (currentScreen == "game" && act == 1) ShowTitleCard(); }).StartingIn(1000);
            if (!kimFlags.Contains("intro")) { kimFlags.Add("intro"); KimSay(C.kimIntro); }
            RenderHeader();
        }

        // Opens a station: the camera moves to the object on the desk and its panel slides in.
        void SetTab(string t)
        {
            string target = STEPS.Contains(t) ? t : "video";
            if (!StationUnlocked(target) && !(deadline && !published))
            {
                ShowToast(LockReason(target));
                PlayTone("fail", 0.5f);
                return;
            }
            if (tab == "video" && t != "video") PauseVideo();
            tab = target;
            if (deadline && !published && tab != "publish")
            {
                tab = "publish";
                ShowToast("Redaktionsschluss – jetzt zählt nur noch der Bericht.");
            }
            if (tab == "publish" && !published && !kimFlags.Contains("publish"))
            {
                kimFlags.Add("publish");
                KimSay(C.text.publishHint);
            }
            proofPicker = null;
            OpenStation();
        }

        public void InteractWithEnvironment(UncutInteractable interactable)
        {
            if (!CanInteractWithEnvironment || interactable == null)
                return;

            if (interactable.Station == UncutStation.Smartphone)
            {
                SetPhoneOpen(!phoneOpen);
                return;
            }

            if (UncutInteractionSystem.TryGetTab(interactable.Station, out string targetTab))
                SetTab(targetTab);
        }

        void Finish()
        {
            if (!published) return;
            StopVideo();
            ShowScreen("ending");
            RenderEnding(false);
        }

        void ToggleFullscreen()
        {
            Screen.fullScreen = !Screen.fullScreen;
        }

        // ======================================================================
        // Keyboard
        // ======================================================================
        void HandleKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (proofPicker != null) { proofPicker = null; RenderTab(); return; }
                if (dialogOpen) { CloseDialog(); return; }
                if (phoneOpen) { SetPhoneOpen(false); return; }
                if (currentScreen == "game" && atStation && !(deadline && !published)) { GoDesk(); return; }
            }
            if (currentScreen == "intro" && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) { StartGame(); return; }
            if (phoneOpen || titleCardOpen) return;
            if (kb.hKey.wasPressedThisFrame && currentScreen == "game") { if (dialogOpen) CloseDialog(); else OpenHelp(); return; }
            if (kb.nKey.wasPressedThisFrame && currentScreen == "game" && !dialogOpen) { OpenNetwork(); return; }
            if (currentScreen == "game" && atStation && tab == "video" && !dialogOpen)
            {
                if (kb.leftArrowKey.wasPressedThisFrame) SkipVideo(-1);
                if (kb.rightArrowKey.wasPressedThisFrame) SkipVideo(1);
                if (kb.spaceKey.wasPressedThisFrame) ToggleVideo();
            }
        }

        // ======================================================================
        // Video (VideoPlayer → RenderTexture → UI background)
        // ======================================================================
        bool videoPeek;          // playing one frame (muted) only to show it while paused
        float videoPeekTarget;
        bool videoHasFrame;
        string loadedVideoUrl;

        void CreateVideoPlayer()
        {
            videoRT = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32) { name = "UNCUT Video" };
            videoRT.Create();
            vp = gameObject.AddComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.isLooping = false;
            vp.source = VideoSource.Url;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = videoRT;
            vp.aspectRatio = VideoAspectRatio.FitInside;
            vp.audioOutputMode = VideoAudioOutputMode.Direct;
            vp.skipOnDrop = true;
            vp.sendFrameReadyEvents = true;
            vp.prepareCompleted += OnVideoPrepared;
            vp.frameReady += OnVideoFrame;
            vp.loopPointReached += OnVideoEnd;
            vp.errorReceived += (src, msg) => ShowToast("Video konnte nicht geladen werden.");
        }

        string VideoUrl(VideoFile f) => Path.Combine(Application.streamingAssetsPath, "UNCUT", f.file);
        VideoFile CurrentVideo => C.Video(videoVersion);

        void LoadVideo(float resumeAt)
        {
            var f = CurrentVideo;
            string url = VideoUrl(f);
            videoTime = Mathf.Clamp(resumeAt, 0, f.duration);
            if (loadedVideoUrl == url && vp.isPrepared)
            {
                if (videoHasFrame) SetPosterVisible(false);
                PeekFrame(videoTime);
                return;
            }
            vp.Stop();
            ClearVideoRT();
            videoHasFrame = false;
            SetPosterVisible(true);
            loadedVideoUrl = url;
            vp.url = url;
            vp.Prepare();
        }

        void ClearVideoRT()
        {
            var prev = RenderTexture.active;
            RenderTexture.active = videoRT;
            GL.Clear(true, true, new Color(0.035f, 0.06f, 0.063f, 1));
            RenderTexture.active = prev;
        }

        void OnVideoPrepared(VideoPlayer source) => PeekFrame(videoTime);

        void PeekFrame(float t)
        {
            if (!vp.isPrepared) { videoTime = t; return; }
            videoPeek = true;
            videoPeekTarget = t;
            for (ushort i = 0; i < vp.audioTrackCount; i++) vp.SetDirectAudioMute(i, true);
            vp.time = Mathf.Min(t, Mathf.Max(0, CurrentVideo.duration - 0.15f));
            vp.Play();
        }

        void OnVideoFrame(VideoPlayer source, long frameIdx)
        {
            if (!videoHasFrame) { videoHasFrame = true; SetPosterVisible(false); }
            if (videoPeek)
            {
                videoPeek = false;
                vp.Pause();
                for (ushort i = 0; i < vp.audioTrackCount; i++) vp.SetDirectAudioMute(i, false);
                videoTime = videoPeekTarget;
                SyncVideoUI();
            }
        }

        void OnVideoEnd(VideoPlayer source)
        {
            vp.Pause();
            videoTime = CurrentVideo.duration;
            SyncVideoUI();
        }

        bool VideoIsPlaying => vp != null && vp.isPlaying && !videoPeek;

        void ToggleVideo()
        {
            if (!vp.isPrepared) return;
            if (VideoIsPlaying) { vp.Pause(); SyncVideoUI(); return; }
            ClearMark();
            if (!videoPlayedOnce) { videoPlayedOnce = true; RenderChecklist(); }
            videoPeek = false;
            for (ushort i = 0; i < vp.audioTrackCount; i++) vp.SetDirectAudioMute(i, false);
            if (videoTime >= CurrentVideo.duration - 0.1f) { videoTime = 0; vp.time = 0; }
            else vp.time = videoTime;
            vp.Play();
            SyncVideoUI();
        }

        void SeekVideo(float t)
        {
            float target = Mathf.Clamp(t, 0, CurrentVideo.duration);
            videoTime = target;
            if (VideoIsPlaying) vp.time = target;
            else PeekFrame(target);
            SyncVideoUI();
        }

        void SkipVideo(float seconds) => SeekVideo(videoTime + seconds);

        void ReplayVideo()
        {
            if (vp.isPlaying) vp.Pause();
            SeekVideo(0);
        }

        void PauseVideo()
        {
            if (vp != null && vp.isPlaying) vp.Pause();
            videoPeek = false;
        }

        void StopVideo()
        {
            if (vp == null) return;
            vp.Stop();
            videoPeek = false;
            videoHasFrame = false;
            loadedVideoUrl = null;
        }

        void UpdateVideo()
        {
            if (vp == null || currentScreen != "game" || tab != "video" || !atStation) return;
            if (VideoIsPlaying)
            {
                videoTime = Mathf.Min((float)vp.time, CurrentVideo.duration);
                SyncVideoUI();
                videoSurface?.MarkDirtyRepaint();
            }
        }

        void SwitchVideo(string version)
        {
            var f = C.Video(version);
            if (f == null) return;
            if (!string.IsNullOrEmpty(f.unlock) && !evidence.Contains(f.unlock)) { ShowToast(f.lockToast); return; }
            PauseVideo();
            ClearMark();
            videoVersion = version;
            videoTime = 0;
            RenderTab();
        }

        void MarkVideoMoment()
        {
            if (VideoIsPlaying) videoTime = (float)vp.time;
            float t = videoTime;
            var status = UncutVideoInvestigation.Inspect(C, gameState, markRect, out var clue);
            switch (status)
            {
                case ClueStatus.NeedsMark:
                    ShowToast("Pausiere und zieh einen Rahmen um die entscheidende Stelle im Bild.");
                    FlashMarkHint();
                    return;
                case ClueStatus.AlreadyRecorded:
                    ShowToast("Diesen Moment hast du bereits dokumentiert.");
                    return;
                case ClueStatus.MarkTooLarge:
                    ShowToast("Der Rahmen ist zu groß – markiere genauer, was du meinst.");
                    return;
                case ClueStatus.WrongMoment:
                case ClueStatus.WrongRegion:
                    string feedback = status == ClueStatus.WrongMoment
                        ? "Hier ist keine entscheidende Spur. Suche einen anderen Moment."
                        : "Richtiger Moment, aber nicht die entscheidende Stelle im Bild.";
                    ShowToast($"+{COST_WRONG_MARK} Min · {feedback}");
                    PlayTone("fail", 0.7f);
                    SpendTime(COST_WRONG_MARK);
                    return;
            }
            ClearMark();
            PauseVideo();
            videoTime = t;
            CheckActProgress();
            RenderHeader();
            RenderTab();
            ShowToast("SPUR GESICHERT · " + (clue.toastLabel ?? clue.label));
            PlayTone("evidence");
            AfterEvidenceChanged();
        }
    }
}









