using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// UN//CUT – all story content, ported 1:1 from cases.js. UncutGame is the engine and contains no case text.
namespace Uncut
{
    [System.Serializable]
    public class FeedLine
    {
        public string who, avatar, text;
        public FeedLine(string who, string avatar, string text) { this.who = who; this.avatar = avatar; this.text = text; }
    }

    [System.Serializable]
    public class IntroData
    {
        public string time, stamp, sender, avatar, preview, closing, titleLine1, titleLine2, copy;
        public string[] messages, stats;
    }

    [System.Serializable]
    public class VideoFile
    {
        public string key, file, label, chip, unlock, lockToast, noteTitle, note;
        public float duration;
    }

    [System.Serializable]
    public class Evidence
    {
        public string id, title, type, summary, description, icon;
    }

    [System.Serializable]
    public class EvidenceGroup
    {
        public string title;
        public string[] ids;
    }

    public class Clue
    {
        public string id, label, where, evidence, toastLabel;
        public Dictionary<string, Vector2> windows = new Dictionary<string, Vector2>();
        // Where in the picture the clue is (normalised 0..1, y from the top) per clip version. None = anywhere.
        public Dictionary<string, Rect> regions = new Dictionary<string, Rect>();
    }

    [System.Serializable]
    public class ResearchAction
    {
        public string id, title, detail, icon, who, avatar, message, kim;
        public string[] gives;
    }

    [System.Serializable]
    public class TimelineEvent
    {
        public string id, label, evidence;
        public int order;
    }

    [System.Serializable]
    public class Claim
    {
        public string id, text, truth, why;
        public bool triggersAccusation;
        public string[] proof = new string[0];
    }

    [System.Serializable]
    public class Connection
    {
        public string a, b, text;
        public Connection(string a, string b, string text) { this.a = a; this.b = b; this.text = text; }
    }

    [System.Serializable]
    public class ClockEvent
    {
        public int at;
        public bool harm, deadline;
        public FeedLine feed;
        public string toast;
    }

    [System.Serializable]
    public class StoryBeat
    {
        public bool rumor;
        public FeedLine feed;
    }

    public class Outcome
    {
        public string[][] events;
        public FeedLine reaction, followUp;
        public string title, subtitle, text;
    }

    [System.Serializable]
    public class CaseTexts
    {
        public string deadlineObjective, researchPrompt, videoIntro, videoFirst, videoLocked, videoOnViral, videoMore,
            timelineIntro, timelineLocked, timelineSolved, timelineWrong, falseNote, exculpatoryHeld, coreQuestion,
            harmedHint, fairnessHint, publishHint;
        public string[] upcoming;
    }

    [System.Serializable]
    public class CaseTips
    {
        // video(has, clue), research(done)
        public Func<Func<string, bool>, Func<string, bool>, string> video;
        public Func<Func<string, bool>, string> research;
        public string timelineMissing, timelineOrder, reportStart;
    }

    [System.Serializable]
    public class Correction { public string evidence, text, report; }
    [System.Serializable]
    public class Twist { public string heading, first, found, noteEvidence, note; }

    public class ReportEntry
    {
        public Claim claim;
        public string proof;
        public string verdict; // backed | unbacked | false | hedge
    }

    [System.Serializable]
    public class CaseData
    {
        public string id, next, chip, label, amount, deadlineLabel, kimIntro, poster, contextClaim;
        public int startMinute;
        public string[] ticks;
        public bool showEnvelope;
        public ProgressionConditions progression = new ProgressionConditions();
        public IntroData intro;
        public List<FeedLine> feed;
        public List<VideoFile> videoFiles;
        public Dictionary<string, Evidence> evidence;
        public List<EvidenceGroup> groups;
        public List<Clue> clues;
        public string[] checklistOrder;
        public List<ResearchAction> research;
        public List<TimelineEvent> timeline;
        public List<Claim> claims;
        public List<KeyValuePair<string, string>> exculpation; // claim id -> evidence id
        public string falseOutcome;
        public Func<List<string>, string> headline;
        public List<Connection> connections;
        public List<ClockEvent> clockEvents;
        public List<StoryBeat> story;
        public CaseTexts text;
        public CaseTips tips;
        public Dictionary<string, Outcome> outcomes;
        public Correction correction;
        public Twist twist;

        // Phase 2
        public ReverseSearch reverse;
        public Dictionary<string, Interview> interviews = new Dictionary<string, Interview>();
        public KimError kimError;
        public string[] networkGroups;

        public VideoFile Video(string key) => videoFiles.FirstOrDefault(v => v.key == key);
        public ResearchAction Research(string rid) => research.FirstOrDefault(r => r.id == rid);
    }

    public static partial class Cases
    {
        static Evidence Ev(string id, string title, string type, string summary, string description, string icon)
            => new Evidence { id = id, title = title, type = type, summary = summary, description = description, icon = icon };

        static Dictionary<string, Evidence> EvDict(params Evidence[] list) => list.ToDictionary(e => e.id);

        static Clue Cl(string id, string label, string where, string evidence, string toastLabel, params (string, float, float)[] windows)
        {
            var c = new Clue { id = id, label = label, where = where, evidence = evidence, toastLabel = toastLabel };
            foreach (var (k, a, b) in windows) c.windows[k] = new Vector2(a, b);
            return c;
        }

        static Outcome Out(string title, string subtitle, string text, FeedLine reaction, FeedLine followUp, params string[][] events)
            => new Outcome { title = title, subtitle = subtitle, text = text, reaction = reaction, followUp = followUp, events = events };

        static string[] E3(string t, string l, string d) => new[] { t, l, d };
        static FeedLine F(string who, string avatar, string text) => new FeedLine(who, avatar, text);

        public static readonly List<CaseData> All = new List<CaseData> { ExtendC1(BuildC1()), ExtendC2(BuildC2()), BuildC3(), BuildC4() };
        public static CaseData Get(string id) => All.First(c => c.id == id);

        static CaseData BuildC1()
        {
            return new CaseData
            {
                id = "c1",
                next = "c2",
                chip = "Fall 01 · 800 Euro",
                label = "FALL 01 · 800 EURO",
                amount = "800 EURO",
                startMinute = 17 * 60 + 42,
                ticks = new[] { "18:00", "18:15" },
                deadlineLabel = "18:30",
                intro = new IntroData
                {
                    time = "17:42", stamp = "17:42:06", sender = "Ben", avatar = "ben",
                    messages = new[] { "Bitte sag mir, dass du das gesehen hast.", "Es geht gerade komplett viral." },
                    preview = "LINA KLAUT 800 € SPENDENGELD?!",
                    stats = new[] { "◉ 2.4k", "↗ 318", "♡ 96" },
                    closing = "Die Redaktion braucht eine Einschätzung.",
                    titleLine1 = "Was du siehst,", titleLine2 = "ist nicht alles.",
                    copy = "Ein sechssekündiger Clip. Eine Anschuldigung. Und eine Schülerin, deren Leben gerade zum Gesprächsthema wird."
                },
                feed = new List<FeedLine>
                {
                    F("Ben", "ben", "Bitte sag mir, dass du das gesehen hast."),
                    F("Ben", "ben", "Es geht gerade komplett viral."),
                    F("Ben", "ben", "Kannst du rausfinden, was wirklich passiert ist?")
                },
                kimIntro = "Hi, ich bin Kim, die Redaktions-KI. Ich sehe nur, was du gesammelt hast. Unten kannst du mich jederzeit fragen.",
                poster = "video-poster",
                showEnvelope = true,
                videoFiles = new List<VideoFile>
                {
                    new VideoFile { key = "viral", file = "viral_clip.mp4", label = "VIRALER REPOST", duration = 6, chip = "Viral · 6 s", noteTitle = "Kurzer Ausschnitt", note = "Lina nimmt einen Umschlag; der Clip endet abrupt." },
                    new VideoFile { key = "extended", file = "extended_clip.mp4", label = "VERLÄNGERTER AUSSCHNITT", duration = 12, chip = "Länger · 12 s", unlock = "archive", lockToast = "Fordere erst die Archivaufnahme an.", noteTitle = "Längere Aufnahme", note = "Mehr vom Ablauf vor und nach dem viralen Moment." },
                    new VideoFile { key = "full", file = "original_full.mp4", label = "ORIGINAL · ARCHIV", duration = 18, chip = "Original · 18 s", unlock = "archive", lockToast = "Fordere erst die Archivaufnahme an.", noteTitle = "Längere Aufnahme", note = "Mehr vom Ablauf vor und nach dem viralen Moment." },
                    new VideoFile { key = "repost", file = "audio_repost.mp4", label = "REPOST MIT NACHTRÄGLICHEM TON", duration = 6, chip = "Nachvertont · 6 s", unlock = "audio", lockToast = "Prüfe zunächst die Herkunft der Tonspur.", noteTitle = "Nachvertont", note = "Zusätzliche Tonspur im Vergleich zum Original." }
                },
                evidence = EvDict(
                    Ev("viral", "Der virale Sechs-Sekunden-Clip", "Video · 17:42", "Lina nimmt einen Umschlag.", "Lina nimmt einen Umschlag aus der Kasse. Der Clip endet, bevor sie den Raum verlässt.", "▷"),
                    Ev("archive", "Die vollständige Archivaufnahme", "Video · Originaldatei", "Zeigt mehr vom Ablauf vor und danach.", "Der längere Ausschnitt zeigt den Raum vor und nach dem viralen Moment.", "▣"),
                    Ev("memo", "Mayas Nachricht aus dem Sekretariat", "Nachricht · Maya", "Eine Lehrkraft bat Lina, den Umschlag wegzubringen.", "Eine Lehrkraft bat Lina, den Umschlag wegen des defekten Schlosses ins Sekretariat zu bringen.", "✉"),
                    Ev("handover", "Übergabeprotokoll", "Dokument · 17:48", "Die Übergabe wurde im Sekretariat dokumentiert.", "Im Sekretariat wurde der verschlossene Umschlag um 17:48 von Frau Demir entgegengenommen.", "▤"),
                    Ev("tally", "Abgleich der Spendensumme", "Kassenliste · intern", "Zwischensumme: 764 Euro, nicht 800.", "Die bestätigte Zwischensumme betrug 764 Euro. Der Post nennt 800 Euro ohne Beleg.", "€"),
                    Ev("audio", "Vergleich der Tonspuren", "Dateivergleich", "Die dramatische Tonspur kam erst im Repost dazu.", "Die dramatische Tonspur fehlt in der Originaldatei. Sie wurde erst im neu geposteten Schnitt ergänzt.", "≋"),
                    Ev("gesture", "Zweite Person im Originalvideo", "Eigene Beobachtung", "Eine Geste ist sichtbar; ihre Bedeutung bleibt offen.", "Vor dem Griff ist eine weitere Person mit auffälliger Geste zu sehen. Die Bedeutung ist damit noch nicht geklärt.", "⌖"),
                    Ev("take-observation", "Umschlag im Ausschnitt", "Eigene Beobachtung", "Der Clip zeigt die Entnahme, nicht den Kontext.", "Im Clip ist die Entnahme sichtbar – nicht, wem das Geld gehört oder was danach geschieht.", "⌕"),
                    Ev("exit-observation", "Weg aus der Aufnahme", "Eigene Beobachtung", "Was nach der Tür geschieht, ist nicht zu sehen.", "Lina bewegt sich zur Tür; was sie anschließend mit dem Umschlag tut, bleibt außerhalb des Bildes.", "⇢"),
                    Ev("audio-observation", "Tonspur im Repost", "Eigene Beobachtung", "Der Ton verstärkt den Eindruck, belegt aber keinen Diebstahl.", "Die neue Tonspur verstärkt den Eindruck von Dramatik, ist aber kein eigenständiger Beleg für Diebstahl.", "≋"),
                    Ev("source", "Ursprung des Reposts", "Quellenprüfung · Noah", "Betrag und Ton stammen aus einem weitergeleiteten Account.", "Noah bestätigt: Die Zahl und die Tonspur kamen aus einem weitergeleiteten Account, nicht aus der Aufnahme.", "↗")
                ),
                groups = new List<EvidenceGroup>
                {
                    new EvidenceGroup { title = "Videos & Ton", ids = new[] { "viral", "archive", "audio" } },
                    new EvidenceGroup { title = "Dokumente & Quellen", ids = new[] { "memo", "handover", "tally", "source" } },
                    new EvidenceGroup { title = "Eigene Beobachtungen", ids = new[] { "take-observation", "gesture", "exit-observation", "audio-observation" } }
                },
                clues = new List<Clue>
                {
                    Cl("teacher", "Zweite Person vor dem Griff", "im längeren Clip oder Original", "gesture", "Zweite Person vor dem Griff", ("full", 0, 4), ("extended", 0, 2)),
                    Cl("envelope", "Der Umschlag wird entnommen", "im viralen Clip", "take-observation", null, ("viral", 1, 5.9f), ("full", 7, 11), ("extended", 4, 8)),
                    Cl("exit", "Weg des Umschlags", "am Ende des längeren Clips", "exit-observation", "Weg des Umschlags bleibt unbekannt", ("full", 11, 17), ("extended", 8, 12)),
                    Cl("sound", "Tonspur des Reposts", "im nachvertonten Clip", "audio-observation", null, ("repost", 1, 99))
                },
                checklistOrder = new[] { "envelope", "teacher", "exit", "sound" },
                research = new List<ResearchAction>
                {
                    new ResearchAction { id = "archive", title = "Videoarchiv anfragen", detail = "Originalclip und Upload-Informationen", icon = "▷", gives = new[] { "archive" }, who = "Ben", avatar = "ben", message = "Das Archiv hat eine längere Aufnahme gefunden. Der Clip beginnt deutlich vor dem Ausschnitt.", kim = "Längere Aufnahme da! Vergleiche sie unter „Clip prüfen“ mit dem viralen Ausschnitt – was fehlt im kurzen?" },
                    new ResearchAction { id = "staff", title = "Im Sekretariat nachfragen", detail = "Mayas Notiz und Übergabeprotokoll", icon = "✉", gives = new[] { "memo", "handover" }, who = "Maya", avatar = "maya", message = "Maya hat im Sekretariat nachgesehen: Es gibt eine dokumentierte Übergabe.", kim = "Zwei Dokumente aus dem Sekretariat. Achte auf die Uhrzeit im Protokoll: Passt sie zum Clip?" },
                    new ResearchAction { id = "tally", title = "Spendensumme abgleichen", detail = "Kassenliste statt geratener Zahl", icon = "€", gives = new[] { "tally" }, who = "Ben", avatar = "ben", message = "Die Kassenliste liegt vor. Die Zahl im Post stimmt nicht mit dem bestätigten Zwischenstand überein.", kim = "Eine Kassenliste mit echter Summe – damit lässt sich die Zahl im Post überprüfen." },
                    new ResearchAction { id = "audio", title = "Tonspur zurückverfolgen", detail = "Originaldatei mit dem Repost vergleichen", icon = "≋", gives = new[] { "audio", "source" }, who = "Noah", avatar = "noah", message = "Noah hat die Originaldatei gefunden: Die dramatische Tonspur wurde beim Repost hinzugefügt.", kim = "Spannend: Der Ton gehört nicht zum Original. Wer hat ihn hinzugefügt – und warum?" }
                },
                timeline = new List<TimelineEvent>
                {
                    new TimelineEvent { id = "request", label = "Lehrkraft bittet Lina, den Umschlag wegzubringen", order = 1, evidence = "memo" },
                    new TimelineEvent { id = "take", label = "Lina nimmt den Umschlag aus der Spendenkasse", order = 2, evidence = "viral" },
                    new TimelineEvent { id = "handover", label = "Lina übergibt den Umschlag im Sekretariat", order = 3, evidence = "handover" },
                    new TimelineEvent { id = "post", label = "Der gekürzte Clip wird mit Anschuldigung geteilt", order = 4, evidence = "viral" }
                },
                claims = new List<Claim>
                {
                    new Claim { id = "take", text = "Im Clip nimmt Lina einen Umschlag aus der Spendenkasse.", truth = "true", proof = new[] { "viral", "take-observation", "archive" } },
                    new Claim { id = "theft", text = "Lina hat 800 € Spendengeld gestohlen.", truth = "false", why = "Kein Beweis zeigt einen Diebstahl – und die Summe stimmt nicht." },
                    new Claim { id = "cut", text = "Der virale Clip schneidet ab, was davor und danach passiert.", truth = "true", proof = new[] { "archive", "gesture", "exit-observation" } },
                    new Claim { id = "request", text = "Eine Lehrkraft hatte Lina gebeten, den Umschlag wegzubringen.", truth = "true", proof = new[] { "memo" } },
                    new Claim { id = "handover", text = "Der Umschlag wurde um 17:48 im Sekretariat abgegeben.", truth = "true", proof = new[] { "handover" } },
                    new Claim { id = "caught", text = "Lina wurde erwischt und musste das Geld zurückgeben.", truth = "false", why = "Ein Gerücht aus dem Klassenchat – keine Quelle bestätigt es." },
                    new Claim { id = "amount", text = "In der Kasse lagen 764 €, nicht 800 €.", truth = "true", proof = new[] { "tally" } },
                    new Claim { id = "source", text = "Die Zahl „800 €“ stammt aus einem weitergeleiteten Account.", truth = "true", proof = new[] { "source" } },
                    new Claim { id = "audio", text = "Die dramatische Tonspur wurde erst beim Repost ergänzt.", truth = "true", proof = new[] { "audio", "audio-observation" } },
                    new Claim { id = "open", text = "Ob Lina etwas falsch gemacht hat, ist bisher nicht belegt.", truth = "hedge" }
                },
                exculpation = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("request", "memo"), new KeyValuePair<string, string>("handover", "handover") },
                contextClaim = "cut",
                falseOutcome = "claim",
                headline = ids =>
                {
                    if (ids.Contains("theft") || ids.Contains("caught")) return "Lina klaut Spendengeld!";
                    if (ids.Contains("request") && ids.Contains("handover")) return "Spendenkasse: Was der virale Clip verschweigt";
                    return "Viraler Clip: Was wir wissen – und was nicht";
                },
                connections = new List<Connection>
                {
                    new Connection("viral", "memo", "Das sichtbare Herausnehmen passt zu einer Anweisung – der kurze Clip zeigt nicht den Anlass."),
                    new Connection("archive", "handover", "Der längere Ablauf und die dokumentierte Übergabe widersprechen der Diebstahlsbehauptung."),
                    new Connection("tally", "source", "Die genannte Summe stammt nicht aus einem geprüften Kassenstand."),
                    new Connection("audio", "source", "Die hinzugefügte Tonspur stammt aus dem Repost, nicht aus der Originalaufnahme."),
                    new Connection("viral", "handover", "Das Video endet vor der dokumentierten Übergabe; es belegt nicht, was danach geschah."),
                    new Connection("memo", "handover", "Anweisung und Übergabeprotokoll sind zwei voneinander getrennte Hinweise auf denselben Ablauf."),
                    new Connection("gesture", "memo", "Im längeren Video ist eine Geste sichtbar. Die Notiz liefert einen möglichen Kontext, der unabhängig geprüft werden muss."),
                    new Connection("gesture", "viral", "Die andere Person wurde durch die Auswahl des sechssekündigen Ausschnitts weggelassen."),
                    new Connection("exit-observation", "handover", "Die Kamera verliert Lina aus dem Blick. Erst das Protokoll dokumentiert den weiteren Weg."),
                    new Connection("take-observation", "memo", "Das Herausnehmen passt zeitlich zur Anweisung; aus dem Clip allein ist aber keine Absicht abzuleiten."),
                    new Connection("audio-observation", "audio", "Der Repost benutzt eine zusätzliche Tonspur, die im geprüften Original nicht vorhanden ist.")
                },
                clockEvents = new List<ClockEvent>
                {
                    new ClockEvent { at = 18, feed = F("Noah", "noah", "Der Lokalblog „Stadtgeflüster“ hat den Clip übernommen. Jetzt sehen ihn auch Leute außerhalb der Schule."), toast = "18:00 · Ein Lokalblog übernimmt den Clip." },
                    new ClockEvent { at = 33, harm = true, feed = F("Lina", "lina", "Leute aus der Parallelklasse schreiben mir, ich sei eine Diebin. Ich will morgen nicht in die Schule."), toast = "18:15 · Lina wird angefeindet." },
                    new ClockEvent { at = 48, deadline = true, feed = F("Maya", "maya", "Die Schulleitung will JETZT eine Stellungnahme der Redaktion. Für Recherche ist keine Zeit mehr."), toast = "18:30 · Redaktionsschluss! Veröffentliche jetzt deinen Bericht." }
                },
                story = new List<StoryBeat>
                {
                    new StoryBeat { feed = F("Noah", "noah", "Der Post nennt 800 Euro. Ich finde keine Quelle für die Zahl.") },
                    new StoryBeat { rumor = true, feed = F("Ben", "ben", "Im Klassenchat heißt es jetzt, Lina sei erwischt worden. Woher kommt das eigentlich?") },
                    new StoryBeat { feed = F("Lina", "lina", "Bitte teilt das nicht weiter. Ich kann gerade nicht alles erklären, aber das Video zeigt nicht die ganze Situation.") },
                    new StoryBeat { rumor = true, feed = F("Maya", "maya", "Wir haben jetzt mehrere Quellen. Achtet darauf, was unabhängig bestätigt ist.") }
                },
                text = new CaseTexts
                {
                    deadlineObjective = "Redaktionsschluss! Die Schulleitung will jetzt eine Stellungnahme – veröffentliche deinen Bericht.",
                    researchPrompt = "Der Clip zeigt nur sechs Sekunden. Recherchiere, was davor und danach passiert ist.",
                    upcoming = new[] { "Um 18:00 will der Lokalblog „Stadtgeflüster“ über den Clip berichten.", "Spätestens um 18:15 wird es für Lina richtig unangenehm, wenn niemand etwas richtigstellt.", "Um 18:30 will die Schulleitung eine Stellungnahme." },
                    videoIntro = "Dieser Sechs-Sekunden-Clip geht viral. Der Post behauptet: „Lina klaut 800 € Spendengeld.“ Was zeigt das Video wirklich?",
                    videoFirst = "Spiele den Clip ab und pausiere, wenn Lina den Umschlag nimmt.",
                    videoLocked = "Mehr sieht man erst in längeren Aufnahmen. Fordere sie in der Recherche an.",
                    videoOnViral = "Wähle unten „Länger“ oder „Original“ – dort zeigt sich, was der Clip abschneidet.",
                    videoMore = "Pausiere an weiteren Stellen und sichere, was der kurze Clip weglässt.",
                    timelineIntro = "Bringe die Ereignisse in die richtige Reihenfolge – so wird sichtbar, was der Clip abschneidet.",
                    timelineLocked = "Bisher kennst du nur den Clip selbst. Was vorher und nachher geschah, erfährst du im Sekretariat.",
                    timelineSolved = "Die Reihenfolge passt zu den unabhängigen Hinweisen. Der Ausschnitt allein hätte das nicht gezeigt.",
                    timelineWrong = "Noch nicht ganz: Vergleiche Anweisung, Aufnahme und Übergabe.",
                    falseNote = "Mindestens eine Aussage stützt sich nur auf Gerüchte – kein Beweis trägt sie.",
                    exculpatoryHeld = "Du hast Beweise, die Lina entlasten – die stehen aber noch nicht im Bericht.",
                    coreQuestion = "Die wichtigste Frage bleibt offen: Warum hat Lina den Umschlag genommen? Dafür fehlt dir noch die Recherche.",
                    harmedHint = "Lina wurde vorher schon angefeindet",
                    fairnessHint = "Schützt der Bericht Lina vor Vorverurteilung?",
                    publishHint = "Kleiner Hinweis zum Bericht: Nicht alles, was im Klassenchat behauptet wird, ist belegt. Und ein Beleg muss inhaltlich zur Aussage passen."
                },
                tips = new CaseTips
                {
                    video = (has, clue) =>
                    {
                        if (!clue("envelope")) return "Achte im viralen Clip auf die Sekunden 1 bis 5 – da greift Lina zum Umschlag. Genau dort pausieren und sichern.";
                        if (!has("archive")) return "Mehr Spuren gibt es nur in längeren Aufnahmen. Die bekommst du über das Videoarchiv in der Recherche.";
                        if (!clue("teacher")) return "Im Original passiert gleich am Anfang etwas, das der virale Clip weglässt. Schau dir die ersten Sekunden genau an.";
                        if (!clue("exit")) return "Was passiert am Ende des längeren Clips? Pausiere kurz, bevor er aufhört.";
                        if (has("audio") && !clue("sound")) return "Hör dir den nachvertonten Clip an und sichere einen Moment nach Sekunde 1.";
                        return "Aus den Videos hast du alles herausgeholt, was ich sehe.";
                    },
                    research = done =>
                    {
                        if (!done("staff")) return "Wenn du wissen willst, wohin der Umschlag gebracht wurde: Frag dort nach, wo Geld an der Schule abgegeben wird.";
                        if (!done("archive")) return "Ein Clip, der mitten im Geschehen beginnt, hat fast immer ein längeres Original.";
                        if (!done("tally")) return "Woher kommt eigentlich die Zahl 800? Irgendwo muss es eine Kassenliste geben.";
                        return "Der dramatische Ton – war der im Original überhaupt schon da?";
                    },
                    timelineMissing = "Für den Ablauf fehlt dir noch, was vor und nach dem Clip passiert ist. Das weiß man im Sekretariat.",
                    timelineOrder = "Überleg: Was kam zuerst – die Bitte der Lehrkraft oder der Griff in die Kasse? Und wann wurde der Clip geteilt?",
                    reportStart = "Fang mit dem an, was der Clip sicher zeigt – und ergänze, was deine Recherche belegt."
                },
                outcomes = new Dictionary<string, Outcome>
                {
                    ["claim"] = Out("Der Shitstorm", "Eine Anschuldigung ist schneller als ihre Korrektur.",
                        "Der Post der Redaktion wird weitergeteilt. Mitschüler wiederholen die unbelegte Zahl und sprechen von Diebstahl, obwohl der kurze Clip nur zeigt, dass Lina den Umschlag nimmt. Lina wird mit Vorwürfen konfrontiert.",
                        F("Ben", "ben", "Der Post wird geteilt. Aber niemand kann mir sagen, woher die 800 Euro kommen."),
                        F("Lina", "lina", "Ich habe das gelesen. Der Betrag stimmt nicht. Bitte korrigiert das."),
                        E3("00:01", "NEUER POST", "Die reißerische Schlagzeile wird direkt weitergeleitet."),
                        E3("00:02", "GRUPPENCHAT", "„Hat sie wirklich 800 € gestohlen?“ – Aus einer Frage wird eine Behauptung."),
                        E3("00:03", "KLARSTELLUNG", "Die Redaktion erhält Widerspruch. Manche haben den ersten Post bereits gespeichert.")),
                    ["rushed"] = Out("Der Schnellschuss", "Schnell veröffentlicht heißt nicht geprüft.",
                        "Die Redaktion veröffentlicht, bevor sie den Fall wirklich geprüft hat. Der Bericht wiederholt im Kern nur, was der Clip ohnehin zeigt, und erklärt nicht, warum Lina den Umschlag genommen hat. Viele lesen ihn deshalb als Bestätigung des Gerüchts. Wer ungeprüft berichtet, verstärkt den Ausschnitt, statt ihn einzuordnen.",
                        F("Ben", "ben", "Wir waren schnell, aber was haben wir eigentlich geprüft? Der Bericht erklärt nichts."),
                        F("Lina", "lina", "Ihr habt über mich geschrieben, ohne irgendwen zu fragen. Jetzt glauben alle, es sei bestätigt."),
                        E3("00:01", "NEUER POST", "Euer Bericht erscheint – aber er sagt kaum mehr als der Clip selbst."),
                        E3("00:02", "KOMMENTARE", "„Und warum hat sie den Umschlag genommen?“ – Darauf gibt euer Text keine Antwort."),
                        E3("00:03", "VERTRAUEN", "Viele lesen den Beitrag als Bestätigung des Gerüchts.")),
                    ["cautious"] = Out("Die offene Frage", "Unsicherheit ehrlich zu benennen, ist eine Entscheidung.",
                        "Die Redaktion berichtet über den Clip, ohne Lina eine Absicht zu unterstellen. Nicht alle sind zufrieden: Einige verlangen eine klare Antwort. Andere teilen nun Quellen statt Vermutungen.",
                        F("Maya", "maya", "Danke, dass ihr die offenen Fragen nicht als Fakten darstellt. Ich leite die Anweisung weiter."),
                        F("Ben", "ben", "Ein paar wollen trotzdem sofort eine eindeutige Antwort. Aber wenigstens behaupten wir nichts Ungeprüftes."),
                        E3("00:01", "NEUER POST", "Eure Redaktion sagt klar, was im Clip zu sehen ist – und was nicht."),
                        E3("00:02", "RÜCKFRAGE", "Mitschüler fordern Belege für den behaupteten Betrag."),
                        E3("00:03", "WEITERE QUELLE", "Jemand bietet neue Informationen zur Übergabe an.")),
                    ["evidence"] = Out("Die Aufklärung", "Der Clip war echt. Die Geschichte darum nicht belegt.",
                        "Die längere Aufnahme, Mayas Information und das Übergabeprotokoll ergeben zusammen ein nachvollziehbares Bild: Eine Lehrkraft bat Lina, den Umschlag ins Sekretariat zu bringen. Die Übergabe wurde um 17:48 dokumentiert. Die Zahl 800 Euro war nicht belegt.",
                        F("Maya", "maya", "Die Quellen sind im Beitrag verlinkt. Einige Leute korrigieren ihren ursprünglichen Post."),
                        F("Noah", "noah", "Der ursprüngliche Post ist noch da. Die Korrektur erreicht nicht automatisch alle."),
                        E3("00:01", "EXKLUSIVE EINORDNUNG", "Die Beweiskette mit Archivaufnahme und Übergabeprotokoll ist veröffentlicht."),
                        E3("00:02", "REAKTION", "Erste Nutzer nehmen ihre ursprüngliche Behauptung zurück."),
                        E3("00:03", "VERBLEIBENDES RISIKO", "Screenshots des alten Reposts kursieren weiterhin.")),
                    ["delay"] = Out("Zu spät eingeordnet", "Nicht zu berichten ist ebenfalls eine Entscheidung.",
                        "Die Redaktion wartet auf mehr Informationen. In der Zwischenzeit bleibt der virale Post im Umlauf. Einige Mitschüler teilen ihn weiter, weil sie keine andere nachvollziehbare Einordnung sehen. Die Verzögerung hat Folgen, auch ohne neue Behauptung.",
                        F("Noah", "noah", "Der CampusWatch-Post bleibt erstmal die einzige Version, die viele sehen."),
                        F("Ben", "ben", "Das Gerücht bleibt stehen, solange niemand den Kontext kennt."),
                        E3("00:01", "KEINE MELDUNG", "Eure Redaktion wartet auf verlässlichere Quellen."),
                        E3("00:02", "TREND", "Der unbelegte Originalpost verbreitet sich weiter."),
                        E3("00:03", "NEUE CHANCE", "Die Redaktion könnte einen Hinweis auf die ungeklärte Quellenlage geben."))
                },
                correction = new Correction
                {
                    evidence = "handover",
                    text = "Du hast den ursprünglichen Post richtiggestellt. Ein Teil der Community sieht die Korrektur, andere haben den ersten Beitrag bereits weitergeleitet. Ben räumt ein, dass er das Video vorschnell geteilt hat.",
                    report = "Die Redaktion korrigiert die Anschuldigung und erklärt, dass Lina den Umschlag auf Bitte einer Lehrkraft ins Sekretariat brachte. Der ursprüngliche Post bleibt in Teilen der Community trotzdem sichtbar."
                },
                twist = new Twist
                {
                    heading = "WAS DER AUSSCHNITT VERBORGEN HAT",
                    first = "Lina nimmt einen Umschlag. Der Clip bricht ab. Ein Post nennt 800 Euro.",
                    found = "Eine Anweisung und dokumentierte Übergabe erklären den Kontext. Der Betrag war nicht belegt.",
                    noteEvidence = "audio",
                    note = "Zusatzhinweis: Die dramatische Tonspur wurde erst beim Repost ergänzt. Ihre Herkunft ließ sich über den Vergleich mit der Originaldatei nachvollziehen."
                }
            };
        }

        static CaseData BuildC2()
        {
            return new CaseData
            {
                id = "c2",
                next = "c3",
                chip = "Fall 02 · Ekel-Alarm",
                label = "FALL 02 · EKEL-ALARM",
                amount = "EKEL-ALARM",
                startMinute = 13 * 60 + 12,
                ticks = new[] { "13:30", "13:45" },
                deadlineLabel = "14:00",
                intro = new IntroData
                {
                    time = "13:12", stamp = "HEUTE 12:41", sender = "Lina", avatar = "lina",
                    messages = new[] { "Schau mal in die Stufengruppe. Schon wieder so ein Clip.", "Diesmal trifft es die Mensa." },
                    preview = "EKEL-ALARM: SCHIMMEL IN UNSERER MENSA?!",
                    stats = new[] { "◉ 5.1k", "↗ 744", "♡ 203" },
                    closing = "Um 14:00 stimmen die Eltern über einen Boykott ab.",
                    titleLine1 = "Ein echtes Video.", titleLine2 = "Die falsche Geschichte.",
                    copy = "Ein Küchen-Clip. Ein Name. Hunderte gleiche Kommentare. Und ein Koch, dessen Job plötzlich auf dem Spiel steht."
                },
                feed = new List<FeedLine>
                {
                    F("Lina", "lina", "Schau mal in die Stufengruppe. Schon wieder so ein Clip."),
                    F("Lina", "lina", "Diesmal trifft es die Mensa. Im Post steht sogar der Name von Herrn Sommer."),
                    F("Ben", "ben", "Ich teile diesmal gar nichts, bevor wir es geprüft haben. Versprochen.")
                },
                kimIntro = "Hi, Kim hier. Neuer Fall, gleiche Regel: Ich sehe nur, was du gesammelt hast. Und Vorsicht: Diesmal kann man auch in die andere Richtung übertreiben.",
                poster = "e2_poster",
                showEnvelope = false,
                videoFiles = new List<VideoFile>
                {
                    new VideoFile { key = "viral", file = "e2_viral.mp4", label = "VIRALER POST", duration = 6, chip = "Viral · 6 s", noteTitle = "Enger Ausschnitt", note = "Jemand kratzt etwas von einem Blech. Ort und Datum stehen nur im eingeblendeten Text." },
                    new VideoFile { key = "extended", file = "e2_extended.mp4", label = "LÄNGERE FASSUNG", duration = 12, chip = "Länger · 12 s", unlock = "original", lockToast = "Finde erst heraus, woher der Clip stammt.", noteTitle = "Volles Bild", note = "Das ganze Bild zeigt mehr als der enge Ausschnitt. Achte auf Einblendungen und Wände." },
                    new VideoFile { key = "full", file = "e2_original.mp4", label = "ORIGINAL · LEHRFILM", duration = 18, chip = "Original · 18 s", unlock = "original", lockToast = "Finde erst heraus, woher der Clip stammt.", noteTitle = "Volles Bild", note = "Das ganze Bild zeigt mehr als der enge Ausschnitt. Achte auf Einblendungen und Wände." },
                    new VideoFile { key = "repost", file = "e2_repost.mp4", label = "REPOST MIT FARBFILTER", duration = 6, chip = "Repost · 6 s", unlock = "compare", lockToast = "Analysiere zuerst die Konten, die den Clip verbreiten.", noteTitle = "Verstärkter Repost", note = "Dieser Upload läuft bei den meisten Konten. Vergleiche die Farben mit dem viralen Post." }
                },
                evidence = EvDict(
                    Ev("viral", "Der virale Mensa-Clip", "Video · heute 12:41", "Jemand kratzt etwas von einem Blech.", "Der Post behauptet, das sei heute in unserer Mensa passiert, und nennt Herrn Sommer. Das Bild ist eng beschnitten.", "▷"),
                    Ev("original", "Lehrfilm vom Berufskolleg", "Video · März 2023", "Die Rückwärtssuche führt zu einem Schulungsfilm.", "Das Berufskolleg Am Hafen hat die Szene im März 2023 als Hygiene-Lehrfilm gedreht. Der virale Clip ist ein Ausschnitt daraus.", "▣"),
                    Ev("compare", "Vergleich der Uploads", "Dateivergleich", "Der Repost ist nachträglich grün eingefärbt.", "Bild für Bild verglichen: Der meistgeteilte Upload ist stärker grün gefiltert als die Quelle.", "◐"),
                    Ev("hygiene", "Kontrollbericht der Mensa", "Dokument · September", "Am Essen nichts beanstandet, Kühlraum-Mangel behoben.", "Die letzte Kontrolle im September fand am Essen nichts. Ein Mangel am Kühlraum aus dem Mai wurde als behoben vermerkt.", "▤"),
                    Ev("statement", "Aussage von Herrn Sommer", "Gespräch · Maya", "Er sagt: „Das bin nicht ich.“", "Herr Sommer sagt, er sei das nicht und die Küche sei nicht seine. Das ist wichtig, aber allein noch kein Beleg: Er ist selbst betroffen.", "✉"),
                    Ev("accounts", "Analyse der Konten", "Quellenprüfung · Noah", "38 neue Konten, gleicher Text, in vier Minuten.", "38 erst diese Woche angelegte Konten posteten innerhalb von vier Minuten wortgleich denselben Text.", "⌗"),
                    Ev("contract", "Ausschreibung Mensa-Vertrag", "Dokument · Schulträger", "Der Vertrag wird diese Woche neu vergeben.", "Der Schulträger vergibt den Mensa-Vertrag diese Woche neu. Eine Bewerberin ist die Mittagswerk GmbH.", "§"),
                    Ev("link", "Werbelink in den Posts", "Quellenprüfung · Ben", "Viele Posts verlinken Mittagswerk. Ein Absender fehlt.", "Viele Posts enthalten einen Link zur Mittagswerk GmbH. Die Firma bestreitet jede Beteiligung. Wer die Konten betreibt, bleibt unbekannt.", "↗"),
                    Ev("scrape-observation", "Kratzen am Blech", "Eigene Beobachtung", "Sichtbar ist das Kratzen, nicht was es ist.", "Zu sehen ist, dass jemand etwas abkratzt. Was das ist und wo das passiert, zeigt das Bild nicht.", "⌕"),
                    Ev("sign-observation", "Schild „SO NICHT!“", "Eigene Beobachtung", "Vor der Szene hält jemand ein Warnschild hoch.", "Eine Ausbilderin hält vor dem Kratzen ein rotes Schild „SO NICHT!“ hoch. Der Ausschnitt lässt es weg.", "⌖"),
                    Ev("bin-observation", "Blech landet im Müll", "Eigene Beobachtung", "Das Essen wird entsorgt, nicht serviert.", "Nach dem Kratzen wird alles in die Entsorgung gekippt. Der virale Clip endet vorher.", "⇢"),
                    Ev("filter-observation", "Grünstich im Repost", "Eigene Beobachtung", "Die Farbe lässt das Essen schlimmer aussehen.", "Im Repost ist das ganze Bild grünlich. Das verstärkt den Ekel, belegt aber keinen Schimmel.", "◐")
                ),
                groups = new List<EvidenceGroup>
                {
                    new EvidenceGroup { title = "Videos & Vergleiche", ids = new[] { "viral", "original", "compare" } },
                    new EvidenceGroup { title = "Dokumente & Quellen", ids = new[] { "hygiene", "statement", "accounts", "contract", "link" } },
                    new EvidenceGroup { title = "Eigene Beobachtungen", ids = new[] { "scrape-observation", "sign-observation", "bin-observation", "filter-observation" } }
                },
                clues = new List<Clue>
                {
                    Cl("sign", "Schild vor der Szene", "am Anfang der längeren Fassungen", "sign-observation", null, ("full", 0.5f, 5), ("extended", 0, 2)),
                    Cl("scrape", "Das Blech wird abgekratzt", "im viralen Clip", "scrape-observation", null, ("viral", 1, 5.9f), ("full", 7, 11.5f), ("extended", 4, 8.5f)),
                    Cl("bin", "Was mit dem Blech passiert", "am Ende der längeren Fassungen", "bin-observation", null, ("full", 12.5f, 18), ("extended", 9.5f, 12)),
                    Cl("filter", "Grünstich im Bild", "im Repost", "filter-observation", null, ("repost", 1, 99))
                },
                checklistOrder = new[] { "scrape", "sign", "bin", "filter" },
                research = new List<ResearchAction>
                {
                    new ResearchAction { id = "reverse", title = "Rückwärtssuche starten", detail = "Einzelbilder im Netz suchen: Gibt es den Clip schon länger?", icon = "⌕", gives = new[] { "original" }, who = "Noah", avatar = "noah", message = "Treffer! Die Bilder stammen aus einem Lehrfilm vom Berufskolleg Am Hafen. Der ist von 2023.", kim = "Altes Material, neu verpackt. Schau dir unter „Clip prüfen“ an, was der enge Ausschnitt alles weglässt." },
                    new ResearchAction { id = "kitchen", title = "In der Mensa nachfragen", detail = "Kontrollbericht und Gespräch mit Herrn Sommer", icon = "✉", gives = new[] { "hygiene", "statement" }, who = "Maya", avatar = "maya", message = "Ich war in der Mensa. Herr Sommer ist fertig mit den Nerven, hat mir aber den Kontrollbericht gezeigt.", kim = "Lies den Bericht genau: Er entlastet die Mensa, verschweigt aber auch nichts. Und eine Aussage von Betroffenen ist noch kein Beleg." },
                    new ResearchAction { id = "accounts", title = "Konten analysieren", detail = "Wer verbreitet den Clip, und wie?", icon = "⌗", gives = new[] { "accounts", "compare" }, who = "Noah", avatar = "noah", message = "Das sind keine normalen Leute: 38 frische Konten, gleicher Text, alles in vier Minuten. Und der Clip wurde umgefärbt.", kim = "Organisierte Verbreitung sagt etwas über das Wie. Über das Wer sagt sie noch nichts. Den gefilterten Repost findest du jetzt unter „Clip prüfen“." },
                    new ResearchAction { id = "money", title = "Dem Geld folgen", detail = "Wer hätte etwas davon, wenn die Mensa schlecht dasteht?", icon = "§", gives = new[] { "contract", "link" }, who = "Ben", avatar = "ben", message = "Heiße Spur! Der Mensa-Vertrag wird neu vergeben und in den Posts steckt ein Link zur Mittagswerk GmbH. Das ist doch unsere Schlagzeile!", kim = "Ein Motiv und ein Link. Frag dich, was davon wirklich bewiesen ist, bevor du es druckst." }
                },
                timeline = new List<TimelineEvent>
                {
                    new TimelineEvent { id = "film", label = "Das Berufskolleg dreht einen Hygiene-Lehrfilm", order = 1, evidence = "original" },
                    new TimelineEvent { id = "cooling", label = "Der Kühlraum-Mangel der Mensa wird behoben", order = 2, evidence = "hygiene" },
                    new TimelineEvent { id = "post", label = "Ein Konto postet den Ausschnitt als „Mensa heute“", order = 3, evidence = "viral" },
                    new TimelineEvent { id = "wave", label = "Dutzende neue Konten teilen denselben Text", order = 4, evidence = "accounts" }
                },
                claims = new List<Claim>
                {
                    new Claim { id = "shown", text = "Im Clip kratzt jemand in Kochkleidung etwas von einem Blech.", truth = "true", proof = new[] { "viral", "scrape-observation", "original" } },
                    new Claim { id = "mold", triggersAccusation = true, text = "In unserer Mensa wird verschimmeltes Essen serviert.", truth = "false", why = "Der Clip zeigt eine andere Küche, und die Kontrolle fand am Essen nichts." },
                    new Claim { id = "elsewhere", text = "Der Clip stammt aus einem Lehrfilm von 2023, nicht aus unserer Mensa.", truth = "true", proof = new[] { "original", "sign-observation", "bin-observation" } },
                    new Claim { id = "inspection", text = "Die Kontrolle fand am Essen nichts; ein Kühlraum-Mangel ist behoben.", truth = "true", proof = new[] { "hygiene" } },
                    new Claim { id = "perfect", text = "In der Mensa gab es noch nie ein Hygieneproblem.", truth = "false", why = "Überkorrektur: Der Kontrollbericht nennt den behobenen Kühlraum-Mangel." },
                    new Claim { id = "bots", text = "Dutzende neue Konten posteten denselben Text in wenigen Minuten.", truth = "true", proof = new[] { "accounts" } },
                    new Claim { id = "firm", text = "Die Mittagswerk GmbH steckt hinter der Kampagne.", truth = "false", why = "Ein Motiv und ein Link sind ein Verdacht, kein Beweis. So entstand auch der Vorwurf gegen Herrn Sommer." },
                    new Claim { id = "filter", text = "Die grüne Färbung im Repost wurde nachträglich verstärkt.", truth = "true", proof = new[] { "compare", "filter-observation" } },
                    new Claim { id = "contract", text = "Der Mensa-Vertrag wird diese Woche neu vergeben.", truth = "true", proof = new[] { "contract" } },
                    new Claim { id = "open", text = "Wer die Kampagne gestartet hat, ist bisher nicht belegt.", truth = "hedge" }
                },
                exculpation = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("elsewhere", "original"), new KeyValuePair<string, string>("inspection", "hygiene") },
                contextClaim = "bots",
                // Accusing the mensa repeats the rumor; accusing others or overcorrecting is its own mistake.
                falseOutcome = "backfire",
                headline = ids =>
                {
                    if (ids.Contains("mold")) return "Ekel-Alarm: Schimmel in der Mensa!";
                    if (ids.Contains("firm")) return "Enthüllt: Mittagswerk hinter Fake-Kampagne!";
                    if (ids.Contains("elsewhere") && ids.Contains("inspection")) return "Mensa-Clip: Alter Lehrfilm, falscher Kontext";
                    return "Mensa-Clip: Was wir wissen – und was nicht";
                },
                connections = new List<Connection>
                {
                    new Connection("viral", "original", "Der virale Clip ist ein enger Ausschnitt aus einem älteren Lehrfilm. Ort und Datum im Post stimmen nicht."),
                    new Connection("original", "statement", "Der Lehrfilm bestätigt von unabhängiger Seite, was Herr Sommer sagt: andere Küche, andere Person."),
                    new Connection("viral", "statement", "Herr Sommer widerspricht dem Post. Als Betroffener braucht er aber eine unabhängige Bestätigung."),
                    new Connection("sign-observation", "viral", "Das Warnschild steht nur Sekunden vor dem viralen Ausschnitt. Der enge Bildausschnitt lässt es weg."),
                    new Connection("bin-observation", "viral", "Der virale Clip endet, bevor das Blech in der Entsorgung landet. Serviert wird nichts."),
                    new Connection("sign-observation", "bin-observation", "Warnschild und Entsorgung zeigen zusammen: Die Szene ist eine Übung, kein Küchenalltag."),
                    new Connection("scrape-observation", "original", "Das Kratzen ist echt. Im Lehrfilm ist es aber das Beispiel dafür, wie man es nicht macht."),
                    new Connection("hygiene", "statement", "Der Kontrollbericht stützt Herrn Sommer, ohne den behobenen Kühlraum-Mangel zu verschweigen."),
                    new Connection("hygiene", "viral", "Der Post behauptet Schimmel, die amtliche Kontrolle fand am Essen nichts."),
                    new Connection("accounts", "compare", "Gleicher Text und gleicher umgefärbter Clip: Die Verbreitung wirkt organisiert."),
                    new Connection("filter-observation", "compare", "Was im Bild auffällt, bestätigt der Dateivergleich: Der Grünstich wurde hinzugefügt."),
                    new Connection("accounts", "link", "Der Link taucht in vielen Posts auf. Das ist ein Hinweis, aber kein Beweis für einen Urheber."),
                    new Connection("contract", "link", "Motiv und Link ergeben einen Verdacht. Mehr nicht: Wer die Konten betreibt, ist unbekannt.")
                },
                clockEvents = new List<ClockEvent>
                {
                    new ClockEvent { at = 18, feed = F("Noah", "noah", "Die Stadtteil-Elterngruppe hat den Clip übernommen. Jetzt fragen schon die ersten, ob man die Kinder noch essen lassen kann."), toast = "13:30 · Die Elterngruppe teilt den Clip." },
                    new ClockEvent { at = 33, harm = true, feed = F("Lina", "lina", "Herr Sommer ist gerade aus der Küche gegangen. Jemand hat sein Foto unter den Clip gesetzt. Ich weiß, wie sich das anfühlt."), toast = "13:45 · Herr Sommer wird angefeindet." },
                    new ClockEvent { at = 48, deadline = true, feed = F("Maya", "maya", "Die Elternvertretung stimmt JETZT über den Boykott ab. Für Recherche ist keine Zeit mehr."), toast = "14:00 · Abstimmung! Veröffentliche jetzt deinen Bericht." }
                },
                story = new List<StoryBeat>
                {
                    new StoryBeat { feed = F("Noah", "noah", "Im Post steht „heute, 12:41“. Aber der Text ist nur eingeblendet. Wer hat das eigentlich überprüft?") },
                    new StoryBeat { rumor = true, feed = F("Ben", "ben", "In der Stufengruppe heißt es jetzt, das Gesundheitsamt sei schon da. Stimmt das überhaupt?") },
                    new StoryBeat { feed = F("Lina", "lina", "Egal, was rauskommt: Schreibt nur, was ihr belegen könnt. Auch über die, die ihr nicht mögt.") },
                    new StoryBeat { rumor = true, feed = F("Maya", "maya", "Wir haben jetzt mehrere Quellen. Achtet darauf, was unabhängig bestätigt ist.") }
                },
                text = new CaseTexts
                {
                    deadlineObjective = "Abstimmung! Die Elternvertretung braucht jetzt eure Einordnung – veröffentliche deinen Bericht.",
                    researchPrompt = "Im Post steht „heute in unserer Mensa“. Prüfe, woher der Clip wirklich stammt.",
                    upcoming = new[] { "Um 13:30 droht die Elterngruppe im Stadtteil den Clip zu übernehmen.", "Spätestens um 13:45 wird es für Herrn Sommer richtig unangenehm, wenn niemand etwas richtigstellt.", "Um 14:00 stimmt die Elternvertretung über den Boykott ab." },
                    videoIntro = "Dieser Clip läuft in der Stufengruppe. Der Post behauptet: „Heute in unserer Mensa. Herr Sommer serviert Schimmel.“ Was zeigt das Video wirklich?",
                    videoFirst = "Spiele den Clip ab und pausiere, wenn am Blech gekratzt wird.",
                    videoLocked = "Der Ausschnitt ist eng. Finde über die Recherche heraus, ob es den Clip schon länger gibt.",
                    videoOnViral = "Wähle unten „Länger“ oder „Original“ – dort siehst du das ganze Bild.",
                    videoMore = "Pausiere an weiteren Stellen und sichere, was der enge Ausschnitt verbirgt.",
                    timelineIntro = "Bringe die Ereignisse in die richtige Reihenfolge – so wird sichtbar, wie alt das Material wirklich ist.",
                    timelineLocked = "Bisher kennst du nur den Post. Wie alt das Material ist und was in der Mensa los war, zeigt erst die Recherche.",
                    timelineSolved = "Passt. Der Film ist Jahre alt, die Welle von heute. Beides gehört nicht zusammen.",
                    timelineWrong = "Noch nicht ganz: Wie alt ist das Material, und wann kam die Welle?",
                    falseNote = "Mindestens eine Aussage geht weiter, als deine Belege tragen. Das gilt in beide Richtungen.",
                    exculpatoryHeld = "Du hast Belege, die Herrn Sommer entlasten – die stehen aber noch nicht vollständig im Bericht.",
                    coreQuestion = "Die wichtigste Frage bleibt offen: Woher stammt der Clip, und wie steht die Mensa wirklich da? Dafür fehlt dir noch Recherche.",
                    harmedHint = "Herr Sommer wurde schon angefeindet",
                    fairnessHint = "Ist der Bericht fair zu allen Beteiligten?",
                    publishHint = "Kleiner Hinweis zum Bericht: Wer einen Fake widerlegt, darf selbst nicht übertreiben. Jede Aussage braucht einen Beleg, auch die gegen die Gegenseite."
                },
                tips = new CaseTips
                {
                    video = (has, clue) =>
                    {
                        if (!clue("scrape")) return "Achte im viralen Clip auf die Sekunden 1 bis 5 – da wird am Blech gekratzt. Genau dort pausieren und sichern.";
                        if (!has("original")) return "Das Bild ist auffällig eng. Mit einer Rückwärtssuche findest du vielleicht das Original.";
                        if (!clue("sign")) return "Im Original passiert am Anfang etwas, das der Ausschnitt weglässt. Was hält die Person links hoch?";
                        if (!clue("bin")) return "Wohin kommt das Blech am Ende? Schau dir die letzten Sekunden der längeren Fassung an.";
                        if (has("compare") && !clue("filter")) return "Vergleiche die Farben im Repost mit dem viralen Post und sichere einen Moment nach Sekunde 1.";
                        return "Aus den Videos hast du alles herausgeholt, was ich sehe.";
                    },
                    research = done =>
                    {
                        if (!done("reverse")) return "Bei Clips ohne klare Quelle lohnt sich zuerst eine Rückwärtssuche: Gab es die Bilder schon früher?";
                        if (!done("kitchen")) return "Wie steht die Mensa wirklich da? Das steht nicht im Netz, dafür musst du dort nachfragen.";
                        if (!done("accounts")) return "Wer teilt das eigentlich? Sieh dir die Konten genauer an.";
                        return "Die Spur zum Geld klingt spannend. Frag dich vorher, ob sie dir einen Beleg oder nur eine Schlagzeile bringt.";
                    },
                    timelineMissing = "Für den Ablauf fehlt dir noch, wie alt das Material ist und was in der Mensa war. Das bringt die Recherche.",
                    timelineOrder = "Überleg: Was ist am längsten her? Und was ist heute passiert?",
                    reportStart = "Fang mit dem an, was der Clip sicher zeigt – und ergänze, was deine Recherche belegt."
                },
                outcomes = new Dictionary<string, Outcome>
                {
                    ["claim"] = Out("Der Boykott", "Wer ein Gerücht wiederholt, macht es glaubwürdig.",
                        "Die Redaktion bestätigt, was der Post nur behauptet hat. Die Elternvertretung ruft zum Boykott auf, und Herr Sommer steht mit Namen am Pranger. Dabei stammt der Clip aus einer ganz anderen Küche.",
                        F("Ben", "ben", "Die Leute zitieren uns als Quelle. Aber wir haben den Clip nie richtig geprüft."),
                        F("Lina", "lina", "Ihr wisst, was das mit jemandem macht. Bitte korrigiert das."),
                        E3("00:01", "NEUER POST", "Die Schlagzeile der Schulredaktion gilt jetzt als Bestätigung."),
                        E3("00:02", "ELTERNGRUPPE", "„Sogar die Schülerzeitung schreibt es.“ – Die Abstimmung kippt Richtung Boykott."),
                        E3("00:03", "KLARSTELLUNG", "Herr Sommer widerspricht. Viele haben den Post bereits geteilt.")),
                    ["backfire"] = Out("Der Gegenschlag", "Auch die richtige Seite braucht Belege.",
                        "Die Redaktion widerlegt den Clip, schießt dann aber übers Ziel hinaus und behauptet mehr, als sie beweisen kann. Genau so war auch der Vorwurf gegen Herrn Sommer entstanden: aus einem Verdacht, der gut in die Geschichte passte. Die Debatte dreht sich nun um euren Fehler statt um den Fake.",
                        F("Maya", "maya", "Wir haben eine Beschwerde auf dem Tisch. Für diese eine Aussage haben wir keinen Beleg."),
                        F("Lina", "lina", "Der Rest des Berichts war gut. Aber jetzt redet niemand mehr darüber."),
                        E3("00:01", "NEUER POST", "Eure Enthüllung geht schnell rum – die Kampagne scheint entlarvt."),
                        E3("00:02", "WIDERSPRUCH", "Betroffene verlangen Belege für eure Behauptung. Ihr habt keine."),
                        E3("00:03", "VERTRAUEN", "„Die machen doch genau dasselbe“, heißt es jetzt in den Kommentaren.")),
                    ["rushed"] = Out("Der Schnellschuss", "Schnell veröffentlicht heißt nicht geprüft.",
                        "Die Redaktion veröffentlicht, bevor sie den Fall wirklich geprüft hat. Der Bericht sagt nicht, woher der Clip stammt und wie die Mensa wirklich dasteht. Viele lesen ihn deshalb als Bestätigung des Gerüchts.",
                        F("Ben", "ben", "Wir waren schnell, aber was haben wir eigentlich geprüft? Der Bericht erklärt nichts."),
                        F("Lina", "lina", "Herr Sommer hat das gelesen. Niemand von uns hat vorher mit ihm gesprochen."),
                        E3("00:01", "NEUER POST", "Euer Bericht erscheint – aber er sagt kaum mehr als der Clip selbst."),
                        E3("00:02", "KOMMENTARE", "„Und ist das jetzt unsere Mensa oder nicht?“ – Darauf gibt euer Text keine Antwort."),
                        E3("00:03", "VERTRAUEN", "Viele lesen den Beitrag als Bestätigung des Gerüchts.")),
                    ["cautious"] = Out("Die offene Frage", "Ehrlich, aber nicht fertig.",
                        "Die Redaktion berichtet sauber über die Verbreitung, klärt aber nicht vollständig, woher der Clip stammt und wie die Mensa dasteht. Nichts daran ist falsch. Herr Sommer ist damit aber noch nicht entlastet.",
                        F("Maya", "maya", "Immerhin behaupten wir nichts. Aber die entscheidende Frage ist noch offen."),
                        F("Ben", "ben", "Die Abstimmung wird vertagt. Herr Sommer hängt weiter in der Luft."),
                        E3("00:01", "NEUER POST", "Eure Redaktion sagt klar, was bekannt ist – und was nicht."),
                        E3("00:02", "RÜCKFRAGE", "Eltern wollen wissen, ob sie ihre Kinder in der Mensa essen lassen können."),
                        E3("00:03", "WEITERE QUELLE", "Jemand verweist auf den Kontrollbericht der Mensa.")),
                    ["evidence"] = Out("Der richtige Kontext", "Das Video war echt. Nur die Geschichte dazu nicht.",
                        "Die Bilder stammen aus einem Lehrfilm von 2023, der zeigt, wie man es nicht machen soll. Die Mensa hat ihre letzte Kontrolle bestanden, ein Kühlraum-Mangel wurde offen benannt. Wer die Kampagne gestartet hat, lässt der Bericht offen, weil es niemand belegen kann.",
                        F("Maya", "maya", "Der Bericht nennt auch den Kühlraum. Genau das macht ihn glaubwürdig."),
                        F("Lina", "lina", "Herr Sommer hat sich bedankt. Er ist morgen wieder in der Küche."),
                        E3("00:01", "EINORDNUNG", "Lehrfilm, Kontrollbericht und Kontenanalyse sind veröffentlicht."),
                        E3("00:02", "REAKTION", "Die Elternvertretung sagt die Abstimmung über den Boykott ab."),
                        E3("00:03", "VERBLEIBENDES RISIKO", "Die Konten sind noch aktiv. Wer sie betreibt, ist weiter unbekannt.")),
                    ["delay"] = Out("Zu spät eingeordnet", "Nicht zu berichten ist ebenfalls eine Entscheidung.",
                        "Die Redaktion schweigt, und die Abstimmung läuft ohne sie. Die Elternvertretung entscheidet auf Grundlage eines Clips, den niemand geprüft hat. Die Verzögerung hat Folgen, auch ohne neue Behauptung.",
                        F("Noah", "noah", "Die Konten bleiben die einzige Version, die viele sehen."),
                        F("Ben", "ben", "Wir hatten etwas in der Hand. Jetzt ist die Entscheidung ohne uns gefallen."),
                        E3("00:01", "KEINE MELDUNG", "Eure Redaktion wartet auf verlässlichere Quellen."),
                        E3("00:02", "ABSTIMMUNG", "Ohne Einordnung stimmt die Elternvertretung für den Boykott."),
                        E3("00:03", "FOLGE", "Herr Sommer wird vorerst aus der Ausgabe abgezogen."))
                },
                correction = new Correction
                {
                    evidence = "original",
                    text = "Du hast die unbelegte Behauptung zurückgenommen. Ein Teil der Leute sieht die Korrektur, andere haben den ersten Beitrag längst weitergeleitet. Ben sagt: „Wieder was gelernt. Leider wieder auf Kosten von jemand anderem.“",
                    report = "Die Redaktion nimmt die unbelegte Aussage zurück und erklärt, was sie wirklich weiß: Der Clip stammt aus einem Lehrfilm von 2023, nicht aus unserer Mensa. Der erste Post bleibt in Teilen der Community trotzdem sichtbar."
                },
                twist = new Twist
                {
                    heading = "WAS DER ENGE BILDAUSSCHNITT VERBORGEN HAT",
                    first = "Jemand kratzt etwas vom Blech. Ein Post sagt: heute, unsere Mensa, Herr Sommer.",
                    found = "Ein Lehrfilm von 2023 zeigt, wie man es nicht machen soll. Das Blech landet im Müll, nicht auf dem Teller.",
                    noteEvidence = "link",
                    note = "Offene Frage: Der Link zur Mittagswerk GmbH ist ein Verdacht, kein Beweis. Wer die Konten betreibt, ist bis heute nicht belegt."
                }
            };
        }
    }
}
