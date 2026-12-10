using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Video;

public sealed partial class UncutLab : MonoBehaviour
{
    [SerializeField] private GameObject legacyApplication;
    [SerializeField] private Camera labCamera;
    [SerializeField] private Canvas canvas;
    [SerializeField] private Transform room;
    private RectTransform overlay;
    private Text objective;
    private Text status;
    private Text timer;
    private Text videoPlayLabel;
    private RawImage screen;
    private Slider scrubber;
    private VideoPlayer player;
    private AudioSource sound;
    private AudioClip ring;
    private AudioClip tick;
    private AudioClip ambience;
    private RenderTexture videoTexture;
    private Texture poster;
    private Font font;
    private Sprite roundedSprite;
    private readonly Dictionary<string, UnityEngine.UI.Button> stationButtons = new Dictionary<string, UnityEngine.UI.Button>();
    private readonly Dictionary<string, RectTransform> stationHints = new Dictionary<string, RectTransform>();
    private readonly Dictionary<string, Collider> stationColliders = new Dictionary<string, Collider>();
    private int stage;
    private bool seeking;
    private string openPanel;
    private bool muted;
    private float nextRing;
    private Vector3 cameraStart;
    private Quaternion rotationStart;
    private Vector3 cameraTarget;
    private Quaternion rotationTarget;
    [SerializeField] private GameObject boardEvidence;
    [SerializeField] private UncutSmartphone smartphoneTemplate;
    private bool videoEvidence;
    private bool messageReviewed;
    private bool callsReviewed;
    private Camera previousCamera;
    private AudioListener previousListener;
    private Text panelStatus;
    private Text notification;
    private CanvasGroup notificationGroup;
    private Coroutine notificationRoutine;
    private Coroutine overlayFade;
    private float cameraStartFov;
    private float cameraTargetFov;

    public void BuildLab(GameObject previous)
    {
        legacyApplication = previous;
        room = new GameObject("Kriminallabor - Raum").transform;
        room.SetParent(transform, false);
        Material wall = Mat("Wand", "#35444b");
        Material floor = Mat("Boden", "#28343a");
        Material metal = Mat("Metall", "#364d55");
        Material dark = Mat("Dunkles Gehaeuse", "#172830");
        Material wood = Mat("Arbeitstisch", "#655b4e");
        Material paper = Mat("Aktenpapier", "#d9d3b9");
        Material amber = Mat("Warnlicht", "#d8a56a");
        Material cyan = Mat("Monitor", "#6db3b7");
        Material glass = Mat("Labor", "#a9c5bc");
        Box("Boden", new Vector3(0, -0.15f, 0), new Vector3(14, 0.3f, 12), floor);
        Box("Rueckwand", new Vector3(0, 3.2f, 5), new Vector3(14, 6.4f, 0.3f), wall);
        Box("Wand links", new Vector3(-7, 3.2f, 0), new Vector3(0.3f, 6.4f, 10), wall);
        Box("Wand rechts", new Vector3(7, 3.2f, 0), new Vector3(0.3f, 6.4f, 10), wall);
        for (int i = -3; i <= 3; i++)
            Box("Wandfuge " + i, new Vector3(i * 2f, 3.2f, 4.82f), new Vector3(0.035f, 6.3f, 0.04f), metal);
        Box("Schreibtisch", new Vector3(0, 1.05f, 0.5f), new Vector3(7.7f, 0.22f, 2.8f), wood);
        Box("Tisch links", new Vector3(-3.3f, 0.48f, 0.5f), new Vector3(0.25f, 1.05f, 2.3f), metal);
        Box("Tisch rechts", new Vector3(3.3f, 0.48f, 0.5f), new Vector3(0.25f, 1.05f, 2.3f), metal);
        Box("Computerfuss", new Vector3(-1.6f, 1.32f, 1), new Vector3(1.05f, 0.08f, 0.7f), metal);
        Box("Computerstand", new Vector3(-1.6f, 1.65f, 1.15f), new Vector3(0.18f, 0.65f, 0.18f), metal);
        Station("Computer", "computer", new Vector3(-1.6f, 2.15f, 1.05f), new Vector3(2.5f, 1.5f, 0.20f), dark);
        Box("Monitorbild", new Vector3(-1.6f, 2.15f, 0.93f), new Vector3(2.25f, 1.24f, 0.04f), cyan);
        Box("Monitor Kopfzeile", new Vector3(-1.6f, 2.6f, 0.895f), new Vector3(2.13f, 0.12f, 0.03f), dark);
        Box("Monitor Zeitlinie", new Vector3(-1.6f, 1.72f, 0.895f), new Vector3(2f, 0.06f, 0.03f), dark);
        Box("Tastatur", new Vector3(-1.6f, 1.19f, -0.12f), new Vector3(1.6f, 0.08f, 0.45f), dark);
        Station("Telefon", "phone", new Vector3(1.55f, 1.25f, 0.35f), new Vector3(0.95f, 0.23f, 0.65f), dark);
        Box("Telefonhoerer", new Vector3(1.55f, 1.43f, 0.4f), new Vector3(0.85f, 0.15f, 0.23f), metal);
        Station("Smartphone", "mobile", new Vector3(2.75f, 1.2f, -0.15f), new Vector3(0.48f, 0.10f, 0.85f), dark);
        Box("Smartphone Display", new Vector3(2.75f, 1.265f, -0.15f), new Vector3(0.38f, 0.03f, 0.7f), cyan);
        Station("Ermittlungswand", "board", new Vector3(2.65f, 3.05f, 4.65f), new Vector3(4.4f, 2.6f, 0.22f), wood);
        Box("Wandkarte 01", new Vector3(1.5f, 3.35f, 4.49f), new Vector3(0.95f, 0.8f, 0.04f), paper);
        Box("Wandkarte 02", new Vector3(3.2f, 2.6f, 4.49f), new Vector3(1.05f, 0.8f, 0.04f), paper);
        Box("Wandkarte 03", new Vector3(4.1f, 3.45f, 4.49f), new Vector3(0.75f, 0.65f, 0.04f), paper);
        boardEvidence = Box("Gesicherte Spur an der Wand", new Vector3(2.35f, 2.55f, 4.46f), new Vector3(0.65f, 0.62f, 0.05f), cyan);
        boardEvidence.SetActive(false);
        Station("Laborstation", "lab", new Vector3(-4.65f, 1.1f, 2.75f), new Vector3(2.7f, 0.3f, 1.6f), metal);
        Box("Labor Schrank", new Vector3(-4.65f, 0.5f, 2.75f), new Vector3(2.3f, 1f, 1.3f), dark);
        Box("Leuchttisch", new Vector3(-4.65f, 1.28f, 2.55f), new Vector3(1.4f, 0.08f, 0.9f), glass);
        Box("Dokument auf Leuchttisch", new Vector3(-4.65f, 1.34f, 2.55f), new Vector3(0.7f, 0.04f, 0.55f), paper);
        Box("Aktenstapel", new Vector3(0.15f, 1.22f, 0.7f), new Vector3(1.1f, 0.16f, 0.8f), paper);
        Box("Deckenleuchte links", new Vector3(-3.6f, 6f, 2f), new Vector3(2.5f, 0.08f, 0.3f), amber);
        Box("Deckenleuchte rechts", new Vector3(3.6f, 6f, 2f), new Vector3(2.5f, 0.08f, 0.3f), amber);
        MakeLight("Arbeitslicht links", new Vector3(-3, 5.4f, 0), new Color(0.71f, 0.87f, 1f), 150f, 12f);
        MakeLight("Arbeitslicht rechts", new Vector3(3, 5.3f, 1), new Color(1f, 0.75f, 0.48f), 130f, 11f);
        GameObject cameraObject = new GameObject("Labor Kamera", typeof(Camera), typeof(AudioListener));
        cameraObject.transform.SetParent(transform, false);
        labCamera = cameraObject.GetComponent<Camera>();
        labCamera.transform.position = new Vector3(0, 5.1f, -9.5f);
        labCamera.transform.LookAt(new Vector3(0, 1.8f, 1.5f));
        labCamera.fieldOfView = 48f;
        labCamera.clearFlags = CameraClearFlags.SolidColor;
        labCamera.backgroundColor = new Color(0.09f, 0.13f, 0.16f);
        BuildCanvas();
    }

    private Material Mat(string name, string color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        material.name = name;
        Color c;
        if (!ColorUtility.TryParseHtmlString(color, out c))
            throw new ArgumentException("Ungueltige Laborfarbe " + color);
        material.color = c;
        return material;
    }

    private GameObject Box(string name, Vector3 position, Vector3 size, Material material)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = name;
        item.transform.SetParent(room, false);
        item.transform.localPosition = position;
        item.transform.localScale = size;
        item.GetComponent<Renderer>().sharedMaterial = material;
        return item;
    }

    private void Station(string name, string id, Vector3 position, Vector3 size, Material material)
    {
        Box(name, position, size, material).AddComponent<UncutLabStation>().stationId = id;
    }

    private void MakeLight(string name, Vector3 pos, Color color, float intensity, float range)
    {
        GameObject obj = new GameObject(name, typeof(Light));
        obj.transform.SetParent(room, false);
        obj.transform.localPosition = pos;
        Light light = obj.GetComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
    }

    private void BuildCanvas()
    {
        GameObject obj = new GameObject("Labor HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        obj.transform.SetParent(transform, false);
        canvas = obj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = obj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        GameObject events = new GameObject("Labor EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        events.transform.SetParent(transform, false);
        events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private void Start()
    {
        font = Resources.Load<Font>("Uncut/Fonts/IBMPlexSans-Regular");
        if (font == null)
        {
            Debug.LogError("UNCUT: IBM-Plex-Schrift fehlt; Standardschrift wird verwendet.");
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        roundedSprite = Resources.Load<Sprite>("Uncut/Icons/Polish/rounded");
        if (roundedSprite == null) Debug.LogError("UNCUT: Abgerundetes UI-Sprite fehlt.");
        poster = Resources.Load<Texture2D>("Uncut/video-poster");
        cameraStart = labCamera.transform.position;
        rotationStart = labCamera.transform.rotation;
        cameraTarget = cameraStart;
        rotationTarget = rotationStart;
        cameraStartFov = labCamera.fieldOfView;
        cameraTargetFov = cameraStartFov;
        canvas.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        previousCamera = Camera.main;
        if (previousCamera != null && previousCamera != labCamera)
        {
            previousListener = previousCamera.GetComponent<AudioListener>();
            previousCamera.enabled = false;
            if (previousListener != null) previousListener.enabled = false;
        }
        sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        GenerateAudio();
        sound.clip = ambience;
        sound.loop = true;
        sound.volume = 0.045f;
        sound.Play();
        player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.prepareCompleted += OnPrepared;
        player.seekCompleted += OnSeekCompleted;
        player.errorReceived += OnVideoError;
        player.loopPointReached += OnVideoEnd;
        videoTexture = new RenderTexture(1280, 720, 0);
        videoTexture.Create();
        player.targetTexture = videoTexture;
        BuildHUD();
        SetStage(0);
    }

    private void GenerateAudio()
    {
        const int rate = 22050;
        ambience = AudioClip.Create("Laborraum Ambience", rate * 2, 1, rate, false);
        float[] hum = new float[rate * 2];
        for (int i = 0; i < hum.Length; i++)
            hum[i] = (float)(0.12 * Math.Sin(2 * Math.PI * 55 * i / rate) + 0.04 * Math.Sin(2 * Math.PI * 82.5 * i / rate));
        ambience.SetData(hum, 0);
        ring = AudioClip.Create("Telefonklingeln", rate, 1, rate, false);
        float[] samples = new float[rate];
        for (int i = 0; i < samples.Length; i++)
        {
            double t = (double)i / rate;
            double envelope = t < 0.35 || (t > 0.5 && t < 0.85) ? 1 : 0;
            samples[i] = (float)(envelope * 0.18 * (Math.Sin(2 * Math.PI * 440 * t) + Math.Sin(2 * Math.PI * 480 * t)));
        }
        ring.SetData(samples, 0);
        tick = AudioClip.Create("Aktenmeldung", rate / 4, 1, rate, false);
        float[] tone = new float[rate / 4];
        for (int i = 0; i < tone.Length; i++)
            tone[i] = (float)(0.15 * Math.Sin(2 * Math.PI * 660 * i / rate) * Math.Exp(-5.0 * i / tone.Length));
        tick.SetData(tone, 0);
    }

    private void Update()
    {
        float cameraBlend = 1f - Mathf.Exp(-4.5f * Time.unscaledDeltaTime);
        labCamera.transform.position = Vector3.Lerp(labCamera.transform.position, cameraTarget, cameraBlend);
        labCamera.transform.rotation = Quaternion.Slerp(labCamera.transform.rotation, rotationTarget, cameraBlend);
        labCamera.fieldOfView = Mathf.Lerp(labCamera.fieldOfView, cameraTargetFov, cameraBlend);
        UpdateStationHints();
        if ((stage == 0 || stage == 5) && Time.unscaledTime >= nextRing)
        {
            if (!muted) sound.PlayOneShot(ring, 0.8f);
            nextRing = Time.unscaledTime + 4f;
        }
        if (player.isPrepared && !seeking && openPanel == "computer")
        {
            if (timer != null) timer.text = Format(player.time) + " / 00:06";
            if (scrubber != null) scrubber.SetValueWithoutNotify((float)player.time);
        }
        if (videoPlayLabel != null)
            videoPlayLabel.text = player.isPlaying ? "PAUSE" : "WIEDERGABE";
        if (openPanel != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }
        if (openPanel != null || Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame
            || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            return;
        Ray ray = labCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit[] hits = Physics.RaycastAll(ray, 100f);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            UncutLabStation station = hit.collider.GetComponent<UncutLabStation>();
            if (station != null)
            {
                Open(station.stationId);
                break;
            }
        }
    }

    private void BuildHUD()
    {
        RectTransform header = Panel(canvas.transform, "Header", 0, 0, 1920, 84, C("#0b1821", 0.94f));
        Panel(header, "Signallinie", 0, 80, 1920, 4, C("#c36a52"));
        Label(header, "Marke", "UN//CUT", 36, 12, 280, 50, 30, C("#f4f1e9"), true);
        Label(header, "Rubrik", " /  INVESTIGATION UNIT", 260, 25, 420, 35, 14, C("#91b5b4"), true);
        Label(header, "Fall", "01   /   DER FEHLENDE KONTEXT", 780, 25, 550, 35, 15, C("#e6bc8e"), true);
        Button(header, "Ton", muted ? "TON AUS" : "TON AN", 1600, 16, 260, 50, () => { muted = !muted; sound.mute = muted; BuildHUDRefreshSound(); });
        RectTransform bottom = Panel(canvas.transform, "Leitstand", 0, 916, 1920, 164, C("#0b1821", 0.96f));
        Panel(bottom, "Akzent", 0, 0, 8, 164, C("#c36a52"));
        objective = Label(bottom, "Auftrag", "", 36, 15, 940, 45, 18, C("#e8efeb"), true);
        status = Label(bottom, "Status", "", 36, 60, 950, 62, 15, C("#bed0d0"), false);
        AddHudIcon(Button(bottom, "Telefon oeffnen", "TELEFON", 1020, 36, 165, 55, () => Open("phone")), "phone");
        AddHudIcon(Button(bottom, "Computer oeffnen", "COMPUTER", 1195, 36, 170, 55, () => Open("computer")), "computer");
        AddHudIcon(Button(bottom, "Smartphone oeffnen", "SMARTPHONE", 1375, 36, 180, 55, () => Open("mobile")), "mobile");
        AddHudIcon(Button(bottom, "Beweiswand oeffnen", "BEWEISWAND", 1565, 36, 160, 55, () => Open("board")), "board");
        AddHudIcon(Button(bottom, "Labor oeffnen", "LABOR", 1735, 36, 150, 55, () => Open("lab")), "lab");
        Label(bottom, "Bedienung", "Markierte Station wählen  ·  Im Raum anklicken oder unten auswählen", 1020, 110, 850, 32, 13, C("#a7bcbd"), false);
        Button(header, "Klassisches Archiv", "KLASSISCHE FÄLLE", 1360, 16, 225, 50, OpenLegacy);
        RectTransform notice = Panel(canvas.transform, "Meldung", 1380, 104, 495, 82, C("#152c32", 0.97f));
        Round(notice);
        Panel(notice, "Meldung Akzent", 0, 0, 5, 82, C("#e2ae7b"));
        notification = Label(notice, "Meldung Text", "", 20, 10, 455, 62, 16, C("#edf4ed"), true);
        notificationGroup = notice.gameObject.AddComponent<CanvasGroup>();
        notificationGroup.alpha = 0;
        notificationGroup.blocksRaycasts = false;
        BuildStationHints();
    }

    private void AddHudIcon(UnityEngine.UI.Button button, string id)
    {
        Sprite sprite = Resources.Load<Sprite>("Uncut/Icons/" + id);
        if (sprite == null)
        {
            Debug.LogError("UNCUT: Stationssymbol fehlt: " + id);
            return;
        }
        button.GetComponent<Image>().color = C("#23434a");
        RectTransform rect = button.GetComponent<RectTransform>();
        Text label = button.GetComponentInChildren<Text>();
        SetRect(label.rectTransform, 45, 0, rect.sizeDelta.x - 49, rect.sizeDelta.y);
        label.alignment = TextAnchor.MiddleLeft;
        label.fontSize = 13;
        GameObject icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        icon.transform.SetParent(button.transform, false);
        SetRect(icon.GetComponent<RectTransform>(), 9, 10, 32, 32);
        Image image = icon.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        Panel(button.transform, "Akzent", 9, 51, rect.sizeDelta.x - 18, 2, C("#87c9c1", 0.8f));
        RectTransform hint = Panel(button.transform, "Empfehlung", rect.sizeDelta.x - 15, 7, 7, 7, C("#e9b27e"));
        Round(hint);
        hint.gameObject.SetActive(false);
        stationButtons[id] = button;
    }

    private void RefreshStationButtons()
    {
        foreach (KeyValuePair<string, UnityEngine.UI.Button> entry in stationButtons)
        {
            string id = entry.Key;
            bool suggested = StationSuggested(id);
            entry.Value.GetComponent<Image>().color = C(openPanel == id ? "#467b78" : suggested ? "#31565a" : "#203b41");
            entry.Value.transform.Find("Empfehlung").gameObject.SetActive(suggested && openPanel != id);
        }
    }

    private bool StationSuggested(string id)
    {
        return (stage == 0 || stage == 5) && id == "phone"
            || stage == 1 && (id == "computer" || id == "mobile")
            || stage == 2 && id == "mobile"
            || (stage == 3 || stage == 6) && id == "board"
            || stage == 4 && id == "lab";
    }

    private void BuildStationHints()
    {
        foreach (UncutLabStation station in room.GetComponentsInChildren<UncutLabStation>(true))
        {
            Collider target = station.GetComponent<Collider>();
            if (target == null)
            {
                Debug.LogError("UNCUT: Collider für Station fehlt: " + station.stationId);
                continue;
            }
            string id = station.stationId;
            string caption = id == "phone" ? "TELEFON" : id == "computer" ? "VIDEO"
                : id == "mobile" ? "SMARTPHONE" : id == "board" ? "BEWEISWAND" : "LABOR";
            RectTransform hint = Panel(canvas.transform, "Stationshinweis " + id, 0, 0, 138, 36, C("#193a40", 0.96f));
            hint.anchorMin = hint.anchorMax = new Vector2(0.5f, 0.5f);
            hint.pivot = new Vector2(0.5f, 0.5f);
            Round(hint);
            hint.GetComponent<Image>().raycastTarget = true;
            UnityEngine.UI.Button hintButton = hint.gameObject.AddComponent<UnityEngine.UI.Button>();
            hintButton.onClick.AddListener(() => Open(id));
            hint.gameObject.AddComponent<UncutUiFeedback>();
            AddIcon(hint, id, 9, 8, 20, false);
            Text label = Label(hint, "Hinweis", caption, 33, 0, 100, 36, 12, C("#edf6ef"), true);
            label.alignment = TextAnchor.MiddleLeft;
            hint.gameObject.SetActive(false);
            stationColliders.Add(id, target);
            stationHints.Add(id, hint);
        }
    }

    private void UpdateStationHints()
    {
        RectTransform canvasRect = canvas.transform as RectTransform;
        foreach (KeyValuePair<string, RectTransform> entry in stationHints)
        {
            bool show = openPanel == null && StationSuggested(entry.Key);
            if (entry.Value.gameObject.activeSelf != show) entry.Value.gameObject.SetActive(show);
            if (!show) continue;
            Bounds bounds = stationColliders[entry.Key].bounds;
            Vector3 screenPoint = labCamera.WorldToScreenPoint(bounds.center + Vector3.up * (bounds.extents.y + 0.45f));
            Vector2 point;
            if (screenPoint.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out point))
                entry.Value.anchoredPosition = point;
        }
    }

    private void BuildHUDRefreshSound()
    {
        foreach (UnityEngine.UI.Button b in canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            if (b.name == "Ton")
                b.GetComponentInChildren<Text>().text = muted ? "TON AUS" : "TON AN";
    }

    private void SetStage(int value)
    {
        stage = value;
        if (value == 0)
        {
            ResetBoard();
            videoEvidence = false;
            messageReviewed = false;
            callsReviewed = false;
            if (player != null) player.Stop();
            seeking = false;
            if (screen != null) screen.texture = poster;
        }
        string[] titles = {
            "EINGEHENDER ANRUF  /  Nimm das Telefon ab.",
            "FALLDATEI  /  Untersuche das Video oder prüfe Mayas Nachricht und Anrufliste.",
            "NEUE NACHRICHT  /  Öffne das Smartphone.",
            "AKTE AKTUALISIERT  /  Untersuche das Übergabeprotokoll an der Beweiswand.",
            "LABORAUFTRAG  /  Vergleiche das Protokoll am Leuchttisch.",
            "RÜCKRUF  /  Nimm das klingelnde Telefon ab.",
            "DEDUKTION  /  Verbinde die Hinweise an der Beweiswand.",
            "FALL ABGESCHLOSSEN  /  Deine Entscheidung ist dokumentiert."
        };
        objective.text = titles[stage];
        status.text = stage == 0 || stage == 5 ? "Das Telefon klingelt. Wähle die Station, um den Anruf anzunehmen."
            : "Die Stationen bleiben frei zugänglich. Der aktuelle Auftrag führt dich durch die Untersuchung.";
        if (boardEvidence != null) boardEvidence.SetActive(stage >= 2);
        RefreshStationButtons();
        if (stage == 0 || stage == 5) nextRing = 0;
        else if (!muted) sound.PlayOneShot(tick, 0.7f);
        if (notificationRoutine != null) StopCoroutine(notificationRoutine);
        notificationRoutine = StartCoroutine(ShowNotification(titles[stage]));
    }

    private IEnumerator ShowNotification(string message)
    {
        notification.text = message;
        float elapsed = 0;
        while (elapsed < 3.8f)
        {
            elapsed += Time.unscaledDeltaTime;
            notificationGroup.alpha = openPanel == null ? Mathf.Min(1f, elapsed * 5f, (3.8f - elapsed) * 3f) : 0f;
            notificationGroup.transform.localScale = Vector3.one * Mathf.Lerp(0.96f, 1f, Mathf.Clamp01(elapsed * 5f));
            yield return null;
        }
        notificationGroup.alpha = 0;
        notificationRoutine = null;
    }

    private void Open(string id)
    {
        if (openPanel != null) Close();
        openPanel = id;
        RefreshStationButtons();
        if (!muted) sound.PlayOneShot(tick, 0.45f);
        Vector3 focus = id == "computer" ? new Vector3(-1.6f, 2.15f, 1f)
            : id == "phone" ? new Vector3(1.55f, 1.2f, 0.4f)
            : id == "mobile" ? new Vector3(2.75f, 1.2f, 0f)
            : id == "board" ? new Vector3(2.65f, 3f, 4.6f) : new Vector3(-4.65f, 1.2f, 2.7f);
        cameraTarget = Vector3.Lerp(cameraStart, focus + new Vector3(0, 1.5f, -3.2f), 0.64f);
        rotationTarget = Quaternion.LookRotation(focus - cameraTarget);
        cameraTargetFov = 39f;
        overlay = Panel(canvas.transform, "Station " + id, 230, 120, 1460, 750, C("#101f29", 0.97f));
        Round(overlay);
        overlay.GetComponent<Image>().raycastTarget = true;
        Panel(overlay, "Signal", 0, 28, 6, 694, C(id == "mobile" ? "#d39a71" : id == "lab" ? "#d7c9a5" : id == "board" ? "#c36a52" : "#79bab8"));
        Panel(overlay, "Kopftrennlinie", 42, 75, 1375, 2, C("#537578", 0.75f));
        AddIcon(overlay, id, 42, 23, 30, false);
        Label(overlay, "Panel heading", id == "phone" ? "TELEFON  /  VERBINDUNG" : id == "mobile" ? "SMARTPHONE  /  SPUREN" : id == "computer" ? "COMPUTER  /  VIDEOFORENSIK" : id == "board" ? "ERMITTLUNGSWAND  /  FALL 01" : "LABOR  /  DOKUMENTENPRÜFUNG", 86, 25, 1040, 45, 21, C("#9cd8d2"), true);
        panelStatus = Label(overlay, "Stationsmeldung", "", 45, 690, 1300, 42, 16, C("#edc88f"), true);
        AddButtonIcon(Button(overlay, "Zurueck", "ZURÜCK  /  ESC", 1160, 20, 260, 50, Close), "arrow-left");
        if (id == "phone") RenderPhone();
        else if (id == "computer") RenderComputer();
        else if (id == "mobile") RenderMobile();
        else if (id == "board") RenderBoardPanel();
        else RenderLabPanel();
        CanvasGroup group = overlay.gameObject.AddComponent<CanvasGroup>();
        overlayFade = StartCoroutine(Fade(group));
    }

    private IEnumerator Fade(CanvasGroup group)
    {
        group.alpha = 0;
        RectTransform rect = group.GetComponent<RectTransform>();
        Vector2 target = rect.anchoredPosition;
        float elapsed = 0;
        while (group != null && elapsed < 0.22f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / 0.22f);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            group.alpha = eased;
            rect.anchoredPosition = target + new Vector2(0, -18f * (1f - eased));
            yield return null;
        }
        if (group != null) { group.alpha = 1; rect.anchoredPosition = target; }
        overlayFade = null;
    }

    private IEnumerator FadeOut(RectTransform oldOverlay, CanvasGroup group)
    {
        float start = group.alpha;
        float elapsed = 0;
        while (oldOverlay != null && elapsed < 0.14f)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = start * (1f - Mathf.Clamp01(elapsed / 0.14f));
            yield return null;
        }
        if (oldOverlay != null) Destroy(oldOverlay.gameObject);
    }

    private void Close()
    {
        Close(true);
    }

    private void Close(bool pauseVideo)
    {
        if (pauseVideo && player != null && player.isPlaying) player.Pause();
        openPanel = null;
        RefreshStationButtons();
        screen = null;
        timer = null;
        videoPlayLabel = null;
        scrubber = null;
        panelStatus = null;
        if (overlayFade != null) { StopCoroutine(overlayFade); overlayFade = null; }
        if (overlay != null)
        {
            CanvasGroup group = overlay.GetComponent<CanvasGroup>();
            if (group != null)
            {
                group.interactable = false;
                group.blocksRaycasts = false;
                StartCoroutine(FadeOut(overlay, group));
            }
            else { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); }
            overlay = null;
        }
        cameraTarget = cameraStart;
        rotationTarget = rotationStart;
        cameraTargetFov = cameraStartFov;
    }

    private void RenderPhone()
    {
        Panel(overlay, "Telefon Signal", 65, 110, 8, 460, C("#d5a176"));
        Label(overlay, "Telefon Nummer", "01  /  EINGEHENDE LEITUNG", 95, 550, 1080, 40, 14, C("#8faead"), true);
        Label(overlay, "Telefon Status", stage == 0 || stage == 5 ? "●  EINGEHENDER ANRUF" : "KEIN EINGEHENDER ANRUF", 65, 110, 1100, 45, 18, C("#e9bf86"), true);
        Label(overlay, "Gespraech", stage == 0 ? "Die Leitung rauscht. Jemand kennt den Clip – und weiß, dass etwas fehlt."
            : stage == 5 ? "Die Leitung ist wieder offen. Maya meldet sich aus dem Sekretariat."
            : stage > 0 ? "Noah: „Der kurze Clip zeigt nicht, warum Lina den Umschlag nimmt.“" : "", 65, 175, 1250, 120, 25, C("#e8efeb"), false);
        if (stage == 0)
            AddButtonIcon(Button(overlay, "Anruf annehmen", "ANRUF ANNEHMEN", 65, 360, 330, 65, () => {
                SetStage(1);
                RefreshPanel("phone");
            }), "phone-call");
        else if (stage == 5)
            AddButtonIcon(Button(overlay, "Rueckruf annehmen", "RÜCKRUF ANNEHMEN", 65, 360, 330, 65, () => {
                SetStage(6);
                RefreshPanel("phone");
            }), "phone-call");
        if (stage == 1)
            Label(overlay, "Anruf Inhalt", "NOAH  /  „Ein Clip wird geteilt. Lina nimmt einen Umschlag. Der Vorwurf lautet Diebstahl. Ich schicke dir die Datei – sieh sie dir an, bevor du urteilst.“", 65, 310, 1200, 180, 23, C("#d8e6e2"), false);
        if (stage >= 6)
            Label(overlay, "Rueckruf Inhalt", "MAYA  /  „Das Protokoll stimmt mit unserem Original überein. Lina brachte den Umschlag auf Bitte einer Lehrkraft zu uns. Was im Umschlag war, zeigt das Video nicht.“", 65, 310, 1200, 190, 23, C("#d8e6e2"), false);
    }

    private void RenderComputer()
    {
        Label(overlay, "Clip Info", stage == 0 ? "DATEI GESPERRT  /  Zuerst den Anruf annehmen." : "CLIP 01  /  VIRALER AUSSCHNITT  /  FIKTIVE REKONSTRUKTION", 42, 85, 1250, 40, 15, C("#e9bf86"), true);
        RectTransform frame = Panel(overlay, "Video Monitor", 45, 140, 820, 460, C("#080f13"));
        Panel(overlay, "Monitor Akzent", 45, 134, 820, 4, C("#76b8b3"));
        GameObject display = new GameObject("Video", typeof(RectTransform), typeof(RawImage));
        display.transform.SetParent(frame, false);
        SetRect(display.GetComponent<RectTransform>(), 0, 0, 820, 460);
        screen = display.GetComponent<RawImage>();
        screen.texture = player.isPrepared && (player.isPlaying || player.time > 0.01) ? videoTexture : poster;
        screen.raycastTarget = false;
        timer = Label(overlay, "Videozeit", "00:00 / 00:06", 910, 145, 460, 45, 21, C("#e8efeb"), true);
        Label(overlay, "Analysehinweis", videoEvidence
            ? "Der Ausschnitt zeigt eine Entnahme. Er zeigt nicht, was vorher geschah oder wohin der Umschlag gebracht wurde."
            : "Prüfe, was im Bild tatsächlich zu sehen ist. Ein kurzer Ausschnitt zeigt nicht den gesamten Kontext.", 910, 205, 460, 150, 20, C("#d1dfdc"), false);
        UnityEngine.UI.Button play = Button(overlay, "Video Play", player.isPlaying ? "PAUSE" : "WIEDERGABE", 910, 375, 210, 56, ToggleVideo);
        AddButtonIcon(play, "play");
        videoPlayLabel = play.GetComponentInChildren<Text>();
        play.interactable = stage >= 1;
        AddButtonIcon(Button(overlay, "Video Seek 2", "00:02 ANSEHEN", 1140, 375, 220, 56, () => Seek(2)), "clock-3");
        AddButtonIcon(Button(overlay, "Video Mark", "MOMENT SICHERN", 910, 455, 450, 62, MarkMoment), "scan-line");
        Label(overlay, "Video Hilfe", "Pausiere bei 00:01–00:05 oder wähle 00:02. Sichere dann die sichtbare Beobachtung.", 910, 540, 450, 100, 16, C("#a9c4c4"), false);
        GameObject sliderObject = new GameObject("Video Zeitachse", typeof(RectTransform), typeof(Image), typeof(Slider));
        sliderObject.transform.SetParent(overlay, false);
        SetRect(sliderObject.GetComponent<RectTransform>(), 45, 625, 820, 24);
        sliderObject.GetComponent<Image>().color = C("#3c5a60");
        RectTransform fill = Panel(sliderObject.transform, "Fill", 0, 0, 820, 24, C("#86c5bf"));
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        scrubber = sliderObject.GetComponent<Slider>();
        scrubber.fillRect = fill;
        scrubber.minValue = 0;
        scrubber.maxValue = 5.9f;
        scrubber.SetValueWithoutNotify((float)player.time);
        scrubber.onValueChanged.AddListener(Seek);
    }

    private void ToggleVideo()
    {
        if (stage == 0) { SetStatus("Nimm zuerst den Anruf an."); return; }
        if (player.isPlaying) { player.Pause(); RefreshPanel("computer"); return; }
        if (player.isPrepared)
        {
            if (player.time >= 5.8)
            {
                player.Stop();
                player.Prepare();
                SetStatus("Videodatei wird erneut geladen …");
                return;
            }
            player.Play();
            screen.texture = videoTexture;
            RefreshPanel("computer");
            return;
        }
        VideoClip clip = Resources.Load<VideoClip>("Uncut/viral_clip_unity");
        if (clip == null) { SetStatus("Videodatei fehlt. Bitte Projektimport prüfen."); Debug.LogError("UNCUT Labor: viral_clip_unity fehlt."); return; }
        player.clip = clip;
        player.Prepare();
        SetStatus("Videodatei wird geladen …");
    }

    private void OnPrepared(VideoPlayer source)
    {
        if (openPanel != "computer") return;
        source.Play();
        if (screen != null) screen.texture = videoTexture;
        SetStatus("Video bereit. Suche den Griff zum Umschlag.");
    }

    private void Seek(float time)
    {
        if (stage == 0) { SetStatus("Nimm zuerst den Anruf an."); return; }
        if (!player.isPrepared) { SetStatus("Starte zuerst die Wiedergabe."); return; }
        player.Pause();
        if (Math.Abs(player.time - time) < 0.01) { SetStatus("Zeitpunkt bereit. Du kannst den Moment sichern."); return; }
        seeking = true;
        player.time = Mathf.Clamp(time, 0, 5.9f);
        SetStatus("Zeitpunkt wird geladen …");
    }

    private void OnSeekCompleted(VideoPlayer source)
    {
        seeking = false;
        if (screen != null) screen.texture = videoTexture;
        SetStatus("Zeitpunkt bereit. Du kannst den Moment sichern.");
    }

    private void OnVideoError(VideoPlayer source, string message)
    {
        seeking = false;
        Debug.LogError("UNCUT Labor Video: " + message);
        SetStatus("Video konnte nicht abgespielt werden. Datei und Codec prüfen.");
    }

    private void OnVideoEnd(VideoPlayer source) { SetStatus("Clip beendet. Wähle einen Zeitpunkt oder starte erneut."); }

    private void MarkMoment()
    {
        if (stage == 0) { SetStatus("Nimm zuerst den Anruf an."); return; }
        if (!player.isPrepared || seeking || player.time < 1 || player.time >= 5.9)
        {
            SetStatus("Wähle zuerst einen geladenen Zeitpunkt zwischen 00:01 und 00:05.");
            return;
        }
        player.Pause();
        videoEvidence = true;
        if (stage == 1)
        {
            SetStage(messageReviewed ? 3 : 2);
            SetStatus(messageReviewed
                ? "SPUR GESICHERT  /  Mayas bereits gelesener Hinweis führt zum Protokoll."
                : "SPUR GESICHERT  /  Lina nimmt einen Umschlag. Neue Nachricht auf dem Smartphone.");
        }
        else SetStatus("SPUR GESICHERT  /  Lina nimmt einen Umschlag. Der Inhalt bleibt unbekannt.");
    }

    private void RenderMobile()
    {
        if (smartphoneTemplate == null)
        {
            Debug.LogError("UNCUT: Smartphone-Vorlage fehlt in Scene2.");
            SetStatus("Smartphone-Oberfläche fehlt. Szenenreferenz prüfen.");
            return;
        }
        UncutSmartphone phone = Instantiate(smartphoneTemplate, overlay);
        phone.gameObject.SetActive(true);
        phone.Initialize(stage, videoEvidence, messageReviewed, callsReviewed, poster,
            ReviewMobileMessage, ReviewMobileCalls);
        Label(overlay, "Smartphone Kontext Titel", "SPUREN IN DEINER HAND", 560, 145, 700, 45, 25, C("#f0eee3"), true);
        Label(overlay, "Smartphone Kontext", "Entsperre das Gerät und öffne eine App.\n\nLies Mayas Nachricht und prüfe die Anrufliste, um auch ohne Video eine Spur zum Protokoll zu finden.\n\nDie Galerie und die Fallakte zeigen deinen aktuellen Stand.", 560, 210, 700, 330, 21, C("#c7dad5"), false);
    }

    private void ReviewMobileMessage()
    {
        messageReviewed = true;
        if (stage == 2)
        {
            SetStage(3);
            SetStatus("Mayas Hinweis ist gelesen. Das Protokoll liegt an der Beweiswand.");
        }
        else TryCommunicationLead();
    }

    private void ReviewMobileCalls()
    {
        callsReviewed = true;
        TryCommunicationLead();
    }

    private void TryCommunicationLead()
    {
        if (stage == 1 && messageReviewed && callsReviewed)
        {
            SetStage(3);
            SetStatus("KOMMUNIKATIONSSPUR  /  Nachricht und Anrufprotokoll führen zum Übergabeprotokoll.");
        }
    }

    private void RenderBoardPanel()
    {
        BuildInvestigationBoard();
    }

    private void EvidencePanel(string title, string body, float x, float y)
    {
        RectTransform card = Panel(overlay, title, x, y, 420, 250, C("#344a52"));
        Round(card);
        Label(card, "Title", title, 22, 22, 375, 35, 15, C("#e9bf86"), true);
        Label(card, "Body", body, 22, 75, 375, 150, 18, C("#edf1e9"), false);
    }

    private void RenderLabPanel()
    {
        Label(overlay, "Labor Intro", "LEUCHTTISCH  /  DOKUMENT MIT ARCHIVKOPIE VERGLEICHEN", 55, 100, 1250, 40, 17, C("#e9bf86"), true);
        EvidencePanel("PROTOKOLL", stage >= 4 ? "17:48  /  Übergabe an Frau Demir\nSignatur: F. Demir\nUmschlag verschlossen" : "Auftrag noch nicht verfügbar.", 55, 190);
        EvidencePanel("ARCHIVKOPIE", stage >= 4 ? "17:48  /  Eingang im Sekretariat\nSignatur: F. Demir\nAnlass: defektes Kassenschloss" : "Prüfe zuerst die Beweiswand.", 530, 190);
        Label(overlay, "Labor Ergebnis", stage >= 5 ? "✓ ZEIT UND SIGNATUR STIMMEN ÜBEREIN. DER INHALT BLEIBT UNBEKANNT." : "Vergleiche Uhrzeit und Signatur. Eine Übereinstimmung belegt nicht den Inhalt.", 55, 480, 1300, 80, 19, C("#b9d8d1"), true);
        if (stage == 4)
            AddButtonIcon(Button(overlay, "Labor vergleichen", "DOKUMENTE VERGLEICHEN", 55, 575, 470, 60, () => { SetStage(5); RefreshPanel("lab"); }), "scan-line");
    }

    private void Ending(bool factual)
    {
        SetStage(7);
        Close();
        openPanel = "ending";
        overlay = Panel(canvas.transform, "Fallabschluss", 230, 120, 1460, 750, C("#14242e", 0.98f));
        Round(overlay);
        overlay.GetComponent<Image>().raycastTarget = true;
        Label(overlay, "Ende Titel", factual ? "DER FEHLENDE KONTEXT" : "DER VORWURF VERBREITET SICH", 65, 55, 1300, 70, 38, C("#e8efeb"), true);
        Label(overlay, "Ende Text", factual
            ? (videoEvidence && timelineConnected
                ? "Du veröffentlichst, was die Quellen tragen: Der Clip zeigt die Entnahme, das geprüfte Protokoll eine spätere Übergabe. Die Bitte der Lehrkraft stammt aus Mayas Rückruf. Ein Diebstahl ist nicht belegt."
                : "Das geprüfte Übergabeprotokoll dokumentiert den verschlossenen Umschlag. Maya berichtet im Rückruf von der Bitte einer Lehrkraft. Über den Inhalt und eine mögliche Straftat erlauben diese Quellen keinen sicheren Schluss.")
            : "Die unbelegte Anschuldigung wird weitergeteilt. Das Video allein beweist weder einen Diebstahl noch den Betrag. Auch wenn du später korrigierst, haben andere den ersten Beitrag bereits gesehen.", 65, 170, 1250, 250, 25, C("#d7e3df"), false);
        Label(overlay, "Ende Hinweis", "FALL 01  /  Jede Quelle zeigt nur einen Teil. Trenne Beobachtung, Aussage und Schlussfolgerung.", 65, 490, 1250, 70, 18, C("#e9bf86"), true);
        AddButtonIcon(Button(overlay, "Fall erneut", "FALL ERNEUT SPIELEN", 65, 600, 360, 65, () => { Close(); SetStage(0); }), "check");
        AddButtonIcon(Button(overlay, "Raum ansehen", "ZURÜCK INS LABOR", 450, 600, 360, 65, Close), "arrow-left");
        overlayFade = StartCoroutine(Fade(overlay.gameObject.AddComponent<CanvasGroup>()));
    }

    private void RefreshPanel(string id) { Close(false); Open(id); }
    private void SetStatus(string message) { if (status != null) status.text = message; if (panelStatus != null) panelStatus.text = message; }
    private string Format(double value) { return "00:" + Mathf.FloorToInt((float)Math.Max(0, value) + 0.001f).ToString("00"); }

    private void OpenLegacy()
    {
        if (legacyApplication == null) { SetStatus("Klassisches Fallarchiv fehlt."); Debug.LogError("UNCUT: Klassisches Fallarchiv nicht zugewiesen."); return; }
        if (player.isPlaying) player.Pause();
        sound.Pause();
        if (previousCamera != null) previousCamera.enabled = true;
        if (previousListener != null) previousListener.enabled = true;
        legacyApplication.SetActive(true);
        gameObject.SetActive(false);
    }

    public void ReturnFromLegacy()
    {
        legacyApplication.SetActive(false);
        gameObject.SetActive(true);
        if (previousCamera != null) previousCamera.enabled = false;
        if (previousListener != null) previousListener.enabled = false;
        sound.UnPause();
    }

    private RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        SetRect(obj.GetComponent<RectTransform>(), x, y, w, h);
        obj.GetComponent<Image>().color = color;
        obj.GetComponent<Image>().raycastTarget = false;
        return obj.GetComponent<RectTransform>();
    }

    private void Round(RectTransform rect)
    {
        if (roundedSprite == null) return;
        Image image = rect.GetComponent<Image>();
        image.sprite = roundedSprite;
        image.type = Image.Type.Sliced;
    }

    private void AddIcon(Transform parent, string id, float x, float y, float size, bool polished)
    {
        string path = polished ? "Uncut/Icons/Polish/" : "Uncut/Icons/";
        Sprite sprite = Resources.Load<Sprite>(path + id);
        if (sprite == null) { Debug.LogError("UNCUT: UI-Symbol fehlt: " + path + id); return; }
        GameObject icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        icon.transform.SetParent(parent, false);
        SetRect(icon.GetComponent<RectTransform>(), x, y, size, size);
        Image image = icon.GetComponent<Image>();
        image.sprite = sprite;
        image.color = C("#c7e4dc");
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private void AddButtonIcon(UnityEngine.UI.Button button, string id)
    {
        RectTransform rect = button.GetComponent<RectTransform>();
        Text label = button.GetComponentInChildren<Text>();
        SetRect(label.rectTransform, 40, 0, rect.sizeDelta.x - 50, rect.sizeDelta.y);
        AddIcon(button.transform, id, 13, (rect.sizeDelta.y - 22) * 0.5f, 22, true);
    }

    private Text Label(Transform parent, string name, string value, float x, float y, float w, float h, int size, Color color, bool bold)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        SetRect(obj.GetComponent<RectTransform>(), x, y, w, h);
        Text text = obj.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private UnityEngine.UI.Button Button(Transform parent, string name, string text, float x, float y, float w, float h, UnityEngine.Events.UnityAction action)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(UnityEngine.UI.Button));
        obj.transform.SetParent(parent, false);
        SetRect(obj.GetComponent<RectTransform>(), x, y, w, h);
        obj.GetComponent<Image>().color = C("#41666b");
        Round(obj.GetComponent<RectTransform>());
        UnityEngine.UI.Button button = obj.GetComponent<UnityEngine.UI.Button>();
        obj.AddComponent<UncutUiFeedback>();
        ColorBlock colors = button.colors;
        colors.normalColor = C("#c9d8d5");
        colors.highlightedColor = C("#ffffff");
        colors.pressedColor = C("#e6b487");
        colors.disabledColor = C("#56636a");
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        button.onClick.AddListener(action);
        Text label = Label(obj.transform, "Label", text, 12, 0, w - 24, h, 15, C("#eff8f5"), true);
        label.alignment = TextAnchor.MiddleCenter;
        return button;
    }

    private void SetRect(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
    }

    private Color C(string value, float alpha = 1)
    {
        Color color;
        if (!ColorUtility.TryParseHtmlString(value, out color)) throw new ArgumentException("Invalid color " + value);
        color.a = alpha;
        return color;
    }

    private void OnDestroy()
    {
        if (videoTexture != null) { videoTexture.Release(); Destroy(videoTexture); }
        if (ambience != null) Destroy(ambience);
        if (ring != null) Destroy(ring);
        if (tick != null) Destroy(tick);
    }
}
