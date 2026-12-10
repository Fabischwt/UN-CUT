using System.Collections.Generic;
using UnityEngine;

// UN//CUT – content for the phase-2 mechanics: marked picture regions, reverse image search,
// interviews, Kim's wrong assessment and the groups of the spread network.
namespace Uncut
{
    [System.Serializable]
    public class SearchHit
    {
        public string image;        // Resources/UNCUT/<image>
        public bool mirrored;
        public Color tint = Color.white;
        public bool lowRes;
        public string source, date, info;
        public bool correct;
        public string feedback;     // shown after picking it
    }

    [System.Serializable]
    public class ReverseSearch
    {
        public string researchId;
        public string title, intro, stillImage, stillCaption;
        public List<SearchHit> hits = new List<SearchHit>();
        public int wrongCost = 3;
    }

    [System.Serializable]
    public class InterviewOption
    {
        public string text, kind, answer; // kind: good | leading | off
        public InterviewOption(string kind, string text, string answer) { this.kind = kind; this.text = text; this.answer = answer; }
    }

    [System.Serializable]
    public class InterviewRound
    {
        public string prompt;
        public List<InterviewOption> options = new List<InterviewOption>();
    }

    [System.Serializable]
    public class Interview
    {
        public string researchId, person, role, avatar, opening, closing;
        public List<InterviewRound> rounds = new List<InterviewRound>();
        public int leadingCost = 3, offCost = 2;
    }

    [System.Serializable]
    public class KimError
    {
        public string text;            // the confident but wrong assessment
        public int confidence;
        public string[] disproof;      // evidence ids that show it was wrong
        public string correction;      // Kim admits the mistake
        public string summary;         // short form for the ending
    }

    public static partial class Cases
    {
        static Rect R(float x, float y, float w, float h) => new Rect(x, y, w, h);

        static void Regions(CaseData c, string clue, params (string version, Rect rect)[] list)
        {
            var cl = c.clues.Find(x => x.id == clue);
            foreach (var (v, r) in list) cl.regions[v] = r;
        }

        static CaseData ExtendC1(CaseData c)
        {
            // Same camera framing in every version of case 1.
            Regions(c, "teacher", ("full", R(0.20f, 0.36f, 0.27f, 0.54f)), ("extended", R(0.20f, 0.36f, 0.27f, 0.54f)));
            Regions(c, "envelope", ("viral", R(0.33f, 0.40f, 0.32f, 0.42f)), ("full", R(0.33f, 0.40f, 0.32f, 0.42f)), ("extended", R(0.33f, 0.40f, 0.32f, 0.42f)));
            Regions(c, "exit", ("full", R(0.52f, 0.26f, 0.48f, 0.68f)), ("extended", R(0.52f, 0.26f, 0.48f, 0.68f)));

            c.reverse = new ReverseSearch
            {
                researchId = "archive",
                title = "Videoarchiv: Welche Datei ist das Original?",
                intro = "Das Archiv liefert drei Dateien mit derselben Szene. Nur eine ist die unbearbeitete Aufnahme der Flurkamera. Vergleiche Details: Spiegelung, Farben, Auflösung, Zeitstempel.",
                stillImage = "c1_viral",
                stillCaption = "Standbild aus dem viralen Clip",
                hits = new List<SearchHit>
                {
                    new SearchHit { image = "c1_viral", mirrored = true, source = "Stadtgeflüster · Repost", date = "heute, 17:58", info = "854 × 480 · neu kodiert", feedback = "Gespiegelt: Das Schild „SPENDEN“ hängt hier links statt rechts. Das ist eine bearbeitete Kopie." },
                    new SearchHit { image = "c1_viral", source = "Schularchiv · CAM 02 Flur Ost", date = "heute, 17:42:00", info = "1280 × 720 · Originaldatei, 18 s", correct = true, feedback = "Treffer: Kamera, Zeitstempel und Bildausschnitt passen. Die Datei ist länger als der virale Clip." },
                    new SearchHit { image = "c1_viral", lowRes = true, tint = new Color(1f, 0.5f, 0.45f), source = "CampusWatch · Story", date = "heute, 17:44", info = "540 × 304 · mit Filter", feedback = "Rotstich und geringe Auflösung: Das ist die virale Fassung selbst, nicht die Quelle." }
                }
            };

            c.interviews["staff"] = new Interview
            {
                researchId = "staff",
                person = "Frau Demir",
                role = "Sekretariat",
                avatar = "demir",
                opening = "Frau Demir sortiert gerade Post. Maya steht neben dir. Du hast Zeit für zwei Fragen – stell sie gut.",
                closing = "Frau Demir reicht dir eine Kopie des Übergabeprotokolls. Maya schickt dir ihre Notizen.",
                rounds = new List<InterviewRound>
                {
                    new InterviewRound
                    {
                        prompt = "Was fragst du zuerst?",
                        options = new List<InterviewOption>
                        {
                            new InterviewOption("leading", "„Lina hat doch Geld aus der Kasse genommen, oder?“", "„Genommen? So würde ich das nicht nennen. Und wenn Sie mir so kommen, sage ich lieber gar nichts über Schüler.“"),
                            new InterviewOption("good", "„Was ist heute Nachmittag mit der Spendenkasse passiert?“", "„Herr Albers hat gegen halb sechs angerufen: Das Schloss der Kasse klemmt. Er hat eine Schülerin gebeten, den Umschlag zu mir zu bringen.“"),
                            new InterviewOption("off", "„War das Schulfest eigentlich ein Erfolg?“", "„Da fragen Sie besser die SV. Was wollen Sie denn wirklich wissen?“")
                        }
                    },
                    new InterviewRound
                    {
                        prompt = "Sie erwähnt den Umschlag. Wie hakst du nach?",
                        options = new List<InterviewOption>
                        {
                            new InterviewOption("off", "„Kennen Sie den Account CampusWatch?“", "„Social Media? Da bin ich die Falsche.“"),
                            new InterviewOption("leading", "„Fehlte da nicht Geld, als er ankam?“", "„Der Umschlag war verschlossen. Ich zähle doch nicht nach, nur weil ein Video kursiert.“"),
                            new InterviewOption("good", "„Wurde der Umschlag bei Ihnen abgegeben – und ist das irgendwo festgehalten?“", "„Ja, um 17:48. Ich habe die Übergabe ins Protokoll eingetragen. Hier, sehen Sie selbst.“")
                        }
                    }
                }
            };

            c.kimError = new KimError
            {
                text = "KI-Analyse abgeschlossen: Die Tonspur des viralen Clips ist zu 94 % original – keine Nachbearbeitung erkennbar.",
                confidence = 94,
                disproof = new[] { "audio", "audio-observation" },
                correction = "Korrektur von mir: Ich lag falsch. Die dramatische Tonspur wurde erst beim Repost ergänzt. Meine 94 % waren nur ein Mustervergleich, keine Quellenprüfung. Gut, dass du nachgesehen hast.",
                summary = "Kim hielt die Tonspur für „zu 94 % original“ – sie wurde aber erst beim Repost ergänzt."
            };
            c.networkGroups = new[] { "Klasse 9b", "Schule", "Lokalblog", "Stadt" };
            return c;
        }

        static CaseData ExtendC2(CaseData c)
        {
            Regions(c, "sign", ("full", R(0.10f, 0.22f, 0.30f, 0.64f)), ("extended", R(0.10f, 0.22f, 0.30f, 0.64f)));
            Regions(c, "scrape", ("viral", R(0.22f, 0.36f, 0.48f, 0.42f)), ("full", R(0.30f, 0.44f, 0.30f, 0.36f)), ("extended", R(0.30f, 0.44f, 0.30f, 0.36f)));
            Regions(c, "bin", ("full", R(0.58f, 0.30f, 0.42f, 0.64f)), ("extended", R(0.58f, 0.30f, 0.42f, 0.64f)));

            c.reverse = new ReverseSearch
            {
                researchId = "reverse",
                title = "Rückwärtssuche: Woher stammt das Bild?",
                intro = "Die Suche findet drei Bilder, die dem Standbild ähneln. Welches ist die ursprüngliche Quelle? Achte auf Blech, Koch, Mütze – und auf alles, was der enge Ausschnitt nicht zeigt.",
                stillImage = "c2_viral",
                stillCaption = "Standbild aus dem viralen Post",
                hits = new List<SearchHit>
                {
                    new SearchHit { image = "c2_viral", tint = new Color(0.72f, 1f, 0.66f), source = "@mensa_wahrheit + 37 Konten", date = "heute, 12:41", info = "720 × 405 · Grünfilter", feedback = "Das ist der virale Post selbst, nur umgefärbt. Gesucht ist eine ältere Quelle." },
                    new SearchHit { image = "c2_viral", mirrored = true, lowRes = true, source = "Elterngruppe Stadtteil", date = "heute, 13:05", info = "480 × 270 · Weiterleitung", feedback = "Gespiegelt und verkleinert: eine Weiterleitung von heute, keine Quelle." },
                    new SearchHit { image = "c2_film", source = "Berufskolleg Am Hafen · Lehrfilm", date = "14.03.2023", info = "1280 × 720 · Hygiene Modul 3", correct = true, feedback = "Treffer: Gleiches Blech, gleicher Koch, gleiche Mütze – aber das volle Bild zeigt eine Lehrküche, Kalender „März 2023“ und eine Entsorgung." }
                }
            };

            c.interviews["kitchen"] = new Interview
            {
                researchId = "kitchen",
                person = "Herr Sommer",
                role = "Mensa-Koch",
                avatar = "sommer",
                opening = "Herr Sommer steht in der Küchentür, sichtlich angespannt. Maya ist dabei. Du hast Zeit für zwei Fragen.",
                closing = "Herr Sommer holt den Kontrollbericht aus dem Büro. Maya notiert seine Aussage.",
                rounds = new List<InterviewRound>
                {
                    new InterviewRound
                    {
                        prompt = "Wie beginnst du das Gespräch?",
                        options = new List<InterviewOption>
                        {
                            new InterviewOption("good", "„Wie haben Sie den Clip heute erlebt?“", "„Ich hab das Video gesehen und dachte, ich spinne. Das ist nicht meine Küche, und das bin nicht ich.“"),
                            new InterviewOption("leading", "„Warum haben Sie verschimmeltes Essen ausgegeben?“", "„Ich habe gar nichts ausgegeben! Wenn Sie so fragen, ist das Gespräch gleich vorbei.“"),
                            new InterviewOption("off", "„Was gibt es morgen zu essen?“", "„Linsen. Aber deswegen sind Sie nicht hier, oder?“")
                        }
                    },
                    new InterviewRound
                    {
                        prompt = "Er widerspricht dem Post. Was brauchst du jetzt?",
                        options = new List<InterviewOption>
                        {
                            new InterviewOption("leading", "„Also gab es bei Ihnen nie irgendein Problem?“", "„Das würde ich so nicht sagen. Wer behauptet, alles sei immer perfekt, lügt auch.“"),
                            new InterviewOption("off", "„Steckt die Konkurrenz dahinter?“", "„Vielleicht. Aber beweisen kann ich das nicht – und Sie auch nicht.“"),
                            new InterviewOption("good", "„Gibt es einen offiziellen Bericht, der zeigt, wie die Küche dasteht?“", "„Die Kontrolle im September. Am Essen nichts. Im Mai war der Kühlraum zu warm – ist repariert und steht auch drin. Ich zeig's Ihnen.“")
                        }
                    }
                }
            };

            c.kimError = new KimError
            {
                text = "KI-Analyse abgeschlossen: Fliesen, Licht und Arbeitsplatte passen zu 91 % zu unserer Mensa. Für mich sieht das eindeutig nach unserer Küche aus.",
                confidence = 91,
                disproof = new[] { "original", "sign-observation", "bin-observation" },
                correction = "Korrektur von mir: Das war daneben. Der Clip stammt aus einem Lehrfilm des Berufskollegs. Ähnliche Fliesen beweisen gar nichts – ich habe nur Muster verglichen, keine Quelle geprüft.",
                summary = "Kim hielt die Küche „zu 91 %“ für unsere Mensa – es war ein Lehrfilm von 2023."
            };
            c.networkGroups = new[] { "Stufengruppe", "Neue Konten", "Elterngruppe", "Stadtteil" };
            return c;
        }
    }
}
