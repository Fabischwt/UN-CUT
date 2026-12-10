using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class UncutGame
{
    private sealed class ReportClaim
    {
        public readonly string id, text, kind;
        public readonly string[] proof;
        public ReportClaim(string id, string text, string kind, params string[] proof)
        {
            this.id = id;
            this.text = text;
            this.kind = kind;
            this.proof = proof;
        }
    }

    private sealed class ReportResult
    {
        public int accuracy, fairness, tempo, total, backed;
        public bool exculpated;
        public string type;
    }

    private static readonly ReportClaim[] Claims =
    {
        new ReportClaim("take", "Im Clip nimmt Lina einen Umschlag aus der Spendenkasse.", "true", "viral", "take-observation", "archive"),
        new ReportClaim("theft", "Lina hat 800 Euro Spendengeld gestohlen.", "false"),
        new ReportClaim("cut", "Der virale Clip schneidet ab, was davor und danach passiert.", "true", "archive", "gesture", "exit-observation"),
        new ReportClaim("request", "Eine Lehrkraft bat Lina, den Umschlag wegzubringen.", "true", "memo"),
        new ReportClaim("handover", "Der Umschlag wurde um 17:48 im Sekretariat abgegeben.", "true", "handover"),
        new ReportClaim("caught", "Lina wurde erwischt und musste das Geld zurückgeben.", "false"),
        new ReportClaim("amount", "In der Kasse lagen 764 Euro, nicht 800 Euro.", "true", "tally"),
        new ReportClaim("source", "Die Zahl 800 Euro stammt aus einem weitergeleiteten Account.", "true", "source"),
        new ReportClaim("audio", "Die dramatische Tonspur wurde erst beim Repost ergänzt.", "true", "audio", "audio-observation"),
        new ReportClaim("open", "Ob Lina etwas falsch gemacht hat, ist bisher nicht belegt.", "hedge")
    };

    private readonly Dictionary<string, string> report = new Dictionary<string, string>();
    [SerializeField] private Text clockText;
    [SerializeField] private Text objectiveText;
    private int elapsedMinutes;
    private int reportPage;
    private bool deadlineReached;
    private bool linaHarmed;
    private ReportResult reportResult;
    private GameObject reportDetails;

    private void ResetReportAndClock()
    {
        report.Clear();
        reportPage = 0;
        elapsedMinutes = 0;
        deadlineReached = false;
        linaHarmed = false;
        reportResult = null;
        if (reportDetails != null)
        {
            reportDetails.SetActive(false);
            Destroy(reportDetails);
            reportDetails = null;
        }
    }

    private string ClockLabel()
    {
        int time = 17 * 60 + 42 + elapsedMinutes;
        return (time / 60).ToString("00") + ":" + (time % 60).ToString("00");
    }

    private void SpendMinutes(int cost)
    {
        if (published || deadlineReached)
            return;
        int before = elapsedMinutes;
        elapsedMinutes = Mathf.Min(48, elapsedMinutes + cost);
        if (before < 18 && elapsedMinutes >= 18)
            AppendChat("Noah  ·  18:00: Ein Lokalblog übernimmt den Clip.");
        if (before < 33 && elapsedMinutes >= 33)
        {
            linaHarmed = true;
            AppendChat("Lina  ·  18:15: Ich werde wegen des Clips angefeindet.");
        }
        if (elapsedMinutes >= 48)
        {
            deadlineReached = true;
            tab = "publish";
            notice = "18:30  ·  Redaktionsschluss. Veröffentliche jetzt deinen Bericht.";
            AppendChat("Maya  ·  Redaktionsschluss: Für weitere Recherche ist keine Zeit.");
        }
    }

    private string NextStep()
    {
        if (published || deadlineReached) return "publish";
        if (!evidence.Contains("take-observation") && !evidence.Contains("gesture")
            && !evidence.Contains("exit-observation") && !evidence.Contains("audio-observation")) return "video";
        if (researched.Count == 0) return "desk";
        if (connections.Count == 0) return "board";
        if (!timelineCorrect && AvailableEvents().Count >= 3) return "timeline";
        if (actions > 0) return "desk";
        return "publish";
    }

    private void RefreshGuidance()
    {
        if (clockText != null)
            clockText.text = ClockLabel() + "  /  18:30";
        if (objectiveText == null)
            return;
        string step = NextStep();
        string instruction = step == "video" ? "Im Clip einen Moment sichern."
            : step == "desk" ? "Recherche wählen oder fortsetzen."
            : step == "board" ? "Zwei passende Hinweise verbinden."
            : step == "timeline" ? "Ereignisse zeitlich ordnen."
            : deadlineReached ? "Redaktionsschluss: Bericht veröffentlichen."
            : "Bericht mit Belegen zusammenstellen.";
        objectiveText.text = "NÄCHSTER SCHRITT\n\n" + instruction;
    }

    private bool HandleReportButton(string name)
    {
        if (name == "Action_next")
        {
            tab = NextStep();
            notice = "";
            RenderWorkspace();
        }
        else if (name.StartsWith("Kim_", StringComparison.Ordinal))
        {
            if (published)
                return true;
            string kind = name.Substring(4);
            if (kind == "time")
                AppendChat("Kim  ·  " + ClockLabel() + ". Noch " + (48 - elapsedMinutes) + " Minuten bis zum Redaktionsschluss.");
            else if (kind == "next")
            {
                RefreshGuidance();
                AppendChat("Kim  ·  " + objectiveText.text.Replace("NÄCHSTER SCHRITT\n\n", ""));
            }
            else if (kind == "tip")
            {
                if (tab == "publish")
                {
                    ReportResult result = EvaluateReport();
                    AppendChat("Kim  ·  Belegte Fakten: " + result.backed + " von 5. Prüfe, ob jeder Beleg zur Aussage passt und entlastende Hinweise enthalten sind.");
                    SpendMinutes(3);
                }
                else
                {
                    string hint = tab == "video" ? "Sichere im viralen Clip den Griff zum Umschlag zwischen Sekunde 1 und 5."
                        : tab == "desk" ? "Archiv und Sekretariat helfen, den fehlenden Kontext zu prüfen."
                        : tab == "board" ? "Welche Quelle erklärt, was der Clip allein offenlässt?"
                        : tab == "timeline" ? "Überlege, was vor dem Griff und was nach der Übergabe geschah."
                        : "Aussagen sind Hinweise; vergleiche sie mit unabhängigen Dokumenten.";
                    AppendChat("Kim  ·  " + hint);
                    SpendMinutes(2);
                }
            }
            RefreshShell();
            RenderWorkspace();
        }
        else if (name == "Report_page")
        {
            reportPage = 1 - reportPage;
            RenderWorkspace();
        }
        else if (name.StartsWith("Report_claim_", StringComparison.Ordinal))
        {
            string id = name.Substring("Report_claim_".Length);
            if (published || Array.Find(Claims, claim => claim.id == id) == null)
                return true;
            if (report.ContainsKey(id)) report.Remove(id);
            else report.Add(id, "");
            RenderWorkspace();
        }
        else if (name.StartsWith("Report_proof_", StringComparison.Ordinal))
        {
            string id = name.Substring("Report_proof_".Length);
            if (published || !report.ContainsKey(id))
                return true;
            int current = evidence.IndexOf(report[id]);
            report[id] = current + 1 < evidence.Count ? evidence[current + 1] : "";
            RenderWorkspace();
        }
        else if (name == "Report_publish")
        {
            if (published || report.Count == 0)
                return true;
            reportResult = EvaluateReport();
            Publish(reportResult.type);
        }
        else if (name == "Report_delay")
        {
            if (published || deadlineReached)
                return true;
            reportResult = new ReportResult { accuracy = -1, fairness = linaHarmed ? 25 : 40, tempo = 0, total = linaHarmed ? 25 : 35, type = "delay" };
            Publish("delay");
        }
        else if (name == "Action_report_details")
            ShowReportDetails();
        else if (name == "Report_preview")
            ShowReportPreview();
        else if (name == "Report_details_close")
        {
            if (reportDetails != null)
            {
                reportDetails.SetActive(false);
                Destroy(reportDetails);
                reportDetails = null;
            }
        }
        else
            return false;
        return true;
    }

    private void RenderReportBuilder()
    {
        if (published)
        {
            RenderLegacyPublish();
            return;
        }
        AddTextAt(workspace, "Report Intro", "Aussage wählen; Belegfeld mehrfach anklicken, um die gesicherten Quellen durchzugehen. Die Vorschau zeigt deinen Bericht.", 50f, 85f, 1120f, 52f, 16, Hex("#dce5e1"));
        AddTextAt(workspace, "Report Page", "AUSSAGEN  /  SEITE " + (reportPage + 1) + " VON 2", 50f, 145f, 720f, 30f, 13, Hex("#d9c09b"), FontStyle.Bold);
        for (int i = reportPage * 5; i < reportPage * 5 + 5; i++)
        {
            ReportClaim claim = Claims[i];
            bool selected = report.ContainsKey(claim.id);
            float y = 185f + (i % 5) * 112f;
            MakeButton(workspace, "Report_claim_" + claim.id, (selected ? "☑  " : "□  ") + claim.text,
                50f, y, 735f, 95f, selected ? Hex("#355b50") : Hex("#182120"), Hex("#e8efeb"), 15, TextAnchor.MiddleLeft);
            string chosen = selected ? report[claim.id] : "";
            string proofLabel = claim.kind == "hedge" ? "Kein Beleg nötig" : chosen == "" ? "Beleg wählen →" : EvidenceCards[chosen].title;
            Button proof = MakeButton(workspace, "Report_proof_" + claim.id, proofLabel,
                800f, y, 380f, 95f, Hex("#405360"), Hex("#e8efeb"), 14, TextAnchor.MiddleLeft);
            proof.interactable = selected && claim.kind != "hedge";
        }
        MakeButton(workspace, "Report_page", reportPage == 0 ? "Weitere Aussagen  →" : "←  Erste Aussagen",
            50f, 765f, 260f, 48f, Hex("#405360"), Hex("#e8efeb"), 15, TextAnchor.MiddleCenter);
        AddTextAt(workspace, "Report Preview", "BERICHT  /  " + report.Count + " Aussagen ausgewählt", 50f, 830f, 480f, 40f, 15, Hex("#dce5e1"));
        MakeButton(workspace, "Report_preview", "Vorschau ansehen", 520f, 820f, 250f, 50f, Hex("#405360"), Hex("#e8efeb"), 14, TextAnchor.MiddleCenter);
        Button submit = MakeButton(workspace, "Report_publish", "Bericht veröffentlichen", 820f, 765f, 360f, 50f, Hex("#8fcdbd"), Hex("#10201c"), 16, TextAnchor.MiddleCenter);
        submit.interactable = report.Count > 0;
        Button delay = MakeButton(workspace, "Report_delay", "Vorerst nichts veröffentlichen", 820f, 830f, 360f, 50f, Hex("#405360"), Hex("#e8efeb"), 14, TextAnchor.MiddleCenter);
        delay.interactable = !deadlineReached;
    }

    private void ShowReportPreview()
    {
        StringBuilder preview = new StringBuilder();
        foreach (ReportClaim claim in Claims)
        {
            if (!report.ContainsKey(claim.id)) continue;
            preview.Append(claim.text);
            if (claim.kind != "hedge")
                preview.Append("  /  ").Append(report[claim.id] == "" ? "ohne Beleg" : EvidenceCards[report[claim.id]].title);
            preview.Append("\n\n");
        }
        reportDetails = MakePanel(canvas.transform, "Berichtsvorschau", 120f, 100f, 1680f, 860f, Hex("#20313e")).gameObject;
        reportDetails.GetComponent<Image>().raycastTarget = true;
        AddTextAt(reportDetails.transform, "Preview Heading", "BERICHTSVORSCHAU  /  " + ClockLabel() + " UHR", 45f, 35f, 1400f, 50f, 26, Hex("#e8efeb"), FontStyle.Bold);
        AddTextAt(reportDetails.transform, "Preview List", preview.Length == 0 ? "Noch keine Aussagen ausgewählt." : preview.ToString(), 45f, 110f, 1550f, 650f, 17, Hex("#e8efeb"));
        MakeButton(reportDetails.transform, "Report_details_close", "Zurück", 45f, 780f, 220f, 52f, Hex("#8fcdbd"), Hex("#10201c"), 16, TextAnchor.MiddleCenter);
        WireButtons(reportDetails.transform);
    }

    private string Verdict(ReportClaim claim)
    {
        if (claim.kind == "false") return "Falschbehauptung";
        if (claim.kind == "hedge") return "Einschränkung";
        return Array.IndexOf(claim.proof, report[claim.id]) >= 0 ? "Belegt" : "Nicht belegt";
    }

    private ReportResult EvaluateReport()
    {
        int backed = 0, unbacked = 0, falseCount = 0, hedge = 0;
        bool request = false, handover = false, cut = false;
        foreach (ReportClaim claim in Claims)
        {
            if (!report.ContainsKey(claim.id)) continue;
            string verdict = Verdict(claim);
            if (verdict == "Belegt")
            {
                backed++;
                if (claim.id == "request") request = true;
                if (claim.id == "handover") handover = true;
                if (claim.id == "cut") cut = true;
            }
            else if (verdict == "Nicht belegt") unbacked++;
            else if (verdict == "Falschbehauptung") falseCount++;
            else hedge++;
        }
        bool exculpated = request && handover;
        float accuracy = 100f * Mathf.Min(backed, 5) / 5f - 20 * unbacked - 40 * falseCount;
        if (!exculpated) accuracy = Mathf.Min(accuracy, 60f);
        if (falseCount > 0) accuracy = Mathf.Min(accuracy, 20f);
        int a = Mathf.Clamp(Mathf.FloorToInt(accuracy + 0.5f), 0, 100);
        int f = Mathf.Clamp(30 + (request ? 30 : 0) + (handover ? 30 : 0) + (cut ? 10 : 0)
            + (hedge > 0 && !exculpated ? 20 : 0) - 60 * falseCount - (linaHarmed ? 15 : 0), 0, 100);
        int pace = elapsedMinutes <= 36 ? 100 : elapsedMinutes <= 42 ? 80 : elapsedMinutes < 48 ? 60 : 40;
        int tempo = Mathf.Clamp(Mathf.FloorToInt(pace * a / 100f + 0.5f), 0, 100);
        bool rushed = !exculpated && (researched.Count < 2 || backed < 3 || unbacked > backed);
        return new ReportResult
        {
            accuracy = a, fairness = f, tempo = tempo,
            total = Mathf.Clamp(Mathf.FloorToInt(a * 0.55f + f * 0.3f + tempo * 0.15f + 0.5f), 0, 100),
            backed = backed, exculpated = exculpated,
            type = falseCount > 0 ? "claim" : exculpated ? "evidence" : rushed ? "rushed" : "cautious"
        };
    }

    private string ScoreSummary()
    {
        if (reportResult == null) return "";
        string accuracy = reportResult.accuracy < 0 ? "–" : reportResult.accuracy.ToString();
        return "\nBEWERTUNG   " + reportResult.total + " / 100   ·   Genauigkeit " + accuracy
            + "   ·   Fairness " + reportResult.fairness + "   ·   Tempo " + reportResult.tempo;
    }

    private void ShowReportDetails()
    {
        if (reportResult == null) return;
        reportDetails = MakePanel(canvas.transform, "Berichtsauswertung", 120f, 100f, 1680f, 860f, Hex("#20313e")).gameObject;
        reportDetails.GetComponent<Image>().raycastTarget = true;
        AddTextAt(reportDetails.transform, "Details Heading", "BERICHTSAUSWERTUNG  /  " + reportResult.total + " PUNKTE", 45f, 35f, 1400f, 50f, 26, Hex("#e8efeb"), FontStyle.Bold);
        StringBuilder details = new StringBuilder();
        foreach (ReportClaim claim in Claims)
        {
            if (!report.ContainsKey(claim.id)) continue;
            details.Append(Verdict(claim)).Append("  ·  ").Append(claim.text);
            if (claim.kind != "hedge")
                details.Append("  /  ").Append(report[claim.id] == "" ? "kein Beleg" : EvidenceCards[report[claim.id]].title);
            details.Append("\n\n");
        }
        AddTextAt(reportDetails.transform, "Details List", details.Length == 0 ? "Kein Bericht veröffentlicht." : details.ToString(), 45f, 110f, 1550f, 650f, 17, Hex("#e8efeb"));
        MakeButton(reportDetails.transform, "Report_details_close", "Zurück", 45f, 780f, 220f, 52f, Hex("#8fcdbd"), Hex("#10201c"), 16, TextAnchor.MiddleCenter);
        WireButtons(reportDetails.transform);
    }
}
