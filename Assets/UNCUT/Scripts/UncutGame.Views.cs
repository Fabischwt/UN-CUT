using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// UN//CUT – screens. A 3D newsroom with UI Toolkit station overlays.
// Styles: Resources/UNCUT/USS_Uncut.uss.
namespace Uncut
{
    // Red strings between connected cards on the pinboard.
    public class StringsView : VisualElement
    {
        public readonly List<(Vector2 a, Vector2 b)> lines = new List<(Vector2, Vector2)>();
        public StringsView()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += ctx =>
            {
                var p = ctx.painter2D;
                foreach (var (a, b) in lines)
                {
                    var mid = new Vector2((a.x + b.x) / 2, Mathf.Max(a.y, b.y) + 30);
                    p.strokeColor = new Color(0, 0, 0, 0.25f);
                    p.lineWidth = 3;
                    p.BeginPath(); p.MoveTo(a + new Vector2(2, 3)); p.QuadraticCurveTo(mid + new Vector2(2, 3), b + new Vector2(2, 3)); p.Stroke();
                    p.strokeColor = new Color(0.78f, 0.23f, 0.2f);
                    p.lineWidth = 2.5f;
                    p.BeginPath(); p.MoveTo(a); p.QuadraticCurveTo(mid, b); p.Stroke();
                }
            };
        }
    }

    public partial class UncutGame
    {
        static readonly Dictionary<string, string> STATION_NAMES = new Dictionary<string, string>
        {
            { "video", "Monitor" }, { "research", "Laptop" }, { "board", "Pinnwand" }, { "timeline", "Akten" }, { "publish", "Schreibmaschine" }
        };

        VisualElement rootEl, themeEl, stage, cam, dimmer, hud, stationLayer, stationPanel, dock, introLayer, endingLayer,
            phonePanel, notifyLayer, modalRoot, dragLayer, hotspotLayer, juiceLayer, environmentInteractionPrompt;
        Label toast;
        Label environmentInteractionTitle, environmentInteractionAction, explorationControls;
        VisualElement explorationReticle;
        IVisualElementScheduledItem toastTimer;
        string currentScreen = "intro";
        bool dialogOpen, atStation, phoneOpen;
        int unread;
        Texture2D gradientTex, scanTex, dotTex;

        // HUD / dock / phone refs
        Label caseChip, clockTime, clockEnd, phoneBadge, phoneClock, presence, streakBadge;
        Button hudPhone;
        VisualElement clockEl, clockFill, actionPips, phoneLed, rumorPanel, kimPrompts, workspace;
        ScrollView feedScroll;
        VisualTreeAsset mainHudTemplate;
        VisualTreeAsset chatMessageTemplate;
        VisualTreeAsset smartphoneShellTemplate;
        TextField kimChatInput;
        Button kimChatSend;
        readonly Dictionary<string, VisualElement> dockItems = new Dictionary<string, VisualElement>();
        readonly Dictionary<string, Label> dockNums = new Dictionary<string, Label>();
        readonly Dictionary<string, VisualElement> hotspots = new Dictionary<string, VisualElement>();
        VisualElement dockDesk, dockPhone;

        // video refs
        VisualElement videoSurface, posterEl, scrubFill, scrubThumb, scrubTrack;
        Label timeReadout, toggleBtn;

        // ======================================================================
        // Element helpers
        // ======================================================================
        static void Cls(VisualElement e, string cls)
        {
            if (string.IsNullOrEmpty(cls)) return;
            foreach (var c in cls.Split(' ')) if (c.Length > 0) e.AddToClassList(c);
        }

        VisualElement Div(VisualElement parent, string cls = null)
        {
            var e = new VisualElement();
            Cls(e, cls);
            parent?.Add(e);
            fontsDirty = true;
            return e;
        }

        Label Txt(VisualElement parent, string text, string cls = null)
        {
            var l = new Label(text ?? "");
            l.RemoveFromClassList(Label.ussClassName);
            l.enableRichText = false;
            Cls(l, cls);
            parent?.Add(l);
            fontsDirty = true;
            return l;
        }

        T OnClick<T>(T e, Action action, string sound = "click") where T : VisualElement
        {
            e.AddToClassList("clickable");
            e.AddManipulator(new Clickable(() => { if (sound != null) PlayTone(sound, 0.7f); action(); }));
            return e;
        }

        Label Btn(VisualElement parent, string text, Action action, string cls = "btn", string sound = "click")
        {
            var l = Txt(parent, text, cls);
            return OnClick(l, action, sound);
        }

        VisualElement CloneUiTemplate(VisualElement parent, string resourceName)
        {
            var template = Resources.Load<VisualTreeAsset>("UNCUT/" + resourceName);
            if (template == null)
            {
                Debug.LogError($"[UI] Missing Resources/UNCUT/{resourceName}.uxml.", this);
                return null;
            }

            var instance = template.CloneTree();
            parent.Add(instance);
            return instance;
        }

        // ----------------------------------------------------------------
        // Juice: schwebende Texte, Screen-Shake, Partikel-Burst (prozedural)
        // ----------------------------------------------------------------
        void FloatText(VisualElement anchor, string text, string cls)
        {
            if (juiceLayer == null || anchor == null || rootEl == null || rootEl.panel == null) return;
            var pos = juiceLayer.WorldToLocal(anchor.worldBound.center);
            var l = Txt(juiceLayer, text, "float-text " + cls);
            l.pickingMode = PickingMode.Ignore;
            l.style.left = pos.x - 70;
            l.style.top = pos.y - 14;
            int step = 0;
            IVisualElementScheduledItem it = null;
            it = l.schedule.Execute(() =>
            {
                step++;
                if (step > 9 || l.panel == null) { l.RemoveFromHierarchy(); it?.Pause(); return; }
                float k = step / 9f;
                l.style.translate = new Translate(0, -48f * k);
                l.style.opacity = 1f - k;
            }).Every(45);
        }

        void Shake(VisualElement el)
        {
            if (el == null || el.panel == null) return;
            int step = 0;
            IVisualElementScheduledItem it = null;
            it = el.schedule.Execute(() =>
            {
                step++;
                if (step > 6 || el.panel == null) { el.style.translate = new Translate(0, 0); it?.Pause(); return; }
                float amp = 7f * (1f - step / 7f);
                el.style.translate = new Translate(step % 2 == 0 ? amp : -amp, 0);
            }).Every(45);
        }

        void Burst(VisualElement anchor, Color color, int count = 18)
        {
            if (juiceLayer == null || dotTex == null || anchor == null || anchor.panel == null) return;
            var center = juiceLayer.WorldToLocal(anchor.worldBound.center);
            var rng = new System.Random(7);
            for (int i = 0; i < count; i++)
            {
                var d = Div(juiceLayer, "particle");
                d.pickingMode = PickingMode.Ignore;
                d.style.backgroundImage = new StyleBackground(dotTex);
                d.style.unityBackgroundImageTintColor = color;
                float ang = (float)(rng.NextDouble() * System.Math.PI * 2);
                float dist = 40 + (float)rng.NextDouble() * 95;
                float dx = Mathf.Cos(ang) * dist, dy = Mathf.Sin(ang) * dist * 0.7f - 24;
                d.style.left = center.x - 8;
                d.style.top = center.y - 8;
                int step = 0;
                IVisualElementScheduledItem it = null;
                it = d.schedule.Execute(() =>
                {
                    step++;
                    if (step > 10 || d.panel == null) { d.RemoveFromHierarchy(); it?.Pause(); return; }
                    float k = step / 10f;
                    d.style.translate = new Translate(dx * k, dy * k);
                    d.style.opacity = 1f - k;
                }).Every(40);
            }
        }

        VisualElement Avatar(VisualElement parent, string who, string avatar, string extra = null)
        {
            var a = Div(parent, $"avatar {avatar}-avatar {extra}");
            Txt(a, string.IsNullOrEmpty(who) ? "?" : who.Substring(0, 1), "avatar-letter f-semi");
            return a;
        }

        void Brand(VisualElement parent)
        {
            var row = Div(parent, "brand-row");
            Txt(row, "UN", "brand f-black");
            Txt(row, "//", "brand brand-accent f-black");
            Txt(row, "CUT", "brand f-black");
        }

        static string FormatTime(float n) => $"00:{Mathf.FloorToInt(Mathf.Max(0, n)):00}";
        static void Rot(VisualElement e, float deg) => e.style.rotate = new Rotate(new Angle(deg, AngleUnit.Degree));

        void SetPosterVisible(bool visible)
        {
            if (posterEl != null) posterEl.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            // The video surface only appears once a real frame is in the render texture.
            if (videoSurface != null) videoSurface.style.opacity = visible ? 0f : 1f;
        }

        void ShowToast(string message)
        {
            if (toast == null) return;
            toast.text = message;
            toast.AddToClassList("visible");
            toastTimer?.Pause();
            toastTimer = toast.schedule.Execute(() => toast.RemoveFromClassList("visible")).StartingIn(3400);
        }

        void HideToast()
        {
            toastTimer?.Pause();
            toast?.RemoveFromClassList("visible");
        }

        void BumpClock()
        {
            if (clockEl == null) return;
            clockEl.AddToClassList("bump");
            clockEl.schedule.Execute(() => clockEl.RemoveFromClassList("bump")).StartingIn(260);
            PlayTone("tick", 0.5f);
        }

        // ======================================================================
        // Root
        // ======================================================================
        void BuildRoot()
        {
            rootEl = doc.rootVisualElement;
            rootEl.Clear();
            var sheet = styleSheet != null ? styleSheet : Resources.Load<StyleSheet>("UNCUT/USS_Uncut");
            if (sheet != null && !rootEl.styleSheets.Contains(sheet)) rootEl.styleSheets.Add(sheet);
            rootEl.AddToClassList("uncut-root");

            gradientTex = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var c0 = new Color32(0xf2, 0xb5, 0x44, 255); var c1 = new Color32(0xff, 0x8f, 0x5a, 255); var c2 = new Color32(0xff, 0x5a, 0x4e, 255);
            for (int x = 0; x < 256; x++)
            {
                float t = x / 255f;
                gradientTex.SetPixel(x, 0, t < 0.65f ? Color.Lerp(c0, c1, t / 0.65f) : Color.Lerp(c1, c2, (t - 0.65f) / 0.35f));
            }
            gradientTex.Apply();

            themeEl = Div(rootEl, "uncut");
            stage = Div(themeEl, "stage");

            // The camera layer holds the station hotspots over the 3D environment.
            cam = Div(stage, "camera");
            BuildRoomDecor();
            dimmer = Div(stage, "dimmer");
            dimmer.pickingMode = PickingMode.Ignore;

            stationLayer = Div(stage, "station-layer");
            stationLayer.pickingMode = PickingMode.Ignore;
            BuildHud();
            BuildDock();
            dock.style.display = DisplayStyle.None;
            BuildPhone();
            notifyLayer = Div(stage, "notify-layer");
            notifyLayer.pickingMode = PickingMode.Ignore;
            breakingLayer = Div(stage, "breaking-layer");
            breakingLayer.pickingMode = PickingMode.Ignore;
            introLayer = Div(stage, "intro-layer");
            endingLayer = Div(stage, "ending-layer");
            modalRoot = Div(stage, "modal-root");
            modalRoot.pickingMode = PickingMode.Ignore;
            dragLayer = Div(stage, "drag-layer");
            dragLayer.pickingMode = PickingMode.Ignore;
            toast = Txt(stage, "", "toast");
            toast.pickingMode = PickingMode.Ignore;
            juiceLayer = Div(stage, "juice-layer");
            juiceLayer.pickingMode = PickingMode.Ignore;
            BuildEnvironmentInteractionPrompt();
            explorationReticle = Div(stage, "exploration-reticle");
            explorationReticle.pickingMode = PickingMode.Ignore;
            explorationControls = Txt(stage, "", "exploration-controls f-mono");
            explorationControls.pickingMode = PickingMode.Ignore;
            UpdateExplorationHud(false);

            // Scanline-Streifen (Video) und weicher Partikel-Punkt – prozedural gebaked, keine externen Assets.
            scanTex = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            scanTex.SetPixels32(new[] { new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 110) });
            scanTex.Apply();
            dotTex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var dp = new Color32[32 * 32];
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                float dx = x - 15.5f, dy = y - 15.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 15.5f;
                float a = d >= 1f ? 0f : 1f - d;
                dp[y * 32 + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
            }
            dotTex.SetPixels32(dp);
            dotTex.Apply();

            // Gentle pulse for suggested objects and the phone LED.
            bool pulse = false;
            stage.schedule.Execute(() => { pulse = !pulse; stage.EnableInClassList("pulse-on", pulse); }).Every(700);
        }

        void BuildRoomDecor()
        {
            hotspotLayer = Div(cam, "hotspot-layer");
            hotspotLayer.pickingMode = PickingMode.Ignore;
            var hotspotTemplate = Resources.Load<VisualTreeAsset>("UNCUT/UI_StationHotspot");
            if (hotspotTemplate == null)
                Debug.LogError("[ENVIRONMENT UI] Missing Resources/UNCUT/UI_StationHotspot.uxml.", this);
            Camera sceneCamera = Camera.main;
            foreach (string id in new List<string>(RoomView.Spots.Keys))
            {
                if (environment != null && environment.TryGetStationScreenRect(id, sceneCamera, out var projected))
                    RoomView.Spots[id] = projected;
            }
            foreach (var kv in RoomView.Spots)
            {
                string id = kv.Key;
                var r = kv.Value;
                VisualElement hs;
                if (hotspotTemplate != null)
                {
                    var instance = hotspotTemplate.CloneTree();
                    hs = instance.Q<VisualElement>("station-hotspot");
                    if (hs == null)
                    {
                        Debug.LogError("[ENVIRONMENT UI] UI_StationHotspot.uxml is missing station-hotspot.", this);
                        hs = Div(hotspotLayer, "hotspot");
                    }
                    else
                    {
                        hs.RemoveFromHierarchy();
                        hotspotLayer.Add(hs);
                        var number = hs.Q<Label>("station-hotspot-number");
                        var label = hs.Q<Label>("station-hotspot-label");
                        if (id == "phone")
                        {
                            if (number != null) number.style.display = DisplayStyle.None;
                            if (label != null) label.text = "Handy · Gruppenchat";
                        }
                        else
                        {
                            int numberValue = Array.IndexOf(STEPS, id) + 1;
                            if (number != null) number.text = numberValue.ToString();
                            if (label != null) label.text = $"{STATION_NAMES[id]} · {STEP_LABELS[numberValue - 1]}";
                        }
                    }
                }
                else
                {
                    hs = Div(hotspotLayer, "hotspot");
                }
                hs.style.left = r.x; hs.style.top = r.y; hs.style.width = r.width; hs.style.height = r.height;
                hs.pickingMode = PickingMode.Ignore;
                hotspots[id] = hs;
            }
            phoneLed = Div(cam, "phone-led");
            phoneLed.pickingMode = PickingMode.Ignore;
            BuildKim();
            kimView.style.display = DisplayStyle.None;
            phoneLed.style.display = DisplayStyle.None;
        }

        void BuildEnvironmentInteractionPrompt()
        {
            var template = Resources.Load<VisualTreeAsset>("UNCUT/UI_EnvironmentPrompt");
            if (template == null)
            {
                Debug.LogError("[ENVIRONMENT UI] Missing Resources/UNCUT/UI_EnvironmentPrompt.uxml.", this);
                return;
            }

            var prompt = template.CloneTree().Q<VisualElement>("environment-interaction-prompt");
            environmentInteractionTitle = prompt?.Q<Label>("environment-interaction-title");
            environmentInteractionAction = prompt?.Q<Label>("environment-interaction-action");
            if (environmentInteractionTitle == null || environmentInteractionAction == null)
            {
                Debug.LogError("[ENVIRONMENT UI] UI_EnvironmentPrompt.uxml is missing the station prompt labels.", this);
                return;
            }

            environmentInteractionPrompt = prompt;
            environmentInteractionPrompt.pickingMode = PickingMode.Ignore;
            environmentInteractionTitle.pickingMode = PickingMode.Ignore;
            environmentInteractionAction.pickingMode = PickingMode.Ignore;
            environmentInteractionPrompt.RemoveFromHierarchy();
            stage.Add(environmentInteractionPrompt);
        }

        public bool ExplorationAvailable => currentScreen == "game" && !atStation && !phoneOpen && !dialogOpen && !narrative.Playing && !titleCardOpen;
        public bool CanInteractWithEnvironment => ExplorationAvailable;

        public void UpdateExplorationHud(bool captured)
        {
            bool exploring = ExplorationAvailable;
            explorationReticle?.EnableInClassList("visible", captured && exploring);
            if (explorationControls == null)
                return;
            explorationControls.EnableInClassList("visible", exploring);
            if (exploring)
                explorationControls.text = captured
                    ? "WASD · Gehen    Maus · Umsehen    Esc · Maus freigeben    H · Hilfe"
                    : "Klick in den Raum · Weitergehen    H · Hilfe";
        }

        public void SetEnvironmentHover(string stationId, string displayName, bool captured = false)
        {
            bool show = CanInteractWithEnvironment && !string.IsNullOrEmpty(stationId);
            foreach (var entry in hotspots)
                entry.Value.EnableInClassList("hovered", show && entry.Key == stationId);

            explorationReticle?.EnableInClassList("has-target", show);
            if (environmentInteractionPrompt == null)
                return;
            environmentInteractionPrompt.EnableInClassList("visible", show);
            if (show)
            {
                bool unlocked = stationId == "phone" || StationUnlocked(stationId);
                environmentInteractionTitle.text = displayName ?? stationId;
                environmentInteractionAction.text = unlocked ? (captured ? "E · ÖFFNEN" : "KLICK · ÖFFNEN") : LockReason(stationId);
            }
        }

        // ======================================================================
        // Camera
        // ======================================================================
        void FocusCamera(Rect r, float fill, bool instant = false)
        {
            float s = Mathf.Clamp(Mathf.Min(1440f * fill / r.width, 810f * fill / r.height), 1f, 2.6f);
            float tx = Mathf.Clamp(720 - s * r.center.x, 1440 - 1440 * s, 0);
            float ty = Mathf.Clamp(405 - s * r.center.y, 810 - 810 * s, 0);
            cam.EnableInClassList("instant", instant);
            cam.style.scale = new Scale(new Vector3(s, s, 1));
            cam.style.translate = new Translate(tx, ty);
            if (instant) cam.schedule.Execute(() => cam.RemoveFromClassList("instant")).StartingIn(50);
        }

        void CameraOverview(bool instant = false) => FocusCamera(new Rect(0, 0, 1440, 810), 1f, instant);

        // ======================================================================
        // Screens
        // ======================================================================
        void ShowScreen(string name)
        {
            if (name != "game")
            {
                Camera.main?.GetComponent<UncutFirstPerson>()?.Leave();
                dimmer.EnableInClassList("board-focus", false);
            }
            currentScreen = name;
            introLayer.style.display = name == "intro" ? DisplayStyle.Flex : DisplayStyle.None;
            endingLayer.style.display = name == "ending" ? DisplayStyle.Flex : DisplayStyle.None;
            bool game = name == "game";
            hud.EnableInClassList("shown", game);
            dock.EnableInClassList("shown", game);
            hotspotLayer.pickingMode = PickingMode.Ignore;
            hotspotLayer.style.display = DisplayStyle.None;
            foreach (var hs in hotspots.Values) hs.pickingMode = PickingMode.Ignore;
            if (name == "intro")
            {
                atStation = false;
                stationLayer.Clear();
                workspace = null;
                SetPhoneOpen(false, true);
                unread = 0;
                notifyLayer.Clear();
                introLayer.RemoveFromClassList("out");
                dimmer.EnableInClassList("on", true);
                dimmer.EnableInClassList("intro", true);
                CameraOverview(true);
            }
            else if (name == "ending")
            {
                atStation = false;
                stationLayer.Clear();
                workspace = null;
                SetPhoneOpen(false, true);
                notifyLayer.Clear();
                dimmer.EnableInClassList("on", true);
                dimmer.EnableInClassList("intro", false);
                FocusCamera(new Rect(600, 380, 820, 330), 1f);
                PlayTone("stamp");
            }
            UpdatePhoneBadge();
        }

        void PlayIntroTransition()
        {
            introLayer.AddToClassList("out");
            introLayer.schedule.Execute(() => { if (currentScreen == "game") introLayer.style.display = DisplayStyle.None; }).StartingIn(500);
            dimmer.EnableInClassList("intro", false);
            dimmer.EnableInClassList("on", false);
            dimmer.pickingMode = PickingMode.Ignore;
            FocusCamera(RoomView.Spots["phone"], 0.5f, true);
            cam.schedule.Execute(() => CameraOverview()).StartingIn(80);
            PlayTone("whoosh", 0.8f);
            atStation = false;
            RenderHeader();
        }

        // ======================================================================
        // Intro
        // ======================================================================
        void RenderIntro()
        {
            if (introLayer == null || C == null) return;
            introLayer.Clear();
            var story = C.intro;

            var top = Div(introLayer, "intro-topline");
            Brand(top);
            Txt(top, C.label, "chapter-label f-mono");

            var center = Div(introLayer, "intro-center");
            var phoneCol = Div(center, "intro-phone-col");
            var eyebrow = Div(phoneCol, "intro-eyebrow");
            Div(eyebrow, "live-dot");
            Txt(eyebrow, $"EINGEHENDE NACHRICHT · {story.time}", "eyebrow f-mono");

            var phone = Div(phoneCol, "phone intro-phone");
            Div(phone, "phone-speaker");
            var status = Div(phone, "phone-status");
            Txt(status, story.time, "f-mono");
            Txt(status, "◔ ◔ ▰", "f-mono");
            var header = Div(phone, "chat-header");
            Avatar(header, story.sender, story.avatar);
            var names = Div(header, "chat-names");
            Txt(names, story.sender, "chat-name f-bold");
            Txt(names, "Schulredaktion", "chat-sub");
            Div(header, "online-dot");

            var msgs = Div(phone, "intro-messages");
            var items = new List<VisualElement>();
            items.Add(Txt(msgs, story.messages[0], "bubble incoming intro-msg"));
            items.Add(Txt(msgs, story.messages[1], "bubble incoming intro-msg"));
            var preview = Div(msgs, "viral-preview intro-msg");
            var mini = Div(preview, "mini-video");
            var poster = Resources.Load<Texture2D>("UNCUT/" + C.poster);
            if (poster != null) mini.style.backgroundImage = new StyleBackground(poster);
            Div(mini, "mini-shade");
            Txt(mini, "▶", "play-triangle");
            Txt(mini, story.stamp, "video-stamp f-mono");
            Txt(preview, story.preview, "viral-title f-bold");
            var stats = Div(preview, "viral-stats");
            foreach (var s in story.stats) Txt(stats, s, "f-mono");
            items.Add(preview);
            items.Add(Txt(msgs, story.closing, "bubble incoming intro-msg"));
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                bool first = i == 0;
                item.schedule.Execute(() =>
                {
                    item.AddToClassList("in");
                    if (currentScreen == "intro") PlayTone(first ? "buzz" : "notify", first ? 0.6f : 0.35f);
                }).StartingIn(600 + i * 800);
            }
            var input = Div(phone, "phone-input");
            Txt(input, "Nachricht …");
            Txt(input, "➤", "accent");

            var copy = Div(center, "intro-copy");
            Txt(copy, "EINE NACHRICHT. TAUSEND WAHRHEITEN.", "eyebrow accent f-mono");
            Txt(copy, story.titleLine1, "intro-title f-serif-bold");
            Txt(copy, story.titleLine2, "intro-title accent f-serif-bold");
            Txt(copy, story.copy, "intro-text");
            var picker = Div(copy, "case-picker");
            foreach (var c in caseCatalog.All)
            {
                var id = c.id;
                Btn(picker, c.chip, () => LoadCase(id), "chip" + (c.id == C.id ? " active" : ""));
            }
            var rtRow = Div(copy, "realtime-row");
            Btn(rtRow, realtimeOn ? "◉ Echtzeit-Uhr: an" : "○ Echtzeit-Uhr: aus", () => { realtimeOn = !realtimeOn; SaveAudioPrefs(); RenderIntro(); }, "chip" + (realtimeOn ? " active" : ""));
            Txt(rtRow, "Die Zeit läuft auch ohne Aktionen weiter.", "realtime-hint");
            var start = OnClick(Div(copy, "btn primary start-button"), StartGame);
            Txt(start, "Fall öffnen", "f-bold");
            Txt(start, "↗", "f-bold start-arrow");
            Txt(copy, "FIKTIONALES SZENARIO · DU BESTIMMST, WAS DIE REDAKTION VERÖFFENTLICHT", "micro-copy f-mono");

            Btn(copy, "UN//CUT · Intro wiederholen", PlayGlobalNarrative, "btn outline");
            var footer = Div(introLayer, "intro-footer");
            Txt(footer, "MEDIENREDAKTION · SCHULZEITUNG", "f-mono");
            Txt(footer, "DRÜCKE ENTER ZUM STARTEN", "f-mono");
        }

        // ======================================================================
        // HUD, dock, phone
        // ======================================================================
        void BuildHud()
        {
            mainHudTemplate = Resources.Load<VisualTreeAsset>("UNCUT/UI_MainHud");
            if (mainHudTemplate == null)
            {
                Debug.LogError("[UI] Missing Resources/UNCUT/UI_MainHud.uxml.", this);
                return;
            }

            hud = mainHudTemplate.CloneTree().Q<VisualElement>("hud");
            stage.Add(hud);
            caseChip = hud.Q<Label>("case-chip");
            BuildSticky();

            var file = OnClick(hud.Q<VisualElement>("hud-file"), OpenEvidenceFile, null);
            file.tooltip = "Beweis-Akte: alles, was du bisher weißt";
            evidenceButtonLabel = hud.Q<Label>("evidence-button-label");
            clockEl = hud.Q<VisualElement>("hud-clock");
            clockTime = hud.Q<Label>("clock-time");
            clockFill = hud.Q<VisualElement>("clock-fill");
            clockEnd = hud.Q<Label>("clock-end");
            var grad = hud.Q<VisualElement>(className: "gradient-fill");
            grad.style.backgroundImage = new StyleBackground(gradientTex);
            liveLabel = hud.Q<Label>("live-label");

            hud.Q<VisualElement>("hud-actions").tooltip = "Verbleibende Rechercheaktionen. Recherchiere am Laptop.";
            actionPips = hud.Q<VisualElement>("action-pips");
            streakBadge = hud.Q<Label>("streak-badge");
            streakBadge.pickingMode = PickingMode.Ignore;
            streakBadge.tooltip = "Belege-Kette auf der Pinnwand: ab ×3 kostet Recherche 4 Minuten weniger";
            hudPhone = hud.Q<Button>("hud-phone");
            hudPhone.clicked += () => SetPhoneOpen(!phoneOpen);
            hudPhone.tooltip = "Nachrichten am Handy lesen";
            hudPhone.style.display = DisplayStyle.None;
            var helpBtn = OnClick(hud.Q<Label>("help-button"), OpenHelp);
            helpBtn.tooltip = "Hilfe & Shortcuts (H)";
            OnClick(hud.Q<Label>("settings-button"), OpenSettings);
            OnClick(hud.Q<Label>("fullscreen-button"), ToggleFullscreen);
        }

        void BuildDock()
        {
            dock = Div(stage, "dock");
            dockDesk = OnClick(Div(dock, "dock-item desk"), GoDesk, null);
            Txt(dockDesk, "⌂", "dock-icon");
            Txt(dockDesk, "Schreibtisch", "dock-label f-semi");
            Div(dock, "dock-sep");
            for (int i = 0; i < STEPS.Length; i++)
            {
                string step = STEPS[i];
                var item = OnClick(Div(dock, "dock-item"), () => SetTab(step), null);
                dockNums[step] = Txt(item, (i + 1).ToString(), "dock-num f-bold");
                Txt(item, STEP_LABELS[i], "dock-label f-semi");
                dockItems[step] = item;
            }
            Div(dock, "dock-sep");
            dockPhone = OnClick(Div(dock, "dock-item phone-item"), () => SetPhoneOpen(!phoneOpen), null);
            Txt(dockPhone, "✆", "dock-icon");
            Txt(dockPhone, "Handy", "dock-label f-semi");
            phoneBadge = Txt(dockPhone, "", "badge f-bold");
            var net = OnClick(Div(dock, "dock-item"), OpenNetwork, null);
            Txt(net, "◎", "dock-icon");
            Txt(net, "Netz", "dock-label f-semi");
        }

        void BuildPhone()
        {
            smartphoneShellTemplate = Resources.Load<VisualTreeAsset>("UNCUT/UI_SmartphoneShell");
            if (smartphoneShellTemplate == null)
            {
                Debug.LogError("[KIM CHAT] Missing Resources/UNCUT/UI_SmartphoneShell.uxml.", this);
                return;
            }

            phonePanel = smartphoneShellTemplate.CloneTree().Q<VisualElement>("phone-panel");
            stage.Add(phonePanel);
            phoneClock = phonePanel.Q<Label>("phone-clock");
            presence = phonePanel.Q<Label>("phone-presence");
            var phoneClose = phonePanel.Q<Label>("phone-close");
            if (phoneClock == null || presence == null || phoneClose == null)
            {
                Debug.LogError("[KIM CHAT] UI_SmartphoneShell.uxml is missing a required named element.", this);
                phonePanel.RemoveFromHierarchy();
                phonePanel = null;
                return;
            }

            phoneClock.text = "17:42";
            OnClick(phoneClose, () => SetPhoneOpen(false), "click");
            rumorPanel = Div(phonePanel, "live-rumor");
            feedScroll = new ScrollView(ScrollViewMode.Vertical);
            feedScroll.AddToClassList("live-feed");
            feedScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            feedScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            feedScroll.mouseWheelScrollSize = 40;
            phonePanel.Add(feedScroll);
            chatMessageTemplate = Resources.Load<VisualTreeAsset>("UNCUT/UI_ChatMessage");
            if (chatMessageTemplate == null)
                Debug.LogError("[KIM CHAT] Missing Resources/UNCUT/UI_ChatMessage.uxml.", this);
            var chatComposerAsset = Resources.Load<VisualTreeAsset>("UNCUT/UI_KimChatComposer");
            if (chatComposerAsset == null)
            {
                Debug.LogError("[KIM CHAT] Missing Resources/UNCUT/UI_KimChatComposer.uxml.", this);
            }
            else
            {
                var chatComposer = chatComposerAsset.CloneTree();
                phonePanel.Add(chatComposer);
                kimChatInput = chatComposer.Q<TextField>("kim-chat-input");
                kimChatSend = chatComposer.Q<Button>("kim-chat-send");
                if (kimChatInput == null || kimChatSend == null)
                {
                    Debug.LogError("[KIM CHAT] UI_KimChatComposer.uxml must contain kim-chat-input and kim-chat-send.", this);
                }
                else
                {
                    kimChatInput.multiline = false;
                    kimChatInput.maxLength = KIM_CHAT_INPUT_LIMIT;
                    kimChatInput.RegisterValueChangedCallback(_ => UpdateKimChatAvailability());
                    kimChatInput.RegisterCallback<KeyDownEvent>(evt =>
                    {
                        if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) return;
                        evt.StopPropagation();
                        SubmitKimChatMessage();
                    });
                    kimChatSend.clicked += SubmitKimChatMessage;
                }
            }
            kimPrompts = Div(phonePanel, "kim-prompts");
            UpdateKimChatAvailability();
        }

        void SubmitKimChatMessage()
        {
            if (kimChatInput == null) return;
            string message = kimChatInput.value;
            kimChatInput.value = string.Empty;
            SendKimChatMessage(message);
            UpdateKimChatAvailability();
        }

        void UpdateKimChatAvailability()
        {
            if (kimChatInput == null || kimChatSend == null) return;
            bool canSend = !published && !kimRequestPending;
            kimChatInput.SetEnabled(canSend);
            kimChatSend.SetEnabled(canSend && !string.IsNullOrWhiteSpace(kimChatInput.value));
        }

        void SetPhoneOpen(bool open, bool silent = false)
        {
            phoneOpen = open;
            phonePanel?.EnableInClassList("open", open);
            if (phonePanel != null) phonePanel.style.visibility = open ? Visibility.Visible : Visibility.Hidden;
            if (open)
            {
                unread = 0;
                notifyLayer?.Clear();
                ScrollFeedToEnd();
            }
            if (!open) kimChatInput?.Blur();
            if (!silent) PlayTone(open ? "paper" : "click", 0.5f);
            UpdatePhoneBadge();
        }

        void UpdatePhoneBadge()
        {
            if (hudPhone != null)
            {
                hudPhone.text = unread > 0 ? $"Handy · {unread}" : "Handy";
                hudPhone.style.display = unread > 0 || phoneOpen ? DisplayStyle.Flex : DisplayStyle.None;
                hudPhone.EnableInClassList("active", phoneOpen);
            }
            if (phoneBadge == null) return;
            phoneBadge.text = unread > 0 ? unread.ToString() : "";
            phoneBadge.style.display = unread > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            phoneLed.EnableInClassList("on", unread > 0);
            dockPhone.EnableInClassList("active", phoneOpen);
        }

        // Called when a chat message has finished "typing".
        void OnFeedRevealed(FeedItem item)
        {
            if (currentScreen != "game") return;
            if (item.avatar == "kim" && item.tag != "Korrektur") SetKimMood("talk", 2.6f);
            if (phoneOpen) { PlayTone("tick", 0.5f); return; }
            QueueNotification(item);
        }

        void ShowNotification(FeedItem item)
        {
            while (notifyLayer.childCount >= 3) notifyLayer.RemoveAt(0);
            var card = OnClick(Div(notifyLayer, "notification" + (item.avatar == "kim" ? " kim" : "")), () => SetPhoneOpen(true), null);
            card.pickingMode = PickingMode.Position;
            Avatar(card, item.who, item.avatar);
            var col = Div(card, "notification-body");
            var head = Div(col, "notification-head");
            Txt(head, item.who + (item.avatar == "kim" ? " · KI" : ""), "f-bold");
            Txt(head, item.time, "muted f-mono");
            if (!string.IsNullOrEmpty(item.tag)) Txt(col, item.tag, "bubble-tag f-mono" + (item.tag.StartsWith("Korrektur") ? " correction" : ""));
            string text = item.text.Length > 120 ? item.text.Substring(0, 117) + " …" : item.text;
            Txt(col, text, "notification-text");
            card.schedule.Execute(() => card.AddToClassList("in")).StartingIn(20);
            card.schedule.Execute(() => card.RemoveFromClassList("in")).StartingIn(5200);
            card.schedule.Execute(() => card.RemoveFromHierarchy()).StartingIn(5600);
        }

        void RenderTopbarStatic()
        {
            if (caseChip == null) return;
            caseChip.text = C.label;
            clockEnd.text = $"Schluss {C.deadlineLabel}";
        }

        void UpdateActionPips(VisualElement pips)
        {
            if (pips.childCount != ResearchBudget)
            {
                pips.Clear();
                for (int i = 0; i < ResearchBudget; i++) Div(pips, "pip");
            }
            for (int i = 0; i < pips.childCount; i++) pips[i].EnableInClassList("full", i < actions);
        }

        void RenderHeader()
        {
            if (C == null || hud == null) return;
            if (currentScreen != "game" && currentScreen != "ending") return;
            var physicalBoard = environment != null ? environment.GetStationTarget("board")?.GetComponent<UncutPhysicalEvidenceBoard>() : null;
            physicalBoard?.Sync(C, evidence, connections);
            clockTime.text = ClockLabel();
            clockFill.style.width = Length.Percent(Mathf.Round(minutes * 100f / DEADLINE));
            clockEl.EnableInClassList("late", minutes >= 33);
            clockEl.EnableInClassList("over", deadline);
            liveLabel.style.display = realtimeOn && !published && !deadline ? DisplayStyle.Flex : DisplayStyle.None;
            phoneClock.text = ClockLabel();
            UpdateActionPips(actionPips);
            if (streakBadge != null)
            {
                streakBadge.text = boardStreak >= 3 ? "−4 MIN" : boardStreak >= 2 ? "×" + boardStreak : "";
                streakBadge.EnableInClassList("on", boardStreak >= 3);
            }

            string nextStation = RenderChecklist()?.station ?? (act >= 3 ? "publish" : "research");
            RefreshEvidenceButton();

            dockDesk.EnableInClassList("active", !atStation);
            for (int i = 0; i < STEPS.Length; i++)
            {
                string t = STEPS[i];
                bool done = StepDone(t);
                var item = dockItems[t];
                item.EnableInClassList("active", atStation && t == tab);
                item.EnableInClassList("done", done);
                bool unlocked = StationUnlocked(t);
                item.EnableInClassList("suggested", t == nextStation && unlocked && !(atStation && t == tab));
                item.EnableInClassList("locked", !unlocked);
                dockNums[t].text = !unlocked ? "🔒" : done ? "✓" : (i + 1).ToString();
                hotspots[t].EnableInClassList("suggested", t == nextStation && unlocked);
                hotspots[t].EnableInClassList("done", done);
                hotspots[t].EnableInClassList("locked", !unlocked);
            }
            RenderRumor();
            RenderKimPrompts();
            UpdatePhoneBadge();
        }

        void RenderRumor()
        {
            rumorPanel.Clear();
            string level = rumor <= 2 ? "niedrig" : rumor <= 4 ? "steigend" : "hoch";
            rumorPanel.tooltip = rumor <= 2 ? "Der Clip wird geteilt. Noch ist unklar, was davor und danach passiert."
                : rumor <= 4 ? "Im Gruppenchat kursieren neue Behauptungen. Niemand nennt eine verlässliche Quelle."
                : "Die Anschuldigung verbreitet sich schneller als ihre Überprüfung.";
            var row = Div(rumorPanel, "rumor-row");
            Txt(row, "Stimmung im Netz", "rumor-label");
            Txt(row, $"Gerüchte · {level}", $"rumor-level level-{level} f-semi");
            var meter = Div(rumorPanel, "rumor-meter");
            var fill = Div(meter, "rumor-fill");
            fill.style.width = Length.Percent(Mathf.Min(100, rumor * 100f / 6));
            var g = Div(fill, "gradient-fill");
            g.style.backgroundImage = new StyleBackground(gradientTex);
            g.style.width = 270;
        }

        void RenderKimPrompts()
        {
            if (kimPrompts == null) return;
            kimPrompts.Clear();
            if (published)
            {
                Txt(kimPrompts, "Kim wertet deinen Bericht aus …", "kim-offline");
                UpdateKimChatAvailability();
                return;
            }
            var ids = new List<string> { "next", "tip", "time" };
            if (tab == "publish" && report.Count > 0) ids[1] = "review";
            foreach (var id in ids)
            {
                var b = OnClick(Div(kimPrompts, "kim-prompt"), () => AskKim(id));
                if (kimRequestPending) b.SetEnabled(false);
                Txt(b, KimLabel(id), "kim-prompt-label");
                int cost = KimCost(id);
                if (cost > 0 && !deadline) Txt(b, $"−{cost} Min", "kim-cost f-semi");
            }
            UpdateKimChatAvailability();
        }

        void ScrollFeedToEnd()
        {
            feedScroll?.schedule.Execute(() =>
            {
                float h = feedScroll.contentContainer.layout.height - feedScroll.contentViewport.layout.height;
                feedScroll.scrollOffset = new Vector2(0, Mathf.Max(0, h));
            }).StartingIn(30);
        }

        void RenderLivePhone(int freshIndex = -1)
        {
            if (feedScroll == null) return;
            feedScroll.Clear();
            if (chatMessageTemplate == null) return;
            for (int i = 0; i < Math.Min(phoneShown, feed.Count); i++)
            {
                var item = feed[i];
                var prev = i > 0 ? feed[i - 1] : null;
                bool showSender = prev == null || prev.who != item.who || prev.mine != item.mine;
                var msg = chatMessageTemplate.CloneTree();
                var sender = msg.Q<VisualElement>("chat-sender");
                var avatar = msg.Q<VisualElement>("chat-avatar");
                var avatarLetter = msg.Q<Label>("chat-avatar-letter");
                var senderName = msg.Q<Label>("chat-sender-name");
                var kimBadge = msg.Q<Label>("chat-kim-badge");
                var bubble = msg.Q<VisualElement>("chat-bubble");
                var tag = msg.Q<Label>("chat-tag");
                var text = msg.Q<Label>("chat-text");
                var time = msg.Q<Label>("chat-time");
                if (sender == null || avatar == null || avatarLetter == null || senderName == null ||
                    kimBadge == null || bubble == null || tag == null || text == null || time == null)
                {
                    Debug.LogError("[KIM CHAT] UI_ChatMessage.uxml is missing a required named element.", this);
                    return;
                }

                Cls(msg, $"from-{item.avatar}" + (item.mine ? " mine" : ""));
                sender.style.display = showSender && !item.mine ? DisplayStyle.Flex : DisplayStyle.None;
                Cls(avatar, $"{item.avatar}-avatar");
                avatarLetter.text = string.IsNullOrEmpty(item.who) ? "?" : item.who.Substring(0, 1);
                avatarLetter.enableRichText = false;
                senderName.text = item.who;
                senderName.enableRichText = false;
                kimBadge.style.display = item.avatar == "kim" ? DisplayStyle.Flex : DisplayStyle.None;
                Cls(bubble, (item.mine ? "mine" : "incoming") + (item.avatar == "kim" ? " kim" : ""));
                tag.style.display = string.IsNullOrEmpty(item.tag) ? DisplayStyle.None : DisplayStyle.Flex;
                if (!string.IsNullOrEmpty(item.tag))
                {
                    tag.text = item.tag;
                    tag.enableRichText = false;
                    if (item.tag.StartsWith("Korrektur")) tag.AddToClassList("correction");
                }
                text.text = item.text;
                text.enableRichText = false;
                time.text = item.time ?? ClockLabel(0);
                time.enableRichText = false;
                feedScroll.Add(msg);
                if (i == freshIndex)
                {
                    msg.AddToClassList("msg-enter");
                    msg.schedule.Execute(() => msg.AddToClassList("msg-in")).StartingIn(20);
                }
            }
            if (phoneTyping != null || kimRequestPending)
            {
                var typing = Div(feedScroll, "live-typing");
                string typingWho = phoneTyping != null ? phoneTyping.who : "Kim";
                string typingAvatar = phoneTyping != null ? phoneTyping.avatar : "kim";
                Avatar(typing, typingWho, typingAvatar, "small");
                var dots = Div(typing, "bubble incoming typing-bubble");
                var d = new List<VisualElement> { Div(dots, "typing-dot"), Div(dots, "typing-dot"), Div(dots, "typing-dot") };
                int step = 0;
                typing.schedule.Execute(() =>
                {
                    for (int k = 0; k < 3; k++) d[k].EnableInClassList("lit", k == step % 3);
                    step++;
                }).Every(160);
            }
            bool someoneTyping = phoneTyping != null || kimRequestPending;
            string typingName = phoneTyping != null ? phoneTyping.who : "Kim";
            presence.text = someoneTyping ? $"{typingName} schreibt …" : "Ben, Lina, Maya, Noah, Kim";
            presence.EnableInClassList("typing", someoneTyping);
            ScrollFeedToEnd();
            RenderKimPrompts();
        }

        // ======================================================================
        // Stations
        // ======================================================================
        void OpenStation()
        {
            if (currentScreen != "game") return;
            bool wasAtStation = atStation;
            atStation = true;
            checklistExpanded = false;
            notifyLayer.Clear();
            SetPhoneOpen(false, true);
            FocusCamera(RoomView.Spots[tab], 0.95f);
            if(Camera.main != null && environment != null) Camera.main.GetComponent<UncutFirstPerson>()?.Focus(environment.GetStationTarget(tab));
            dimmer.EnableInClassList("on", true);
            dimmer.EnableInClassList("board-focus", tab == "board");
            dimmer.pickingMode = PickingMode.Position;
            hotspotLayer.style.display = DisplayStyle.None;
            PlayTone("whoosh", 0.55f);
            if (tab == "board" || tab == "timeline") PlayTone("paper", 0.6f);
            if (tab == "publish") PlayTone("type", 0.8f);

            stationLayer.Clear();
            stationPanel = Div(stationLayer, "station station-" + tab);
            stationPanel.pickingMode = PickingMode.Position;
            if (tab == "research")
            {
                var chrome = Div(stationPanel, "browser-chrome");
                var dots = Div(chrome, "browser-dots");
                Div(dots, "dot red"); Div(dots, "dot yellow"); Div(dots, "dot green");
                Txt(Div(chrome, "browser-tab"), "Recherche · Quellen", "f-semi");
                Txt(Div(chrome, "browser-url"), "intern.schulredaktion.de/recherche", "f-mono");
            }
            if (tab == "video")
            {
                var chin = Div(stationPanel, "monitor-chin");
                Txt(chin, "UN//CUT · VIEWER", "f-mono");
                Div(chin, "monitor-led");
            }
            var back = Btn(stationPanel, "✕  Zurück in den Raum · Esc", GoDesk, "back-button f-semi", null);
            back.tooltip = "Zurück zum Schreibtisch (Esc)";
            if (deadline && !published) back.style.display = DisplayStyle.None;
            workspace = Div(stationPanel, "workspace-content");
            RenderHeader();
            RenderTab();
            var panel = stationPanel;
            panel.schedule.Execute(() => panel.AddToClassList("in")).StartingIn(wasAtStation ? 140 : 420);
        }

        void GoDesk()
        {
            if (currentScreen != "game") return;
            if (deadline && !published) { ShowToast("Redaktionsschluss – jetzt zählt nur noch der Bericht."); return; }
            if (!atStation) return;
            Camera.main?.GetComponent<UncutFirstPerson>()?.Leave();
            atStation = false;
            checklistExpanded = false;
            HoldNotifications(1f);
            PauseVideo();
            var panel = stationPanel;
            panel?.RemoveFromClassList("in");
            panel?.schedule.Execute(() => panel.RemoveFromHierarchy()).StartingIn(300);
            stationPanel = null;
            workspace = null;
            dimmer.EnableInClassList("on", false);
            dimmer.EnableInClassList("board-focus", false);
            dimmer.pickingMode = PickingMode.Ignore;
            hotspotLayer.style.display = DisplayStyle.None;
            CameraOverview();
            PlayTone("whoosh", 0.5f);
            RenderHeader();
        }

        void RenderTab()
        {
            if (workspace == null || !atStation) return;
            workspace.Clear();
            videoSurface = null; posterEl = null; timeReadout = null; toggleBtn = null; scrubFill = null; scrubThumb = null;
            if (tab == "video") RenderVideoTab();
            else if (tab == "research") RenderResearchTab();
            else if (tab == "board") RenderBoardTab();
            else if (tab == "timeline") RenderTimelineTab();
            else RenderPublishTab();
        }

        VisualElement SectionIntro(int step, string title, string text, Action<VisualElement> aside = null)
        {
            var row = Div(workspace, "section-intro");
            var left = Div(row, "section-intro-text");
            if (step > 0) Txt(left, $"SCHRITT {step} VON 5 · {STATION_NAMES[STEPS[step - 1]].ToUpperInvariant()}", "step-eyebrow f-mono");
            Txt(left, title, "section-title f-serif-bold");
            Txt(left, text, "section-copy");
            if (aside != null) aside(Div(row, "section-aside"));
            return row;
        }

        // ---------------------------------------------------------------- video (monitor)
        void RenderVideoTab()
        {
            var info = CurrentVideo;
            bool Unlocked(VideoFile f) => string.IsNullOrEmpty(f.unlock) || evidence.Contains(f.unlock);
            var found = videoClues.Select(c => c.id).ToList();
            SectionIntro(1, "Clip prüfen", C.text.videoIntro);

            var layout = CloneUiTemplate(workspace, "UI_VideoInvestigation");
            if (layout == null) return;
            var stageEl = layout.Q<VisualElement>("footage-stage");
            posterEl = layout.Q<VisualElement>("video-poster");
            var poster = Resources.Load<Texture2D>("UNCUT/" + C.poster);
            if (poster != null) posterEl.style.backgroundImage = new StyleBackground(poster);
            videoSurface = layout.Q<VisualElement>("video-surface");
            videoSurface.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(videoRT));
            videoSurface.pickingMode = PickingMode.Ignore;
            var legend = layout.Q<Label>("footage-legend");
            legend.text = $"{info.label} · SIMULATION";
            legend.pickingMode = PickingMode.Ignore;
            BuildMarkLayer(stageEl);
            if (scanTex != null)
            {
                var scan = Div(stageEl, "scanlines");
                scan.pickingMode = PickingMode.Ignore;
                scan.style.backgroundImage = new StyleBackground(scanTex);
                scan.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.Repeat);
                scan.style.opacity = 0.14f;
            }
            SetPosterVisible(!(videoHasFrame && vp.isPrepared && loadedVideoUrl == VideoUrl(info)));

            toggleBtn = OnClick(layout.Q<Label>("video-toggle"), ToggleVideo);
            OnClick(layout.Q<Label>("video-skip-back"), () => SkipVideo(-1));
            OnClick(layout.Q<Label>("video-skip-forward"), () => SkipVideo(1));
            timeReadout = layout.Q<Label>("time-readout");
            scrubTrack = layout.Q<VisualElement>("scrubber");
            scrubFill = layout.Q<VisualElement>("scrub-fill");
            scrubThumb = layout.Q<VisualElement>("scrub-thumb");
            RegisterScrubber(scrubTrack);
            OnClick(layout.Q<Label>("video-replay"), ReplayVideo);

            var toggle = layout.Q<VisualElement>("video-version-toggle");
            foreach (var f in C.videoFiles)
            {
                var key = f.key;
                bool enabled = Unlocked(f);
                var chip = OnClick(Div(toggle, "chip" + (key == videoVersion ? " active" : "") + (enabled ? "" : " locked")), () => SwitchVideo(key));
                if (!enabled) { Txt(chip, "🔒", "lock-icon"); chip.tooltip = "Noch gesperrt – erst recherchieren"; }
                Txt(chip, f.chip);
            }

            layout.Q<Label>("video-note-title").text = info.noteTitle;
            layout.Q<Label>("video-note-text").text = info.note;

            string tip = found.Count == 0 ? $"{C.text.videoFirst} Dann zieh mit der Maus einen Rahmen um die Stelle im Bild. Ein Fehlgriff kostet {COST_WRONG_MARK} Minuten."
                : !Unlocked(C.Video("full")) ? C.text.videoLocked
                : videoVersion == "viral" ? C.text.videoOnViral
                : C.text.videoMore;
            layout.Q<Label>("video-clue-tip").text = tip;
            OnClick(layout.Q<Label>("video-mark-button"), MarkVideoMoment, null);
            layout.Q<Label>("video-clue-count").text = $"{found.Count} / {C.clues.Count}";
            var checklist = layout.Q<VisualElement>("video-checklist-items");
            foreach (var id in C.checklistOrder)
            {
                var clue = C.clues.First(c => c.id == id);
                var li = Div(checklist, "checklist-item" + (found.Contains(id) ? " found" : ""));
                if (found.Contains(id)) { Txt(li, "✓", "check-mark f-bold"); Txt(li, clue.label, "f-semi"); }
                else { Txt(li, "?", "check-q"); Txt(li, $"Unentdeckt – {clue.where}"); }
            }

            SyncVideoUI();
            LoadVideo(videoTime);
        }

        void RegisterScrubber(VisualElement track)
        {
            bool dragging = false;
            void SeekAt(Vector2 worldPos)
            {
                var local = track.WorldToLocal(worldPos);
                float w = Mathf.Max(1, track.layout.width);
                SeekVideo(Mathf.Clamp01(local.x / w) * CurrentVideo.duration);
            }
            track.RegisterCallback<PointerDownEvent>(e => { dragging = true; track.CapturePointer(e.pointerId); SeekAt(e.position); e.StopPropagation(); });
            track.RegisterCallback<PointerMoveEvent>(e => { if (dragging && track.HasPointerCapture(e.pointerId)) SeekAt(e.position); });
            track.RegisterCallback<PointerUpEvent>(e => { dragging = false; if (track.HasPointerCapture(e.pointerId)) track.ReleasePointer(e.pointerId); });
        }

        void SyncVideoUI()
        {
            if (timeReadout == null || C == null) return;
            float dur = CurrentVideo.duration;
            timeReadout.text = $"{FormatTime(videoTime)} / {FormatTime(dur)}";
            float pct = dur > 0 ? Mathf.Clamp01(videoTime / dur) * 100f : 0;
            if (scrubFill != null) scrubFill.style.width = Length.Percent(pct);
            if (scrubThumb != null) scrubThumb.style.left = Length.Percent(pct);
            if (toggleBtn != null) toggleBtn.text = VideoIsPlaying ? "Ⅱ" : "▶";
        }

        // ---------------------------------------------------------------- research (laptop)
        void RenderResearchTab()
        {
            SectionIntro(2, "Quellen prüfen", $"Noch {actions} Rechercheaktionen · {ResearchCost()} Minuten pro Prüfung.");
            var researchWorkspace = CloneUiTemplate(workspace, "UI_ResearchWorkspace");
            if (researchWorkspace == null) return;
            UpdateActionPips(researchWorkspace.Q<VisualElement>("budget-pips"));

            var grid = researchWorkspace.Q<VisualElement>("research-grid");
            foreach (var action in C.research)
            {
                var id = action.id;
                bool done = researched.Contains(id);
                bool blocked = !done && (actions <= 0 || published);
                var card = Div(grid, "research-card" + (done ? " done" : "") + (blocked ? " blocked" : ""));
                var icon = Div(card, "research-icon");
                Txt(icon, action.icon, "research-icon-glyph");
                var body = Div(card, "research-body");
                Txt(body, done ? "GEPRÜFT" : blocked ? "NICHT VERFÜGBAR" : "OFFENE QUELLE", "research-state f-mono");
                Txt(body, action.title, "research-title f-bold");
                Txt(body, done ? action.message : action.detail, "research-text");
                if (done)
                {
                    var foundList = Div(body, "research-found");
                    foreach (var e in action.gives) Txt(foundList, Ev(e).title, "found-chip");
                }
                Div(body, "spacer");
                if (!done && blocked) Txt(body, deadline ? "Redaktionsschluss" : "Keine Aktion übrig", "btn disabled f-bold");
                else if (!done)
                {
                    TimePreview(body, ResearchCost());
                    string verb = C.interviews.ContainsKey(id) ? "Interview führen" : C.reverse != null && C.reverse.researchId == id ? "Bildvergleich starten" : "Prüfen";
                    Btn(body, $"{verb} (−1 Aktion · {ResearchCost()} Min)", () => StartResearch(id), "btn primary f-bold", "type");
                }
            }
        }

        // ---------------------------------------------------------------- board (pinboard)
        VisualElement connectionsPop;

        void RenderBoardTab()
        {
            if (environment != null && environment.GetStationTarget("board")?.GetComponent<UncutPhysicalEvidenceBoard>() != null) { RenderPhysicalBoardView(); return; }
            SectionIntro(3, "Beweise verbinden", $"Klicke zwei Zettel an, die zusammenpassen. Jede falsche Kombination kostet {COST_WRONG_CONNECTION} Minuten.", aside =>
            {
                var summary = OnClick(Div(aside, "connections-summary"), () =>
                {
                    if (connectionsPop != null) connectionsPop.style.display = connectionsPop.resolvedStyle.display == DisplayStyle.None ? DisplayStyle.Flex : DisplayStyle.None;
                });
                Txt(summary, "Rote Fäden", "f-semi");
                Txt(summary, connections.Count.ToString(), "count-badge f-bold");
            });

            var boardWorkspace = CloneUiTemplate(workspace, "UI_InvestigationBoard");
            if (boardWorkspace == null) return;
            var boardArea = boardWorkspace.Q<VisualElement>("board-area");
            var columns = boardArea.Q<VisualElement>("board-columns");
            var cards = new Dictionary<string, VisualElement>();
            int cardIndex = 0;
            foreach (var group in C.groups)
            {
                var held = group.ids.Where(evidence.Contains).ToList();
                var col = Div(columns, "board-column");
                var h = Div(col, "board-column-head");
                Txt(h, group.title, "f-semi");
                Txt(h, held.Count.ToString(), "count");
                var gridEl = Div(col, "board-grid");
                if (held.Count == 0) Txt(gridEl, "Noch nichts gesichert", "board-empty f-hand");
                foreach (var id in held)
                {
                    var ev = Ev(id);
                    bool selected = selectedEvidence.Contains(id);
                    bool connected = connections.Any(p => p.Contains(id));
                    var card = OnClick(Div(gridEl, "evidence-card" + (selected ? " selected" : "") + (connected ? " connected" : "")), () => SelectEvidence(id), "pin");
                    Rot(card, (cardIndex % 3 - 1) * 1.1f);
                    cardIndex++;
                    card.tooltip = ev.description;
                    Div(card, "pin");
                    if(id == "viral") { var thumbnail = Div(card, "evidence-thumbnail"); thumbnail.style.height = 65; thumbnail.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("UNCUT/" + C.poster)); }
                    Btn(card, "Inhalt prüfen", () => { ShowToast(ev.description); }, "chip");
                    Txt(card, ev.type.ToUpperInvariant(), "evidence-type f-mono");
                    Txt(card, ev.title, "evidence-title f-semi");
                    Txt(card, ev.summary, "evidence-summary");
                    cards[id] = card;
                }
            }

            // Red strings drawn on top of the cards.
            var strings = new StringsView();
            strings.AddToClassList("strings");
            boardArea.Add(strings);
            void Layout(GeometryChangedEvent _)
            {
                strings.lines.Clear();
                foreach (var pair in connections)
                {
                    if (!cards.TryGetValue(pair[0], out var a) || !cards.TryGetValue(pair[1], out var b)) continue;
                    var pa = strings.WorldToLocal(new Vector2(a.worldBound.center.x, a.worldBound.yMin + 8));
                    var pb = strings.WorldToLocal(new Vector2(b.worldBound.center.x, b.worldBound.yMin + 8));
                    strings.lines.Add((pa, pb));
                }
                strings.MarkDirtyRepaint();
            }
            columns.RegisterCallback<GeometryChangedEvent>(Layout);

            var feedback = boardWorkspace.Q<VisualElement>("board-feedback");
            Rot(feedback, -0.4f);
            if (selectedEvidence.Count == 1)
            {
                feedback.AddToClassList("pending");
                Txt(feedback, "1 / 2 gewählt:", "f-bold");
                Txt(feedback, $"{Ev(selectedEvidence[0]).title} – wähle einen zweiten Zettel.");
            }
            else if (hasLastConnection)
            {
                feedback.AddToClassList(lastSupported ? "success" : "fail");
                Txt(feedback, lastSupported ? "✓ Zusammenhang erkannt" : "✗ Kein belastbarer Zusammenhang", "feedback-head f-bold");
                Txt(feedback, lastConnectionText, "feedback-text");
            }
            else Txt(feedback, "Tipp: Kombiniere den Clip mit dem, was deine Recherche ergeben hat.");

            connectionsPop = boardWorkspace.Q<VisualElement>("connections-pop");
            connectionsPop.style.display = DisplayStyle.None;
            if (connections.Count == 0) Txt(connectionsPop, "Gesicherte Verbindungen erscheinen hier.", "muted");
            foreach (var pair in connections)
            {
                var li = Div(connectionsPop, "connection-item");
                Txt(li, $"{Ev(pair[0]).title} + {Ev(pair[1]).title}", "f-bold");
                Txt(li, ExplainConnection(pair[0], pair[1]), "muted");
            }
        }

        // ---------------------------------------------------------------- timeline (files)
        readonly List<VisualElement> timelineSlots = new List<VisualElement>();

        void RenderTimelineTab()
        {
            var unlocked = TimelineUnlocked();
            if (unlocked.Count < 3)
            {
                SectionIntro(4, "Ablauf rekonstruieren", C.text.timelineIntro);
                var locked = Div(workspace, "step-locked");
                Txt(locked, "🔒", "lock-big");
                Txt(locked, "Noch zu wenig in den Akten", "locked-title f-serif-bold");
                Txt(locked, C.text.timelineLocked, "locked-text");
                Btn(locked, "Zum Laptop (Recherche)", () => SetTab("research"), "btn primary f-bold", null);
                return;
            }
            SectionIntro(4, "Ablauf rekonstruieren", $"Ziehe jede Karteikarte in eine Akte – oder klicke erst die Karte, dann die Akte. Jede falsche Prüfung kostet {COST_WRONG_TIMELINE} Minuten.");
            var wrap = CloneUiTemplate(workspace, "UI_TimelineWorkspace");
            if (wrap == null) return;
            var slotsRow = wrap.Q<VisualElement>("timeline-slots");
            timelineSlots.Clear();
            string[] names = { "VORHER", "DANN", "DANACH", "SPÄTER" };
            for (int i = 0; i < unlocked.Count; i++)
            {
                int index = i;
                var slot = OnClick(Div(slotsRow, "timeline-slot"), () =>
                {
                    if (pendingEvent != null) { var p = pendingEvent; pendingEvent = null; SetTimelineEvent(p, index); PlayTone("paper", 0.6f); }
                }, null);
                var tabEl = Div(slot, "folder-tab");
                Txt(tabEl, $"0{i + 1} · {(i < names.Length ? names[i] : "EREIGNIS")}", "slot-label f-mono");
                if (timeline.TryGetValue(i, out var placedId))
                {
                    var placed = C.timeline.First(e => e.id == placedId);
                    TimelineCard(slot, placed);
                }
                else Txt(slot, "leer", "slot-empty f-hand");
                timelineSlots.Add(slot);
            }
            var used = timeline.Values.ToList();
            var pool = wrap.Q<VisualElement>("timeline-pool");
            int k = 0;
            foreach (var ev in unlocked.Where(e => !used.Contains(e.id))) { var card = TimelineCard(pool, ev); Rot(card, (k++ % 2 == 0 ? -1.5f : 1.2f)); }

            string feedbackText = timelineCorrect ? "Die Ereigniskette ist stimmig." : timelineChecked ? "Die Reihenfolge passt noch nicht." : "Ordne alle Ereignisse zu.";
            var feedback = wrap.Q<Label>("timeline-feedback");
            feedback.text = feedbackText;
            feedback.EnableInClassList("success", timelineCorrect);
            var buttons = wrap.Q<VisualElement>("timeline-buttons");
            Btn(buttons, "Zurücksetzen", ClearTimeline, "btn outline", "paper");
            Btn(buttons, "Ablauf prüfen", CheckTimeline, "btn primary f-bold", "stamp");
        }

        // Timeline cards support click-then-slot and drag-and-drop.
        Label TimelineCard(VisualElement parent, TimelineEvent ev)
        {
            var card = Txt(parent, ev.label, "timeline-event" + (pendingEvent == ev.id ? " selected" : ""));
            card.AddToClassList("clickable");
            bool down = false, dragging = false;
            Vector2 start = Vector2.zero;
            Label ghost = null;
            card.RegisterCallback<PointerDownEvent>(e =>
            {
                down = true; dragging = false; start = e.position;
                card.CapturePointer(e.pointerId);
                e.StopPropagation();
            });
            card.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!down || !card.HasPointerCapture(e.pointerId)) return;
                if (!dragging && ((Vector2)e.position - start).magnitude > 6)
                {
                    dragging = true;
                    ghost = Txt(dragLayer, ev.label, "timeline-event ghost");
                    ghost.style.width = card.layout.width;
                    card.AddToClassList("dragging");
                    PlayTone("paper", 0.5f);
                }
                if (dragging && ghost != null)
                {
                    var local = dragLayer.WorldToLocal(e.position);
                    ghost.style.left = local.x - card.layout.width / 2;
                    ghost.style.top = local.y - 20;
                    foreach (var s in timelineSlots) s.EnableInClassList("over", s.worldBound.Contains(e.position));
                }
            });
            card.RegisterCallback<PointerUpEvent>(e =>
            {
                if (!down) return;
                down = false;
                if (card.HasPointerCapture(e.pointerId)) card.ReleasePointer(e.pointerId);
                e.StopPropagation();
                if (dragging)
                {
                    ghost?.RemoveFromHierarchy();
                    ghost = null;
                    int target = timelineSlots.FindIndex(s => s.worldBound.Contains(e.position));
                    foreach (var s in timelineSlots) s.RemoveFromClassList("over");
                    card.RemoveFromClassList("dragging");
                    if (target >= 0) { pendingEvent = null; SetTimelineEvent(ev.id, target); PlayTone("paper", 0.6f); }
                    return;
                }
                pendingEvent = ev.id;
                workspace.Query<Label>(className: "timeline-event").ForEach(c => c.RemoveFromClassList("selected"));
                card.AddToClassList("selected");
                PlayTone("click", 0.6f);
                ShowToast("Wähle jetzt eine Akte auf der Zeitleiste.");
            });
            return card;
        }

        // ---------------------------------------------------------------- publish (typewriter)
        void RenderPublishTab()
        {
            if (published)
            {
                SectionIntro(0, "Bericht veröffentlicht", "Die Reaktionen auf deine Entscheidung.");
                var seq = Div(workspace, "reaction-sequence");
                var publishedEvents = C.outcomes[ending].events;
                for (int i = 0; i < publishedEvents.Length; i++)
                {
                    var e = publishedEvents[i];
                    var beat = Div(seq, "reaction-beat");
                    Txt(beat, $"{e[0]} · {e[1]}", "beat-label f-mono");
                    Txt(beat, e[2], "beat-text");
                    beat.schedule.Execute(() => { beat.AddToClassList("in"); PlayTone("notify", 0.3f); }).StartingIn(300 + i * 450);
                }
                var netBox = Div(workspace, "published-network");
                var netHead = Div(netBox, "published-network-head");
                Txt(netHead, "AUSBREITUNG NACH DEINER ENTSCHEIDUNG", "f-mono");
                var (inf, cor) = NetworkCounts();
                Txt(netHead, $"{inf} sahen die Behauptung · {cor} die Einordnung", "muted");
                var miniNet = new NetworkView(C, true);
                miniNet.AddToClassList("network-mini");
                netBox.Add(miniNet);
                miniNet.AnimateTo(inf, cor, 0, 0);
                var finish = OnClick(Div(workspace, "btn primary finish-button"), Finish, null);
                Txt(finish, "Bewertung ansehen", "f-bold");
                Txt(finish, "→", "f-bold start-arrow");
                return;
            }

            SectionIntro(5, "Bericht schreiben", "Aussagen auswählen, mit deiner Akte belegen und den Entwurf prüfen.");
            var layout = CloneUiTemplate(workspace, "UI_ReportWorkspace");
            if (layout == null) return;
            var builder = layout.Q<VisualElement>("report-builder");
            var list = layout.Q<VisualElement>("claim-list");
            VisualElement openButton = null;
            foreach (var claim in C.claims)
            {
                var id = claim.id;
                bool included = report.ContainsKey(id);
                string proof = included ? report[id] : "";
                var row = Div(list, "claim-row" + (included ? " included" : ""));
                var toggle = OnClick(Div(row, "claim-toggle"), () => ToggleClaim(id), "type");
                Txt(Div(toggle, "claim-check"), included ? "✓" : "", "claim-check-mark f-black");
                Txt(toggle, claim.text, "claim-text");
                if (claim.truth == "hedge") Txt(row, "Einschränkung · kein Beleg nötig", "claim-note");
                else
                {
                    var select = Div(row, "proof-select" + (proofPicker == id ? " open" : "") + (included ? "" : " disabled"));
                    select.EnableInClassList("needs-proof", included && string.IsNullOrEmpty(proof));
                    Txt(select, string.IsNullOrEmpty(proof) ? (included ? "Beleg fehlt" : "Beleg wählen …") : Ev(proof).title, "proof-label");
                    Txt(select, "▾", "proof-caret");
                    if (included) OnClick(select, () => { proofPicker = proofPicker == id ? null : id; RenderTab(); });
                    if (proofPicker == id) openButton = select;
                }
            }

            var ids = ReportIds();
            var previewEl = builder.Q<VisualElement>("report-preview");
            Rot(previewEl, 0.6f);
            var mast = Div(previewEl, "preview-mast");
            Txt(mast, "UN//CUT", "preview-masthead f-serif-bold");
            Txt(mast, $"ONLINE · {ClockLabel()} UHR", "preview-kicker f-mono");
            Txt(previewEl, C.headline(ids), "preview-headline f-serif-bold");
            int withoutProof = C.claims.Count(claim => claim.truth != "hedge" &&
                report.TryGetValue(claim.id, out var proofId) && string.IsNullOrEmpty(proofId));
            if (withoutProof > 0) Txt(previewEl, $"Noch ohne Beleg: {withoutProof}", "cite missing f-semi");
            var bodyEl = Div(previewEl, "preview-body" + (ids.Count > 5 ? " dense" : ""));
            if (ids.Count == 0) Txt(bodyEl, "Wähle links die Aussagen, die in euren Bericht sollen.", "preview-empty f-serif");
            foreach (var id in ids)
            {
                var claim = C.claims.First(c => c.id == id);
                var p = Div(bodyEl, "preview-para");
                Txt(p, claim.text, "preview-text f-serif");
                if (claim.truth != "hedge")
                {
                    string proof = report[id];
                    if (!string.IsNullOrEmpty(proof)) Txt(p, $"Beleg: {Ev(proof).title}", "cite f-semi");
                    else Txt(p, "ohne Beleg", "cite missing f-semi");
                }
            }
            var actionsEl = Div(previewEl, "preview-actions");
            if (ids.Count > 0) Btn(actionsEl, "Veröffentlichen", () => Publish("report"), "btn primary paper-primary f-bold", "stamp");
            else Txt(actionsEl, "Veröffentlichen", "btn primary paper-primary disabled f-bold");
            if (!deadline) Btn(actionsEl, "Vorerst nichts veröffentlichen", () => Publish("delay"), "btn outline paper-outline");

            if (proofPicker != null && openButton != null)
            {
                OnClick(Div(builder, "proof-away"), () => { proofPicker = null; RenderTab(); }, null);
                var menu = Div(builder, "proof-menu");
                var options = new List<(string id, string title)> { ("", "Kein Beleg") };
                options.AddRange(evidence.Select(e => (e, Ev(e).title)));
                string chosen = report[proofPicker];
                foreach (var (eid, title) in options)
                {
                    var opt = Btn(menu, title, () => PickProof(eid), "proof-option" + (eid == chosen ? " selected" : ""), "type");
                    if (eid != "") opt.tooltip = Ev(eid).description;
                }

                var btn = openButton;
                void Place(GeometryChangedEvent _)
                {
                    menu.UnregisterCallback<GeometryChangedEvent>(Place);
                    var b = builder.WorldToLocal(btn.worldBound);
                    float left = Mathf.Min(b.xMax + 8, builder.layout.width - menu.layout.width);
                    float top = Mathf.Max(0, Mathf.Min(b.yMin, builder.layout.height - menu.layout.height));
                    menu.style.left = left;
                    menu.style.top = top;
                    menu.AddToClassList("placed");
                }
                menu.RegisterCallback<GeometryChangedEvent>(Place);
            }
        }

        // ======================================================================
        // Ending – the front page of the school paper
        // ======================================================================
        void RenderEnding(bool correction)
        {
            endingLayer.Clear();
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("ending-scroll");
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            endingLayer.Add(scroll);
            var outcome = C.outcomes.TryGetValue(ending ?? "cautious", out var o) ? o : C.outcomes["cautious"];
            var page = Div(scroll, "newspaper");
            Rot(page, -0.5f);
            page.schedule.Execute(() => page.AddToClassList("in")).StartingIn(60);

            var mast = Div(page, "news-mast");
            Txt(mast, $"{C.label.Split('·')[0].Trim()} · ABGESCHLOSSEN", "news-meta f-mono");
            Txt(mast, "DIE SCHULZEITUNG", "news-masthead f-serif-bold");
            Txt(mast, $"Sonderausgabe · {ClockLabel()} Uhr", "news-meta f-mono");
            Div(page, "news-rule");

            Txt(page, correction ? "Zu spät korrigiert" : outcome.title, "news-title f-serif-bold");
            Txt(page, correction ? "Die Korrektur erreicht nicht automatisch alle." : outcome.subtitle, "news-subtitle f-serif");
            var cols = Div(page, "news-columns");
            var main = Div(cols, "news-main");
            Txt(main, correction ? C.correction.text : outcome.text, "news-text f-serif");

            if (correction)
            {
                var corr = Div(main, "correction-report");
                Txt(corr, "KORREKTUR · NACH DEM ERSTEN POST", "f-mono f-bold");
                Txt(corr, C.correction.report, "correction-text f-serif");
            }
            else
            {
                var twist = Div(main, "twist-card");
                Txt(twist, C.twist.heading, "twist-heading f-mono");
                var tc = Div(twist, "twist-columns");
                var a = Div(tc, "twist-col");
                Txt(a, "WAS DU ZUERST SAHST", "twist-small f-mono");
                Txt(a, C.twist.first, "twist-text f-serif");
                var b = Div(tc, "twist-col");
                Txt(b, "WAS DIE HINWEISE ZEIGEN", "twist-small f-mono");
                Txt(b, C.twist.found, "twist-text f-serif");
                if (evidence.Contains(C.twist.noteEvidence)) Txt(twist, C.twist.note, "source-note f-serif");
            }

            // Score sidebar: the editor-in-chief's verdict.
            var r = result ?? new ReportResult { accuracy = null, fairness = 0, tempo = 0, total = 0 };
            var side = Div(cols, "news-side");
            string rank = r.total >= 85 ? "Redaktionsprofi" : r.total >= 65 ? "Solide Recherche" : r.total >= 40 ? "Mit Lücken" : "Schaden angerichtet";
            var stamp = Div(side, "score-stamp" + (r.total >= 65 ? " good" : r.total >= 40 ? " mid" : " bad"));
            Rot(stamp, -6);
            Txt(stamp, "GESAMT", "stamp-small f-mono");
            Txt(stamp, r.total.ToString(), "stamp-big f-serif-bold");
            Txt(stamp, rank.ToUpperInvariant(), "stamp-rank f-mono f-bold");
            void Cell(string label, int? value, string hint)
            {
                var cell = Div(side, "score-cell");
                var head = Div(cell, "score-head");
                Txt(head, label.ToUpperInvariant(), "score-small f-mono");
                Txt(head, value.HasValue ? value.Value.ToString() : "–", "score-value f-serif-bold");
                var barEl = Div(cell, "score-bar");
                Div(barEl, "score-bar-fill").style.width = Length.Percent(value ?? 0);
                Txt(cell, hint, "score-hint");
            }
            Cell("Genauigkeit", r.accuracy, r.accuracy == null ? "Nichts veröffentlicht" : $"{Math.Min(r.backed, FACT_GOAL)} von {FACT_GOAL} nötigen Fakten belegt" + (r.exculpated ? "" : " · Entlastung fehlt"));
            Cell("Fairness", r.fairness, harmed ? C.text.harmedHint : C.text.fairnessHint);
            Cell("Tempo", r.tempo, r.type == "delay" ? "Das Gerücht blieb unwidersprochen" : $"{ClockLabel()} Uhr · hängt an der Genauigkeit");
            if (C.kimError != null && kimErrorSaid)
            {
                var ki = Div(side, "ki-check" + (kimErrorCorrected ? " caught" : " missed"));
                Txt(ki, "KI-CHECK", "score-small f-mono");
                Txt(ki, C.kimError.summary, "ki-check-text f-serif");
                Txt(ki, kimErrorCorrected ? "Deine Recherche hat den Irrtum aufgedeckt." : "Du hast es nicht überprüft. Eine KI-Einschätzung ist kein Beleg.", "ki-check-verdict f-semi");
            }

            if (r.entries.Count + r.missing.Count > 0)
            {
                Div(page, "news-rule thin");
                Txt(page, "IHR BERICHT IM FAKTENCHECK", "news-section f-mono");
                var review = Div(page, "claim-review");
                foreach (var e in r.entries)
                {
                    string note = e.verdict == "backed" ? $"belegt durch {Ev(e.proof).title}"
                        : e.verdict == "unbacked" ? (!string.IsNullOrEmpty(e.proof) ? $"„{Ev(e.proof).title}“ belegt das nicht" : "stimmt, war aber nicht belegt")
                        : e.verdict == "false" ? e.claim.why : "ehrliche Einschränkung";
                    string icon = e.verdict == "backed" ? "✓" : e.verdict == "unbacked" ? "!" : e.verdict == "false" ? "✗" : "~";
                    ReviewItem(review, e.verdict, icon, e.claim.text, note);
                }
                foreach (var m in r.missing) ReviewItem(review, "missing", "○", m, "fehlte im Bericht");
            }

            var actionsEl = Div(page, "ending-actions");
            if ((ending == "claim" || ending == "backfire") && !correction && C.correction != null && evidence.Contains(C.correction.evidence))
                Btn(actionsEl, "Korrektur veröffentlichen", () => { RenderEnding(true); PlayTone("stamp"); }, "btn outline");
            Btn(actionsEl, "Folgen erneut ansehen", () => NarrativeEnding(C.outcomes[ending]), "btn outline");
            var again = OnClick(Div(actionsEl, "btn primary"), ResetGame);
            Txt(again, "Noch einmal spielen", "f-bold");
            Txt(again, "↻", "f-bold start-arrow");
            Btn(actionsEl, "Ermittlungsakte ansehen", () =>
            {
                ShowScreen("game");
                dimmer.EnableInClassList("on", false);
                CameraOverview();
                RenderHeader();
                SetTab("board");
            }, "btn outline");
            if (C.next != null)
            {
                var nextId = C.next;
                Btn(actionsEl, $"Weiter: {caseCatalog.Get(nextId).chip} →", () => LoadCase(nextId), "btn outline");
            }
        }

        void ReviewItem(VisualElement parent, string verdict, string icon, string title, string note)
        {
            var li = Div(parent, "review-item " + verdict);
            Txt(li, icon, "review-icon f-bold");
            var col = Div(li, "review-body");
            Txt(col, title, "f-semi");
            Txt(col, note, "review-note");
        }

        // ======================================================================
        // Settings dialog
        // ======================================================================
        VisualElement OpenMenuDialog(string classes, float rotation, string eyebrow, string title)
        {
            CloseDialog();
            dialogOpen = true;
            var backdrop = Div(modalRoot, "modal-backdrop");
            backdrop.RegisterCallback<PointerDownEvent>(e => { if (e.target == backdrop) CloseDialog(); });
            var dialog = Div(backdrop, classes);
            Rot(dialog, rotation);
            var head = Div(dialog, "dialog-heading");
            var titles = Div(head, "col");
            Txt(titles, eyebrow, "eyebrow f-mono");
            Txt(titles, title, "dialog-title f-serif-bold");
            Btn(head, "✕", CloseDialog, "icon-button");
            return dialog;
        }

        void OpenSettings()
        {
            var dialog = OpenMenuDialog("settings-dialog", -0.6f, "SPIELMENÜ", "Einstellungen");
            var options = Div(dialog, "settings-options");

            void Toggle(string label, bool value, Action flip)
            {
                var row = OnClick(Div(options, "settings-option"), () => { flip(); SaveAudioPrefs(); OpenSettings(); });
                Txt(row, label);
                Txt(row, value ? "An" : "Aus", "accent f-bold");
            }
            void Volume(string label,string key,float initial,Action<float> apply=null)
            {
                var slider=new Slider(label,0,1){value=PlayerPrefs.GetFloat(key,initial)};
                slider.RegisterValueChangedCallback(evt=>{PlayerPrefs.SetFloat(key,evt.newValue);apply?.Invoke(evt.newValue);}); options.Add(slider);
            }
            Volume("Gesamt","uncut-master-volume",.8f,v=>AudioListener.volume=v);
            Volume("Atmosphäre / Musik","uncut-ambience-volume",.5f);
            Volume("Sprache","uncut-voice-volume",.8f);
            Volume("Interaktion","uncut-effects-volume",.55f);
            Toggle("Musik", musicOn, () => musicOn = !musicOn);
            Toggle("Raumklang", ambienceOn, () => ambienceOn = !ambienceOn);
            Toggle("Effekte", sfxOn, () => sfxOn = !sfxOn);
            Toggle("Echtzeit-Uhr (1 Spielminute / 7 s)", realtimeOn, () => { realtimeOn = !realtimeOn; RenderHeader(); });

            var detail = Div(options, "progressive-detail");
            var summaryRow = Div(detail, "detail-summary");
            Txt(summaryRow, "▸", "detail-caret");
            Txt(summaryRow, "Redaktionsnotiz", "f-semi");
            var detailText = Txt(detail, "Alle Figuren, Beiträge, Zahlen und Reaktionen sind fiktiv. Die Clips sind stilisierte Rekonstruktionen.", "detail-text");
            detailText.style.display = DisplayStyle.None;
            OnClick(summaryRow, () => detailText.style.display = detailText.resolvedStyle.display == DisplayStyle.None ? DisplayStyle.Flex : DisplayStyle.None);

            Btn(options, "Spiel neu starten", ResetGame, "btn outline restart-button");
        }

        void OpenHelp()
        {
            var dialog = OpenMenuDialog("settings-dialog help-dialog", 0.4f, "SPIELHILFE", "Shortcuts & aktuelles Ziel");
            var body = Div(dialog, "help-body");
            var next = NextStep();
            Txt(body, "AKTUELLES ZIEL", "eyebrow f-mono");
            Txt(body, next.text, "help-goal f-semi");
            void Row(string keys, string desc)
            {
                var r = Div(body, "help-row");
                Txt(r, keys, "kbd f-mono");
                Txt(r, desc, "help-desc");
            }
            Row("WASD · Maus", "Gehen und umsehen");
            Row("E", "An der Station arbeiten");
            Row("N", "Verbreitungsnetz ansehen");
            Row("←  →", "Video spulen");
            Row("Leertaste", "Video abspielen / pausieren");
            Row("H", "Diese Hilfe öffnen bzw. schließen");
            Row("Esc", "Dialog schließen, Station verlassen oder Maus freigeben");
            var foot = Div(body, "help-foot");
            Btn(foot, "Schließen", CloseDialog, "btn primary f-bold", "click");
        }

        void CloseDialog()
        {
            // A running interview or image comparison has to be finished.
            if (minigameOpen && minigameLocked) return;
            minigameOpen = false;
            dialogOpen = false;
            modalRoot?.Clear();
        }
    }
}













