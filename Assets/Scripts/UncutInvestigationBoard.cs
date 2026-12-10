using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class UncutLab
{
    private readonly Dictionary<string, Vector2> boardPositions = new Dictionary<string, Vector2>();
    private readonly Dictionary<string, RectTransform> boardCards = new Dictionary<string, RectTransform>();
    private readonly List<RectTransform> boardLines = new List<RectTransform>();
    private RectTransform boardSurface;
    private string selectedEvidence;
    private bool timelineConnected;
    private bool contextConnected;
    private bool contextFromTimeline;

    private void ResetBoard()
    {
        boardPositions.Clear();
        selectedEvidence = null;
        timelineConnected = false;
        contextConnected = false;
        contextFromTimeline = false;
    }

    private void BuildInvestigationBoard()
    {
        selectedEvidence = null;
        boardCards.Clear();
        boardLines.Clear();
        string instruction = contextConnected
            ? "ENTSCHEIDUNG  /  Wähle, wie du den Fall veröffentlichen möchtest."
            : stage == 3 ? "PROTOKOLL SICHERN  /  Nimm den Hinweis unten in die Akte auf."
            : stage < 3 ? "SPUREN SAMMELN  /  Prüfe die Hinweise am Computer oder Smartphone."
            : "HELLE KARTEN VERKNÜPFEN  /  Zwei Karten auswählen oder eine Karte auf eine andere ziehen.";
        Label(overlay, "Board Anleitung", instruction, 50, 90, 1320, 40, 17, C("#e7bd8e"), true);
        boardSurface = Panel(overlay, "Ermittlungsflaeche", 50, 140, 1360, 390, C("#172d34"));
        Round(boardSurface);
        for (int i = 1; i < 7; i++)
            Panel(boardSurface, "Raster vertikal " + i, i * 194, 0, 1, 390, C("#64837e", 0.13f));
        for (int i = 1; i < 4; i++)
            Panel(boardSurface, "Raster horizontal " + i, 0, i * 98, 1360, 1, C("#64837e", 0.13f));

        AddBoardCard("clip", "01 / VIDEOFRAGMENT", videoEvidence
            ? "00:02  ·  Lina nimmt einen Umschlag. Der Clip zeigt weder Absicht noch Übergabe."
            : "OPTIONAL  /  Sichere den Moment am Computer.", 20, 15, videoEvidence);
        AddBoardCard("protocol", "02 / ÜBERGABEPROTOKOLL", stage >= 3
            ? "17:48  ·  Frau Demir nimmt einen verschlossenen Umschlag im Sekretariat entgegen."
            : "NOCH OFFEN  /  Prüfe Nachricht und Anrufliste – oder Nachricht und Video.", 1040, 15, stage >= 4);
        AddBoardCard("inference", "03 / ZEITLINIE", timelineConnected
            ? "Entnahme und spätere Übergabe sind dokumentiert. Der Clip allein erzählt nicht die ganze Geschichte."
            : "OPTIONAL  /  Verbinde Video und Protokoll zur Zeitlinie.", 20, 215, timelineConnected);
        AddBoardCard("witness", "04 / MAYAS RÜCKRUF", stage >= 6
            ? "Lina brachte den Umschlag laut Maya auf Bitte einer Lehrkraft ins Sekretariat."
            : "NOCH OFFEN  /  Vergleiche die Dokumente und nimm den Rückruf an.", 1040, 215, stage >= 6);
        DrawBoardLines();

        Label(overlay, "Board Fortschritt", "ZEITLINIE  /  " + (timelineConnected ? "GESICHERT" : "OPTIONAL")
            + "      KONTEXT  /  " + (contextConnected ? "GESICHERT" : "OFFEN"), 50, 550, 1320, 35, 18, C("#9cd8d2"), true);
        if (stage == 3)
            AddButtonIcon(Button(overlay, "Protokoll sichern", "PROTOKOLL IN DIE AKTE AUFNEHMEN", 50, 600, 500, 60, () => { SetStage(4); RefreshPanel("board"); }), "check");
        else if (stage < 4)
            Label(overlay, "Board Hinweis", "Prüfe das Video und Mayas Nachricht – oder Nachricht und Anrufliste auf dem Smartphone.", 50, 600, 1300, 55, 17, C("#d2dfd9"), false);
        else if (!contextConnected)
            Label(overlay, "Board Hinweis", timelineConnected
                ? "Nächste Frage: Welche Aussage ergänzt die dokumentierte Zeitlinie um den Anlass?"
                : "Verbinde Video und Protokoll – oder nach dem Rückruf Protokoll und Aussage.", 50, 600, 1300, 55, 17, C("#d2dfd9"), false);
        else if (stage == 6)
        {
            AddButtonIcon(Button(overlay, "Belegt veroeffentlichen", "BELEGTEN KONTEXT VERÖFFENTLICHEN", 50, 600, 570, 60, () => Ending(true)), "check");
            AddButtonIcon(Button(overlay, "Vorwurf veroeffentlichen", "VORWURF TROTZDEM TEILEN", 650, 600, 510, 60, () => Ending(false)), "info");
        }
        else
            Label(overlay, "Board Hinweis", "Die Schlussfolgerung ist in der Akte gesichert.", 50, 600, 1300, 55, 17, C("#d2dfd9"), false);
    }

    private void AddBoardCard(string id, string title, string body, float x, float y, bool available)
    {
        RectTransform card = Panel(boardSurface, "Beweis " + id, x, y, 300, 160, C(available ? "#e5ded0" : "#36474a"));
        Round(card);
        Vector2 position;
        if (boardPositions.TryGetValue(id, out position)) card.anchoredPosition = position;
        card.GetComponent<Image>().raycastTarget = true;
        Panel(card, "Kartenakzent", 0, 0, 7, 160, C(available ? "#c36a52" : "#758582"));
        Label(card, "Kartenkennung", title, 18, 12, 255, 26, 13, C(available ? "#8c483a" : "#b3c2bd"), true);
        RectTransform indicator = Panel(card, "Kartenstatus", 278, 18, 8, 8, C(available ? "#c36a52" : "#81928e"));
        Round(indicator);
        Label(card, "Karteninhalt", body, 18, 47, 265, 105, 16, C(available ? "#1c3033" : "#c2cfca"), false);
        UncutEvidenceCard interaction = card.gameObject.AddComponent<UncutEvidenceCard>();
        interaction.Id = id;
        interaction.Available = available;
        interaction.OnSelect = SelectEvidence;
        interaction.OnMoved = MoveEvidence;
        interaction.OnConnect = ConnectEvidence;
        boardCards.Add(id, card);
    }

    private void MoveEvidence(string id, Vector2 position)
    {
        boardPositions[id] = position;
        DrawBoardLines();
    }

    private void SelectEvidence(string id)
    {
        if (selectedEvidence == null)
        {
            selectedEvidence = id;
            boardCards[id].GetComponent<Image>().color = C("#f4c893");
            SetStatus("AUSGEWÄHLT  /  Wähle eine zweite Karte oder ziehe eine Karte auf eine andere.");
            return;
        }
        string first = selectedEvidence;
        selectedEvidence = null;
        boardCards[first].GetComponent<Image>().color = C("#e5ded0");
        if (first == id)
        {
            SetStatus("Auswahl aufgehoben.");
            return;
        }
        ConnectEvidence(first, id);
    }

    private void ConnectEvidence(string first, string second)
    {
        if (selectedEvidence != null && boardCards.ContainsKey(selectedEvidence))
            boardCards[selectedEvidence].GetComponent<Image>().color = C("#e5ded0");
        selectedEvidence = null;
        if (boardCards.ContainsKey(first)) boardCards[first].GetComponent<Image>().color = C("#e5ded0");
        if (PairIs(first, second, "clip", "protocol") && stage >= 4)
        {
            if (!timelineConnected)
            {
                timelineConnected = true;
                RefreshPanel("board");
                SetStatus("VERBINDUNG BESTÄTIGT  /  Die Zeitlinie ist als neue Erkenntnis verfügbar.");
                if (!muted) sound.PlayOneShot(tick, 0.9f);
            }
            else SetStatus("Diese Verbindung ist bereits gesichert.");
        }
        else if ((PairIs(first, second, "inference", "witness") && timelineConnected
            || PairIs(first, second, "protocol", "witness")) && stage >= 6)
        {
            if (!contextConnected)
            {
                contextConnected = true;
                contextFromTimeline = PairIs(first, second, "inference", "witness");
                RefreshPanel("board");
                objective.text = "ENTSCHEIDUNG  /  Wähle, wie du den Fall veröffentlichen möchtest.";
                SetStatus("KONTEXT GESICHERT  /  Maya ergänzt das Protokoll; der Inhalt bleibt unbekannt.");
                if (!muted) sound.PlayOneShot(tick, 0.9f);
            }
            else SetStatus("Diese Verbindung ist bereits gesichert.");
        }
        else
            SetStatus("KEIN BELEG  /  Diese beiden Karten beantworten die aktuelle Frage nicht.");
    }

    private static bool PairIs(string first, string second, string a, string b)
    {
        return (first == a && second == b) || (first == b && second == a);
    }

    private void DrawBoardLines()
    {
        foreach (RectTransform line in boardLines)
            if (line != null) Destroy(line.gameObject);
        boardLines.Clear();
        if (timelineConnected) AddBoardLine("clip", "protocol");
        if (contextConnected) AddBoardLine(contextFromTimeline ? "inference" : "protocol", "witness");
    }

    private void AddBoardLine(string from, string to)
    {
        Vector2 a = boardCards[from].anchoredPosition + new Vector2(150, -80);
        Vector2 b = boardCards[to].anchoredPosition + new Vector2(150, -80);
        Vector2 delta = b - a;
        RectTransform line = Panel(boardSurface, "Verbindung " + from + " " + to, 0, 0, delta.magnitude, 4, C("#e5a56f"));
        line.pivot = new Vector2(0, 0.5f);
        line.anchoredPosition = a;
        line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        line.SetAsFirstSibling();
        boardLines.Add(line);
    }
}

public sealed class UncutEvidenceCard : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
{
    public string Id;
    public bool Available;
    public Action<string> OnSelect;
    public Action<string, Vector2> OnMoved;
    public Action<string, string> OnConnect;
    private RectTransform card;
    private RectTransform surface;
    private CanvasGroup group;
    private Vector2 dragOffset;
    private Vector2 dragStart;
    private bool dragging;

    private void Awake()
    {
        card = GetComponent<RectTransform>();
        surface = card.parent as RectTransform;
        group = gameObject.AddComponent<CanvasGroup>();
    }

    public void OnPointerEnter(PointerEventData eventData) { if (Available) card.localScale = Vector3.one * 1.025f; }
    public void OnPointerExit(PointerEventData eventData) { card.localScale = Vector3.one; }
    public void OnPointerClick(PointerEventData eventData) { if (Available && !dragging) OnSelect(Id); }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!Available) return;
        Vector2 pointer;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(surface, eventData.position, eventData.pressEventCamera, out pointer)) return;
        dragOffset = card.anchoredPosition - (pointer - new Vector2(surface.rect.xMin, surface.rect.yMax));
        dragStart = card.anchoredPosition;
        dragging = true;
        group.blocksRaycasts = false;
        card.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging) return;
        Vector2 pointer;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(surface, eventData.position, eventData.pressEventCamera, out pointer)) return;
        Vector2 position = pointer - new Vector2(surface.rect.xMin, surface.rect.yMax) + dragOffset;
        position.x = Mathf.Clamp(position.x, 0, surface.rect.width - card.rect.width);
        position.y = Mathf.Clamp(position.y, -surface.rect.height + card.rect.height, 0);
        card.anchoredPosition = position;
        OnMoved(Id, position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging) return;
        List<RaycastResult> hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, hits);
        UncutEvidenceCard target = null;
        foreach (RaycastResult hit in hits)
        {
            target = hit.gameObject.GetComponentInParent<UncutEvidenceCard>();
            if (target != null && target != this && target.Available) break;
            target = null;
        }
        group.blocksRaycasts = true;
        dragging = false;
        card.localScale = Vector3.one;
        if (target != null)
        {
            card.anchoredPosition = dragStart;
            OnMoved(Id, dragStart);
            OnConnect(Id, target.Id);
        }
    }
}
