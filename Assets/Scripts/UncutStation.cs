using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class UncutGame
{
    private GameObject secondCaseScreen;
    private readonly HashSet<string> secondSources = new HashSet<string>();
    private string secondView;
    private string secondSelected;
    private string secondNotice;
    private string secondDecision;
    private bool secondCompared;
    private AudioSource stationAudio;
    private AudioClip stationHum;
    private AudioClip stationClick;
    private bool stationMuted;

    private void ConfigureStationSound()
    {
        stationAudio = gameObject.AddComponent<AudioSource>();
        stationAudio.playOnAwake = false;
        stationAudio.loop = true;
        stationAudio.volume = 0.045f;
        const int rate = 22050;
        float[] hum = new float[rate * 2];
        for (int i = 0; i < hum.Length; i++)
        {
            double t = (double)i / rate;
            hum[i] = (float)(0.18 * Math.Sin(2 * Math.PI * 55 * t)
                + 0.07 * Math.Sin(2 * Math.PI * 82.5 * t));
        }
        stationHum = AudioClip.Create("Station ambience", hum.Length, 1, rate, false);
        stationHum.SetData(hum, 0);
        float[] click = new float[rate / 18];
        for (int i = 0; i < click.Length; i++)
            click[i] = (float)(0.16 * Math.Sin(2 * Math.PI * 620 * i / rate)
                * Math.Exp(-7.0 * i / click.Length));
        stationClick = AudioClip.Create("Station control", click.Length, 1, rate, false);
        stationClick.SetData(click, 0);
        stationAudio.clip = stationHum;
        stationAudio.Play();
    }

    private void PlayStationClick()
    {
        if (stationAudio != null && !stationMuted && stationClick != null)
            stationAudio.PlayOneShot(stationClick, 0.5f);
    }

    private void ToggleStationSound()
    {
        stationMuted = !stationMuted;
        if (stationAudio != null)
            stationAudio.mute = stationMuted;
        foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
        {
            if (button.name != "Action_sound")
                continue;
            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
                label.text = stationMuted ? "Ambiente aus" : "Ambiente an";
        }
    }

    private void DestroyStationSound()
    {
        if (stationHum != null)
            Destroy(stationHum);
        if (stationClick != null)
            Destroy(stationClick);
    }

    private bool HandleSecondCaseButton(string name)
    {
        if (name == "Action_case2")
        {
            secondSources.Clear();
            secondSelected = null;
            secondNotice = "";
            secondDecision = null;
            secondCompared = false;
            secondView = "brief";
            if (videoPlayer != null)
                videoPlayer.Stop();
            introScreen.SetActive(false);
            gameScreen.SetActive(false);
            endingScreen.SetActive(false);
            RenderSecondCase();
        }
        else if (name == "Case2_home")
        {
            if (secondCaseScreen != null)
            {
                secondCaseScreen.SetActive(false);
                Destroy(secondCaseScreen);
                secondCaseScreen = null;
            }
            ResetState();
            ShowIntro();
        }
        else if (name.StartsWith("Case2_view_", StringComparison.Ordinal))
        {
            secondView = name.Substring("Case2_view_".Length);
            secondNotice = "";
            RenderSecondCase();
        }
        else if (name.StartsWith("Case2_source_", StringComparison.Ordinal))
        {
            string source = name.Substring("Case2_source_".Length);
            if (source != "original" && source != "log" && source != "witness")
                return true;
            secondSources.Add(source);
            secondNotice = "Quelle gesichert. Prüfe ihren Kontext, bevor du Schlussfolgerungen ziehst.";
            RenderSecondCase();
        }
        else if (name.StartsWith("Case2_compare_", StringComparison.Ordinal))
        {
            string source = name.Substring("Case2_compare_".Length);
            if (source != "post" && !secondSources.Contains(source))
                return true;
            if (secondSelected == null)
            {
                secondSelected = source;
                secondNotice = "Erste Quelle ausgewählt. Wähle eine zweite.";
            }
            else if (secondSelected == source)
            {
                secondSelected = null;
                secondNotice = "Auswahl aufgehoben.";
            }
            else
            {
                bool match = PairKey(secondSelected, source) == PairKey("post", "original");
                secondSelected = null;
                if (match)
                {
                    secondCompared = true;
                    secondNotice = "Widerspruch gesichert: Der Repost blendet den Abholschein im Original aus.";
                }
                else
                    secondNotice = "Diese Quellen allein zeigen nicht, ob der Bildausschnitt etwas auslässt.";
            }
            RenderSecondCase();
        }
        else if (name.StartsWith("Case2_publish_", StringComparison.Ordinal))
        {
            string choice = name.Substring("Case2_publish_".Length);
            if (choice != "claim" && choice != "cautious" && choice != "evidence")
                return true;
            if (choice == "evidence" && (!secondCompared || !secondSources.Contains("log")))
            {
                secondNotice = "Vergleiche zuerst Repost und Original und prüfe das Abholprotokoll.";
                RenderSecondCase();
                return true;
            }
            secondDecision = choice;
            secondView = "ending";
            RenderSecondCase();
        }
        else
            return false;
        return true;
    }

    private void RenderSecondCase()
    {
        if (secondCaseScreen != null)
        {
            secondCaseScreen.SetActive(false);
            Destroy(secondCaseScreen);
        }
        secondCaseScreen = MakePanel(canvas.transform, "Fall 02", 0f, 0f, 1920f, 1080f, Hex("#182430")).gameObject;
        Transform root = secondCaseScreen.transform;
        MakePanel(root, "Station Header", 0f, 0f, 1920f, 74f, Hex("#263746"));
        MakePanel(root, "Amber Strip", 0f, 70f, 1920f, 4f, Hex("#c99e65"));
        AddTextAt(root, "Station Brand", "UN//CUT   /   FORENSIK-STATION", 34f, 15f, 580f, 42f, 20, Hex("#e8efeb"), FontStyle.Bold);
        AddTextAt(root, "Station Number", "AKTE 02  ·  DAS FOTO AUS DEM ARCHIV", 645f, 18f, 710f, 34f, 16, Hex("#d9c09b"), FontStyle.Bold);
        MakeButton(root, "Action_sound", stationMuted ? "Ambiente aus" : "Ambiente an", 1560f, 15f, 150f, 44f, Hex("#354958"), Hex("#e8efeb"), 14, TextAnchor.MiddleCenter);
        MakeButton(root, "Case2_home", "Fallauswahl", 1725f, 15f, 160f, 44f, Hex("#405360"), Hex("#e8efeb"), 14, TextAnchor.MiddleCenter);
        RectTransform rail = MakePanel(root, "Case Navigation", 0f, 74f, 300f, 1006f, Hex("#263543"));
        AddTextAt(rail, "Navigation Heading", "FALLVERLAUF", 28f, 50f, 245f, 30f, 14, Hex("#d9c09b"), FontStyle.Bold);
        string[] views = { "brief", "sources", "compare", "publish" };
        string[] labels = { "01   Fall sichten", "02   Quellen prüfen", "03   Widerspruch", "04   Entscheidung" };
        for (int i = 0; i < views.Length; i++)
            MakeButton(rail, "Case2_view_" + views[i], labels[i], 20f, 112f + i * 72f, 260f, 56f,
                secondView == views[i] ? Hex("#4b6a72") : Hex("#344754"), Hex("#e8efeb"), 16, TextAnchor.MiddleLeft);
        AddTextAt(rail, "Sources Count", "QUELLEN IN DER AKTE\n" + secondSources.Count + " / 3 geprüft", 28f, 490f, 245f, 80f, 17, Hex("#cbd9dc"), FontStyle.Bold);
        AddTextAt(rail, "Comparison Status", "BILDVERGLEICH\n" + (secondCompared ? "Widerspruch gesichert" : "Noch offen"), 28f, 610f, 245f, 80f, 16, Hex("#d9c09b"), FontStyle.Bold);
        AddTextAt(rail, "Fiction Note", "FIKTIVE REKONSTRUKTION\nAlle Personen und Ereignisse sind erfunden.", 28f, 860f, 245f, 90f, 14, Hex("#b4c3c9"));
        RectTransform content = MakePanel(root, "Case Content", 330f, 105f, 1545f, 850f, Hex("#20313e"));
        if (secondView == "brief") RenderSecondBrief(content);
        else if (secondView == "sources") RenderSecondSources(content);
        else if (secondView == "compare") RenderSecondCompare(content);
        else if (secondView == "publish") RenderSecondPublish(content);
        else RenderSecondEnding(content);
        AddTextAt(root, "Case Notice", secondNotice ?? "", 365f, 980f, 1450f, 62f, 17, Hex("#edc88f"), FontStyle.Bold);
        WireButtons(root);
        CanvasGroup transition = secondCaseScreen.AddComponent<CanvasGroup>();
        StartCoroutine(FadeSecondCase(transition));
    }

    private IEnumerator FadeSecondCase(CanvasGroup group)
    {
        group.alpha = 0.65f;
        while (group != null && group.gameObject.activeInHierarchy && group.alpha < 1f)
        {
            group.alpha = Mathf.Min(1f, group.alpha + Time.unscaledDeltaTime * 4f);
            yield return null;
        }
    }

    private void RenderSecondBrief(Transform parent)
    {
        AddTextAt(parent, "Heading", "Das Foto aus dem Archiv", 45f, 35f, 1300f, 65f, 38, Hex("#e8efeb"), FontStyle.Bold);
        AddTextAt(parent, "Subheading", "FALL 02   /   EIN FOTO. EIN VORWURF. EIN FEHLENDER RAND.", 48f, 105f, 1200f, 35f, 14, Hex("#d9c09b"), FontStyle.Bold);
        RectTransform image = MakePanel(parent, "Repost Reconstruction", 48f, 170f, 690f, 400f, Hex("#435663"));
        AddTextAt(image, "Repost Label", "SCHEMATISCHE REKONSTRUKTION  /  REPOST", 25f, 22f, 625f, 35f, 14, Hex("#e8efeb"), FontStyle.Bold);
        MakePanel(image, "Desk", 45f, 250f, 600f, 20f, Hex("#a39783"));
        MakePanel(image, "Laptop", 270f, 144f, 160f, 100f, Hex("#788d98"));
        MakePanel(image, "Person Head", 480f, 90f, 55f, 58f, Hex("#d2bca5"));
        MakePanel(image, "Person Body", 465f, 150f, 85f, 100f, Hex("#263746"));
        AddTextAt(image, "Photo caption", "ARCHIVRAUM   ·   NORA AM TISCH", 45f, 310f, 610f, 38f, 15, Hex("#e8efeb"), FontStyle.Bold);
        RectTransform post = MakePanel(parent, "Post", 780f, 170f, 700f, 400f, Hex("#344754"));
        AddTextAt(post, "Post Heading", "DER VIRALE POST", 30f, 28f, 630f, 35f, 14, Hex("#d9c09b"), FontStyle.Bold);
        AddTextAt(post, "Post Claim", "„Nora hat das Tablet\naus dem Archiv gestohlen!“", 30f, 85f, 630f, 125f, 29, Hex("#f2eee5"), FontStyle.Bold);
        AddTextAt(post, "Post Description", "Der Ausschnitt zeigt Nora neben dem Gerät. Der Beitrag behauptet einen Diebstahl – aber das Bild allein erklärt nicht, was danach geschah.", 30f, 235f, 625f, 120f, 18, Hex("#d2dcde"));
        AddTextAt(parent, "Mission", "AUFTRAG   /   Sichere Quellen, vergleiche den Ausschnitt und entscheide, was die Redaktion verantworten kann.", 48f, 620f, 1400f, 75f, 19, Hex("#d2dcde"));
        MakeButton(parent, "Case2_view_sources", "Quellen prüfen   →", 48f, 730f, 300f, 58f, Hex("#a9d8d7"), Hex("#14282c"), 18, TextAnchor.MiddleCenter);
    }

    private void RenderSecondSources(Transform parent)
    {
        AddTextAt(parent, "Heading", "Quellen sichern", 48f, 35f, 1300f, 65f, 38, Hex("#e8efeb"), FontStyle.Bold);
        AddTextAt(parent, "Instruction", "Jede Quelle liefert einen Teil des Bildes. Die Aussage bleibt eine ungeprüfte Erinnerung.", 48f, 110f, 1350f, 50f, 18, Hex("#cbd9dc"));
        AddSecondSource(parent, "original", "ORIGINALFOTO  /  REDAKTIONSARCHIV",
            "Der vollständige Bildrand zeigt neben dem Tablet einen Abholschein. Nora steht neben dem Tisch; eine Übergabe selbst ist nicht zu sehen.", 190f);
        AddSecondSource(parent, "log", "ABHOLPROTOKOLL  /  TECHNIK",
            "Das Tablet wurde um 16:15 zur Reparatur übergeben. Das Protokoll nennt Nora als beauftragte Abholerin.", 375f);
        AddSecondSource(parent, "witness", "AUSSAGE  /  HAUSMEISTER",
            "„Ich habe Nora mit dem Gerät Richtung Ausgang gehen sehen. Was auf dem Formular stand, konnte ich nicht erkennen.“", 560f);
        MakeButton(parent, "Case2_view_compare", "Zum Bildvergleich   →", 1160f, 760f, 320f, 55f, Hex("#a9d8d7"), Hex("#14282c"), 17, TextAnchor.MiddleCenter);
    }

    private void AddSecondSource(Transform parent, string id, string title, string description, float y)
    {
        bool found = secondSources.Contains(id);
        RectTransform card = MakePanel(parent, "Quelle " + id, 48f, y, 1430f, 150f, Hex("#344754"));
        MakePanel(card, "Source Accent", 0f, 0f, 5f, 150f, Hex("#c99e65"));
        AddTextAt(card, "Source Heading", title, 26f, 17f, 1020f, 32f, 15, Hex("#d9c09b"), FontStyle.Bold);
        AddTextAt(card, "Source Description", found ? description : "Quelle öffnen und ihren Inhalt in der Akte sichern.", 26f, 58f, 1020f, 72f, 17, Hex("#e8efeb"));
        Button button = MakeButton(card, "Case2_source_" + id, found ? "Gesichert" : "Quelle öffnen", 1120f, 50f, 260f, 55f, Hex("#4b6a72"), Hex("#e8efeb"), 16, TextAnchor.MiddleCenter);
        button.interactable = !found;
    }

    private void RenderSecondCompare(Transform parent)
    {
        AddTextAt(parent, "Heading", "Quellen gegenüberstellen", 48f, 35f, 1300f, 65f, 38, Hex("#e8efeb"), FontStyle.Bold);
        AddTextAt(parent, "Instruction", "Welche zwei Quellen zeigen, dass der Repost entscheidenden Kontext ausblendet? Wähle zwei Karten.", 48f, 110f, 1370f, 60f, 18, Hex("#cbd9dc"));
        AddCompareCard(parent, "post", "REPOST", "Zugeschnittener Bildausschnitt und Diebstahlsbehauptung.", 48f, 210f);
        AddCompareCard(parent, "original", "ORIGINALFOTO", secondSources.Contains("original") ? "Der vollständige Bildrand enthält einen Abholschein." : "Noch nicht gesichert – öffne die Quelle.", 760f, 210f);
        AddCompareCard(parent, "log", "ABHOLPROTOKOLL", secondSources.Contains("log") ? "Beauftragung und Übergabe zur Reparatur sind dokumentiert." : "Noch nicht gesichert – öffne die Quelle.", 48f, 430f);
        AddCompareCard(parent, "witness", "ZEUGENAUSSAGE", secondSources.Contains("witness") ? "Beobachtet wurde der Weg zum Ausgang, nicht der Inhalt des Formulars." : "Noch nicht gesichert – öffne die Quelle.", 760f, 430f);
        AddTextAt(parent, "Comparison Result", secondCompared ? "WIDERSPRUCH GESICHERT  /  Der Abholschein fehlt im Repost." : "OFFEN  /  Vergleiche den Repost mit einer unabhängigen Quelle.", 48f, 680f, 1350f, 48f, 18, Hex("#d9c09b"), FontStyle.Bold);
        MakeButton(parent, "Case2_view_publish", "Zur Entscheidung   →", 1160f, 760f, 320f, 55f, Hex("#a9d8d7"), Hex("#14282c"), 17, TextAnchor.MiddleCenter);
    }

    private void AddCompareCard(Transform parent, string id, string title, string description, float x, float y)
    {
        Button card = MakeButton(parent, "Case2_compare_" + id, title + "\n\n" + description, x, y, 670f, 170f,
            secondSelected == id ? Hex("#527b7d") : Hex("#344754"), Hex("#e8efeb"), 17, TextAnchor.MiddleLeft);
        card.interactable = id == "post" || secondSources.Contains(id);
    }

    private void RenderSecondPublish(Transform parent)
    {
        AddTextAt(parent, "Heading", "Redaktionelle Entscheidung", 48f, 35f, 1300f, 65f, 38, Hex("#e8efeb"), FontStyle.Bold);
        AddTextAt(parent, "Instruction", "Was lässt sich wirklich belegen? Wähle, wie eure Redaktion mit dem Vorwurf umgeht.", 48f, 110f, 1380f, 50f, 18, Hex("#cbd9dc"));
        AddSecondChoice(parent, "claim", "A  /  VORWURF ÜBERNEHMEN", "Den Diebstahl als Tatsache verbreiten, obwohl das Foto allein keine Absicht zeigt.", 200f, true);
        AddSecondChoice(parent, "cautious", "B  /  VORSICHTIG BERICHTEN", "Den viralen Vorwurf benennen, aber die Schuldfrage ausdrücklich offenlassen.", 375f, true);
        AddSecondChoice(parent, "evidence", "C  /  KONTEXT VERÖFFENTLICHEN", "Repost und Original vergleichen und die dokumentierte Abholung als Quelle nennen.", 550f, secondCompared && secondSources.Contains("log"));
        AddTextAt(parent, "Evidence Requirements", "Für C: Repost mit Originalfoto vergleichen und Abholprotokoll sichern.", 48f, 755f, 1350f, 45f, 16, Hex("#d9c09b"));
    }

    private void AddSecondChoice(Transform parent, string id, string title, string description, float y, bool enabled)
    {
        RectTransform card = MakePanel(parent, "Entscheidung " + id, 48f, y, 1430f, 145f, Hex("#344754"));
        AddTextAt(card, "Title", title, 25f, 18f, 1000f, 30f, 17, Hex("#e8efeb"), FontStyle.Bold);
        AddTextAt(card, "Description", description, 25f, 58f, 1000f, 68f, 16, Hex("#cbd9dc"));
        Button button = MakeButton(card, "Case2_publish_" + id, enabled ? "Auswählen" : "Noch gesperrt", 1120f, 45f, 260f, 55f, Hex("#4b6a72"), Hex("#e8efeb"), 16, TextAnchor.MiddleCenter);
        button.interactable = enabled;
    }

    private void RenderSecondEnding(Transform parent)
    {
        string heading = secondDecision == "claim" ? "Der falsche Verdacht" : secondDecision == "evidence" ? "Der fehlende Bildrand" : "Die offene Frage";
        string outcome = secondDecision == "claim"
            ? "Der Vorwurf verbreitet sich. Nora wird beschuldigt, obwohl die Redaktion die Übergabe nicht geprüft hat. Eine spätere Richtigstellung erreicht nicht alle."
            : secondDecision == "evidence"
                ? "Die Redaktion zeigt den ausgelassenen Abholschein und verweist auf das Protokoll. Der Diebstahlsvorwurf ist nicht belegt; das Gerät wurde zur Reparatur übergeben."
                : "Die Redaktion beschreibt den Vorwurf, ohne ihn zu bestätigen. Das verhindert eine unbelegte Anschuldigung, lässt aber den Kontext zunächst offen.";
        AddTextAt(parent, "Ending Label", "AKTE 02  /  FOLGEN", 48f, 45f, 1000f, 35f, 15, Hex("#d9c09b"), FontStyle.Bold);
        AddTextAt(parent, "Ending Title", heading, 48f, 115f, 1350f, 85f, 44, Hex("#e8efeb"), FontStyle.Bold);
        AddTextAt(parent, "Ending Body", outcome, 48f, 235f, 1330f, 175f, 23, Hex("#d2dcde"));
        RectTransform reveal = MakePanel(parent, "Auflösung", 48f, 460f, 1380f, 170f, Hex("#344754"));
        AddTextAt(reveal, "Reveal", "AUFLÖSUNG  /  Das Original zeigt einen Abholschein. Das Technikprotokoll dokumentiert die beauftragte Übergabe zur Reparatur. Ein zugeschnittenes Bild belegt keinen Diebstahl.", 26f, 26f, 1310f, 120f, 18, Hex("#e8efeb"));
        MakeButton(parent, "Action_case2", "Fall erneut spielen", 48f, 730f, 300f, 60f, Hex("#a9d8d7"), Hex("#14282c"), 17, TextAnchor.MiddleCenter);
        MakeButton(parent, "Case2_home", "Zur Fallauswahl", 370f, 730f, 300f, 60f, Hex("#405360"), Hex("#e8efeb"), 17, TextAnchor.MiddleCenter);
    }
}
