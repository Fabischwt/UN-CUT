using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Video;

public sealed partial class UncutGame : MonoBehaviour
{
    private const int ResearchBudget = 3;

    [SerializeField] private Canvas canvas;
    [SerializeField] private GameObject introScreen;
    [SerializeField] private GameObject gameScreen;
    [SerializeField] private GameObject endingScreen;
    [SerializeField] private RectTransform workspace;
    [SerializeField] private Text actionValue;
    [SerializeField] private Text evidenceValue;
    [SerializeField] private Text chatLog;
    [SerializeField] private Text gameNotice;
    [SerializeField] private Text endingTitle;
    [SerializeField] private Text endingBody;
    [SerializeField] private Text endingOutcome;
    [SerializeField] private RawImage videoDisplay;
    [SerializeField] private Text videoStatus;
    [SerializeField] private VideoPlayer videoPlayer;

    private readonly List<string> evidence = new List<string>();
    private readonly HashSet<string> researched = new HashSet<string>();
    private readonly List<string> connections = new List<string>();
    private readonly Dictionary<string, string> connectionDescriptions = new Dictionary<string, string>();
    private readonly Dictionary<int, string> timeline = new Dictionary<int, string>();
    private readonly List<string> chat = new List<string>();
    private readonly HashSet<string> interviewed = new HashSet<string>();

    private Font uiFont;
    private RenderTexture videoTexture;
    private Texture2D poster;
    private int actions;
    private string tab = "desk";
    private string selectedEvidence;
    private string selectedEvent;
    private string selectedVideo = "viral";
    private string decision;
    private string notice;
    private float videoTime;
    private float pendingSeek = -1f;
    private bool published;
    private bool timelineChecked;
    private bool timelineCorrect;
    private bool playAfterPrepare;
    private bool videoPreparing;
    private bool videoSeeking;
    private int boardPage;
    private AudioSource videoAudio;
    private Slider videoScrubber;
    private CanvasGroup workspaceFade;

    private static readonly string[] ResearchIds = { "archive", "staff", "tally", "audio" };
    private static readonly string[] ResearchTitles =
    {
        "Videoarchiv anfragen",
        "Im Sekretariat nachfragen",
        "Spendensumme abgleichen",
        "Tonspur zurückverfolgen"
    };
    private static readonly string[] ResearchDetails =
    {
        "Originalclip und Upload-Informationen",
        "Mayas Notiz und Übergabeprotokoll",
        "Kassenliste statt geratener Zahl",
        "Originaldatei mit dem Repost vergleichen"
    };
    private static readonly string[] EventIds = { "request", "take", "handover", "post" };
    private static readonly string[] EventLabels =
    {
        "Eine Lehrkraft bittet Lina, den Umschlag wegzubringen",
        "Lina nimmt den Umschlag aus der Spendenkasse",
        "Lina übergibt den Umschlag im Sekretariat",
        "Der gekürzte Clip wird mit Anschuldigung geteilt"
    };

    private static readonly Dictionary<string, EvidenceCard> EvidenceCards =
        new Dictionary<string, EvidenceCard>
        {
            { "viral", new EvidenceCard("Der virale Sechs-Sekunden-Clip", "VIDEO · 17:42", "Lina nimmt einen Umschlag aus der Kasse. Der Clip endet, bevor sie den Raum verlässt.", "▷") },
            { "archive", new EvidenceCard("Die vollständige Archivaufnahme", "VIDEO · ORIGINALDATEI", "Der längere Ausschnitt zeigt den Raum vor und nach dem viralen Moment.", "▣") },
            { "memo", new EvidenceCard("Mayas Nachricht aus dem Sekretariat", "NACHRICHT · MAYA", "Eine Lehrkraft bat Lina, den Umschlag wegen des defekten Schlosses ins Sekretariat zu bringen.", "✉") },
            { "handover", new EvidenceCard("Übergabeprotokoll", "DOKUMENT · 17:48", "Im Sekretariat wurde der verschlossene Umschlag um 17:48 von Frau Demir entgegengenommen.", "▤") },
            { "tally", new EvidenceCard("Abgleich der Spendensumme", "KASSENLISTE · INTERN", "Die bestätigte Zwischensumme betrug 764 Euro. Der Post nennt 800 Euro ohne Beleg.", "€") },
            { "audio", new EvidenceCard("Vergleich der Tonspuren", "DATEIVERGLEICH", "Die dramatische Tonspur fehlt in der Originaldatei. Sie wurde erst im neu geposteten Schnitt ergänzt.", "≋") },
            { "gesture", new EvidenceCard("Zweite Person im Originalvideo", "EIGENE BEOBACHTUNG", "Vor dem Griff ist eine weitere Person mit auffälliger Geste zu sehen. Die Bedeutung ist damit noch nicht geklärt.", "⌖") },
            { "take-observation", new EvidenceCard("Umschlag im Ausschnitt", "EIGENE BEOBACHTUNG", "Im Clip ist die Entnahme sichtbar – nicht, wem das Geld gehört oder was danach geschieht.", "⌕") },
            { "exit-observation", new EvidenceCard("Weg aus der Aufnahme", "EIGENE BEOBACHTUNG", "Lina bewegt sich zur Tür; was sie anschließend mit dem Umschlag tut, bleibt außerhalb des Bildes.", "⇢") },
            { "audio-observation", new EvidenceCard("Tonspur im Repost", "EIGENE BEOBACHTUNG", "Die neue Tonspur verstärkt den Eindruck von Dramatik, ist aber kein eigenständiger Beleg für Diebstahl.", "≋") },
            { "source", new EvidenceCard("Ursprung des Reposts", "QUELLENPRÜFUNG · NOAH", "Noah bestätigt: Die Zahl und die Tonspur kamen aus einem weitergeleiteten Account, nicht aus der Aufnahme.", "↗") }
            ,{ "witness-ben", new EvidenceCard("Bens Erinnerung", "ZEUGENAUSSAGE · UNGEPRÜFT", "Ben sah Lina mit einem Umschlag. Ob sie ihn behalten hat, weiß er nicht.", "B") }
            ,{ "witness-lina", new EvidenceCard("Linas Darstellung", "ZEUGENAUSSAGE · UNGEPRÜFT", "Lina sagt, sie habe den Umschlag auf Bitte einer Lehrkraft weggebracht. Ihre Aussage allein belegt den Ablauf nicht.", "L") }
            ,{ "witness-maya", new EvidenceCard("Mayas Beobachtung", "ZEUGENAUSSAGE · UNGEPRÜFT", "Maya erinnert sich an ein defektes Schloss. Den Inhalt des Umschlags hat sie nicht geprüft.", "M") }
        };

    private void Start()
    {
        if (canvas == null)
            BuildSceneUI();

        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        poster = Resources.Load<Texture2D>("Uncut/video-poster");
        if (videoPlayer == null)
            videoPlayer = GetComponent<VideoPlayer>();
        ConfigureVideo();
        ConfigureStationSound();

        ResetState();
        WireButtons(canvas.transform);
        AddLaboratoryReturn();
        ShowIntro();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame
            && introScreen != null && introScreen.activeInHierarchy)
            StartCase();
        if (videoPlayer == null || !videoPlayer.isPrepared || videoSeeking)
            return;

        videoTime = (float)videoPlayer.time;
        if (videoStatus != null && videoStatus.gameObject.activeInHierarchy)
            videoStatus.text = string.Format("{0}  /  {1}", FormatTime(videoTime), VideoDuration(selectedVideo));
        if (videoScrubber != null && videoScrubber.gameObject.activeInHierarchy)
        {
            videoScrubber.maxValue = Mathf.Max(0.01f, (float)videoPlayer.length);
            videoScrubber.SetValueWithoutNotify(videoTime);
        }
    }

    public void BuildSceneUI()
    {
        if (canvas != null)
            return;

        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        poster = Resources.Load<Texture2D>("Uncut/video-poster");

        GameObject canvasObject = new GameObject("UNCUT Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = false;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystemObject.transform.SetParent(transform, false);
        eventSystemObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        introScreen = MakePanel(canvas.transform, "Intro Screen", 0f, 0f, 1920f, 1080f, Hex("#182430")).gameObject;
        gameScreen = MakePanel(canvas.transform, "Game Screen", 0f, 0f, 1920f, 1080f, Hex("#182430")).gameObject;
        endingScreen = MakePanel(canvas.transform, "Ending Screen", 0f, 0f, 1920f, 1080f, Hex("#182430")).gameObject;

        BuildIntro();
        BuildGameShell();
        BuildEnding();

        videoPlayer = gameObject.GetComponent<VideoPlayer>();
        if (videoPlayer == null)
            videoPlayer = gameObject.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.waitForFirstFrame = true;

        introScreen.SetActive(true);
        gameScreen.SetActive(false);
        endingScreen.SetActive(false);
        WireButtons(canvas.transform);
    }

    private void BuildIntro()
    {
        MakePanel(introScreen.transform, "Station Upper Wall", 0f, 0f, 1920f, 115f, Hex("#263746"));
        MakePanel(introScreen.transform, "Station Console", 0f, 950f, 1920f, 130f, Hex("#263746"));
        MakePanel(introScreen.transform, "Station Light", 0f, 111f, 1920f, 4f, Hex("#c99e65"));
        MakePanel(introScreen.transform, "Monitor Border", 234f, 174f, 532f, 774f, Hex("#667a86"));
        MakePanel(introScreen.transform, "Intro Accent", 68f, 104f, 1784f, 2f, Hex("#314d47"));
        MakePanel(introScreen.transform, "Forensic Edge", 220f, 190f, 4f, 742f, Hex("#87c9b8"));
        AddTextAt(introScreen.transform, "System Marker", "EVIDENCE SYSTEM  /  01.02                                      ARCHIVSTATUS: LOKAL", 842f, 170f, 860f, 30f, 13, Hex("#708f85"), FontStyle.Bold);
        AddTextAt(introScreen.transform, "Brand", "UN//CUT", 68f, 32f, 320f, 54f, 24, Hex("#e8efeb"), FontStyle.Bold);
        MakeButton(introScreen.transform, "Action_sound", "Ambiente an", 1700f, 34f, 150f, 44f, Hex("#354958"), Hex("#e8efeb"), 14, TextAnchor.MiddleCenter);
        AddTextAt(introScreen.transform, "Case Label", "FALLARCHIV  ·  02 AKTEN", 1270f, 40f, 380f, 36f, 16, Hex("#a5b0ac"), FontStyle.Normal, TextAnchor.MiddleRight);
        AddTextAt(introScreen.transform, "Incoming", "●  EINGEHENDE NACHRICHT  ·  17:42", 250f, 128f, 610f, 34f, 15, Hex("#8fcdbd"), FontStyle.Bold);

        RectTransform phone = MakePanel(introScreen.transform, "Nachrichtenvorschau", 250f, 190f, 500f, 742f, Hex("#151c1e"));
        AddTextAt(phone, "Phone Time", "17:42                                              ◔  ◔  ▰", 28f, 20f, 440f, 30f, 14, Hex("#bdc9c4"), FontStyle.Normal);
        AddTextAt(phone, "Chat Header", "●  Ben\n     Schulredaktion", 26f, 67f, 440f, 60f, 17, Hex("#e6eeea"), FontStyle.Bold);
        AddTextAt(phone, "Ben Message 1", "Bitte sag mir, dass du das gesehen hast.", 26f, 145f, 422f, 60f, 17, Hex("#dce5e1"));
        AddTextAt(phone, "Ben Message 2", "Es geht gerade komplett viral.", 26f, 214f, 422f, 48f, 17, Hex("#dce5e1"));

        RectTransform viralCard = MakePanel(phone, "Viral Post Preview", 26f, 278f, 422f, 288f, Hex("#202827"));
        GameObject previewImageObject = new GameObject("Preview Image", typeof(RectTransform), typeof(RawImage));
        previewImageObject.transform.SetParent(viralCard, false);
        SetTopLeft(previewImageObject.GetComponent<RectTransform>(), 0f, 0f, 422f, 178f);
        RawImage posterImage = previewImageObject.GetComponent<RawImage>();
        posterImage.texture = poster;
        posterImage.color = Color.white;
        posterImage.raycastTarget = false;
        AddTextAt(viralCard, "Preview Overlay", "▶  17:42:06", 12f, 10f, 390f, 28f, 13, Color.white, FontStyle.Bold);
        AddTextAt(viralCard, "Viral Headline", "LINA KLAUT 800 € SPENDENGELD?!", 14f, 193f, 392f, 48f, 17, Hex("#f1e7df"), FontStyle.Bold);
        AddTextAt(viralCard, "Viral Stats", "◉ 2.4k             ↗ 318             ♡ 96", 14f, 246f, 392f, 30f, 13, Hex("#aab5b0"));
        AddTextAt(phone, "Ben Message 3", "Die Redaktion braucht eine Einschätzung.", 26f, 587f, 422f, 60f, 17, Hex("#dce5e1"));
        MakeButton(introScreen.transform, "Action_start", "Fall 01 öffnen     →", 842f, 646f, 300f, 62f, Hex("#8fcdbd"), Hex("#10201c"), 19, TextAnchor.MiddleCenter);
        MakeButton(introScreen.transform, "Action_case2", "Fall 02 öffnen     →", 1160f, 646f, 300f, 62f, Hex("#d3a66d"), Hex("#1b252c"), 19, TextAnchor.MiddleCenter);
        AddTextAt(introScreen.transform, "Second Case Label", "NEUE AKTE  /  DAS FOTO AUS DEM ARCHIV", 1160f, 720f, 500f, 35f, 14, Hex("#d9c09b"), FontStyle.Bold);
        AddTextAt(introScreen.transform, "Intro Eyebrow", "EINE NACHRICHT. TAUSEND WAHRHEITEN.", 842f, 246f, 700f, 34f, 15, Hex("#8fcdbd"), FontStyle.Bold);
        AddTextAt(introScreen.transform, "Intro Title", "Was du siehst,\n<color=#8fcdbd>ist nicht alles.</color>", 842f, 298f, 860f, 190f, 64, Hex("#e8efeb"), FontStyle.Bold);
        AddTextAt(introScreen.transform, "Intro Description", "Ein sechssekündiger Clip. Eine Anschuldigung. Und eine Schülerin, deren Leben gerade zum Gesprächsthema wird.", 846f, 508f, 720f, 100f, 22, Hex("#a9b5b1"));
        AddTextAt(introScreen.transform, "Intro Footnote", "EIN FIKTIVES MYSTERY-SPIEL ÜBER KONTEXT, QUELLENPRÜFUNG UND VERANTWORTUNG.", 68f, 1010f, 1320f, 30f, 12, Hex("#78847f"));
    }

    private void BuildGameShell()
    {
        RectTransform topbar = MakePanel(gameScreen.transform, "Topbar", 0f, 0f, 1920f, 68f, Hex("#111719"));
        MakePanel(topbar, "Status Line", 0f, 64f, 1920f, 4f, Hex("#c99e65"));
        AddTextAt(topbar, "Topbar Brand", "UN//CUT", 28f, 8f, 250f, 50f, 20, Hex("#e8efeb"), FontStyle.Bold);
        AddTextAt(topbar, "Topbar Case", "●  FALL 01  /  800 EURO     ·     FORENSIK-STATION", 590f, 10f, 730f, 46f, 14, Hex("#bdc9c4"), FontStyle.Normal, TextAnchor.MiddleCenter);
        clockText = AddTextAt(topbar, "Clock", "17:42  /  18:30", 1340f, 10f, 260f, 46f, 17, Hex("#e8efeb"), FontStyle.Bold, TextAnchor.MiddleCenter);
        MakeButton(topbar, "Action_restart", "↻", 1792f, 13f, 46f, 42f, Hex("#202827"), Hex("#dce5e1"), 22, TextAnchor.MiddleCenter);
        MakeButton(topbar, "Action_sound", "Ambiente an", 1630f, 13f, 146f, 42f, Hex("#354958"), Hex("#e8efeb"), 14, TextAnchor.MiddleCenter);

        RectTransform left = MakePanel(gameScreen.transform, "Navigation Rail", 0f, 68f, 280f, 1012f, Hex("#141a1c"));
        MakePanel(left, "Navigation Edge", 278f, 0f, 2f, 1012f, Hex("#30423d"));
        AddTextAt(left, "Case Context", "SCHULREDAKTION\nFall 01  /  17:42", 22f, 25f, 236f, 58f, 14, Hex("#a9b5b1"), FontStyle.Normal);
        string[] navIds = { "desk", "video", "witness", "board", "timeline", "publish" };
        string[] navLabels = { "01   Arbeitsplatz", "02   Videoanalyse", "03   Aussagen", "04   Ermittlungsboard", "05   Ereignis-Timeline", "06   Veröffentlichen" };
        for (int i = 0; i < navIds.Length; i++)
        {
            MakeButton(left, "Tab_" + navIds[i], navLabels[i], 14f, 118f + i * 61f, 252f, 49f, Hex("#1b2324"), Hex("#dce5e1"), 15, TextAnchor.MiddleLeft);
        }
        AddTextAt(left, "Action Label", "RECHERCHEBUDGET", 22f, 510f, 238f, 26f, 12, Hex("#899791"), FontStyle.Bold);
        actionValue = AddTextAt(left, "Action Value", "3 / 3 Aktionen", 22f, 540f, 238f, 34f, 18, Hex("#8fcdbd"), FontStyle.Bold);
        AddTextAt(left, "Evidence Label", "ERMITTLUNGSAKTE", 22f, 600f, 238f, 26f, 12, Hex("#899791"), FontStyle.Bold);
        evidenceValue = AddTextAt(left, "Evidence Value", "1 Hinweis gesichert", 22f, 630f, 238f, 34f, 17, Hex("#e8efeb"), FontStyle.Normal);
        objectiveText = AddTextAt(left, "Objective", "", 22f, 715f, 236f, 135f, 15, Hex("#e8efeb"), FontStyle.Bold);
        MakeButton(left, "Action_next", "Nächster Schritt  →", 18f, 875f, 244f, 55f, Hex("#405360"), Hex("#e8efeb"), 15, TextAnchor.MiddleCenter);

        RectTransform right = MakePanel(gameScreen.transform, "Reaction Rail", 1580f, 68f, 340f, 1012f, Hex("#141a1c"));
        MakePanel(right, "Chat Edge", 0f, 0f, 2f, 1012f, Hex("#30423d"));
        AddTextAt(right, "Chat Heading", "REDAKTIONSCHAT", 22f, 28f, 290f, 28f, 13, Hex("#8fcdbd"), FontStyle.Bold);
        chatLog = AddTextAt(right, "Chat Log", "", 22f, 74f, 296f, 480f, 15, Hex("#dce5e1"));
        AddTextAt(right, "Kim Label", "KIM  /  REGELBASIERTE HILFE", 22f, 575f, 290f, 26f, 12, Hex("#8fcdbd"), FontStyle.Bold);
        MakeButton(right, "Kim_next", "Was mache ich jetzt?", 18f, 610f, 300f, 48f, Hex("#405360"), Hex("#e8efeb"), 14, TextAnchor.MiddleCenter);
        MakeButton(right, "Kim_tip", "Tipp −2 / Bericht −3 Min", 18f, 668f, 300f, 48f, Hex("#405360"), Hex("#e8efeb"), 13, TextAnchor.MiddleCenter);
        MakeButton(right, "Kim_time", "Wie viel Zeit bleibt?", 18f, 726f, 300f, 48f, Hex("#405360"), Hex("#e8efeb"), 14, TextAnchor.MiddleCenter);
        AddTextAt(right, "Fiction Note", "Kim arbeitet regelbasiert und offline. Alle Figuren und Ereignisse sind fiktiv.", 22f, 815f, 292f, 100f, 13, Hex("#899791"));

        workspace = MakeRect(gameScreen.transform, "Workspace", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(280f, 0f), new Vector2(-340f, -68f));
        gameNotice = AddTextAt(gameScreen.transform, "Game Notice", "", 320f, 1020f, 1200f, 40f, 14, Hex("#d7b76f"), FontStyle.Bold);
    }

    private void BuildEnding()
    {
        AddTextAt(endingScreen.transform, "Ending Brand", "UN//CUT  ·  FALL 01 ABGESCHLOSSEN", 90f, 58f, 900f, 42f, 16, Hex("#8fcdbd"), FontStyle.Bold);
        endingTitle = AddTextAt(endingScreen.transform, "Ending Title", "", 180f, 200f, 1420f, 104f, 54, Hex("#e8efeb"), FontStyle.Bold);
        endingBody = AddTextAt(endingScreen.transform, "Ending Body", "", 180f, 330f, 1390f, 190f, 22, Hex("#b7c3be"));
        RectTransform outcome = MakePanel(endingScreen.transform, "Outcome Panel", 180f, 555f, 1390f, 136f, Hex("#182120"));
        endingOutcome = AddTextAt(outcome, "Ending Outcome", "", 24f, 18f, 1340f, 104f, 17, Hex("#dce5e1"));
        AddTextAt(endingScreen.transform, "Ending Context", "WAS DER AUSSCHNITT VERBORGEN HAT", 180f, 722f, 900f, 30f, 13, Hex("#8fcdbd"), FontStyle.Bold);
        AddTextAt(endingScreen.transform, "Ending Explanation", "Zuerst: Lina nimmt einen Umschlag. Der Clip bricht ab. Ein Post nennt 800 Euro.\nDanach: Eine Anweisung und eine dokumentierte Übergabe erklären den Kontext. Der Betrag war nicht belegt.", 180f, 762f, 1390f, 100f, 18, Hex("#c1ccc7"));
        MakeButton(endingScreen.transform, "Action_restart", "Noch einmal spielen   ↻", 180f, 900f, 280f, 58f, Hex("#8fcdbd"), Hex("#10201c"), 17, TextAnchor.MiddleCenter);
        MakeButton(endingScreen.transform, "Action_review", "Ermittlungsakte ansehen", 480f, 900f, 280f, 58f, Hex("#202827"), Hex("#dce5e1"), 16, TextAnchor.MiddleCenter);
        MakeButton(endingScreen.transform, "Action_correct", "Korrektur veröffentlichen", 780f, 900f, 300f, 58f, Hex("#202827"), Hex("#dce5e1"), 16, TextAnchor.MiddleCenter);
        MakeButton(endingScreen.transform, "Action_report_details", "Berichtsauswertung", 1100f, 900f, 300f, 58f, Hex("#202827"), Hex("#dce5e1"), 16, TextAnchor.MiddleCenter);
    }

    private void ResetState()
    {
        evidence.Clear();
        evidence.Add("viral");
        researched.Clear();
        connections.Clear();
        connectionDescriptions.Clear();
        timeline.Clear();
        chat.Clear();
        interviewed.Clear();
        ResetReportAndClock();
        chat.Add("Ben  ·  Bitte sag mir, dass du das gesehen hast.");
        chat.Add("Ben  ·  Es geht gerade komplett viral.");
        chat.Add("Ben  ·  Kannst du rausfinden, was wirklich passiert ist?");
        actions = ResearchBudget;
        tab = "video";
        selectedEvidence = null;
        selectedEvent = null;
        selectedVideo = "viral";
        decision = null;
        notice = "";
        videoTime = 0f;
        pendingSeek = -1f;
        published = false;
        timelineChecked = false;
        timelineCorrect = false;
        playAfterPrepare = false;
        videoPreparing = false;
        videoSeeking = false;
        boardPage = 0;
        if (videoPlayer != null)
        {
            videoPlayer.Stop();
            videoPlayer.clip = null;
        }
        RefreshShell();
        RenderWorkspace();
    }

    private void ShowIntro()
    {
        introScreen.SetActive(true);
        gameScreen.SetActive(false);
        endingScreen.SetActive(false);
    }

    private void StartCase()
    {
        introScreen.SetActive(false);
        gameScreen.SetActive(true);
        endingScreen.SetActive(false);
        AppendChat("Kim  ·  Ich helfe regelbasiert anhand deiner Akte. Frage mich unten im Chat.");
        RefreshShell();
        RenderWorkspace();
    }

    private void RefreshShell()
    {
        if (actionValue != null)
            actionValue.text = actions + " / " + ResearchBudget + " Aktionen";
        if (evidenceValue != null)
            evidenceValue.text = evidence.Count + (evidence.Count == 1 ? " Hinweis gesichert" : " Hinweise gesichert");
        if (chatLog != null)
        {
            StringBuilder output = new StringBuilder();
            for (int i = 0; i < chat.Count; i++)
            {
                if (i > 0)
                    output.Append("\n\n");
                output.Append(chat[i]);
            }
            chatLog.text = output.ToString();
        }
        if (gameNotice != null)
            gameNotice.text = notice;
        RefreshGuidance();
        if (gameScreen != null)
        {
            string[] ids = { "desk", "video", "witness", "board", "timeline", "publish" };
            foreach (string id in ids)
            {
                GameObject nav = FindButton(gameScreen.transform, "Tab_" + id);
                if (nav != null)
                    nav.GetComponent<Image>().color = id == tab ? Hex("#355b50") : Hex("#1b2324");
            }
        }
    }

    private void RenderWorkspace()
    {
        if (workspace == null)
            return;

        if (tab != "video")
        {
            playAfterPrepare = false;
            if (videoPlayer != null && videoPlayer.isPlaying)
                videoPlayer.Pause();
        }
        for (int i = workspace.childCount - 1; i >= 0; i--)
        {
            GameObject child = workspace.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }

        string title = tab == "desk" ? "Dein Arbeitsplatz"
            : tab == "video" ? "Videoanalyse"
            : tab == "witness" ? "Aussagen & Quellen"
            : tab == "board" ? "Ermittlungsboard"
            : tab == "timeline" ? "Ereignis-Timeline"
            : published ? "Reaktionen auf deinen Bericht" : "Redaktionelle Entscheidung";
        AddTextAt(workspace, "View Title", title, 48f, 30f, 1120f, 50f, 30, Hex("#e8efeb"), FontStyle.Bold);
        if (tab == "desk")
            RenderDesk();
        else if (tab == "video")
            RenderVideo();
        else if (tab == "witness")
            RenderWitnesses();
        else if (tab == "board")
            RenderBoard();
        else if (tab == "timeline")
            RenderTimeline();
        else
            RenderPublish();

        RefreshShell();
        WireButtons(workspace);
        if (Application.isPlaying)
        {
            if (workspaceFade == null)
                workspaceFade = workspace.gameObject.AddComponent<CanvasGroup>();
            StopAllCoroutines();
            StartCoroutine(FadeWorkspace());
        }
    }

    private IEnumerator FadeWorkspace()
    {
        workspaceFade.alpha = 0.45f;
        while (workspaceFade.alpha < 1f)
        {
            workspaceFade.alpha = Mathf.Min(1f, workspaceFade.alpha + Time.unscaledDeltaTime * 5f);
            yield return null;
        }
    }

    private void RenderDesk()
    {
        AddTextAt(workspace, "Desk Intro", "Der Clip zeigt einen echten Moment. Finde heraus, was davor und danach geschah.", 50f, 88f, 1135f, 56f, 18, Hex("#a9b5b1"));
        RectTransform summary = MakePanel(workspace, "Case Summary", 842f, 172f, 390f, 500f, Hex("#182120"));
        AddTextAt(summary, "Summary Label", "DER VIRALE POST", 22f, 22f, 346f, 28f, 13, Hex("#d7b76f"), FontStyle.Bold);
        AddTextAt(summary, "Summary Headline", "LINA KLAUT\n800 € SPENDENGELD?!", 22f, 65f, 346f, 94f, 23, Hex("#f1e7df"), FontStyle.Bold);
        AddTextAt(summary, "Summary Copy", "Ein kurzer Ausschnitt verbreitet sich in der Schule. Die Redaktion braucht eine Einschätzung – aber die Zahl und die Absicht sind noch nicht belegt.", 22f, 183f, 346f, 126f, 16, Hex("#b7c3be"));
        AddTextAt(summary, "Summary Divider", "────────────────────", 22f, 330f, 346f, 26f, 14, Hex("#56625e"));
        AddTextAt(summary, "Summary Goal", "DEIN ZIEL", 22f, 365f, 346f, 24f, 13, Hex("#8fcdbd"), FontStyle.Bold);
        AddTextAt(summary, "Summary Goal Copy", "Trenne Beobachtung von Vermutung. Drei Rechercheaktionen stehen zur Verfügung.", 22f, 402f, 346f, 76f, 16, Hex("#dce5e1"));

        AddTextAt(workspace, "Research Title", "Wähle deine Recherche", 50f, 174f, 740f, 36f, 20, Hex("#e8efeb"), FontStyle.Bold);
        for (int i = 0; i < ResearchIds.Length; i++)
        {
            string id = ResearchIds[i];
            bool done = researched.Contains(id);
            bool canResearch = actions > 0 && !done && !published && !deadlineReached;
            Button button = MakeButton(workspace, "Research_" + id,
                ResearchTitles[i] + (done ? "  ·  geprüft" : "\n" + ResearchDetails[i] + "    ·    −1"),
                50f, 224f + i * 112f, 740f, 92f,
                done ? Hex("#1c2825") : Hex("#182120"),
                done ? Hex("#8fcdbd") : Hex("#dce5e1"), 17, TextAnchor.MiddleLeft);
            button.interactable = canResearch;
        }
    }

    private void RenderVideo()
    {
        AddTextAt(workspace, "Video Intro", "Untersuche den Ausschnitt. Eine Archivaufnahme wird erst nach Recherche freigeschaltet.", 50f, 88f, 1135f, 46f, 17, Hex("#a9b5b1"));
        RectTransform videoFrame = MakePanel(workspace, "Video Frame", 50f, 154f, 720f, 434f, Hex("#090d0d"));
        RectTransform videoRect = MakeRect(videoFrame, "Video Texture", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        videoDisplay = videoRect.gameObject.AddComponent<RawImage>();
        videoDisplay.raycastTarget = false;
        videoDisplay.texture = videoPlayer != null && videoPlayer.isPrepared && videoPlayer.time > 0.05
            ? videoTexture
            : poster;
        videoDisplay.color = Color.white;
        videoStatus = AddTextAt(videoFrame, "Video Status", FormatTime(videoTime) + "  /  " + VideoDuration(selectedVideo), 16f, 394f, 680f, 28f, 14, Hex("#dce5e1"), FontStyle.Bold);

        RectTransform controls = MakePanel(workspace, "Video Controls", 800f, 154f, 432f, 434f, Hex("#182120"));
        AddTextAt(controls, "Clip Label", "AKTIVE VIDEO-SPUR", 20f, 20f, 390f, 24f, 12, Hex("#8fcdbd"), FontStyle.Bold);
        AddTextAt(controls, "Clip Description", VideoLabel(selectedVideo) + "\n\nDer Bildausschnitt zeigt nicht, was außerhalb der Kamera geschieht.", 20f, 58f, 390f, 84f, 16, Hex("#dce5e1"));
        MakeButton(controls, "Video_toggle", videoPlayer != null && videoPlayer.isPlaying ? "Pause" : "▶  Wiedergabe", 20f, 160f, 188f, 48f, Hex("#8fcdbd"), Hex("#10201c"), 16, TextAnchor.MiddleCenter);
        MakeButton(controls, "Video_restart", "↻  Zurück zum Anfang", 220f, 160f, 190f, 48f, Hex("#202827"), Hex("#dce5e1"), 14, TextAnchor.MiddleCenter);
        AddTextAt(controls, "Available Tracks", "VERFÜGBARE SPUREN", 20f, 230f, 390f, 24f, 12, Hex("#899791"), FontStyle.Bold);
        AddVideoChoice(controls, "viral", "Viral · 6 s", 20f, 263f, true);
        AddVideoChoice(controls, "extended", "Verlängert · 12 s", 220f, 263f, evidence.Contains("archive"));
        AddVideoChoice(controls, "full", "Original · 18 s", 20f, 312f, evidence.Contains("archive"));
        AddVideoChoice(controls, "repost", "Repost + Ton · 6 s", 220f, 312f, evidence.Contains("audio"));
        AddTextAt(controls, "Video Clues",
            "SPUREN   " + VideoClueCount() + " / 4\n"
            + (evidence.Contains("take-observation") ? "✓ Umschlag" : "○ Viraler Ausschnitt")
            + "     " + (evidence.Contains("gesture") ? "✓ Zweite Person" : "○ Längerer Clip")
            + "\n" + (evidence.Contains("exit-observation") ? "✓ Weg zur Tür" : "○ Ende des längeren Clips")
            + "     " + (evidence.Contains("audio-observation") ? "✓ Tonspur" : "○ Repost-Ton"),
            20f, 365f, 400f, 64f, 12, Hex("#dce5e1"));

        AddTextAt(workspace, "Moment Label", "SPURENSUCHE  /  ZEITLEISTE", 50f, 610f, 470f, 30f, 13, Hex("#8fcdbd"), FontStyle.Bold);
        AddTextAt(workspace, "Moment Copy", "Klicke in die Zeitleiste oder wähle einen Zeitpunkt. Sichere anschließend deine Beobachtung.", 50f, 645f, 1120f, 45f, 15, Hex("#a9b5b1"));
        MakeVideoScrubber();
        string[] seekTimes = selectedVideo == "full" ? new[] { "1", "3", "8", "13" }
            : selectedVideo == "extended" ? new[] { "1", "3", "5", "9" } : new[] { "1", "2", "3", "5" };
        for (int i = 0; i < seekTimes.Length; i++)
            MakeButton(workspace, "Seek_" + seekTimes[i], "00:" + seekTimes[i].PadLeft(2, '0'), 50f + i * 118f, 762f, 104f, 42f, Hex("#202827"), Hex("#dce5e1"), 14, TextAnchor.MiddleCenter);
        MakeButton(workspace, "Video_mark", "Moment sichern", 556f, 756f, 215f, 54f, Hex("#8fcdbd"), Hex("#10201c"), 16, TextAnchor.MiddleCenter);
        MakeButton(workspace, "Video_back", "−1 s", 800f, 756f, 120f, 54f, Hex("#405360"), Hex("#e8efeb"), 15, TextAnchor.MiddleCenter);
        MakeButton(workspace, "Video_forward", "+1 s", 930f, 756f, 120f, 54f, Hex("#405360"), Hex("#e8efeb"), 15, TextAnchor.MiddleCenter);
        AddTextAt(workspace, "Video Disclaimer", "Fiktive Rekonstruktionen – keine echten Aufnahmen und keine KI-Authentizitätsanalyse.", 50f, 850f, 1135f, 56f, 13, Hex("#899791"));
    }

    private void MakeVideoScrubber()
    {
        GameObject sliderObject = new GameObject("Video Scrubber", typeof(RectTransform), typeof(Image), typeof(Slider));
        sliderObject.transform.SetParent(workspace, false);
        SetTopLeft(sliderObject.GetComponent<RectTransform>(), 50f, 705f, 720f, 28f);
        sliderObject.GetComponent<Image>().color = Hex("#283b35");
        RectTransform fillArea = MakeRect(sliderObject.transform, "Fill Area", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform fill = MakeRect(fillArea, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        fill.gameObject.AddComponent<Image>().color = Hex("#8fcdbd");
        videoScrubber = sliderObject.GetComponent<Slider>();
        videoScrubber.fillRect = fill;
        videoScrubber.minValue = 0f;
        videoScrubber.maxValue = selectedVideo == "full" ? 18f : selectedVideo == "extended" ? 12f : 6f;
        videoScrubber.SetValueWithoutNotify(videoTime);
        videoScrubber.onValueChanged.AddListener(SeekVideo);
    }

    private void RenderWitnesses()
    {
        AddTextAt(workspace, "Witness Intro", "Lies die Aussagen der Beteiligten. Sie sind Hinweise – keine unabhängig bestätigten Fakten.", 50f, 88f, 1120f, 56f, 17, Hex("#a9b5b1"));
        AddTextAt(workspace, "Witness Classification", "QUELLENPROTOKOLL   /   KOSTENLOS   /   FIKTIVE AUSSAGEN", 50f, 153f, 1120f, 30f, 13, Hex("#8fcdbd"), FontStyle.Bold);
        AddWitness("ben", "BEN  /  REDAKTION", "„Ich habe gesehen, wie sie den Umschlag nahm. Was danach passierte, habe ich nicht gesehen.“", 200f);
        AddWitness("lina", "LINA  /  BETROFFENE", "„Eine Lehrkraft hat mich gebeten, ihn ins Sekretariat zu bringen. Der kurze Clip zeigt das nicht.“", 352f);
        AddWitness("maya", "MAYA  /  SEKRETARIAT", "„Das Schloss an der Kasse klemmte. Was im Umschlag war, habe ich selbst nicht nachgezählt.“", 504f);
        RectTransform note = MakePanel(workspace, "Source Warning", 50f, 700f, 1120f, 100f, Hex("#222b25"));
        AddTextAt(note, "Warning Text", "PRÜFFRAGE  /  Welche Aussage lässt sich unabhängig durch Archivaufnahme, Kassenliste oder Übergabeprotokoll stützen?", 22f, 24f, 1060f, 56f, 16, Hex("#d7c58d"), FontStyle.Bold);
    }

    private void AddWitness(string id, string title, string statement, float y)
    {
        bool done = interviewed.Contains(id);
        RectTransform card = MakePanel(workspace, "Witness " + id, 50f, y, 1120f, 128f, Hex("#182120"));
        AddTextAt(card, "Source", title + "   ·   AUSSAGE", 22f, 16f, 750f, 25f, 13, Hex("#8fcdbd"), FontStyle.Bold);
        AddTextAt(card, "Statement", done ? statement : "Aussage lesen und als ungeprüften Hinweis zur Akte hinzufügen.", 22f, 52f, 750f, 65f, 16, Hex("#dce5e1"));
        Button button = MakeButton(card, "Witness_" + id, done ? "In der Akte ✓" : "Aussage aufnehmen", 826f, 38f, 270f, 50f, Hex("#263c34"), Hex("#dce5e1"), 14, TextAnchor.MiddleCenter);
        button.interactable = !done && !published;
    }

    private void AddVideoChoice(Transform parent, string version, string label, float x, float y, bool available)
    {
        Button button = MakeButton(parent, "Video_" + version, label, x, y, 190f, 40f,
            selectedVideo == version ? Hex("#30443e") : Hex("#202827"),
            available ? Hex("#dce5e1") : Hex("#77827e"), 13, TextAnchor.MiddleCenter);
        button.interactable = available;
    }

    private void RenderBoard()
    {
        AddTextAt(workspace, "Board Intro", "Wähle zwei Beweiskarten. Eine Kombination trägt nur dann eine Schlussfolgerung, wenn die Quellen zusammenpassen.", 50f, 88f, 1120f, 60f, 17, Hex("#a9b5b1"));
        AddTextAt(workspace, "Board Instructions", selectedEvidence == null
            ? "Klicke zwei Hinweise an, um sie zu verbinden."
            : "Erster Hinweis gewählt – wähle jetzt den zweiten.", 50f, 154f, 1120f, 32f, 15, Hex("#8fcdbd"), FontStyle.Bold);

        const int pageSize = 6;
        int pageCount = Mathf.Max(1, Mathf.CeilToInt(evidence.Count / (float)pageSize));
        boardPage = Mathf.Clamp(boardPage, 0, pageCount - 1);
        int columns = 2;
        const float cardWidth = 555f;
        const float cardHeight = 96f;
        const float gapX = 22f;
        const float gapY = 12f;
        for (int i = boardPage * pageSize; i < Mathf.Min(evidence.Count, (boardPage + 1) * pageSize); i++)
        {
            EvidenceCard card = EvidenceCards[evidence[i]];
            int position = i - boardPage * pageSize;
            int column = position % columns;
            int row = position / columns;
            bool selected = selectedEvidence == evidence[i];
            Button button = MakeButton(workspace, "Evidence_" + evidence[i],
                card.type + "\n" + card.title + "\n" + card.description,
                50f + column * (cardWidth + gapX), 204f + row * (cardHeight + gapY),
                cardWidth, cardHeight, selected ? Hex("#294039") : Hex("#182120"),
                Hex("#dce5e1"), 14, TextAnchor.MiddleLeft);
            button.interactable = true;
        }

        Button previous = MakeButton(workspace, "Board_previous", "← Zurück", 50f, 550f, 160f, 42f, Hex("#202827"), Hex("#dce5e1"), 14, TextAnchor.MiddleCenter);
        previous.interactable = boardPage > 0;
        AddTextAt(workspace, "Board Page", "SEITE  " + (boardPage + 1) + " / " + pageCount, 230f, 555f, 260f, 30f, 14, Hex("#a9b5b1"), FontStyle.Bold);
        Button next = MakeButton(workspace, "Board_next", "Weiter →", 500f, 550f, 160f, 42f, Hex("#202827"), Hex("#dce5e1"), 14, TextAnchor.MiddleCenter);
        next.interactable = boardPage + 1 < pageCount;
        float connectionsY = 620f;
        AddTextAt(workspace, "Connections Header", "ERKANNTE ZUSAMMENHÄNGE  ·  " + connections.Count, 50f, connectionsY, 1120f, 30f, 13, Hex("#8fcdbd"), FontStyle.Bold);
        StringBuilder connectionSummary = new StringBuilder();
        if (connections.Count == 0)
            connectionSummary.Append("Verbinde Hinweise, um begründete Schlussfolgerungen festzuhalten. Ungültige Kombinationen werden nicht gespeichert.");
        else
            for (int i = Mathf.Max(0, connections.Count - 2); i < connections.Count; i++)
            {
                if (i > Mathf.Max(0, connections.Count - 2))
                    connectionSummary.Append("\n\n");
                connectionSummary.Append(connectionDescriptions[connections[i]]);
            }
        AddTextAt(workspace, "Connections List", connectionSummary.ToString(), 50f, connectionsY + 40f, 1120f, 160f, 15, Hex("#b7c3be"));
    }

    private void RenderTimeline()
    {
        List<int> available = AvailableEvents();
        AddTextAt(workspace, "Timeline Intro", "Ordne die Ereignisse: Ziehe eine Karte auf ein Zeitfenster oder klicke erst Karte und dann Zeitfenster.", 50f, 88f, 1120f, 50f, 17, Hex("#a9b5b1"));
        AddTextAt(workspace, "Timeline Events Label", "EREIGNISSE ZUM ANORDNEN", 50f, 158f, 1120f, 25f, 13, Hex("#8fcdbd"), FontStyle.Bold);
        for (int i = 0; i < available.Count; i++)
        {
            int eventIndex = available[i];
            bool placed = timeline.ContainsValue(EventIds[eventIndex]);
            Button button = MakeButton(workspace, "Event_" + EventIds[eventIndex],
                EventLabels[eventIndex],
                50f, 198f + i * 72f, 1120f, 58f,
                selectedEvent == EventIds[eventIndex] ? Hex("#294039") : Hex("#182120"),
                placed ? Hex("#78847f") : Hex("#dce5e1"), 15, TextAnchor.MiddleLeft);
            button.interactable = true;
            string eventId = EventIds[eventIndex];
            button.gameObject.AddComponent<UncutTimelineDrag>().OnDropSlot = slot =>
            {
                selectedEvent = eventId;
                PlaceTimelineEvent(slot);
            };
        }

        AddTextAt(workspace, "Timeline Slots Label", "ZEITFENSTER", 50f, 510f, 1120f, 26f, 13, Hex("#8fcdbd"), FontStyle.Bold);
        for (int i = 0; i < available.Count; i++)
        {
            string assigned = timeline.ContainsKey(i) ? EventLabel(timeline[i]) : "Ereignis hier ablegen";
            MakeButton(workspace, "Slot_" + i, "0" + (i + 1) + "  ·  " + (i == 0 ? "VORHER" : i == 1 ? "DANN" : i == 2 ? "DANACH" : "SPÄTER") + "\n" + assigned,
                50f + i * 280f, 550f, 260f, 122f,
                Hex("#1b2324"), Hex("#dce5e1"), 14, TextAnchor.MiddleLeft);
        }

        string feedback = timelineCorrect
            ? "Rekonstruktion stimmig: Der Clip zeigt einen echten Moment, aber nicht die ganze Ereigniskette."
            : timelineChecked ? "Die Reihenfolge passt noch nicht. Nutze die Hinweise und ordne die Ereignisse erneut."
            : "Klicke eine Ereigniskarte und danach das passende Zeitfenster.";
        AddTextAt(workspace, "Timeline Feedback", feedback, 50f, 712f, 1120f, 48f, 15, timelineCorrect ? Hex("#8fcdbd") : Hex("#b7c3be"));
        MakeButton(workspace, "Timeline_reset", "Zurücksetzen", 720f, 794f, 190f, 48f, Hex("#202827"), Hex("#dce5e1"), 14, TextAnchor.MiddleCenter);
        MakeButton(workspace, "Timeline_check", "Ablauf prüfen", 930f, 794f, 240f, 48f, Hex("#8fcdbd"), Hex("#10201c"), 16, TextAnchor.MiddleCenter);
    }

    private void RenderPublish()
    {
        RenderReportBuilder();
    }

    private void RenderLegacyPublish()
    {
        if (published)
        {
            AddTextAt(workspace, "Published Intro", "Der Beitrag ist draußen. Auch eine Korrektur erreicht nicht automatisch alle.", 50f, 88f, 1120f, 54f, 18, Hex("#a9b5b1"));
            RectTransform panel = MakePanel(workspace, "Published Reactions", 50f, 166f, 1120f, 354f, Hex("#182120"));
            AddTextAt(panel, "Reaction Heading", "REAKTIONEN · LIVE", 24f, 22f, 1070f, 24f, 13, Hex("#8fcdbd"), FontStyle.Bold);
            AddTextAt(panel, "Reaction Chain", ReactionText(), 24f, 62f, 1070f, 258f, 17, Hex("#dce5e1"));
            RectTransform chatPanel = MakePanel(workspace, "After Chat", 50f, 548f, 1120f, 182f, Hex("#182120"));
            AddTextAt(chatPanel, "After Chat Text", string.Join("\n\n", chat.ToArray()), 22f, 16f, 1075f, 145f, 15, Hex("#c1ccc7"));
            AddTextAt(workspace, "Reaction Disclaimer", "Die Simulation zeigt keine echten Reichweiten oder realen Personen.", 50f, 758f, 1100f, 30f, 13, Hex("#899791"));
            MakeButton(workspace, "Action_finish", "Folgen ansehen   →", 50f, 810f, 240f, 54f, Hex("#8fcdbd"), Hex("#10201c"), 16, TextAnchor.MiddleCenter);
            return;
        }

        AddTextAt(workspace, "Publish Intro", "Noah: „Die Konkurrenz ist schneller. Uns bleiben nur die Informationen, die wir wirklich geprüft haben.“", 50f, 88f, 1120f, 60f, 17, Hex("#a9b5b1"));
        AddPublishOption("claim", "A  ·  Eilmeldung mit harter Schlagzeile", "„Lina klaut 800 €?“ – zugespitzt, ohne die Herkunft der Zahl zu prüfen. Viel Aufmerksamkeit · hohes Fehlerrisiko.", 50f, 176f, Hex("#35201f"));
        AddPublishOption("cautious", "B  ·  Vorsichtig berichten", "Der Clip geht viral – eure Redaktion trennt Beobachtungen von Vermutungen.", 50f, 324f, Hex("#182120"));
        bool canEvidence = CanPublishEvidence();
        AddPublishOption("evidence", "C  ·  Evidenzbasierte Einordnung", canEvidence
            ? "Archivaufnahme, Nachricht und Übergabeprotokoll ergeben zusammen einen belegten Ablauf."
            : "Gesperrt: Prüfe Archiv, Nachricht und Übergabe; verknüpfe Hinweise oder ordne die Timeline.", 50f, 472f, Hex("#182120"), canEvidence);
        AddPublishOption("delay", "D  ·  Veröffentlichung vertagen", "Warten ist ebenfalls eine Entscheidung. Das Gerücht verbreitet sich in der Zwischenzeit weiter.", 50f, 620f, Hex("#182120"));
        AddTextAt(workspace, "Publish Risk", actions + " Rechercheaktionen übrig   ·   " + evidence.Count + " Hinweise in der Akte", 50f, 790f, 1100f, 30f, 14, Hex("#899791"));
    }

    private void AddPublishOption(string id, string title, string description, float x, float y, Color background, bool enabled = true)
    {
        RectTransform card = MakePanel(workspace, "Publish Option " + id, x, y, 1120f, 132f, background);
        AddTextAt(card, "Option Title", title, 20f, 12f, 770f, 30f, 17, Hex("#e8efeb"), FontStyle.Bold);
        AddTextAt(card, "Option Description", description, 20f, 48f, 770f, 72f, 14, Hex("#b7c3be"));
        Button button = MakeButton(card, "Publish_" + id, id == "claim" ? "So veröffentlichen" : id == "delay" ? "Vertagen" : id == "evidence" ? "Einordnung teilen" : "Vorsichtig berichten",
            816f, 43f, 276f, 52f, enabled ? Hex("#263631") : Hex("#202827"), enabled ? Hex("#dce5e1") : Hex("#77827e"), 14, TextAnchor.MiddleCenter);
        button.interactable = enabled;
    }

    private void RenderEnding(string type, bool corrected)
    {
        string title;
        string body;
        string outcome;
        switch (type)
        {
            case "claim":
                title = corrected ? "Zu spät korrigiert" : "Der Shitstorm";
                body = corrected
                    ? "Du hast den ursprünglichen Post richtiggestellt. Ein Teil der Community sieht die Korrektur, andere haben den ersten Beitrag bereits weitergeleitet."
                    : "Der Post wird weitergeteilt. Mitschüler wiederholen die unbelegte Zahl und sprechen von Diebstahl, obwohl der kurze Clip nur zeigt, dass Lina den Umschlag nimmt.";
                outcome = "DEINE ENTSCHEIDUNG   Ungeprüfte Behauptung\nCOMMUNITY   " + (corrected ? "Ein Teil korrigiert, ein Teil teilt weiter" : "Anschuldigung verbreitet") + "\nDEINE AKTE   " + evidence.Count + " Hinweise gesammelt";
                break;
            case "evidence":
                title = "Die Aufklärung";
                body = "Mayas Information und das Übergabeprotokoll ergeben ein nachvollziehbares Bild: Eine Lehrkraft bat Lina, den Umschlag ins Sekretariat zu bringen. Die Übergabe wurde um 17:48 dokumentiert. Die Zahl 800 Euro war nicht belegt.";
                outcome = "DEINE ENTSCHEIDUNG   Quellen belegt verknüpft\nCOMMUNITY   Erste Korrekturen sichtbar\nDEINE AKTE   " + evidence.Count + " Hinweise gesammelt";
                break;
            case "delay":
                title = "Zu spät eingeordnet";
                body = "Die Redaktion wartet auf mehr Informationen. In der Zwischenzeit bleibt der virale Post im Umlauf. Auch nicht zu berichten ist eine Entscheidung – und hat Folgen.";
                outcome = "DEINE ENTSCHEIDUNG   Veröffentlichung vertagt\nCOMMUNITY   Gerücht bleibt sichtbar\nDEINE AKTE   " + evidence.Count + " Hinweise gesammelt";
                break;
            case "rushed":
                title = "Der Schnellschuss";
                body = "Der Bericht erscheint schnell, erklärt aber kaum mehr als der Ausschnitt. Die wichtigste Frage nach dem Kontext bleibt offen.";
                outcome = "DEINE ENTSCHEIDUNG   Zu wenig geprüft\nCOMMUNITY   Gerücht bleibt bestehen\nDEINE AKTE   " + evidence.Count + " Hinweise gesammelt";
                break;
            default:
                title = "Die offene Frage";
                body = "Die Redaktion berichtet über den Clip, ohne Lina eine Absicht zu unterstellen. Nicht alle sind zufrieden. Andere teilen nun Quellen statt Vermutungen.";
                outcome = "DEINE ENTSCHEIDUNG   Vorsichtig berichtet\nCOMMUNITY   Gemischte Reaktionen\nDEINE AKTE   " + evidence.Count + " Hinweise gesammelt";
                break;
        }

        endingTitle.text = title;
        endingBody.text = body;
        endingOutcome.text = outcome + ScoreSummary();
        endingScreen.SetActive(true);
        gameScreen.SetActive(false);
        introScreen.SetActive(false);
        WireButtons(endingScreen.transform);
        GameObject correctionButton = FindButton(endingScreen.transform, "Action_correct");
        if (correctionButton != null)
            correctionButton.SetActive(type == "claim" && !corrected && evidence.Contains("handover"));
        GameObject details = FindButton(endingScreen.transform, "Action_report_details");
        if (details != null)
            details.SetActive(reportResult != null);
    }

    private GameObject FindButton(Transform parent, string buttonName)
    {
        Button[] buttons = parent.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i].gameObject.name == buttonName)
                return buttons[i].gameObject;
        return null;
    }

    private void WireButtons(Transform root)
    {
        Button[] buttons = root.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            string buttonName = buttons[i].gameObject.name;
            buttons[i].onClick.RemoveAllListeners();
            buttons[i].onClick.AddListener(() => HandleButton(buttonName));
        }
    }

    private void HandleButton(string buttonName)
    {
        if (buttonName != "Action_sound")
            PlayStationClick();
        if (HandleSecondCaseButton(buttonName))
            return;
        if (HandleReportButton(buttonName))
            return;
        if (buttonName == "Action_start")
            StartCase();
        else if (buttonName == "Action_sound")
            ToggleStationSound();
        else if (buttonName == "Action_restart")
        {
            ResetState();
            ShowIntro();
        }
        else if (buttonName == "Action_finish")
            RenderEnding(decision, false);
        else if (buttonName == "Action_correct")
        {
            AppendChat("Redaktion  ·  Korrektur veröffentlicht. Der erste Beitrag bleibt teilweise sichtbar.");
            RenderEnding("claim", true);
        }
        else if (buttonName == "Action_review")
        {
            endingScreen.SetActive(false);
            gameScreen.SetActive(true);
            tab = "board";
            RenderWorkspace();
        }
        else if (buttonName.StartsWith("Tab_", StringComparison.Ordinal))
        {
            tab = deadlineReached && !published ? "publish" : buttonName.Substring(4);
            notice = deadlineReached && !published ? "Redaktionsschluss: Jetzt ist nur noch der Bericht möglich." : "";
            RenderWorkspace();
        }
        else if (buttonName.StartsWith("Research_", StringComparison.Ordinal))
            Research(buttonName.Substring(9));
        else if (buttonName.StartsWith("Witness_", StringComparison.Ordinal))
            Interview(buttonName.Substring(8));
        else if (buttonName == "Board_previous" || buttonName == "Board_next")
        {
            boardPage += buttonName == "Board_next" ? 1 : -1;
            RenderWorkspace();
        }
        else if (buttonName.StartsWith("Evidence_", StringComparison.Ordinal))
            SelectEvidence(buttonName.Substring(9));
        else if (buttonName == "Video_toggle")
            ToggleVideo();
        else if (buttonName == "Video_restart")
            RestartVideo();
        else if (buttonName == "Video_mark")
            MarkVideoMoment();
        else if (buttonName == "Video_back" || buttonName == "Video_forward")
            SeekVideo(videoTime + (buttonName == "Video_back" ? -1f : 1f));
        else if (buttonName.StartsWith("Video_", StringComparison.Ordinal))
            SelectVideo(buttonName.Substring(6));
        else if (buttonName.StartsWith("Seek_", StringComparison.Ordinal))
            SeekVideo(float.Parse(buttonName.Substring(5)));
        else if (buttonName.StartsWith("Event_", StringComparison.Ordinal))
        {
            selectedEvent = buttonName.Substring(6);
            RenderWorkspace();
        }
        else if (buttonName.StartsWith("Slot_", StringComparison.Ordinal))
            PlaceTimelineEvent(int.Parse(buttonName.Substring(5)));
        else if (buttonName == "Timeline_check")
            CheckTimeline();
        else if (buttonName == "Timeline_reset")
        {
            timeline.Clear();
            timelineChecked = false;
            timelineCorrect = false;
            selectedEvent = null;
            RenderWorkspace();
        }
        else if (buttonName.StartsWith("Publish_", StringComparison.Ordinal))
            Publish(buttonName.Substring(8));
    }

    private void Interview(string id)
    {
        if (published || (id != "ben" && id != "lina" && id != "maya") || !interviewed.Add(id))
            return;
        Unlock("witness-" + id);
        notice = "Aussage aufgenommen. Als Zeugenaussage bleibt sie unabhängig zu prüfen.";
        AppendChat((id == "ben" ? "Ben" : id == "lina" ? "Lina" : "Maya") + "  ·  Die Aussage liegt in der Ermittlungsakte.");
        RenderWorkspace();
    }

    private void Research(string id)
    {
        if (!Array.Exists(ResearchIds, item => item == id) || researched.Contains(id) || actions <= 0 || published || deadlineReached)
            return;

        researched.Add(id);
        actions--;
        if (id == "archive")
        {
            Unlock("archive");
            AppendChat("Noah  ·  Das Archiv hat eine längere Aufnahme gefunden. Der Clip beginnt deutlich vor dem Ausschnitt.");
            notice = "Archivaufnahme freigeschaltet.";
        }
        else if (id == "staff")
        {
            Unlock("memo");
            Unlock("handover");
            AppendChat("Maya  ·  Es gibt eine dokumentierte Übergabe im Sekretariat.");
            notice = "Mayas Nachricht und das Übergabeprotokoll liegen vor.";
        }
        else if (id == "tally")
        {
            Unlock("tally");
            AppendChat("Ben  ·  Die bestätigte Zwischensumme liegt bei 764 Euro. Die Zahl im Post ist nicht belegt.");
            notice = "Kassenliste gesichert: 764 Euro.";
        }
        else
        {
            Unlock("audio");
            Unlock("source");
            AppendChat("Noah  ·  Die dramatische Tonspur wurde beim Repost hinzugefügt.");
            notice = "Tonspur und Ursprung des Reposts geprüft.";
        }
        SpendMinutes(12);
        RefreshShell();
        RenderWorkspace();
    }

    private void Unlock(string id)
    {
        if (!evidence.Contains(id))
        {
            evidence.Add(id);
            if (id == "memo" || id == "handover")
            {
                timeline.Clear();
                selectedEvent = null;
                timelineChecked = false;
                timelineCorrect = false;
            }
        }
    }

    private void SelectEvidence(string id)
    {
        if (selectedEvidence == null)
        {
            selectedEvidence = id;
            RenderWorkspace();
            return;
        }
        if (selectedEvidence == id)
        {
            selectedEvidence = null;
            RenderWorkspace();
            return;
        }

        string first = selectedEvidence;
        string second = id;
        string key = PairKey(first, second);
        string explanation = ExplainConnection(first, second);
        selectedEvidence = null;
        if (explanation == null)
        {
            notice = "Diese Kombination reicht nicht für eine belastbare Schlussfolgerung.";
            SpendMinutes(5);
        }
        else if (!connections.Contains(key))
        {
            connections.Add(key);
            connectionDescriptions.Add(key, explanation);
            notice = explanation;
        }
        else
        {
            notice = "Diese Verbindung ist bereits in der Akte.";
        }
        RefreshShell();
        RenderWorkspace();
    }

    private string ExplainConnection(string first, string second)
    {
        string key = PairKey(first, second);
        if (key == PairKey("viral", "memo"))
            return "Das sichtbare Herausnehmen passt zu einer Anweisung – der kurze Clip zeigt nicht den Anlass.";
        if (key == PairKey("archive", "handover"))
            return "Der längere Ablauf und die dokumentierte Übergabe widersprechen der Diebstahlsbehauptung.";
        if (key == PairKey("tally", "source"))
            return "Die genannte Summe stammt nicht aus einem geprüften Kassenstand.";
        if (key == PairKey("audio", "source"))
            return "Die hinzugefügte Tonspur stammt aus dem Repost, nicht aus der Originalaufnahme.";
        if (key == PairKey("viral", "handover"))
            return "Das Video endet vor der dokumentierten Übergabe; es belegt nicht, was danach geschah.";
        if (key == PairKey("memo", "handover"))
            return "Anweisung und Übergabeprotokoll sind zwei voneinander getrennte Hinweise auf denselben Ablauf.";
        if (key == PairKey("gesture", "memo"))
            return "Die Notiz liefert einen möglichen Kontext zur Geste, der unabhängig geprüft werden muss.";
        if (key == PairKey("gesture", "viral"))
            return "Die andere Person wurde durch die Auswahl des sechssekündigen Ausschnitts weggelassen.";
        if (key == PairKey("exit-observation", "handover"))
            return "Erst das Übergabeprotokoll dokumentiert, was nach dem Ende der Aufnahme geschah.";
        if (key == PairKey("take-observation", "memo"))
            return "Das Herausnehmen passt zeitlich zur Anweisung; aus dem Clip allein ist keine Absicht abzuleiten.";
        if (key == PairKey("audio-observation", "audio"))
            return "Der Repost benutzt eine zusätzliche Tonspur, die im geprüften Original nicht vorhanden ist.";
        if (key == PairKey("witness-lina", "memo"))
            return "Linas Darstellung passt zu Mayas Nachricht. Ein Übergabeprotokoll kann den weiteren Weg zusätzlich prüfen.";
        if (key == PairKey("witness-maya", "memo"))
            return "Mayas Erinnerung an das Schloss passt zur Nachricht aus dem Sekretariat; sie belegt weder Inhalt noch Betrag.";
        if (key == PairKey("witness-ben", "viral"))
            return "Ben und der Ausschnitt beschreiben die Entnahme. Beide zeigen nicht, was danach geschah.";
        return null;
    }

    private string PairKey(string first, string second)
    {
        return string.CompareOrdinal(first, second) < 0 ? first + "|" + second : second + "|" + first;
    }

    private List<int> AvailableEvents()
    {
        List<int> available = new List<int>();
        if (evidence.Contains("memo"))
            available.Add(0);
        available.Add(1);
        if (evidence.Contains("handover"))
            available.Add(2);
        available.Add(3);
        return available;
    }

    private void PlaceTimelineEvent(int slot)
    {
        if (selectedEvent == null)
        {
            notice = "Wähle zuerst eine Ereigniskarte.";
            RefreshShell();
            return;
        }

        int oldSlot = -1;
        foreach (KeyValuePair<int, string> pair in timeline)
            if (pair.Value == selectedEvent)
                oldSlot = pair.Key;
        string displaced = timeline.ContainsKey(slot) ? timeline[slot] : null;
        if (oldSlot >= 0)
            timeline.Remove(oldSlot);
        if (displaced != null && oldSlot >= 0)
            timeline[oldSlot] = displaced;
        timeline[slot] = selectedEvent;
        selectedEvent = null;
        timelineChecked = false;
        timelineCorrect = false;
        notice = "";
        RenderWorkspace();
    }

    private void CheckTimeline()
    {
        List<int> available = AvailableEvents();
        if (available.Count < 3 || timeline.Count < available.Count)
        {
            timelineChecked = true;
            timelineCorrect = false;
            notice = available.Count < 3 ? "Finde zuerst weitere Ereignisse." : "Ordne zuerst alle Ereignisse zu.";
            RenderWorkspace();
            return;
        }
        timelineCorrect = timeline.Count == available.Count;
        for (int i = 0; i < available.Count && timelineCorrect; i++)
            timelineCorrect = timeline.ContainsKey(i) && timeline[i] == EventIds[available[i]];
        timelineChecked = true;
        notice = timelineCorrect ? "Die Ereigniskette ist stimmig." : "Die Reihenfolge passt noch nicht.";
        if (!timelineCorrect)
            SpendMinutes(5);
        RenderWorkspace();
    }

    private bool CanPublishEvidence()
    {
        bool fullEvidence = evidence.Contains("archive") && evidence.Contains("memo") && evidence.Contains("handover");
        bool linked = connections.Contains(PairKey("archive", "handover"))
            || connections.Contains(PairKey("viral", "memo")) && connections.Contains(PairKey("memo", "handover"));
        return fullEvidence && (linked || timelineCorrect);
    }

    private void Publish(string type)
    {
        decision = type;
        published = true;
        if (type == "claim")
        {
            AppendChat("Ben  ·  Der Post wird geteilt. Aber niemand kann mir sagen, woher die 800 Euro kommen.");
            AppendChat("Lina  ·  Der Betrag stimmt nicht. Bitte korrigiert das.");
        }
        else if (type == "cautious")
        {
            AppendChat("Maya  ·  Danke, dass ihr offene Fragen nicht als Fakten darstellt.");
            AppendChat("Ben  ·  Einige wollen eine eindeutige Antwort. Wenigstens behaupten wir nichts Ungeprüftes.");
        }
        else if (type == "evidence")
        {
            AppendChat("Maya  ·  Die Quellen sind im Beitrag verlinkt. Einige Leute korrigieren ihren ursprünglichen Post.");
            AppendChat("Noah  ·  Der ursprüngliche Post ist noch da. Die Korrektur erreicht nicht automatisch alle.");
        }
        else if (type == "rushed")
        {
            AppendChat("Ben  ·  Wir waren schnell, aber der Bericht erklärt den Kontext nicht.");
            AppendChat("Lina  ·  Der kurze Bericht beantwortet die Vorwürfe nicht.");
        }
        else
        {
            AppendChat("Noah  ·  Der CampusWatch-Post bleibt erstmal die einzige Version, die viele sehen.");
            AppendChat("Ben  ·  Das Gerücht bleibt stehen, solange niemand den Kontext kennt.");
        }
        notice = "";
        tab = "publish";
        RenderWorkspace();
    }

    private string ReactionText()
    {
        if (decision == "claim")
            return "00:01  ·  NEUER POST\nDie reißerische Schlagzeile wird direkt weitergeleitet.\n\n00:02  ·  WIDERSPRUCH\nLina weist auf den unbelegten Betrag hin.\n\n00:03  ·  KLARSTELLUNG\nManche haben den ersten Post bereits gespeichert.";
        if (decision == "evidence")
            return "00:01  ·  NEUER POST\nEure Redaktion trennt sichtbar Beobachtung und Schlussfolgerung.\n\n00:02  ·  ERSTE KORREKTUR\nEinige Mitschüler teilen die Quellen.\n\n00:03  ·  VERBLEIBENDES RISIKO\nScreenshots des alten Reposts kursieren weiterhin.";
        if (decision == "rushed")
            return "00:01  ·  NEUER POST\nDer Bericht erscheint, sagt aber kaum mehr als der Clip.\n\n00:02  ·  RÜCKFRAGE\nWarum nahm Lina den Umschlag?\n\n00:03  ·  OFFENE FRAGEN\nDer Kontext bleibt ungeklärt.";
        if (decision == "delay")
            return "00:01  ·  KEINE MELDUNG\nEure Redaktion wartet auf verlässlichere Quellen.\n\n00:02  ·  TREND\nDer unbelegte Originalpost verbreitet sich weiter.\n\n00:03  ·  NEUE CHANCE\nDie Redaktion könnte die ungeklärte Quellenlage benennen.";
        return "00:01  ·  NEUER POST\nDie Redaktion sagt, was im Clip zu sehen ist – und was nicht.\n\n00:02  ·  REAKTIONEN\nEinige fordern weiter eine eindeutige Antwort.\n\n00:03  ·  RISIKO\nDer ursprüngliche Repost bleibt im Umlauf.";
    }

    private void AppendChat(string message)
    {
        chat.Add(message);
        while (chat.Count > 5)
            chat.RemoveAt(0);
    }

    private void SelectVideo(string version)
    {
        if (version != "viral" && version != "extended" && version != "full" && version != "repost")
            return;
        if (version == "extended" || version == "full")
            if (!evidence.Contains("archive"))
                return;
        if (version == "repost" && !evidence.Contains("audio"))
            return;

        selectedVideo = version;
        videoTime = 0f;
        pendingSeek = -1f;
        playAfterPrepare = false;
        PrepareVideo();
        RenderWorkspace();
    }

    private void ConfigureVideo()
    {
        if (videoPlayer == null)
        {
            Debug.LogError("UNCUT: VideoPlayer fehlt.");
            return;
        }
        videoAudio = GetComponent<AudioSource>();
        if (videoAudio == null)
            videoAudio = gameObject.AddComponent<AudioSource>();
        videoAudio.playOnAwake = false;
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.prepareCompleted -= OnVideoPrepared;
        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.seekCompleted -= OnVideoSeekCompleted;
        videoPlayer.seekCompleted += OnVideoSeekCompleted;
        videoPlayer.errorReceived -= OnVideoError;
        videoPlayer.errorReceived += OnVideoError;
        videoPlayer.loopPointReached -= OnVideoEnded;
        videoPlayer.loopPointReached += OnVideoEnded;
    }

    private void PrepareVideo()
    {
        if (videoPlayer == null)
        {
            notice = "Videoanalyse nicht verfügbar: VideoPlayer fehlt.";
            Debug.LogError("UNCUT: VideoPlayer fehlt.");
            RefreshShell();
            return;
        }
        VideoClip clip = Resources.Load<VideoClip>("Uncut/" + VideoResourceName(selectedVideo));
        if (clip == null)
        {
            videoPreparing = false;
            playAfterPrepare = false;
            notice = "Die Videodatei konnte nicht geladen werden: " + selectedVideo;
            Debug.LogError("UNCUT: Videodatei fehlt: " + VideoResourceName(selectedVideo));
            RefreshShell();
            return;
        }

        if (videoTexture == null)
        {
            videoTexture = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
            videoTexture.Create();
        }
        videoPlayer.Stop();
        videoSeeking = false;
        videoPreparing = true;
        videoPlayer.targetTexture = videoTexture;
        videoPlayer.clip = clip;
        videoPlayer.audioOutputMode = clip.audioTrackCount > 0 ? VideoAudioOutputMode.AudioSource : VideoAudioOutputMode.None;
        if (clip.audioTrackCount > 0)
        {
            videoPlayer.controlledAudioTrackCount = 1;
            videoPlayer.EnableAudioTrack(0, true);
            videoPlayer.SetTargetAudioSource(0, videoAudio);
        }
        videoPlayer.Prepare();
        if (videoDisplay != null)
            videoDisplay.texture = poster;
    }

    private void OnVideoPrepared(VideoPlayer source)
    {
        if (source != videoPlayer)
            return;
        videoPreparing = false;
        notice = "";
        RefreshShell();
        if (pendingSeek >= 0f)
        {
            float target = pendingSeek;
            pendingSeek = -1f;
            if (target > 0.05f)
            {
                BeginSeek(target);
                return;
            }
            videoTime = 0f;
        }
        if (playAfterPrepare)
        {
            source.Play();
            playAfterPrepare = false;
            if (videoDisplay != null)
                videoDisplay.texture = videoTexture;
            SetButtonLabel("Video_toggle", "Pause");
        }
    }

    private void OnVideoSeekCompleted(VideoPlayer source)
    {
        if (source != videoPlayer)
            return;
        videoSeeking = false;
        videoTime = (float)source.time;
        if (pendingSeek >= 0f)
        {
            float target = pendingSeek;
            pendingSeek = -1f;
            BeginSeek(target);
            return;
        }
        if (videoDisplay != null)
            videoDisplay.texture = videoTexture;
        if (playAfterPrepare && tab == "video")
        {
            playAfterPrepare = false;
            source.Play();
            SetButtonLabel("Video_toggle", "Pause");
        }
        notice = "Zeitpunkt bereit. Du kannst den Moment sichern.";
        RefreshShell();
    }

    private void OnVideoError(VideoPlayer source, string message)
    {
        videoPreparing = false;
        videoSeeking = false;
        playAfterPrepare = false;
        notice = "Video konnte nicht abgespielt werden. Prüfe die Datei und den Codec.";
        Debug.LogError("UNCUT Videoanalyse: " + message);
        if (videoDisplay != null)
            videoDisplay.texture = poster;
        RefreshShell();
    }

    private void OnVideoEnded(VideoPlayer source)
    {
        SetButtonLabel("Video_toggle", "▶  Wiedergabe");
        notice = "Clip beendet. Wiedergabe starten oder Zeitpunkt wählen.";
        RefreshShell();
    }

    private void ToggleVideo()
    {
        if (videoPlayer == null)
            return;
        if (videoPlayer.isPlaying)
        {
            videoPlayer.Pause();
            SetButtonLabel("Video_toggle", "▶  Wiedergabe");
        }
        else if (videoPreparing || videoSeeking)
        {
            playAfterPrepare = !playAfterPrepare;
            notice = playAfterPrepare ? "Wiedergabe startet nach dem Laden." : "Wiedergabe bleibt pausiert.";
            RefreshShell();
        }
        else if (videoPlayer.isPrepared)
        {
            if (videoPlayer.time >= videoPlayer.length - 0.1)
            {
                playAfterPrepare = true;
                BeginSeek(0f);
                return;
            }
            videoPlayer.Play();
            if (videoDisplay != null && videoTexture != null)
                videoDisplay.texture = videoTexture;
            SetButtonLabel("Video_toggle", "Pause");
        }
        else
        {
            pendingSeek = videoTime;
            playAfterPrepare = true;
            PrepareVideo();
            notice = "Video wird geladen …";
            RefreshShell();
        }
    }

    private void RestartVideo()
    {
        videoTime = 0f;
        playAfterPrepare = false;
        if (videoPlayer != null && videoPlayer.isPrepared)
            SeekVideo(0f);
        else
        {
            pendingSeek = 0f;
            PrepareVideo();
        }
        if (videoStatus != null)
            videoStatus.text = "00:00  /  " + VideoDuration(selectedVideo);
    }

    private void SeekVideo(float time)
    {
        if (videoPlayer == null)
            return;
        float max = selectedVideo == "full" ? 17.9f : selectedVideo == "extended" ? 11.9f : 5.9f;
        time = Mathf.Clamp(time, 0f, max);
        if (videoPlayer.isPlaying)
        {
            videoPlayer.Pause();
            SetButtonLabel("Video_toggle", "▶  Wiedergabe");
        }
        playAfterPrepare = false;
        videoTime = time;
        if (videoSeeking || videoPreparing)
            pendingSeek = time;
        else if (videoPlayer.isPrepared)
            BeginSeek(time);
        else
        {
            pendingSeek = time;
            PrepareVideo();
        }
        if (videoStatus != null)
            videoStatus.text = FormatTime(time) + "  /  " + VideoDuration(selectedVideo);
    }

    private void BeginSeek(float time)
    {
        if (videoPlayer.length <= 0.1)
        {
            OnVideoError(videoPlayer, "Die Videodauer ist ungültig.");
            return;
        }
        if (Math.Abs(videoPlayer.time - time) < 0.01)
        {
            videoTime = time;
            if (playAfterPrepare)
            {
                playAfterPrepare = false;
                videoPlayer.Play();
                if (videoDisplay != null)
                    videoDisplay.texture = videoTexture;
                SetButtonLabel("Video_toggle", "Pause");
            }
            else
            {
                notice = "Zeitpunkt bereit. Du kannst den Moment sichern.";
                RefreshShell();
            }
            return;
        }
        videoSeeking = true;
        videoPlayer.time = Mathf.Clamp(time, 0f, Mathf.Max(0f, (float)videoPlayer.length - 0.1f));
        notice = "Zeitpunkt wird geladen …";
        RefreshShell();
    }

    private void SetButtonLabel(string buttonName, string label)
    {
        GameObject buttonObject = FindButton(canvas.transform, buttonName);
        if (buttonObject == null)
            return;
        Text buttonLabel = buttonObject.GetComponentInChildren<Text>();
        if (buttonLabel != null)
            buttonLabel.text = label;
    }

    private void MarkVideoMoment()
    {
        if (videoPlayer == null || !videoPlayer.isPrepared || videoSeeking || videoPreparing)
        {
            notice = "Bitte lade zuerst einen Zeitpunkt im Video.";
            RefreshShell();
            return;
        }
        if (videoPlayer != null && videoPlayer.isPrepared)
            videoTime = (float)videoPlayer.time;

        string clue = null;
        if ((selectedVideo == "full" && videoTime < 4f) || (selectedVideo == "extended" && videoTime < 2f))
            clue = "gesture";
        else if ((selectedVideo == "viral" && videoTime >= 1f && videoTime < 5.9f)
            || (selectedVideo == "full" && videoTime >= 7f && videoTime < 11f)
            || (selectedVideo == "extended" && videoTime >= 4f && videoTime < 8f))
            clue = "take-observation";
        else if ((selectedVideo == "full" && videoTime >= 11f && videoTime < 17f)
            || (selectedVideo == "extended" && videoTime >= 8f && videoTime < 11f))
            clue = "exit-observation";
        else if (selectedVideo == "repost" && videoTime >= 1f)
            clue = "audio-observation";

        if (clue == null)
        {
            notice = "An diesem Zeitpunkt ist noch keine neue Beobachtung gesichert.";
            SpendMinutes(2);
        }
        else if (evidence.Contains(clue))
            notice = "Diese Beobachtung ist bereits in der Akte.";
        else
        {
            Unlock(clue);
            notice = "Beobachtung gesichert: " + EvidenceCards[clue].title;
            if (videoPlayer.isPlaying)
                videoPlayer.Pause();
        }
        RefreshShell();
        RenderWorkspace();
    }

    private string VideoResourceName(string version)
    {
        if (version == "extended") return "extended_clip_unity";
        if (version == "full") return "original_full_unity";
        if (version == "repost") return "audio_repost_unity";
        return "viral_clip_unity";
    }

    private int VideoClueCount()
    {
        int count = 0;
        if (evidence.Contains("take-observation")) count++;
        if (evidence.Contains("gesture")) count++;
        if (evidence.Contains("exit-observation")) count++;
        if (evidence.Contains("audio-observation")) count++;
        return count;
    }

    private string VideoLabel(string version)
    {
        if (version == "extended") return "VERLÄNGERTER AUSSCHNITT  ·  12 s";
        if (version == "full") return "ORIGINAL · ARCHIV  ·  18 s";
        if (version == "repost") return "REPOST MIT NACHTRÄGLICHEM TON  ·  6 s";
        return "VIRALER REPOST  ·  6 s";
    }

    private string VideoDuration(string version)
    {
        if (version == "extended") return "00:12";
        if (version == "full") return "00:18";
        return "00:06";
    }

    private string FormatTime(float seconds)
    {
        int value = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return "00:" + value.ToString("00");
    }

    private string EventLabel(string id)
    {
        for (int i = 0; i < EventIds.Length; i++)
            if (EventIds[i] == id)
                return EventLabels[i];
        return "Ereignis";
    }

    private RectTransform MakePanel(Transform parent, string name, float x, float y, float width, float height, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        SetTopLeft(panel.GetComponent<RectTransform>(), x, y, width, height);
        Image image = panel.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return panel.GetComponent<RectTransform>();
    }

    private RectTransform MakePanel(Transform parent, string name, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = panel.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private RectTransform MakeRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }

    private void SetTopLeft(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private Text AddTextAt(Transform parent, string name, string value, float x, float y, float width, float height, int size, Color color, FontStyle style = FontStyle.Normal, TextAnchor alignment = TextAnchor.UpperLeft)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(Text));
        child.transform.SetParent(parent, false);
        SetTopLeft(child.GetComponent<RectTransform>(), x, y, width, height);
        Text text = child.GetComponent<Text>();
        text.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.lineSpacing = 1.08f;
        text.supportRichText = true;
        text.raycastTarget = false;
        return text;
    }

    private Button MakeButton(Transform parent, string name, string label, float x, float y, float width, float height, Color background, Color foreground, int fontSize, TextAnchor alignment)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        SetTopLeft(buttonObject.GetComponent<RectTransform>(), x, y, width, height);
        Image image = buttonObject.GetComponent<Image>();
        image.color = background;
        image.raycastTarget = true;
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Hex("#35423e");
        colors.pressedColor = Hex("#56766c");
        colors.selectedColor = Hex("#35423e");
        colors.disabledColor = Hex("#202827");
        button.colors = colors;

        Text text = AddTextAt(buttonObject.transform, "Label", label, 0f, 0f, width, height, fontSize, foreground, FontStyle.Normal, alignment);
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16f, 5f);
        textRect.offsetMax = new Vector2(-16f, -5f);
        return button;
    }

    private Color Hex(string value)
    {
        switch (value)
        {
            case "#101416": value = "#182430"; break;
            case "#111719": value = "#263746"; break;
            case "#141a1c": value = "#263543"; break;
            case "#151c1e": value = "#2c3c49"; break;
            case "#182120": value = "#30424e"; break;
            case "#1b2324": value = "#344754"; break;
            case "#202827": value = "#405360"; break;
            case "#263c34": value = "#3e5b61"; break;
            case "#8fcdbd": value = "#a9d8d7"; break;
            case "#899791": value = "#b4c3c9"; break;
            case "#a9b5b1": value = "#c0cdd0"; break;
            case "#78847f": value = "#aab9bf"; break;
        }
        Color color;
        return ColorUtility.TryParseHtmlString(value, out color) ? color : Color.magenta;
    }

    private void OnDestroy()
    {
        DestroyStationSound();
        if (videoTexture != null)
        {
            videoTexture.Release();
            Destroy(videoTexture);
        }
    }

    private sealed class EvidenceCard
    {
        public readonly string title;
        public readonly string type;
        public readonly string description;
        public readonly string icon;

        public EvidenceCard(string title, string type, string description, string icon)
        {
            this.title = title;
            this.type = type;
            this.description = description;
            this.icon = icon;
        }
    }
}
