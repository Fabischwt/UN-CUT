using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uncut.Tests
{
    public class UncutGameLogicTests
    {
        static readonly BindingFlags StaticMembers = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static Assembly ProductionAssembly
        {
            get
            {
                var assembly = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(candidate => candidate.GetName().Name == "Assembly-CSharp");
                return assembly ?? Assembly.Load("Assembly-CSharp");
            }
        }

        static object CaseOne
        {
            get
            {
                var cases = ProductionAssembly.GetType("Uncut.Cases", true);
                var get = cases.GetMethod("Get", StaticMembers);
                return get.Invoke(null, new object[] { "c1" });
            }
        }

        static object Evaluate(Dictionary<string, string> report, int researchedCount, int minutes, bool harmed)
        {
            var evaluator = ProductionAssembly.GetType("Uncut.UncutReportEvaluator", true);
            var method = evaluator.GetMethod("Evaluate", StaticMembers);
            return method.Invoke(null, new[] { CaseOne, report, (object)researchedCount, minutes, harmed });
        }

        static object Field(object target, string name)
        {
            var field = target.GetType().GetField(name, InstanceMembers);
            Assert.That(field, Is.Not.Null, $"Expected field '{name}' on {target.GetType().FullName}.");
            return field.GetValue(target);
        }

        static int IntField(object target, string name) => Convert.ToInt32(Field(target, name));

        static string StringField(object target, string name) => (string)Field(target, name);

        static string VerdictFor(object result, string claimId)
        {
            foreach (var entry in (IEnumerable)Field(result, "entries"))
            {
                var claim = Field(entry, "claim");
                if (StringField(claim, "id") == claimId)
                    return StringField(entry, "verdict");
            }

            Assert.Fail($"No report entry was produced for claim '{claimId}'.");
            return null;
        }

        static Rect EnvelopeRegion()
        {
            var clues = (IEnumerable)Field(CaseOne, "clues");
            var envelope = clues.Cast<object>().Single(clue => StringField(clue, "id") == "envelope");
            var regions = (IDictionary)Field(envelope, "regions");
            return (Rect)regions["viral"];
        }

        static bool RegionHit(Rect mark, Rect region)
        {
            var videoRules = ProductionAssembly.GetType("Uncut.UncutVideoInvestigation", true);
            var method = videoRules.GetMethod("RegionHit", StaticMembers);
            Assert.That(method, Is.Not.Null, "Expected the production video-region validator.");
            return (bool)method.Invoke(null, new object[] { mark, region });
        }

        static bool TryGetInteractionTab(string station, out string tab)
        {
            var interactionSystem = ProductionAssembly.GetType("Uncut.UncutInteractionSystem", true);
            var stationType = ProductionAssembly.GetType("Uncut.UncutStation", true);
            var method = interactionSystem.GetMethod("TryGetTab", StaticMembers);
            Assert.That(method, Is.Not.Null, "Expected the production 3D station router.");
            object[] arguments = { Enum.Parse(stationType, station), null };
            bool mapped = (bool)method.Invoke(null, arguments);
            tab = (string)arguments[1];
            return mapped;
        }

        static Dictionary<string, string> CompleteEvidenceReport() => new Dictionary<string, string>
        {
            ["take"] = "viral",
            ["cut"] = "archive",
            ["request"] = "memo",
            ["handover"] = "handover",
            ["amount"] = "tally"
        };

        [Test]
        public void CorrectEvidenceProducesCompleteEvidenceResult()
        {
            var result = Evaluate(CompleteEvidenceReport(), 3, 36, false);

            Assert.That(IntField(result, "backed"), Is.EqualTo(5));
            Assert.That((bool)Field(result, "exculpated"), Is.True);
            Assert.That(((ICollection)Field(result, "missing")).Count, Is.Zero);
            Assert.That(IntField(result, "accuracy"), Is.EqualTo(100));
            Assert.That(IntField(result, "fairness"), Is.EqualTo(100));
            Assert.That(IntField(result, "tempo"), Is.EqualTo(100));
            Assert.That(IntField(result, "total"), Is.EqualTo(100));
            Assert.That(StringField(result, "type"), Is.EqualTo("evidence"));
        }

        [Test]
        public void IncorrectEvidenceIsUnbackedAndReducesAccuracy()
        {
            var result = Evaluate(new Dictionary<string, string> { ["take"] = "source" }, 3, 36, false);

            Assert.That(VerdictFor(result, "take"), Is.EqualTo("unbacked"));
            Assert.That(IntField(result, "accuracy"), Is.Zero);
            Assert.That(IntField(result, "fairness"), Is.EqualTo(30));
            Assert.That(IntField(result, "total"), Is.EqualTo(9));
            Assert.That(StringField(result, "type"), Is.EqualTo("rushed"));
        }

        [Test]
        public void FalseClaimUsesTheCasesFalseOutcome()
        {
            var result = Evaluate(new Dictionary<string, string> { ["theft"] = "viral" }, 3, 36, false);

            Assert.That(VerdictFor(result, "theft"), Is.EqualTo("false"));
            Assert.That(IntField(result, "accuracy"), Is.Zero);
            Assert.That(IntField(result, "fairness"), Is.Zero);
            Assert.That(IntField(result, "total"), Is.Zero);
            Assert.That(StringField(result, "type"), Is.EqualTo("claim"));
        }

        [TestCase("c2", "mold", "perfect")]
        [TestCase("c3", "fight", "creator")]
        [TestCase("c4", "ai", "rabies")]
        [TestCase("c4", "likes", "rabies")]
        public void FalseAccusationTakesPrecedenceOverOtherFalseClaims(string caseId, string accusation, string other)
        {
            var data = ProductionAssembly.GetType("Uncut.Cases", true).GetMethod("Get", StaticMembers)
                .Invoke(null, new object[] { caseId });
            var evaluate = ProductionAssembly.GetType("Uncut.UncutReportEvaluator", true).GetMethod("Evaluate", StaticMembers);
            var report = new Dictionary<string, string> { [other] = "viral" };
            object Result() => evaluate.Invoke(null, new object[] { data, report, 2, 24, false });

            Assert.That(StringField(Result(), "type"), Is.EqualTo("backfire"));
            report.Add(accusation, "viral");
            Assert.That(StringField(Result(), "type"), Is.EqualTo("claim"));
        }

        [Test]
        public void HedgedClaimIsNotCountedAsBacked()
        {
            var result = Evaluate(new Dictionary<string, string> { ["open"] = "viral" }, 3, 36, false);

            Assert.That(VerdictFor(result, "open"), Is.EqualTo("hedge"));
            Assert.That(IntField(result, "backed"), Is.Zero);
            Assert.That(IntField(result, "fairness"), Is.EqualTo(50));
        }

        [Test]
        public void MissingExculpatoryClaimIsReportedAndCapsAccuracy()
        {
            var result = Evaluate(new Dictionary<string, string> { ["request"] = "memo" }, 3, 36, false);

            Assert.That((bool)Field(result, "exculpated"), Is.False);
            Assert.That(((ICollection)Field(result, "missing")).Count, Is.EqualTo(1));
            Assert.That(IntField(result, "accuracy"), Is.EqualTo(20));
            Assert.That(IntField(result, "fairness"), Is.EqualTo(60));
            Assert.That(IntField(result, "tempo"), Is.EqualTo(20));
            Assert.That(IntField(result, "total"), Is.EqualTo(32));
        }

        [Test]
        public void HarmReducesFairnessAndOverallScore()
        {
            var result = Evaluate(CompleteEvidenceReport(), 3, 36, true);

            Assert.That(IntField(result, "accuracy"), Is.EqualTo(100));
            Assert.That(IntField(result, "fairness"), Is.EqualTo(85));
            Assert.That(IntField(result, "tempo"), Is.EqualTo(100));
            Assert.That(IntField(result, "total"), Is.EqualTo(96));
        }

        [TestCase(36, 100, 100)]
        [TestCase(37, 80, 97)]
        [TestCase(42, 80, 97)]
        [TestCase(43, 60, 94)]
        [TestCase(47, 60, 94)]
        [TestCase(48, 40, 91)]
        public void TempoAndTotalFollowExistingMinuteBoundaries(int minutes, int expectedTempo, int expectedTotal)
        {
            var result = Evaluate(CompleteEvidenceReport(), 3, minutes, false);

            Assert.That(IntField(result, "tempo"), Is.EqualTo(expectedTempo));
            Assert.That(IntField(result, "total"), Is.EqualTo(expectedTotal));
        }

        [Test]
        public void EvaluatedPublicationTypesHaveMatchingCaseOutcomes()
        {
            var caseData = CaseOne;
            var outcomes = (IDictionary)Field(caseData, "outcomes");
            var cautiousReport = new Dictionary<string, string>
            {
                ["take"] = "viral",
                ["cut"] = "archive",
                ["amount"] = "tally"
            };
            var resultTypes = new[]
            {
                StringField(Evaluate(CompleteEvidenceReport(), 3, 36, false), "type"),
                StringField(Evaluate(cautiousReport, 3, 36, false), "type"),
                StringField(Evaluate(new Dictionary<string, string> { ["take"] = "viral" }, 0, 36, false), "type"),
                StringField(Evaluate(new Dictionary<string, string> { ["theft"] = "viral" }, 3, 36, false), "type")
            };

            CollectionAssert.AreEquivalent(new[] { "evidence", "cautious", "rushed", "claim" }, resultTypes);
            foreach (var type in resultTypes)
                Assert.That(outcomes.Contains(type), Is.True, $"Case data has no publication outcome for '{type}'.");
        }

        [Test]
        public void IdenticalInputsProduceIdenticalReportResults()
        {
            var report = CompleteEvidenceReport();
            var first = Evaluate(report, 3, 42, false);
            var second = Evaluate(report, 3, 42, false);

            foreach (var field in new[] { "accuracy", "fairness", "tempo", "total", "backed", "exculpated", "type" })
                Assert.That(Field(first, field), Is.EqualTo(Field(second, field)), $"Field '{field}' changed between identical evaluations.");
            CollectionAssert.AreEqual((IEnumerable)Field(first, "missing"), (IEnumerable)Field(second, "missing"));
            CollectionAssert.AreEqual(EntrySignatures(first), EntrySignatures(second));
        }

        [Test]
        public void RegionValidatorAcceptsSelectionInsideActualEnvelopeRegion()
        {
            var region = EnvelopeRegion();
            var mark = new Rect(
                region.x + region.width * 0.2f,
                region.y + region.height * 0.2f,
                region.width * 0.3f,
                region.height * 0.3f);

            Assert.That(RegionHit(mark, region), Is.True);
        }

        [Test]
        public void RegionValidatorRejectsSelectionOutsideActualEnvelopeRegion()
        {
            Assert.That(RegionHit(new Rect(0.9f, 0.9f, 0.05f, 0.05f), EnvelopeRegion()), Is.False);
        }

        [Test]
        public void RegionValidatorHandlesTouchingAndVideoEdgeBoundaries()
        {
            var region = EnvelopeRegion();
            var touching = new Rect(region.xMax, region.y + region.height * 0.2f, region.width * 0.1f, region.height * 0.1f);
            var videoBounds = new Rect(0f, 0f, 1f, 1f);

            Assert.That(RegionHit(touching, region), Is.False);
            Assert.That(RegionHit(new Rect(0.95f, 0.25f, 0.05f, 0.1f), videoBounds), Is.True);
            Assert.That(RegionHit(new Rect(1f, 0.25f, 0.05f, 0.1f), videoBounds), Is.False);
        }

        [TestCase("Monitor", "video")]
        [TestCase("Laptop", "research")]
        [TestCase("InvestigationBoard", "board")]
        [TestCase("Timeline", "timeline")]
        [TestCase("Typewriter", "publish")]
        public void ThreeDimensionalStationsRouteToExistingGameplayTabs(string station, string expectedTab)
        {
            bool mapped = TryGetInteractionTab(station, out string tab);

            Assert.That(mapped, Is.True);
            Assert.That(tab, Is.EqualTo(expectedTab));
        }

        [Test]
        public void SmartphoneUsesThePhoneInteractionInsteadOfAStationTab()
        {
            bool mapped = TryGetInteractionTab("Smartphone", out string tab);

            Assert.That(mapped, Is.False);
            Assert.That(tab, Is.Null);
        }

        [Test]
        public void ChatMessageTemplateContainsAllRuntimeBindingElements()
        {
            var template = Resources.Load<VisualTreeAsset>("UNCUT/UI_ChatMessage");

            Assert.That(template, Is.Not.Null);
            var message = template.CloneTree();
            foreach (var name in new[]
            {
                "chat-message", "chat-sender", "chat-avatar", "chat-avatar-letter",
                "chat-sender-name", "chat-kim-badge", "chat-bubble", "chat-tag",
                "chat-text", "chat-time"
            })
                Assert.That(message.Q<VisualElement>(name), Is.Not.Null, $"Missing UXML element '{name}'.");
        }

        [Test]
        public void SmartphoneShellTemplateContainsRuntimeBindingElements()
        {
            var template = Resources.Load<VisualTreeAsset>("UNCUT/UI_SmartphoneShell");

            Assert.That(template, Is.Not.Null);
            var phone = template.CloneTree();
            foreach (var name in new[] { "phone-panel", "phone-clock", "phone-close", "phone-presence" })
                Assert.That(phone.Q<VisualElement>(name), Is.Not.Null, $"Missing UXML element '{name}'.");
        }

        [Test]
        public void GameplayLayoutTemplatesContainTheirRuntimeBindingElements()
        {
            var templates = new Dictionary<string, string[]>
            {
                ["UI_MainHud"] = new[] { "hud", "case-chip", "hud-sticky", "hud-file", "evidence-button-label", "hud-clock", "clock-time", "clock-fill", "clock-end", "live-label", "hud-actions", "action-pips", "streak-badge", "hud-phone", "help-button", "settings-button", "fullscreen-button" },
                ["UI_VideoInvestigation"] = new[] { "video-layout", "footage-stage", "video-poster", "video-surface", "video-toggle", "video-skip-back", "video-skip-forward", "time-readout", "scrubber", "scrub-fill", "scrub-thumb", "video-replay", "video-version-toggle", "video-note-title", "video-note-text", "video-clue-tip", "video-mark-button", "video-clue-count", "video-checklist-items" },
                ["UI_ResearchWorkspace"] = new[] { "research-workspace", "research-budget", "budget-pips", "research-grid" },
                ["UI_InvestigationBoard"] = new[] { "investigation-board-workspace", "board-area", "board-columns", "board-feedback", "connections-pop" },
                ["UI_TimelineWorkspace"] = new[] { "timeline-wrap", "timeline-slots", "timeline-pool", "timeline-actions", "timeline-feedback", "timeline-buttons" },
                ["UI_ReportWorkspace"] = new[] { "report-workspace", "report-builder", "claim-list", "report-preview" }
            };

            foreach (var (resourceName, elementNames) in templates)
            {
                var template = Resources.Load<VisualTreeAsset>("UNCUT/" + resourceName);
                Assert.That(template, Is.Not.Null, $"Missing gameplay template '{resourceName}'.");
                var root = template.CloneTree();
                foreach (var name in elementNames)
                    Assert.That(root.Q<VisualElement>(name), Is.Not.Null,
                        $"Missing '{name}' in gameplay template '{resourceName}'.");
            }
        }

        [Test]
        public void RenamedUiResourcesLoadFromTheirResourcesPaths()
        {
            Assert.That(Resources.Load<StyleSheet>("UNCUT/USS_Uncut"), Is.Not.Null);
            Assert.That(Resources.Load<VisualTreeAsset>("UNCUT/UI_KimChatComposer"), Is.Not.Null);
            Assert.That(Resources.Load<VisualTreeAsset>("UNCUT/UI_SmartphoneShell"), Is.Not.Null);
            Assert.That(Resources.Load<VisualTreeAsset>("UNCUT/UI_MainHud"), Is.Not.Null);
            Assert.That(Resources.Load<VisualTreeAsset>("UNCUT/UI_VideoInvestigation"), Is.Not.Null);
            Assert.That(Resources.Load<VisualTreeAsset>("UNCUT/UI_ResearchWorkspace"), Is.Not.Null);
            Assert.That(Resources.Load<VisualTreeAsset>("UNCUT/UI_InvestigationBoard"), Is.Not.Null);
            Assert.That(Resources.Load<VisualTreeAsset>("UNCUT/UI_TimelineWorkspace"), Is.Not.Null);
            Assert.That(Resources.Load<VisualTreeAsset>("UNCUT/UI_ReportWorkspace"), Is.Not.Null);
            Assert.That(Resources.Load<VisualTreeAsset>("UNCUT/UI_StationHotspot"), Is.Not.Null);
            Assert.That(Resources.Load<VisualTreeAsset>("UNCUT/UI_EnvironmentPrompt"), Is.Not.Null);
        }

        static string[] EntrySignatures(object result)
        {
            return ((IEnumerable)Field(result, "entries"))
                .Cast<object>()
                .Select(entry =>
                {
                    var claimId = StringField(Field(entry, "claim"), "id");
                    return $"{claimId}|{StringField(entry, "proof")}|{StringField(entry, "verdict")}";
                })
                .ToArray();
        }
    }
}
