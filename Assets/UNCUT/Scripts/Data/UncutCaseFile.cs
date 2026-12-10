using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Uncut
{
    // JsonUtility cannot read dictionaries, delegates or jagged arrays. Convert them at the loading boundary.
    [Serializable]
    internal sealed class UncutCaseFile : CaseData
    {
        [Serializable] public sealed class Character { public string id, name, avatar; }
        [Serializable] public sealed class ClueFile
        {
            public string id, label, where, evidence, toastLabel;
            public ClueWindow[] versions;
        }
        [Serializable] public sealed class ClueWindow
        {
            public string video;
            public float from, to;
            public bool useRegion;
            public ImageRegion region;
        }
        [Serializable] public sealed class ImageRegion { public float x, y, width, height; }
        [Serializable] public sealed class Exculpation { public string claim, evidence; }
        [Serializable] public sealed class OutcomeEvent { public string time, label, detail; }
        [Serializable] public sealed class OutcomeFile
        {
            public string kind, title, subtitle, text;
            public FeedLine reaction, followUp;
            public OutcomeEvent[] entries;
        }

        public int schemaVersion;
        public Character[] characters;
        public Evidence[] evidenceItems;
        public ClueFile[] clueItems;
        public Exculpation[] exculpatoryPairs;
        public OutcomeFile[] outcomeItems;
        public Interview[] interviewItems;
        public string introCharacter;
        public string reportHeadline, videoHint, researchHint;

        internal static bool TryRead(string json, out CaseData data, out string error)
        {
            data = null;
            try
            {
                var file = JsonUtility.FromJson<UncutCaseFile>(json);
                Require(file != null, "Missing case definition.");
                file.Bind();
                data = file;
                error = null;
                return true;
            }
            catch (ArgumentException ex)
            {
                error = ex.Message;
                return false;
            }
        }

        void Bind()
        {
            Require(schemaVersion == 1, "Expected schemaVersion 1.");
            Require(HasText(id) && HasText(chip) && HasText(label) && HasText(poster), "Missing case ID, labels or poster.");
            next = HasText(next) ? next : null;
            Require(intro != null && intro.messages?.Length >= 2 && intro.stats != null && text != null,
                "The introduction needs two messages, a stats list and objective texts.");
            Require(HasText(kimIntro) && HasText(text.timelineSolved) && HasText(text.publishHint) &&
                text.upcoming?.Length == 3 && text.upcoming.All(HasText),
                "Provide the Kim introduction, timeline and report messages and three time prompts.");
            Require(progression != null && progression.researchActions > 0 &&
                progression.researchForEarlyReport >= 0 && progression.researchForEarlyReport <= progression.researchActions &&
                progression.connectionsForEarlyReport >= 0, "Invalid progression conditions.");
            Require(research != null && research.Count >= progression.researchActions, "Research inventory is smaller than the action budget.");

            evidence = Index(evidenceItems, item => item.id, "evidenceItems");
            Require(evidence.ContainsKey("viral"), "Missing starting evidence 'viral'.");
            Require(evidence.Values.All(item => HasText(item.title) && HasText(item.type)), "Each evidence item needs a title and type.");
            var videos = Index(videoFiles, item => item.key, "videoFiles");
            Require(videos.TryGetValue("viral", out var initialVideo) && !HasText(initialVideo.unlock) && videos.ContainsKey("full"),
                "Provide an unlocked 'viral' video and a 'full' video.");
            Require(videos.Values.All(v => HasText(v.file) && v.duration > 0 &&
                (!HasText(v.unlock) || evidence.ContainsKey(v.unlock))), "Invalid video file, duration or unlock evidence.");

            clues = Index(clueItems, item => item.id, "clueItems").Values.Select(item => MakeClue(item, videos)).ToList();
            Require(clues.Any(c => c.windows.ContainsKey("viral")), "The starting video needs a clue for Act 2.");
            Require(checklistOrder != null && checklistOrder.Length == clues.Count &&
                new HashSet<string>(checklistOrder).SetEquals(clues.Select(c => c.id)), "List each clue once in checklistOrder.");
            Require(groups != null && groups.All(group => group != null && HasText(group.title) &&
                group.ids != null && group.ids.All(KnownEvidence)),
                "Unknown evidence in a group.");
            Require(new HashSet<string>(groups.SelectMany(group => group.ids)).SetEquals(evidence.Keys),
                "Every evidence item needs a group.");
            Require(groups.Sum(group => group.ids.Length) == evidence.Count, "Assign each evidence item to one group.");

            var researchById = Index(research, item => item.id, "research");
            Require(research.All(action => HasText(action.message) && HasText(action.kim) &&
                action.gives != null && action.gives.All(KnownEvidence)), "Missing research message or unknown research evidence.");
            Require(connections != null && connections.All(pair => pair != null && KnownEvidence(pair.a) &&
                KnownEvidence(pair.b) && pair.a != pair.b), "Invalid evidence connection.");
            var timelineById = Index(timeline, item => item.id, "timeline");
            Require(timelineById.Values.All(item => KnownEvidence(item.evidence)) &&
                timeline.Select(item => item.order).Distinct().Count() == timeline.Count, "Invalid timeline evidence or order.");

            var claimById = Index(claims, item => item.id, "claims");
            Require(claims.All(claim => (claim.truth == "true" || claim.truth == "false" || claim.truth == "hedge") &&
                claim.proof != null && claim.proof.All(KnownEvidence)), "Invalid assertion verdict or proof reference.");
            Require(!HasText(contextClaim) || claimById.ContainsKey(contextClaim), "Unknown context claim.");
            exculpation = Index(exculpatoryPairs, pair => pair.claim, "exculpatoryPairs").Values.Select(pair =>
            {
                Require(KnownEvidence(pair.evidence) && claimById.TryGetValue(pair.claim, out var claim) &&
                    claim.truth == "true" && claim.proof.Contains(pair.evidence), $"Invalid exculpatory pair '{pair.claim}'.");
                return new KeyValuePair<string, string>(pair.claim, pair.evidence);
            }).ToList();
            Require(exculpation.Count > 0, "At least one exculpatory claim is needed.");

            var authoredOutcomes = Index(outcomeItems, item => item.kind, "outcomeItems");
            Require(HasText(reportHeadline) && (falseOutcome == "claim" || falseOutcome == "backfire"), "Invalid report headline or falseOutcome.");
            Require(new[] { "delay", "evidence", "cautious", "rushed", falseOutcome }.All(authoredOutcomes.ContainsKey),
                "Missing a reachable outcome.");
            outcomes = authoredOutcomes.ToDictionary(pair => pair.Key, pair => MakeOutcome(pair.Value));
            headline = _ => reportHeadline;
            Require(claims.All(c => !c.triggersAccusation || (c.truth == "false" && authoredOutcomes.ContainsKey("claim"))),
                "An accusation requires a false claim and a 'claim' outcome.");
            tips = tips ?? new CaseTips();
            tips.video = (_, _) => videoHint;
            tips.research = _ => researchHint;
            Require(HasText(videoHint) && HasText(researchHint) && HasText(tips.timelineMissing) &&
                HasText(tips.timelineOrder) && HasText(tips.reportStart), "Missing authored hints.");
            Require(twist != null && (!HasText(twist.noteEvidence) || KnownEvidence(twist.noteEvidence)),
                "Provide a case reveal with an optional valid evidence reference.");
            if (!HasText(twist.noteEvidence)) twist.noteEvidence = null;
            if (correction != null && !HasText(correction.evidence)) correction = null;
            Require(correction == null || KnownEvidence(correction.evidence), "Unknown correction evidence.");

            Require(clockEvents != null && clockEvents.All(ev => ev != null && ev.feed != null && HasText(ev.toast) && ev.at > 0 &&
                ev.at <= UncutProgression.Deadline && (!ev.deadline || ev.at == UncutProgression.Deadline)) &&
                clockEvents.Count(ev => ev.deadline) == 1, "Supply one deadline event at minute 48 and valid clock events.");
            clockEvents = clockEvents.OrderBy(ev => ev.at).ToList();
            feed = feed ?? new List<FeedLine>();
            story = story ?? new List<StoryBeat>();
            Require(story.All(beat => beat != null && beat.feed != null), "Missing story feed line.");

            interviews = Index(interviewItems ?? Array.Empty<Interview>(), item => item.researchId, "interviewItems");
            Require(interviews.Values.All(item => researchById.ContainsKey(item.researchId) && HasText(item.role) && item.rounds != null &&
                item.rounds.Count > 0 && item.rounds.All(round => round?.options != null &&
                    round.options.All(option => option != null) && round.options.Any(option => option.kind == "good"))),
                "An interview needs a research action and a correct option per round.");
            if (reverse != null && !HasText(reverse.researchId)) reverse = null;
            Require(reverse == null || (researchById.ContainsKey(reverse.researchId) && !interviews.ContainsKey(reverse.researchId) &&
                HasText(reverse.stillImage) && reverse.hits != null && reverse.hits.All(hit => hit != null && HasText(hit.image)) &&
                reverse.hits.Count(hit => hit.correct) == 1), "Invalid reverse search configuration.");
            if (kimError != null && !HasText(kimError.text)) kimError = null;
            Require(kimError == null || (HasText(kimError.correction) && kimError.disproof != null &&
                kimError.disproof.All(KnownEvidence)), "Missing Kim correction or unknown disproof evidence.");
            Require(networkGroups == null || networkGroups.Length == 0 || networkGroups.Length == 4, "Expected four network group names.");
            if (networkGroups?.Length == 0) networkGroups = null;

            var cast = Index(characters, character => character.id, "characters");
            Require(cast.Values.All(c => HasText(c.name) && HasText(c.avatar)), "Each character needs a name and avatar.");
            Character Resolve(string key)
            {
                Require(HasText(key) && cast.ContainsKey(key), $"Unknown character '{key}'.");
                return cast[key];
            }

            var sender = Resolve(introCharacter);
            intro.sender = sender.name;
            intro.avatar = sender.avatar;
            foreach (var action in research)
            {
                var character = Resolve(action.who);
                action.who = character.name;
                action.avatar = character.avatar;
            }
            foreach (var item in interviews.Values)
            {
                var character = Resolve(item.person);
                item.person = character.name;
                item.avatar = character.avatar;
            }

            foreach (var line in feed.Concat(story.Select(beat => beat.feed)).Concat(clockEvents.Select(ev => ev.feed))
                .Concat(outcomes.Values.SelectMany(o => new[] { o.reaction, o.followUp })))
            {
                Require(line != null && HasText(line.text), "Missing message text.");
                var character = Resolve(line.who);
                line.who = character.name;
                line.avatar = character.avatar;
            }
        }

        bool KnownEvidence(string key) => HasText(key) && evidence.ContainsKey(key);

        Clue MakeClue(ClueFile file, Dictionary<string, VideoFile> videos)
        {
            Require(KnownEvidence(file.evidence), $"Unknown evidence in clue '{file.id}'.");
            var clue = new Clue { id = file.id, label = file.label, where = file.where, evidence = file.evidence, toastLabel = file.toastLabel };
            if (!HasText(clue.toastLabel)) clue.toastLabel = null;

            var versions = Index(file.versions, item => item.video, $"clue '{file.id}' windows");
            Require(versions.Count > 0, $"Missing windows for '{file.id}'.");
            foreach (var item in versions.Values)
            {
                Require(videos.ContainsKey(item.video) && item.from >= 0 && item.to > item.from && item.from < videos[item.video].duration,
                    $"Invalid window in clue '{file.id}'.");
                clue.windows.Add(item.video, new Vector2(item.from, item.to));
                if (!item.useRegion) continue;
                Require(item.region != null, $"Missing image region in clue '{file.id}'.");
                var region = new Rect(item.region.x, item.region.y, item.region.width, item.region.height);
                Require(region.width > 0 && region.height > 0 && region.xMin >= 0 && region.yMin >= 0 &&
                    region.xMax <= 1 && region.yMax <= 1, $"Invalid image region in clue '{file.id}'.");
                clue.regions.Add(item.video, region);
            }
            return clue;
        }

        static Outcome MakeOutcome(OutcomeFile file)
        {
            var entries = file.entries ?? Array.Empty<OutcomeEvent>();
            Require(entries.All(entry => entry != null), $"Invalid outcome event in '{file.kind}'.");
            return new Outcome
            {
                title = file.title, subtitle = file.subtitle, text = file.text,
                reaction = file.reaction, followUp = file.followUp,
                events = entries.Select(entry => new[] { entry.time, entry.label, entry.detail }).ToArray()
            };
        }

        static Dictionary<string, T> Index<T>(IEnumerable<T> items, Func<T, string> key, string section) where T : class
        {
            Require(items != null, $"Missing {section}.");
            var index = new Dictionary<string, T>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                Require(item != null, $"Missing entry in {section}.");
                string id = key(item);
                Require(HasText(id) && !index.ContainsKey(id), $"Missing or duplicate ID '{id}' in {section}.");
                index.Add(id, item);
            }
            return index;
        }

        static bool HasText(string value) => !string.IsNullOrWhiteSpace(value);

        static void Require(bool condition, string message)
        {
            if (!condition) throw new ArgumentException(message);
        }
    }
}
