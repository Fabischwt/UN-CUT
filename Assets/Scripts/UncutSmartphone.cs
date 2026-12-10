using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public sealed class UncutSmartphone : MonoBehaviour
{
    public GameObject lockScreen;
    public GameObject homeScreen;
    public GameObject appScreen;
    public Text clock;
    public Text date;
    public Text notification;
    public Text appTitle;
    public Text appBody;
    public Text actionLabel;
    public Button unlockButton;
    public Button messagesButton;
    public Button callsButton;
    public Button galleryButton;
    public Button caseButton;
    public Button homeButton;
    public Button actionButton;
    public RawImage photo;
    public GameObject messageBadge;
    public GameObject callsBadge;
    public GameObject messageHistory;
    public RectTransform bodyCard;
    private Action reviewMessage;
    private Action reviewCalls;
    private int stage;
    private bool videoEvidence;
    private bool messageReviewed;
    private bool callsReviewed;
    private string app;
    private Coroutine transition;

    public void Initialize(int currentStage, bool hasVideo, bool readMessage, bool readCalls,
        Texture poster, Action onMessage, Action onCalls)
    {
        if (messageBadge == null || callsBadge == null || messageHistory == null || bodyCard == null)
            throw new InvalidOperationException("UNCUT: Die Smartphone-Vorlage ist nicht vollständig verbunden.");
        stage = currentStage;
        videoEvidence = hasVideo;
        messageReviewed = readMessage;
        callsReviewed = readCalls;
        reviewMessage = onMessage;
        reviewCalls = onCalls;
        photo.texture = poster;
        clock.text = "17:51";
        date.text = DateTime.Now.ToString("dd. MMMM yyyy", CultureInfo.GetCultureInfo("de-DE"));
        notification.text = stage == 0 ? "FALL 01\nNoch keine neuen Hinweise."
            : messageReviewed ? "FALL 01\nDeine Fallakte ist verfügbar."
            : "MAYA  /  NEUE NACHRICHT\nEin Hinweis wartet im Postfach.";
        UpdateBadges();
        unlockButton.onClick.AddListener(() => Show(homeScreen));
        messagesButton.onClick.AddListener(() => OpenApp("messages"));
        callsButton.onClick.AddListener(() => OpenApp("calls"));
        galleryButton.onClick.AddListener(() => OpenApp("gallery"));
        caseButton.onClick.AddListener(() => OpenApp("case"));
        homeButton.onClick.AddListener(() => Show(homeScreen));
        actionButton.onClick.AddListener(Review);
        Show(lockScreen);
    }

    private void OpenApp(string name)
    {
        app = name;
        bool showHistory = name == "messages" && stage >= 1;
        messageHistory.SetActive(showHistory);
        bodyCard.anchoredPosition = new Vector2(20, showHistory ? -230 : -120);
        bodyCard.sizeDelta = new Vector2(310, showHistory ? 150 : name == "gallery" ? 85 : 245);
        appBody.rectTransform.anchoredPosition = new Vector2(14, -12);
        appBody.rectTransform.sizeDelta = new Vector2(282, bodyCard.sizeDelta.y - 24);
        photo.gameObject.SetActive(name == "gallery");
        actionButton.gameObject.SetActive((name == "messages" || name == "calls") && stage >= 1);
        actionButton.interactable = name == "messages" ? !messageReviewed : !callsReviewed;
        if (name == "messages")
        {
            appTitle.text = "NACHRICHTEN  /  MAYA";
            appBody.text = stage == 0
                ? "Noch keine Nachricht. Nimm zuerst den Anruf im Labor an."
                : "MAYA  ·  17:51\nIm Sekretariat liegt ein Übergabeprotokoll. Lina brachte einen verschlossenen Umschlag.\n\nAnlass und Inhalt sind noch ungeklärt.";
            actionLabel.text = messageReviewed ? "NACHRICHT GELESEN" : "NACHRICHT LESEN";
        }
        else if (name == "calls")
        {
            appTitle.text = "ANRUFE";
            appBody.text = stage == 0 ? "Keine Einträge." :
                "17:49  /  MAYA\nVerpasster Anruf aus dem Sekretariat.\n\nDie Gesprächsnotiz verweist auf eine Übergabe. Für eine belastbare Aussage muss Maya zurückgerufen werden.";
            actionLabel.text = callsReviewed ? "PROTOKOLL GEPRÜFT" : "ANRUFLISTE PRÜFEN";
        }
        else if (name == "gallery")
        {
            appTitle.text = "GALERIE";
            appBody.text = videoEvidence ? "CLIP 01  /  Videomoment in der Akte gesichert." : "CLIP 01  /  Vorschau. Ein Videomoment wurde noch nicht gesichert.";
        }
        else
        {
            appTitle.text = "FALLAKTE  /  01";
            appBody.text = "DER FEHLENDE KONTEXT\n\nVideo: " + (videoEvidence ? "Beobachtung gesichert" : "noch nicht untersucht")
                + "\nNachricht: " + (messageReviewed ? "gelesen" : "offen")
                + "\nAnrufliste: " + (callsReviewed ? "geprüft" : "offen")
                + "\n\nVerbinde unabhängige Quellen an der Ermittlungswand.";
        }
        Show(appScreen);
    }

    private void Review()
    {
        if (app == "messages" && !messageReviewed)
        {
            messageReviewed = true;
            reviewMessage();
        }
        else if (app == "calls" && !callsReviewed)
        {
            callsReviewed = true;
            reviewCalls();
        }
        UpdateBadges();
        OpenApp(app);
    }

    private void UpdateBadges()
    {
        messageBadge.SetActive(stage >= 1 && !messageReviewed);
        callsBadge.SetActive(stage >= 1 && !callsReviewed);
    }

    private void Show(GameObject page)
    {
        lockScreen.SetActive(page == lockScreen);
        homeScreen.SetActive(page == homeScreen);
        appScreen.SetActive(page == appScreen);
        if (transition != null) StopCoroutine(transition);
        transition = StartCoroutine(FadePage(page.GetComponent<CanvasGroup>()));
    }

    private IEnumerator FadePage(CanvasGroup group)
    {
        group.alpha = 0;
        while (group.alpha < 1)
        {
            group.alpha = Mathf.Min(1, group.alpha + Time.unscaledDeltaTime * 6f);
            yield return null;
        }
        transition = null;
    }
}
