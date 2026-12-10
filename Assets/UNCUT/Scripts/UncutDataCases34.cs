using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// UN//CUT – case 03 (an AI-generated photo) and case 04 (a real video everyone calls fake).
namespace Uncut
{
    public static partial class Cases
    {
        static VideoFile VF(string key, string file, string label, float duration, string chip, string unlock, string lockToast, string noteTitle, string note)
            => new VideoFile { key = key, file = file, label = label, duration = duration, chip = chip, unlock = unlock, lockToast = lockToast, noteTitle = noteTitle, note = note };

        static Clue Cl2(string id, string label, string where, string evidence, string version, float from, float to, Rect? region)
        {
            var c = new Clue { id = id, label = label, where = where, evidence = evidence };
            c.windows[version] = new Vector2(from, to);
            if (region.HasValue) c.regions[version] = region.Value;
            return c;
        }

        static ResearchAction RA(string id, string title, string detail, string icon, string[] gives, string who, string avatar, string message, string kim)
            => new ResearchAction { id = id, title = title, detail = detail, icon = icon, gives = gives, who = who, avatar = avatar, message = message, kim = kim };

        static Claim CT(string id, string text, params string[] proof) => new Claim { id = id, text = text, truth = "true", proof = proof };
        static Claim CF(string id, string text, string why, bool triggersAccusation = false) =>
            new Claim { id = id, text = text, truth = "false", why = why, triggersAccusation = triggersAccusation };

        static InterviewRound Round(string prompt, params InterviewOption[] options) => new InterviewRound { prompt = prompt, options = options.ToList() };
        static InterviewOption Good(string q, string a) => new InterviewOption("good", q, a);
        static InterviewOption Lead(string q, string a) => new InterviewOption("leading", q, a);
        static InterviewOption Off(string q, string a) => new InterviewOption("off", q, a);

        // ==================================================================== case 03
        static CaseData BuildC3()
        {
            var c = new CaseData
            {
                id = "c3",
                next = "c4",
                chip = "Fall 03 · Schulhof-Foto",
                label = "FALL 03 · SCHULHOF-FOTO",
                amount = "SCHULHOF-FOTO",
                startMinute = 15 * 60 + 12,
                ticks = new[] { "15:30", "15:45" },
                deadlineLabel = "16:00",
                intro = new IntroData
                {
                    time = "15:12", stamp = "GESTERN 17:40", sender = "Noah", avatar = "noah",
                    messages = new[] { "Hast du das Foto in der Stufengruppe gesehen?", "Angeblich gestern auf unserem Schulhof." },
                    preview = "SCHLÄGEREI AUF UNSEREM SCHULHOF – 10c ESKALIERT",
                    stats = new[] { "◉ 7.8k", "↗ 1.2k", "♡ 340" },
                    closing = "Um 16:00 gibt die Schulleitung ein Statement.",
                    titleLine1 = "Ein Foto.", titleLine2 = "Kein Beweis?",
                    copy = "Ein Foto von einer Schlägerei. Eine Klasse am Pranger. Und niemand, der dabei war."
                },
                feed = new List<FeedLine>
                {
                    F("Noah", "noah", "Hast du das Foto in der Stufengruppe gesehen?"),
                    F("Noah", "noah", "Angeblich gestern auf unserem Schulhof. Die 10c."),
                    F("Ben", "ben", "Ich hab's diesmal nicht geteilt. Aber es sieht SO echt aus.")
                },
                kimIntro = "Kim hier. Ein Foto ist schwerer zu prüfen als ein Video – es hat kein Davor und kein Danach. Achte auf Details und auf die Quelle.",
                poster = "e3_poster",
                showEnvelope = false,
                videoFiles = new List<VideoFile>
                {
                    VF("viral", "e3_viral.mp4", "VIRALES FOTO", 6, "Viral · 6 s", null, null, "Komprimierter Clip", "Ein Foto als kurzer Clip, stark komprimiert. Details gehen verloren."),
                    VF("extended", "e3_extended.mp4", "ORIGINALDATEI · ZOOM", 12, "Hochaufgelöst · 12 s", "hires", "Fordere erst die Originaldatei an.", "Volle Auflösung", "Die Kamera fährt über das Bild: Schrift, Hände, Gesichter."),
                    VF("full", "e3_original.mp4", "BILDGENERATOR-GALERIE", 18, "Galerie · 18 s", "gallery", "Finde erst heraus, woher das Bild stammt.", "Die Quelle", "Die Seite, auf der das Bild zuerst auftauchte."),
                    VF("repost", "e3_repost.mp4", "REPOST MIT SIRENE", 6, "Repost · 6 s", "repost", "Analysiere zuerst das Konto, das es verbreitet.", "Verstärkter Repost", "So läuft das Bild bei den meisten Konten. Achte auf den Ton.")
                },
                evidence = EvDict(
                    Ev("viral", "Das virale Schulhof-Foto", "Bild · gestern 17:40", "Zwei Schüler raufen vor der Schule.", "Ein Foto mit einer Rauferei vor einem Schulgebäude, gepostet von @schulhof_insider mit „Die 10c mal wieder“.", "▣"),
                    Ev("hires", "Hochaufgelöste Originaldatei", "Bild · 4096 × 2304", "Zeigt Details, die der Clip verschluckt.", "In voller Auflösung sind Schrift, Hände und Gesichter genau zu erkennen.", "◫"),
                    Ev("gallery", "Galerie eines KI-Generators", "Quelle · PixelDream", "Das Bild stammt aus einem Bildgenerator.", "Die Rückwärtssuche führt zur Galerie von @nachtbild_ai auf PixelDream – mit Prompt und Variationen.", "⌕"),
                    Ev("repost", "Repost mit Sirene", "Video · @schulnews_247", "Der meistgeteilte Upload hat Ton.", "Ein News-Account hat das Foto mit „BREAKING“-Banner und Sirene neu hochgeladen.", "≋"),
                    Ev("metadata", "Metadaten der Datei", "Dateiprüfung", "Keine Kameradaten, Software „PixelDream v4“.", "Die Datei enthält keine Kamera- oder Ortsdaten. Als Software ist „PixelDream v4“ eingetragen, erstellt gestern um 03:12.", "≡"),
                    Ev("janitor", "Aussage von Herrn Brandt", "Gespräch · Hausmeister", "„Der Hof ist seit Montag gesperrt.“", "Hausmeister Brandt sagt, der Schulhof sei seit Montag wegen neuer Fahrradständer gesperrt; gestern sei dort niemand gewesen.", "✉"),
                    Ev("fence", "Foto vom Bauzaun", "Dokument · Montag", "Bauzaun und Aushang am Schulhoftor.", "Das Versicherungsfoto des Hausmeisters zeigt den Bauzaun am Schulhof mit Datum von Montag.", "▤"),
                    Ev("account", "Analyse des Kontos", "Quellenprüfung · Noah", "Gestern angelegt, postet nur KI-Bilder.", "@schulhof_insider wurde gestern angelegt und hat bisher ausschließlich generierte Bilder geteilt.", "⌗"),
                    Ev("fight-observation", "Die „Rauferei“", "Eigene Beobachtung", "Zu sehen ist eine Szene – nicht, wo und wann.", "Das Bild zeigt zwei Raufende vor einer Schule. Ort, Datum und Personen stehen nur im Post.", "⌕"),
                    Ev("sign-observation", "Unlesbares Schild", "Eigene Beobachtung", "„GESAMTSCHUIE AN PRAK“ – verzerrte Buchstaben.", "Das Schild über dem Eingang ergibt keinen Sinn. Bildgeneratoren scheitern oft an Schrift.", "⌖"),
                    Ev("hand-observation", "Hand mit sechs Fingern", "Eigene Beobachtung", "Die erhobene Hand hat sechs Finger.", "In der Bildmitte hat eine Hand sechs Finger – ein typischer Fehler von Bildgeneratoren.", "✋"),
                    Ev("twin-observation", "Doppelte Person", "Eigene Beobachtung", "Rechts stehen zwei identische Personen.", "Zwei Personen am rechten Rand gleichen sich in Kleidung, Frisur und Haltung exakt.", "⧉"),
                    Ev("prompt-observation", "Der Prompt", "Eigene Beobachtung", "„schoolyard fight between teenagers …“", "In der Galerie steht die Textanweisung, mit der das Bild erzeugt wurde – sie beschreibt genau diese Szene.", "✎"),
                    Ev("siren-observation", "Sirene im Repost", "Eigene Beobachtung", "Ein Foto hat keinen Ton – die Sirene wurde ergänzt.", "Der Repost hat eine Sirene und ein „BREAKING“-Banner. Beides wurde nachträglich hinzugefügt.", "≋")
                ),
                groups = new List<EvidenceGroup>
                {
                    new EvidenceGroup { title = "Bilder & Dateien", ids = new[] { "viral", "hires", "gallery", "repost" } },
                    new EvidenceGroup { title = "Dokumente & Quellen", ids = new[] { "metadata", "janitor", "fence", "account" } },
                    new EvidenceGroup { title = "Eigene Beobachtungen", ids = new[] { "fight-observation", "sign-observation", "hand-observation", "twin-observation", "prompt-observation", "siren-observation" } }
                },
                clues = new List<Clue>
                {
                    Cl2("fight", "Die „Rauferei“ im Bild", "im viralen Clip", "fight-observation", "viral", 0.5f, 5.9f, new Rect(0.28f, 0.14f, 0.44f, 0.72f)),
                    Cl2("sign", "Das Schild über dem Eingang", "am Anfang der Originaldatei", "sign-observation", "extended", 0f, 3.6f, new Rect(0.08f, 0.28f, 0.84f, 0.38f)),
                    Cl2("hand", "Die erhobene Hand", "in der Mitte der Originaldatei", "hand-observation", "extended", 4.3f, 8f, new Rect(0.28f, 0.08f, 0.44f, 0.64f)),
                    Cl2("twins", "Die Personen rechts", "am Ende der Originaldatei", "twin-observation", "extended", 8.6f, 12f, new Rect(0.56f, 0.14f, 0.42f, 0.72f)),
                    Cl2("prompt", "Der Text neben dem Bild", "in der Galerie", "prompt-observation", "full", 1f, 9f, new Rect(0.57f, 0.1f, 0.42f, 0.6f)),
                    Cl2("siren", "Der Ton im Repost", "im Repost", "siren-observation", "repost", 1f, 99f, null)
                },
                checklistOrder = new[] { "fight", "sign", "hand", "twins", "prompt", "siren" },
                research = new List<ResearchAction>
                {
                    RA("reverse", "Rückwärtssuche starten", "Gibt es das Bild schon woanders – und wo zuerst?", "⌕", new[] { "gallery" }, "Noah", "noah", "Treffer! Das Bild liegt in der Galerie eines KI-Generators. Hochgeladen gestern Nacht.", "Ein Bildgenerator als Quelle. Unter „Clip prüfen“ kannst du dir die Galerie jetzt ansehen."),
                    RA("hires", "Originaldatei & Metadaten", "Die volle Auflösung anfordern und die Dateidaten prüfen", "◫", new[] { "hires", "metadata" }, "Ben", "ben", "Ich hab die Originaldatei. Keine Kameradaten, nur eine Software: „PixelDream v4“.", "Volle Auflösung heißt: mehr Details. Schau dir unter „Clip prüfen“ Schrift, Hände und Gesichter an."),
                    RA("janitor", "Beim Hausmeister nachfragen", "War gestern überhaupt jemand auf dem Schulhof?", "✉", new[] { "janitor", "fence" }, "Maya", "maya", "Herr Brandt sagt, der Hof ist seit Montag gesperrt. Er hat sogar ein Foto vom Bauzaun.", "Aussage plus Foto mit Datum – das ist mehr als nur eine Erinnerung."),
                    RA("account", "Konto analysieren", "Wer hat es zuerst gepostet, und wer verbreitet es?", "⌗", new[] { "account", "repost" }, "Noah", "noah", "@schulhof_insider gibt es seit gestern und postet nur KI-Bilder. Und ein News-Account hat eine Version mit Sirene hochgeladen.", "Ein frisches Konto sagt etwas über die Verbreitung, aber noch nichts darüber, wer dahintersteckt.")
                },
                timeline = new List<TimelineEvent>
                {
                    new TimelineEvent { id = "fence", label = "Der Hausmeister sperrt den Schulhof wegen Bauarbeiten", order = 1, evidence = "fence" },
                    new TimelineEvent { id = "generated", label = "Das Bild wird nachts im KI-Generator erstellt", order = 2, evidence = "metadata" },
                    new TimelineEvent { id = "post", label = "@schulhof_insider postet es als „gestern auf dem Schulhof“", order = 3, evidence = "viral" },
                    new TimelineEvent { id = "repost", label = "Ein News-Account lädt es mit Sirene neu hoch", order = 4, evidence = "repost" }
                },
                claims = new List<Claim>
                {
                    CT("shown", "Das Bild zeigt eine Rauferei vor einem Schulgebäude.", "viral", "fight-observation", "hires"),
                    CF("fight", "Die 10c hat sich gestern auf unserem Schulhof geprügelt.", "Das Bild ist generiert, und der Schulhof war gesperrt.", triggersAccusation: true),
                    CT("ai", "Das Bild wurde mit einem KI-Bildgenerator erstellt.", "gallery", "metadata", "prompt-observation"),
                    CT("artifacts", "Im Bild stecken typische KI-Fehler wie sechs Finger und unlesbare Schrift.", "hand-observation", "sign-observation", "twin-observation", "hires"),
                    CT("closed", "Der Schulhof war gestern wegen Bauarbeiten gesperrt.", "fence", "janitor"),
                    CF("creator", "Ein Schüler der 9a hat das Bild erstellt, um die 10c fertigzumachen.", "Dafür gibt es keinen einzigen Beleg – so entsteht der nächste falsche Vorwurf."),
                    CT("account", "Das Konto, das es zuerst postete, ist einen Tag alt und teilt nur KI-Bilder.", "account"),
                    CF("always", "KI-Bilder erkennt man immer sofort an sechs Fingern.", "Überverallgemeinerung: Viele KI-Bilder haben keine solchen Fehler."),
                    CT("siren", "Die Sirene im Repost wurde nachträglich ergänzt.", "siren-observation", "repost"),
                    new Claim { id = "open", text = "Wer das Bild erstellt hat, ist bisher nicht belegt.", truth = "hedge" }
                },
                exculpation = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("ai", "gallery"), new KeyValuePair<string, string>("closed", "fence") },
                contextClaim = "account",
                falseOutcome = "backfire",
                headline = ids =>
                {
                    if (ids.Contains("fight")) return "Schlägerei auf dem Schulhof: 10c außer Kontrolle!";
                    if (ids.Contains("creator")) return "Enthüllt: 9a steckt hinter dem Fake-Foto!";
                    if (ids.Contains("ai") && ids.Contains("closed")) return "Schulhof-Foto: Ein Bild, das nie passiert ist";
                    return "Schulhof-Foto: Was wir wissen – und was nicht";
                },
                connections = new List<Connection>
                {
                    new Connection("viral", "gallery", "Das virale Foto liegt in der Galerie eines KI-Generators – es ist kein Schnappschuss vom Schulhof."),
                    new Connection("viral", "fence", "Auf dem Bild ist der Hof offen. Tatsächlich stand dort seit Montag ein Bauzaun."),
                    new Connection("hires", "metadata", "Die Originaldatei hat keine Kameradaten, nur die Software „PixelDream“."),
                    new Connection("gallery", "metadata", "Galerie und Metadaten nennen dieselbe Uhrzeit: gestern, 03:12."),
                    new Connection("hand-observation", "hires", "Sechs Finger: In der hochaufgelösten Datei ist der typische KI-Fehler deutlich."),
                    new Connection("sign-observation", "hires", "Das Schild ist unlesbar – Bildgeneratoren scheitern oft an Schrift."),
                    new Connection("twin-observation", "hires", "Zwei identische Personen: Der Generator hat eine Figur doppelt erzeugt."),
                    new Connection("prompt-observation", "gallery", "Der Prompt beschreibt genau die Szene des viralen Fotos."),
                    new Connection("fight-observation", "gallery", "Die „Rauferei“ ist das Motiv aus dem Prompt – kein Ereignis an unserer Schule."),
                    new Connection("janitor", "fence", "Aussage und datiertes Foto des Hausmeisters stützen sich gegenseitig."),
                    new Connection("account", "viral", "Das Konto, das zuerst postete, ist einen Tag alt und teilt nur KI-Bilder."),
                    new Connection("account", "repost", "Konto und Sirenen-Repost gehören zur selben Verbreitungswelle."),
                    new Connection("siren-observation", "repost", "Ein Foto hat keinen Ton: Die Sirene wurde erst im Repost ergänzt.")
                },
                clockEvents = new List<ClockEvent>
                {
                    new ClockEvent { at = 18, feed = F("Noah", "noah", "Die Lokalzeitung hat bei der Schule angefragt. Jetzt wird's offiziell."), toast = "15:30 · Die Lokalzeitung fragt nach." },
                    new ClockEvent { at = 33, harm = true, feed = F("Lina", "lina", "Zwei aus der 10c wurden im Bus beschimpft. Einer hat geweint."), toast = "15:45 · Schüler der 10c werden angefeindet." },
                    new ClockEvent { at = 48, deadline = true, feed = F("Maya", "maya", "Die Schulleitung gibt JETZT ihr Statement ab. Für Recherche ist keine Zeit mehr."), toast = "16:00 · Redaktionsschluss! Veröffentliche jetzt deinen Bericht." }
                },
                story = new List<StoryBeat>
                {
                    new StoryBeat { feed = F("Noah", "noah", "Das Konto @schulhof_insider gibt es erst seit gestern. Komisch, oder?") },
                    new StoryBeat { rumor = true, feed = F("Ben", "ben", "In der Stufengruppe heißt es, die 10c bekommt Hausverbot. Wer sagt sowas?") },
                    new StoryBeat { feed = F("Lina", "lina", "Die 10c-Leute sagen, sie waren gestern gar nicht in der Schule. Hört ihnen jemand zu?") },
                    new StoryBeat { rumor = true, feed = F("Maya", "maya", "Wir haben mehrere Quellen. Achtet darauf, was unabhängig bestätigt ist.") }
                },
                text = new CaseTexts
                {
                    deadlineObjective = "Redaktionsschluss! Die Schulleitung gibt ihr Statement – veröffentliche deinen Bericht.",
                    researchPrompt = "Das Foto soll „gestern auf unserem Schulhof“ entstanden sein. Prüfe, woher es wirklich stammt.",
                    upcoming = new[] { "Um 15:30 fragt die Lokalzeitung bei der Schule nach.", "Spätestens um 15:45 wird es für die 10c richtig unangenehm.", "Um 16:00 gibt die Schulleitung ein Statement." },
                    videoIntro = "Dieses Foto geht als kurzer Clip herum. Der Post behauptet: „Die 10c hat sich gestern auf unserem Schulhof geprügelt.“ Was zeigt das Bild wirklich?",
                    videoFirst = "Spiele den Clip ab und pausiere auf der „Rauferei“.",
                    videoLocked = "Mehr Details zeigt erst die hochaufgelöste Originaldatei. Fordere sie in der Recherche an.",
                    videoOnViral = "Wähle unten „Hochaufgelöst“ oder „Galerie“ – dort siehst du, was die Kompression verschluckt.",
                    videoMore = "Suche weiter: Schrift, Hände, Gesichter – wo stimmt das Bild nicht?",
                    timelineIntro = "Ordne die Ereignisse – so wird sichtbar, ob die Szene überhaupt passiert sein kann.",
                    timelineLocked = "Bisher kennst du nur das Foto. Wann es entstand und was auf dem Schulhof los war, zeigt erst die Recherche.",
                    timelineSolved = "Passt: Der Hof war gesperrt, das Bild entstand nachts im Generator. Die Szene hat nie stattgefunden.",
                    timelineWrong = "Noch nicht ganz: Was war zuerst – der Bauzaun oder das Bild?",
                    falseNote = "Mindestens eine Aussage geht weiter, als deine Belege tragen – gegen die 10c oder gegen andere.",
                    exculpatoryHeld = "Du hast Belege, die die 10c entlasten – die stehen aber noch nicht vollständig im Bericht.",
                    coreQuestion = "Die wichtigste Frage bleibt offen: Ist das Foto echt, und war der Schulhof überhaupt offen?",
                    harmedHint = "Die 10c wurde schon angefeindet",
                    fairnessHint = "Schützt der Bericht die 10c – ohne andere ohne Beleg zu beschuldigen?",
                    publishHint = "Kleiner Hinweis: Ein KI-Bild zu entlarven heißt nicht, den Ersteller zu kennen. Und nicht jedes KI-Bild hat sechs Finger."
                },
                tips = new CaseTips
                {
                    video = (has, clue) =>
                    {
                        if (!clue("fight")) return "Pausiere im viralen Clip zwischen Sekunde 1 und 5 und zieh einen Rahmen um die beiden in der Mitte.";
                        if (!has("hires")) return "Mehr Details gibt es nur in der hochaufgelösten Datei. Die bekommst du in der Recherche.";
                        if (!clue("sign")) return "Lies das Schild an der Schule – ganz am Anfang der Originaldatei.";
                        if (!clue("hand")) return "Zähl die Finger der erhobenen Hand in der Bildmitte.";
                        if (!clue("twins")) return "Schau am Ende der Originaldatei nach rechts: Wer steht da – und wie oft?";
                        if (has("gallery") && !clue("prompt")) return "In der Galerie steht der Prompt neben dem Bild. Rahme ihn ein.";
                        if (has("repost") && !clue("siren")) return "Hör dir den Repost an. Hatte das Foto überhaupt Ton?";
                        return "Aus dem Material hast du alles herausgeholt, was ich sehe.";
                    },
                    research = done =>
                    {
                        if (!done("reverse")) return "Bei Bildern ohne klare Quelle: zuerst eine Rückwärtssuche.";
                        if (!done("janitor")) return "Ob gestern etwas auf dem Hof war, weiß der, der die Schlüssel hat.";
                        if (!done("hires")) return "Die Originaldatei verrät mehr als ein komprimierter Clip – auch in den Metadaten.";
                        return "Wer hat das zuerst gepostet? Ein Blick auf das Konto lohnt sich.";
                    },
                    timelineMissing = "Für den Ablauf fehlt dir noch, wann das Bild entstand und was auf dem Hof war.",
                    timelineOrder = "Überleg: Seit wann steht der Bauzaun? Und wann wurde das Bild erstellt und gepostet?",
                    reportStart = "Fang mit dem an, was das Bild sicher zeigt – und ergänze, was deine Recherche belegt."
                },
                outcomes = new Dictionary<string, Outcome>
                {
                    ["claim"] = Out("Die Hetzjagd", "Ein Bild reicht, wenn niemand prüft.",
                        "Die Redaktion bestätigt die angebliche Schlägerei. Die 10c wird zum Gespött der Schule, Eltern fordern Konsequenzen. Dabei hat die Szene nie stattgefunden – das Bild stammt aus einem Generator.",
                        F("Ben", "ben", "Die Leute zitieren uns. Aber wir haben das Foto nie wirklich geprüft."),
                        F("Lina", "lina", "Die 10c war gestern nicht mal in der Schule. Bitte korrigiert das."),
                        E3("00:01", "NEUER POST", "„Sogar die Schülerzeitung bestätigt es.“ Das Foto wird erneut geteilt."),
                        E3("00:02", "ELTERNGRUPPE", "Eltern fordern Konsequenzen für die 10c."),
                        E3("00:03", "KLARSTELLUNG", "Der Hausmeister widerspricht. Viele haben das Bild längst gespeichert.")),
                    ["backfire"] = Out("Der falsche Täter", "Auch die Entlarvung braucht Belege.",
                        "Die Redaktion entlarvt das KI-Bild, nennt dann aber einen Schuldigen oder verallgemeinert, ohne es belegen zu können. Genau so war auch der Vorwurf gegen die 10c entstanden. Die Debatte dreht sich nun um euren Fehler.",
                        F("Maya", "maya", "Eine Beschwerde. Für diese eine Aussage haben wir nichts in der Hand."),
                        F("Lina", "lina", "Der Rest war gut. Aber jetzt redet keiner mehr darüber."),
                        E3("00:01", "NEUER POST", "Eure Enthüllung verbreitet sich schnell."),
                        E3("00:02", "WIDERSPRUCH", "Die Betroffenen verlangen Belege. Ihr habt keine."),
                        E3("00:03", "VERTRAUEN", "„Die machen doch genau dasselbe“, heißt es in den Kommentaren.")),
                    ["rushed"] = Out("Der Schnellschuss", "Schnell veröffentlicht heißt nicht geprüft.",
                        "Die Redaktion veröffentlicht, bevor sie geprüft hat, woher das Foto stammt. Der Bericht sagt nicht, ob die Szene echt ist. Viele lesen ihn als Bestätigung.",
                        F("Ben", "ben", "Wir waren schnell, aber was haben wir eigentlich geprüft?"),
                        F("Lina", "lina", "Die 10c hat das gelesen. Niemand hat vorher mit ihnen gesprochen."),
                        E3("00:01", "NEUER POST", "Euer Bericht erscheint – aber er sagt kaum mehr als der Post selbst."),
                        E3("00:02", "KOMMENTARE", "„Ist das jetzt echt oder nicht?“ – Darauf gibt euer Text keine Antwort."),
                        E3("00:03", "VERTRAUEN", "Viele lesen den Beitrag als Bestätigung.")),
                    ["cautious"] = Out("Die offene Frage", "Ehrlich, aber nicht fertig.",
                        "Die Redaktion zeigt Zweifel am Foto, klärt aber nicht vollständig, woher es stammt und ob der Hof offen war. Nichts daran ist falsch – die 10c ist damit aber noch nicht entlastet.",
                        F("Maya", "maya", "Immerhin behaupten wir nichts. Aber die entscheidende Frage bleibt offen."),
                        F("Ben", "ben", "Die Schulleitung wartet ab. Die 10c hängt weiter in der Luft."),
                        E3("00:01", "NEUER POST", "Eure Redaktion sagt, was bekannt ist – und was nicht."),
                        E3("00:02", "RÜCKFRAGE", "Eltern wollen wissen, ob es die Schlägerei gab."),
                        E3("00:03", "WEITERE QUELLE", "Jemand verweist auf den Bauzaun am Schulhof.")),
                    ["evidence"] = Out("Das Bild, das nie passierte", "Täuschend echt. Und trotzdem erfunden.",
                        "Das Foto stammt aus einem Bildgenerator, erstellt nachts um 03:12. Der Schulhof war wegen Bauarbeiten gesperrt. Die 10c ist entlastet – wer das Bild erstellt hat, lässt der Bericht offen, weil es niemand belegen kann.",
                        F("Maya", "maya", "Der Bericht erklärt auch, woran man es erkannt hat. Das teilen gerade viele."),
                        F("Lina", "lina", "Die 10c hat sich bedankt. Morgen ist es Thema im Unterricht."),
                        E3("00:01", "EINORDNUNG", "Galerie, Metadaten und Bauzaun-Foto sind veröffentlicht."),
                        E3("00:02", "REAKTION", "Die Lokalzeitung übernimmt eure Einordnung."),
                        E3("00:03", "VERBLEIBENDES RISIKO", "Das Konto postet bereits das nächste generierte Bild.")),
                    ["delay"] = Out("Zu spät eingeordnet", "Nicht zu berichten ist ebenfalls eine Entscheidung.",
                        "Die Redaktion wartet. Die Schulleitung gibt ihr Statement ohne eure Recherche, und das Foto bleibt die einzige Version, die viele kennen.",
                        F("Noah", "noah", "Das Foto bleibt die einzige Version, die viele sehen."),
                        F("Ben", "ben", "Wir hatten etwas in der Hand. Jetzt ist es zu spät."),
                        E3("00:01", "KEINE MELDUNG", "Eure Redaktion wartet auf verlässlichere Quellen."),
                        E3("00:02", "STATEMENT", "Die Schulleitung kündigt „Aufklärung“ an – ohne Details."),
                        E3("00:03", "FOLGE", "Die 10c bleibt im Gerede."))
                },
                correction = new Correction
                {
                    evidence = "gallery",
                    text = "Du hast die Behauptung zurückgenommen. Viele sehen die Korrektur, andere haben das Bild längst gespeichert. Ben: „Ein Bild war noch nie so billig zu fälschen.“",
                    report = "Die Redaktion stellt klar: Das Foto wurde mit einem KI-Generator erstellt. Auf dem gesperrten Schulhof gab es gestern keinen Vorfall."
                },
                twist = new Twist
                {
                    heading = "WAS DAS BILD NICHT ZEIGEN KONNTE",
                    first = "Eine Rauferei vor unserer Schule, angeblich gestern. Die 10c am Pranger.",
                    found = "Das Bild stammt aus einem Generator, und der Schulhof war gesperrt. Die Szene hat nie stattgefunden.",
                    noteEvidence = "account",
                    note = "Offene Frage: Wer hinter dem Konto steckt, ist nicht belegt – auch wenn viele schon Namen nennen."
                },
                reverse = new ReverseSearch
                {
                    researchId = "reverse",
                    title = "Rückwärtssuche: Woher stammt das Bild?",
                    intro = "Die Suche findet drei Treffer. Nur einer ist der Ursprung. Vergleiche Datum, Quelle – und was auf der Seite noch zu sehen ist.",
                    stillImage = "c3_viral",
                    stillCaption = "Standbild aus dem viralen Post",
                    hits = new List<SearchHit>
                    {
                        new SearchHit { image = "c3_repost", source = "@schulnews_247 · Repost", date = "heute, 09:15", info = "720 × 405 · mit Banner", feedback = "Ein Repost von heute – er kam nach dem Original, nicht davor." },
                        new SearchHit { image = "c3_gallery", source = "PixelDream · Galerie @nachtbild_ai", date = "gestern, 03:12", info = "4096 × 2304 · mit Prompt", correct = true, feedback = "Treffer: Das früheste Vorkommen liegt in der Galerie eines KI-Generators – mit Prompt und Variationen." },
                        new SearchHit { image = "c3_viral", mirrored = true, lowRes = true, source = "Elternforum · Weiterleitung", date = "heute, 07:02", info = "480 × 270 · gespiegelt", feedback = "Gespiegelt und verkleinert: eine Weiterleitung von heute, keine Quelle." }
                    }
                },
                kimError = new KimError
                {
                    text = "KI-Analyse abgeschlossen: Licht, Schatten und Kompression wirken natürlich – zu 88 % ein echtes Foto.",
                    confidence = 88,
                    disproof = new[] { "gallery", "metadata", "hand-observation", "prompt-observation" },
                    correction = "Korrektur von mir: Ich lag falsch. Das Bild stammt aus einem Generator – meine 88 % beruhten auf Kompressionsmustern, nicht auf der Quelle. Echt wirken heißt nicht echt sein.",
                    summary = "Kim hielt das Foto „zu 88 %“ für echt – es stammt aus einem KI-Generator."
                },
                networkGroups = new[] { "Stufengruppe", "Schulnews-Konten", "Eltern", "Lokalpresse" }
            };
            c.interviews["janitor"] = new Interview
            {
                researchId = "janitor", person = "Herr Brandt", role = "Hausmeister", avatar = "brandt",
                opening = "Herr Brandt schließt gerade den Geräteraum ab. Maya ist dabei. Du hast Zeit für zwei Fragen.",
                closing = "Herr Brandt zeigt das Versicherungsfoto vom Bauzaun. Maya fotografiert auch den Aushang am Tor.",
                rounds = new List<InterviewRound>
                {
                    Round("Was fragst du zuerst?",
                        Lead("„Sie haben die Schlägerei gestern doch gesehen, oder?“", "„Welche Schlägerei? Wenn Sie mir was in den Mund legen wollen, bin ich raus.“"),
                        Good("„Was war gestern auf dem Schulhof los?“", "„Nichts. Der Hof ist seit Montag gesperrt, Bauzaun wegen der neuen Fahrradständer. Ich hab das Tor selbst abgeschlossen.“"),
                        Off("„Wann kommen die neuen Fahrradständer?“", "„Nächste Woche. Aber deswegen sind Sie nicht hier.“")),
                    Round("Er sagt, der Hof war zu. Wie hakst du nach?",
                        Off("„Wer steckt eigentlich hinter diesem Account?“", "„Keine Ahnung, ich bin nicht bei Insta.“"),
                        Good("„Können Sie das belegen – gibt es ein Foto oder einen Aushang?“", "„Hier, das Foto vom Bauzaun für die Versicherung, mit Datum. Und der Aushang hängt noch am Tor.“"),
                        Lead("„Also lügt der Post komplett?“", "„Ich weiß nur, was hier war. Ob jemand lügt, müssen Sie rausfinden.“"))
                }
            };
            return c;
        }

        // ==================================================================== case 04
        static CaseData BuildC4()
        {
            var c = new CaseData
            {
                id = "c4",
                next = null,
                chip = "Fall 04 · Fuchs im Flur",
                label = "FALL 04 · FUCHS IM FLUR",
                amount = "FUCHS-VIDEO",
                startMinute = 7 * 60 + 22,
                ticks = new[] { "07:40", "07:55" },
                deadlineLabel = "08:10",
                intro = new IntroData
                {
                    time = "07:22", stamp = "HEUTE 07:14", sender = "Lina", avatar = "lina",
                    messages = new[] { "Hast du Emres Fuchs-Video gesehen? 😂", "Alle sagen, das ist KI." },
                    preview = "FUCHS IN DER BIBLIOTHEK?! (KI-FAIL)",
                    stats = new[] { "◉ 12k", "↗ 2.3k", "♡ 980" },
                    closing = "Zur ersten Stunde entscheidet die Schulleitung über Emre.",
                    titleLine1 = "Zu verrückt,", titleLine2 = "um wahr zu sein?",
                    copy = "Ein verwackelter Clip. Ein Fuchs zwischen Bücherregalen. Und ein Schüler, dem niemand glaubt."
                },
                feed = new List<FeedLine>
                {
                    F("Lina", "lina", "Hast du Emres Fuchs-Video gesehen? 😂"),
                    F("Lina", "lina", "Alle sagen, das ist KI. Emre schwört, es ist echt."),
                    F("Ben", "ben", "Ehrlich, das sieht aus wie aus einem Videospiel.")
                },
                kimIntro = "Kim hier. Heute mal andersherum: Nicht alles, was seltsam aussieht, ist gefälscht. Auch Skepsis braucht Belege.",
                poster = "e4_poster",
                showEnvelope = false,
                videoFiles = new List<VideoFile>
                {
                    VF("viral", "e4_viral.mp4", "VIRALER CLIP", 6, "Viral · 6 s", null, null, "Enger Ausschnitt", "Verwackelt, unscharf, flackernd – und ziemlich unglaublich."),
                    VF("extended", "e4_extended.mp4", "EMRES ORIGINAL", 12, "Original · 12 s", "upload", "Finde erst Emres ungeschnittenes Original.", "Ungeschnitten", "Emres Handyvideo von Anfang bis Ende."),
                    VF("full", "e4_original.mp4", "ÜBERWACHUNGSKAMERA", 18, "Kamera 1 · 18 s", "cctv", "Frag zuerst nach der Überwachungskamera.", "Zweite Perspektive", "Die fest installierte Kamera der Bibliothek."),
                    VF("repost", "e4_repost.mp4", "„KI-FAKE“-REPOST", 6, "Repost · 6 s", "debunk", "Finde erst heraus, wer den Fake-Vorwurf verbreitet.", "Der Fake-Stempel", "So sehen die meisten das Video. Vergleiche es mit dem Original.")
                },
                evidence = EvDict(
                    Ev("viral", "Der virale Fuchs-Clip", "Video · heute 07:14", "Ein Fuchs rennt durch die Bibliothek.", "Ein verwackelter Clip zeigt einen Fuchs zwischen den Regalen, unscharf und flackernd.", "▷"),
                    Ev("upload", "Emres Original-Upload", "Video · 07:14 · 1920 × 1080", "Der früheste Upload stammt von Emre.", "Die Rückwärtssuche findet Emres ungeschnittenes Original als frühesten Upload, zwei Minuten nach der Aufnahme.", "▣"),
                    Ev("cctv", "Überwachungskamera Bibliothek", "Video · Kamera 1 · 07:12", "Eine zweite, unabhängige Perspektive.", "Die Kamera der Bibliothek zeigt denselben Fuchs zur selben Zeit aus einem anderen Winkel.", "◉"),
                    Ev("debunk", "Der „KI-Fake“-Account", "Quellenprüfung · Noah", "Der Account verfremdet echte Videos.", "@ki_fails_daily stempelt Videos als „KI-Fake“ und legt nachträglich Glitch-Filter darüber.", "↗"),
                    Ev("librarian", "Aussage von Frau Yılmaz", "Gespräch · Bibliothek", "„Der Notausgang stand offen.“", "Die Bibliothekarin fand den Bücherwagen umgekippt und Pfotenspuren; der Notausgang stand wegen einer Lieferung offen.", "✉"),
                    Ev("damage", "Foto vom Bücherwagen", "Dokument · 07:20", "Umgekippter Wagen, Pfotenspuren.", "Frau Yılmaz hat den umgekippten Wagen um 07:20 fotografiert und dem Hausmeister gemeldet.", "▤"),
                    Ev("wildlife", "Meldung der Wildtierstation", "Telefonat · Stadt", "Fuchs heute früh in der Nähe gesehen.", "Die Wildtierstation bestätigt eine Fuchssichtung nahe der Schule. Hinweise auf eine Krankheit gibt es keine.", "☎"),
                    Ev("fox-observation", "Fuchs im Bild", "Eigene Beobachtung", "Unscharf, aber deutlich ein Fuchs.", "Der Fuchs ist klar zu erkennen. Die Unschärfe kommt von schneller Bewegung und wenig Licht.", "⌕"),
                    Ev("reflection-observation", "Spiegelbild im Fenster", "Eigene Beobachtung", "Emre spiegelt sich mit dem Handy.", "Im Fenster ist Emre selbst zu sehen, wie er mit dem Handy filmt.", "⌖"),
                    Ev("cart-observation", "Der Wagen kippt", "Eigene Beobachtung", "Der Fuchs stößt den Bücherwagen um.", "Der Fuchs streift den Bücherwagen, Bücher fallen – eine echte physische Folge im Raum.", "⇢"),
                    Ev("door-observation", "Offener Notausgang", "Eigene Beobachtung", "Der Fuchs verlässt die Bibliothek durch die Tür.", "In der Überwachungskamera läuft der Fuchs durch den offenen Notausgang hinaus.", "⇥"),
                    Ev("glitch-observation", "Glitch-Streifen im Repost", "Eigene Beobachtung", "Die Störungen wurden nachträglich ergänzt.", "Im „KI-Fake“-Repost liegen Glitch-Streifen und Farbsäume, die im Original fehlen.", "◐")
                ),
                groups = new List<EvidenceGroup>
                {
                    new EvidenceGroup { title = "Videos & Uploads", ids = new[] { "viral", "upload", "cctv", "debunk" } },
                    new EvidenceGroup { title = "Aussagen & Belege", ids = new[] { "librarian", "damage", "wildlife" } },
                    new EvidenceGroup { title = "Eigene Beobachtungen", ids = new[] { "fox-observation", "reflection-observation", "cart-observation", "door-observation", "glitch-observation" } }
                },
                clues = new List<Clue>
                {
                    Cl2("fox", "Der Fuchs im Bild", "im viralen Clip", "fox-observation", "viral", 0.5f, 5.9f, new Rect(0.06f, 0.3f, 0.9f, 0.64f)),
                    Cl2("reflection", "Wer spiegelt sich im Fenster?", "am Anfang von Emres Original", "reflection-observation", "extended", 0f, 3.2f, new Rect(0.4f, 0.06f, 0.48f, 0.78f)),
                    Cl2("cart", "Was passiert mit dem Wagen?", "in der Mitte von Emres Original", "cart-observation", "extended", 6.2f, 10f, new Rect(0f, 0.44f, 0.52f, 0.54f)),
                    Cl2("door", "Wohin läuft der Fuchs?", "am Ende der Überwachungskamera", "door-observation", "full", 12f, 16.8f, new Rect(0f, 0.16f, 0.36f, 0.76f)),
                    Cl2("glitch", "Störungen im Repost", "im Repost", "glitch-observation", "repost", 0.5f, 99f, null)
                },
                checklistOrder = new[] { "fox", "reflection", "cart", "door", "glitch" },
                research = new List<ResearchAction>
                {
                    RA("reverse", "Rückwärtssuche starten", "Wer hat das Video zuerst gepostet – und wer hat es „entlarvt“?", "⌕", new[] { "upload", "debunk" }, "Noah", "noah", "Der früheste Upload ist von Emre, 07:14. Der „KI-Fake“-Stempel kam von @ki_fails_daily – erst um 07:31.", "Erst das Original, dann der Fake-Stempel. Unter „Clip prüfen“ kannst du beide jetzt vergleichen."),
                    RA("library", "In der Bibliothek nachfragen", "Was hat die Bibliothekarin heute früh vorgefunden?", "✉", new[] { "librarian", "damage" }, "Maya", "maya", "Frau Yılmaz hat den umgekippten Bücherwagen fotografiert. Der Notausgang stand offen.", "Eine Aussage mit Foto und Uhrzeit. Passt das zum Video?"),
                    RA("cctv", "Überwachungskamera anfragen", "Gibt es eine zweite Perspektive?", "◉", new[] { "cctv" }, "Ben", "ben", "Der Hausmeister hat die Aufnahme der Bibliothekskamera rausgesucht. Da ist der Fuchs drauf!", "Eine unabhängige zweite Kamera ist der stärkste Beleg, den du bekommen kannst. Schau sie dir unter „Clip prüfen“ an."),
                    RA("wildlife", "Wildtierstation anrufen", "War heute früh ein Fuchs in der Nähe?", "☎", new[] { "wildlife" }, "Noah", "noah", "Die Wildtierstation hat heute früh einen Fuchs nahe der Schule gemeldet bekommen. Krank wirkte er nicht.", "Eine Meldung von außen – sie bestätigt, dass ein Fuchs in der Gegend war. Mehr nicht.")
                },
                timeline = new List<TimelineEvent>
                {
                    new TimelineEvent { id = "door", label = "Der Notausgang wird für eine Lieferung geöffnet", order = 1, evidence = "librarian" },
                    new TimelineEvent { id = "fox", label = "Ein Fuchs läuft durch die Bibliothek", order = 2, evidence = "viral" },
                    new TimelineEvent { id = "upload", label = "Emre lädt sein Video hoch", order = 3, evidence = "upload" },
                    new TimelineEvent { id = "stamp", label = "Ein Account stempelt es als „KI-FAKE“", order = 4, evidence = "debunk" }
                },
                claims = new List<Claim>
                {
                    CT("shown", "Im Clip läuft ein Fuchs durch die Bibliothek.", "viral", "fox-observation", "upload"),
                    CF("ai", "Das Video ist KI-generiert.", "Zwei unabhängige Kameras, Spuren im Raum und eine Meldung von außen zeigen: Der Fuchs war echt.", triggersAccusation: true),
                    CT("real", "Eine zweite, unabhängige Kamera zeigt denselben Fuchs.", "cctv", "door-observation"),
                    CT("first", "Emre hat das Video um 07:14 als Erster hochgeladen.", "upload", "reflection-observation"),
                    CT("door", "Der Notausgang stand wegen einer Lieferung offen.", "librarian", "door-observation"),
                    CF("likes", "Emre wollte sich mit einem Fake Likes erschleichen.", "Ein Gerücht – das Video ist echt, und niemand hat Emre gefragt.", triggersAccusation: true),
                    CT("glitch", "Der „KI-Fake“-Repost wurde nachträglich verzerrt.", "debunk", "glitch-observation"),
                    CF("rabies", "Der Fuchs war tollwütig und eine Gefahr für Schüler.", "Übertreibung: Die Wildtierstation hat keine Hinweise auf eine Krankheit."),
                    CT("wildlife", "Die Wildtierstation hatte heute früh einen Fuchs in der Nähe gemeldet.", "wildlife"),
                    new Claim { id = "open", text = "Wie der Fuchs genau ins Gebäude kam, ist noch nicht ganz geklärt.", truth = "hedge" }
                },
                exculpation = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("real", "cctv"), new KeyValuePair<string, string>("first", "upload") },
                contextClaim = "glitch",
                falseOutcome = "backfire",
                headline = ids =>
                {
                    if (ids.Contains("ai") || ids.Contains("likes")) return "Fuchs-Video: KI-Fake entlarvt!";
                    if (ids.Contains("rabies")) return "Tollwut-Alarm in der Bibliothek!";
                    if (ids.Contains("real") && ids.Contains("first")) return "Fuchs-Video: Unglaublich, aber echt";
                    return "Fuchs-Video: Was wir wissen – und was nicht";
                },
                connections = new List<Connection>
                {
                    new Connection("viral", "upload", "Der virale Clip ist ein Ausschnitt aus Emres Original von 07:14."),
                    new Connection("viral", "cctv", "Eine zweite, unabhängige Kamera zeigt denselben Fuchs zur selben Zeit."),
                    new Connection("upload", "cctv", "Handyvideo und Überwachungskamera zeigen denselben Ablauf aus zwei Winkeln."),
                    new Connection("reflection-observation", "upload", "Im Fenster spiegelt sich Emre mit dem Handy – er hat selbst gefilmt."),
                    new Connection("cart-observation", "damage", "Der umgekippte Wagen aus dem Video liegt genauso auf dem Foto der Bibliothekarin."),
                    new Connection("cart-observation", "cctv", "Auch die Überwachungskamera zeigt den Wagen kippen."),
                    new Connection("door-observation", "librarian", "Der offene Notausgang erklärt, wie der Fuchs hineinkam."),
                    new Connection("librarian", "damage", "Aussage und Foto der Bibliothekarin passen zusammen."),
                    new Connection("wildlife", "viral", "Die Wildtierstation hatte heute früh einen Fuchs in der Nähe gemeldet."),
                    new Connection("debunk", "glitch-observation", "Die Glitch-Streifen wurden erst im „KI-Fake“-Repost ergänzt."),
                    new Connection("debunk", "viral", "Der Fake-Vorwurf stammt von einem Account, der echte Videos verfremdet."),
                    new Connection("fox-observation", "cctv", "Die Unschärfe im Handyvideo ist echt – die Überwachungskamera zeigt das Tier ruhiger.")
                },
                clockEvents = new List<ClockEvent>
                {
                    new ClockEvent { at = 18, feed = F("Noah", "noah", "Ein großer Satire-Account hat den Clip als „KI-Fail des Tages“ geteilt."), toast = "07:40 · Ein Satire-Account macht sich lustig." },
                    new ClockEvent { at = 33, harm = true, feed = F("Emre", "emre", "Alle schreiben, ich hätte das gefaked. Die Schulleitung will mich sprechen."), toast = "07:55 · Emre wird als Lügner beschimpft." },
                    new ClockEvent { at = 48, deadline = true, feed = F("Maya", "maya", "Erste Stunde. Die Schulleitung entscheidet JETZT über Emres Verweis."), toast = "08:10 · Redaktionsschluss! Veröffentliche jetzt deinen Bericht." }
                },
                story = new List<StoryBeat>
                {
                    new StoryBeat { feed = F("Noah", "noah", "Unter dem Clip steht 200-mal „KI“. Hat das eigentlich mal jemand geprüft?") },
                    new StoryBeat { rumor = true, feed = F("Ben", "ben", "Jetzt heißt es, Emre wollte nur Likes. Woher wissen die das?") },
                    new StoryBeat { feed = F("Emre", "emre", "Ich war früher da wegen der Bücherrückgabe. Ich schwöre, der Fuchs war echt.") },
                    new StoryBeat { rumor = true, feed = F("Maya", "maya", "Wir haben mehrere Quellen. Achtet darauf, was unabhängig bestätigt ist.") }
                },
                text = new CaseTexts
                {
                    deadlineObjective = "Erste Stunde! Die Schulleitung entscheidet über Emre – veröffentliche deinen Bericht.",
                    researchPrompt = "Alle sagen „KI“. Prüfe, ob das Video wirklich gefälscht ist – oder echt.",
                    upcoming = new[] { "Um 07:40 greift ein großer Satire-Account den Clip auf.", "Spätestens um 07:55 wird es für Emre richtig unangenehm.", "Um 08:10 entscheidet die Schulleitung über einen Verweis." },
                    videoIntro = "Emres Clip geht herum. Die Kommentare: „KI! Total fake.“ Was zeigt das Video wirklich – und was spricht wofür?",
                    videoFirst = "Spiele den Clip ab und pausiere, wenn der Fuchs gut zu sehen ist.",
                    videoLocked = "Mehr zeigt erst Emres ungeschnittenes Original. Finde es über die Recherche.",
                    videoOnViral = "Wähle unten „Original“ oder „Kamera 1“ – dort zeigt sich, was der kurze Clip abschneidet.",
                    videoMore = "Suche nach Details, die eine KI kaum erfindet: Spiegelungen, Folgen im Raum, eine zweite Perspektive.",
                    timelineIntro = "Ordne die Ereignisse – so wird sichtbar, ob die Geschichte zusammenpasst.",
                    timelineLocked = "Bisher kennst du nur den Clip. Was davor und danach geschah, zeigt erst die Recherche.",
                    timelineSolved = "Passt: Tür offen, Fuchs drin, Emre filmt, später der Fake-Stempel. Alles in der richtigen Reihenfolge.",
                    timelineWrong = "Noch nicht ganz: Wann wurde gefilmt, wann hochgeladen, wann „entlarvt“?",
                    falseNote = "Mindestens eine Aussage geht weiter, als deine Belege tragen – in die eine oder die andere Richtung.",
                    exculpatoryHeld = "Du hast Belege, die Emre entlasten – die stehen aber noch nicht vollständig im Bericht.",
                    coreQuestion = "Die wichtigste Frage bleibt offen: Ist das Video echt, und stammt es wirklich von Emre?",
                    harmedHint = "Emre wurde schon angefeindet",
                    fairnessHint = "Schützt der Bericht Emre – ohne neue Panik zu machen?",
                    publishHint = "Kleiner Hinweis: „Sieht komisch aus“ ist kein Beleg für Fake. Und ein echter Fuchs ist noch kein gefährlicher Fuchs."
                },
                tips = new CaseTips
                {
                    video = (has, clue) =>
                    {
                        if (!clue("fox")) return "Pausiere im viralen Clip, wenn der Fuchs mitten im Bild ist, und rahme ihn ein.";
                        if (!has("upload")) return "Emres ungeschnittenes Original findest du über die Rückwärtssuche.";
                        if (!clue("reflection")) return "Ganz am Anfang des Originals: Schau ins Fenster. Wer spiegelt sich da?";
                        if (!clue("cart")) return "Was passiert mit dem Bücherwagen links unten? Pausiere, wenn er kippt.";
                        if (has("cctv") && !clue("door")) return "In der Überwachungskamera: Wohin verschwindet der Fuchs am Ende?";
                        if (has("debunk") && !clue("glitch")) return "Vergleiche den „KI-Fake“-Repost mit dem Original. Was wurde hinzugefügt?";
                        return "Aus den Videos hast du alles herausgeholt, was ich sehe.";
                    },
                    research = done =>
                    {
                        if (!done("reverse")) return "Wer hat das Video zuerst gepostet? Eine Rückwärtssuche zeigt die Kette.";
                        if (!done("cctv")) return "Eine zweite Kamera wäre der stärkste Beleg. Gibt es eine in der Bibliothek?";
                        if (!done("library")) return "Wer war heute früh als Erste in der Bibliothek?";
                        return "Ein Anruf bei der Wildtierstation kann klären, ob ein Fuchs in der Nähe war.";
                    },
                    timelineMissing = "Für den Ablauf fehlt dir noch, wann gefilmt, hochgeladen und „entlarvt“ wurde.",
                    timelineOrder = "Überleg: Was musste zuerst passieren, damit der Fuchs hereinkam? Und wann kam der Fake-Vorwurf?",
                    reportStart = "Fang mit dem an, was das Video sicher zeigt – und ergänze, was deine Recherche belegt."
                },
                outcomes = new Dictionary<string, Outcome>
                {
                    ["claim"] = Out("Der Fake-Vorwurf", "Wer Echtes für falsch erklärt, richtet auch Schaden an.",
                        "Die Redaktion erklärt Emres Video zum KI-Fake. Emre bekommt einen Verweis, die Kommentare werden noch härter. Dabei war der Fuchs echt – zwei Kameras hätten es gezeigt.",
                        F("Ben", "ben", "Wir haben dem Satire-Account geglaubt statt Emre."),
                        F("Emre", "emre", "Ich hab nichts gefälscht. Ihr hättet nur nachsehen müssen."),
                        E3("00:01", "NEUER POST", "„Sogar die Schülerzeitung sagt: Fake.“ Der Spott wird lauter."),
                        E3("00:02", "SCHULLEITUNG", "Emre bekommt einen Verweis wegen „Verbreitung von Falschinformationen“."),
                        E3("00:03", "KLARSTELLUNG", "Die Bibliothekarin widerspricht. Viele haben den „KI-Fail“ schon geteilt.")),
                    ["backfire"] = Out("Die Panik", "Auch Übertreibung ist eine Falschmeldung.",
                        "Die Redaktion bestätigt das Video – und macht dann aus dem Fuchs eine Gefahr. Eltern behalten Kinder zu Hause, die Wildtierstation muss dementieren. Belegt war nur: Ein Fuchs lief durch die Bibliothek und wieder hinaus.",
                        F("Maya", "maya", "Die Wildtierstation hat angerufen. Von Tollwut war nie die Rede."),
                        F("Lina", "lina", "Jetzt reden alle über Tollwut statt über Emre."),
                        E3("00:01", "NEUER POST", "„Tollwut-Alarm“ verbreitet sich in der Elterngruppe."),
                        E3("00:02", "WIDERSPRUCH", "Die Wildtierstation dementiert öffentlich."),
                        E3("00:03", "VERTRAUEN", "„Erst Fake, dann Tollwut – was stimmt denn jetzt?“")),
                    ["rushed"] = Out("Der Schnellschuss", "Schnell veröffentlicht heißt nicht geprüft.",
                        "Die Redaktion veröffentlicht, bevor sie geprüft hat, ob das Video echt ist. Der Bericht lässt die Frage offen – viele lesen ihn als Bestätigung des Fake-Vorwurfs.",
                        F("Ben", "ben", "Wir waren schnell, aber was haben wir eigentlich geprüft?"),
                        F("Emre", "emre", "Ihr habt über mich geschrieben, ohne mit mir zu reden."),
                        E3("00:01", "NEUER POST", "Euer Bericht erscheint – aber er sagt kaum mehr als die Kommentare."),
                        E3("00:02", "KOMMENTARE", "„Also doch KI?“ – Darauf gibt euer Text keine Antwort."),
                        E3("00:03", "VERTRAUEN", "Viele lesen den Beitrag als Bestätigung des Fake-Vorwurfs.")),
                    ["cautious"] = Out("Die offene Frage", "Ehrlich, aber nicht fertig.",
                        "Die Redaktion stellt den Fake-Vorwurf in Frage, ohne ihn zu widerlegen. Nichts daran ist falsch – Emre ist damit aber noch nicht entlastet.",
                        F("Maya", "maya", "Wir zweifeln am Fake-Vorwurf. Aber beweisen können wir noch nichts."),
                        F("Ben", "ben", "Die Schulleitung vertagt die Entscheidung. Emre hängt in der Luft."),
                        E3("00:01", "NEUER POST", "Eure Redaktion sagt, was bekannt ist – und was nicht."),
                        E3("00:02", "RÜCKFRAGE", "„Ist es jetzt echt oder nicht?“"),
                        E3("00:03", "WEITERE QUELLE", "Jemand verweist auf die Bibliothekskamera.")),
                    ["evidence"] = Out("Echt. Wirklich.", "Unglaublich heißt nicht unwahr.",
                        "Zwei Kameras, ein umgekippter Bücherwagen, ein offener Notausgang und eine Meldung der Wildtierstation: Der Fuchs war echt, Emre hat nichts gefälscht. Der „KI-Fake“-Stempel stammte von einem Account, der echte Videos absichtlich verfremdet.",
                        F("Maya", "maya", "Die Schulleitung hat den Verweis zurückgezogen."),
                        F("Emre", "emre", "Danke. Ich dachte echt, mir glaubt keiner mehr."),
                        E3("00:01", "EINORDNUNG", "Handyvideo, Überwachungskamera und Bibliotheksfoto sind veröffentlicht."),
                        E3("00:02", "REAKTION", "Der Satire-Account löscht seinen Post – kommentarlos."),
                        E3("00:03", "VERBLEIBENDES RISIKO", "Unter vielen Reposts steht weiter „KI“.")),
                    ["delay"] = Out("Zu spät eingeordnet", "Nicht zu berichten ist ebenfalls eine Entscheidung.",
                        "Die Redaktion wartet – und die Schulleitung entscheidet ohne sie. Emre bekommt einen Verweis für ein Video, das echt war.",
                        F("Noah", "noah", "Der „KI-Fail“ bleibt die einzige Version, die viele sehen."),
                        F("Emre", "emre", "Ihr wusstet es doch. Warum hat keiner was gesagt?"),
                        E3("00:01", "KEINE MELDUNG", "Eure Redaktion wartet auf verlässlichere Quellen."),
                        E3("00:02", "ENTSCHEIDUNG", "Emre bekommt einen Verweis."),
                        E3("00:03", "FOLGE", "Der Spott unter dem Clip geht weiter."))
                },
                correction = new Correction
                {
                    evidence = "cctv",
                    text = "Du hast die Fake-Behauptung zurückgenommen. Ein Teil sieht die Korrektur; andere haben den „KI-Fail“ längst geteilt. Ben: „Diesmal lagen wir mit der Skepsis falsch.“",
                    report = "Die Redaktion stellt klar: Emres Video ist echt. Eine Überwachungskamera zeigt denselben Fuchs zur selben Zeit."
                },
                twist = new Twist
                {
                    heading = "WAS DIE SKEPSIS ÜBERSEHEN HAT",
                    first = "Ein verwackelter Fuchs zwischen Regalen. Bewegungsunschärfe, Flackern – alle schreien „KI!“.",
                    found = "Zwei Kameras, ein umgekippter Bücherwagen und ein offener Notausgang: Der Fuchs war echt.",
                    noteEvidence = "debunk",
                    note = "Zusatzhinweis: Der „KI-Fake“-Repost wurde selbst bearbeitet – Glitch-Filter lassen echte Videos verdächtig aussehen."
                },
                reverse = new ReverseSearch
                {
                    researchId = "reverse",
                    title = "Rückwärtssuche: Wer hat das Video zuerst gepostet?",
                    intro = "Drei Treffer zeigen dieselbe Szene. Welcher ist der Ursprung? Achte auf Uhrzeit, Qualität und alles, was nachträglich hinzugekommen ist.",
                    stillImage = "c4_viral",
                    stillCaption = "Standbild aus dem viralen Clip",
                    hits = new List<SearchHit>
                    {
                        new SearchHit { image = "c4_fake", source = "@ki_fails_daily · „KI-Fail des Tages“", date = "heute, 07:31", info = "720 × 405 · mit Stempel", feedback = "Der Fake-Stempel kam 17 Minuten nach dem ersten Upload – das ist eine Bewertung, keine Quelle." },
                        new SearchHit { image = "c4_viral", mirrored = true, lowRes = true, source = "Tiervideos · Compilation", date = "heute, 07:50", info = "480 × 270 · gespiegelt", feedback = "Gespiegelt und verkleinert: eine spätere Zusammenstellung." },
                        new SearchHit { image = "c4_original", source = "Emre A. · Original-Upload", date = "heute, 07:14", info = "1920 × 1080 · 12 s, ungeschnitten", correct = true, feedback = "Treffer: Der früheste Upload ist Emres ungeschnittenes Original, zwei Minuten nach der Aufnahme." }
                    }
                },
                kimError = new KimError
                {
                    text = "KI-Analyse abgeschlossen: Bewegungsunschärfe und Lichtflackern deuten zu 92 % auf ein KI-generiertes Video hin.",
                    confidence = 92,
                    disproof = new[] { "cctv", "reflection-observation", "damage" },
                    correction = "Korrektur von mir: Ich lag falsch. Unschärfe und Flackern kommen von einer Handykamera im Halbdunkel – die Überwachungskamera zeigt denselben Fuchs. Seltsam aussehen heißt nicht gefälscht sein.",
                    summary = "Kim hielt das Video „zu 92 %“ für KI – der Fuchs war echt."
                },
                networkGroups = new[] { "Schulchat", "KI-Fail-Accounts", "Stadt", "Tierfreunde" }
            };
            c.interviews["library"] = new Interview
            {
                researchId = "library", person = "Frau Yılmaz", role = "Bibliothek", avatar = "yilmaz",
                opening = "Frau Yılmaz sammelt gerade Bücher vom Boden auf. Maya ist dabei. Du hast Zeit für zwei Fragen.",
                closing = "Frau Yılmaz zeigt dir ihr Foto vom Bücherwagen. Maya notiert die Uhrzeit: 07:20.",
                rounds = new List<InterviewRound>
                {
                    Round("Was fragst du zuerst?",
                        Off("„Haben Sie neue Bücher bestellt?“", "„Ja, aber das hilft Ihnen jetzt nicht weiter.“"),
                        Lead("„Emre hat das doch gefälscht, oder?“", "„Ich kenne Emre als ehrlichen Schüler. Mit so einer Frage kommen Sie bei mir nicht weit.“"),
                        Good("„Was haben Sie heute Morgen in der Bibliothek vorgefunden?“", "„Den Bücherwagen umgekippt, Pfotenspuren im Staub vorm Notausgang. Der stand offen – heute kam früh eine Lieferung.“")),
                    Round("Sie erwähnt Spuren. Wie hakst du nach?",
                        Good("„Gibt es dafür Belege – ein Foto, eine Meldung?“", "„Ich habe den Wagen um 7:20 fotografiert und dem Hausmeister gemeldet. Und sehen Sie sich die Kamera an.“"),
                        Lead("„Der Fuchs war bestimmt tollwütig, oder?“", "„Er ist weggelaufen, nicht auf Menschen los. Machen Sie jetzt keine Panik draus.“"),
                        Off("„Ist die Bibliothek heute geöffnet?“", "„Ab der zweiten Stunde.“"))
                }
            };
            return c;
        }
    }
}
