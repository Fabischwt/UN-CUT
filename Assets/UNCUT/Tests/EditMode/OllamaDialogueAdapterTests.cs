using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Uncut.Tests
{
    public class OllamaDialogueAdapterTests
    {
        static readonly BindingFlags StaticMembers = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        static Type AdapterType
        {
            get
            {
                var assembly = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(candidate => candidate.GetName().Name == "Assembly-CSharp");
                assembly = assembly ?? Assembly.Load("Assembly-CSharp");
                return assembly.GetType("Uncut.OllamaDialogueAdapter", true);
            }
        }

        static Type ContextType => AdapterType.Assembly.GetType("Uncut.KimDialogueContext", true);

        static string BuildPrompt(string context, string history, string userMessage, string hint)
        {
            var method = AdapterType.GetMethod("BuildPrompt", StaticMembers);
            return (string)method.Invoke(null, new object[] { context, history, userMessage, hint });
        }

        static string BuildDiscoveredContext(object caseData, string[] evidenceIds, string[] researchIds)
        {
            var method = ContextType.GetMethod("BuildDiscoveredContext", StaticMembers);
            return (string)method.Invoke(null, new object[] { caseData, evidenceIds, researchIds });
        }

        static string BuildConversationHistory(object messages)
        {
            var method = ContextType.GetMethod("BuildConversationHistory", StaticMembers);
            return (string)method.Invoke(null, new[] { messages });
        }

        static object GetCase(string id)
        {
            var casesType = AdapterType.Assembly.GetType("Uncut.Cases", true);
            return casesType.GetMethod("Get", StaticMembers).Invoke(null, new object[] { id });
        }

        static string ReadField(object target, string name)
        {
            return (string)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(target);
        }

        static object CreateFeedItem(string who, string text)
        {
            var itemType = AdapterType.Assembly.GetType("Uncut.FeedItem", true);
            var item = Activator.CreateInstance(itemType);
            itemType.GetField("who").SetValue(item, who);
            itemType.GetField("text").SetValue(item, text);
            return item;
        }

        static string Validate(string response, out string rejectionReason)
        {
            var method = AdapterType.GetMethod("ValidateResponse", StaticMembers);
            object[] arguments = { response, null };
            string result = (string)method.Invoke(null, arguments);
            rejectionReason = (string)arguments[1];
            return result;
        }

        [Test]
        public void PromptIncludesKimRoleContextHistoryQuestionAndAuthoritativeHint()
        {
            const string context = "Akt 2; Phase: Recherche; gesicherte Beweise: 2.";
            const string history = "Spieler: Was wissen wir bereits?\nKim: Der Clip zeigt einen Umschlag.";
            const string userMessage = "Was können wir als Nächstes prüfen?";
            const string hint = "Prüfe zuerst die Quelle des Ausschnitts.";

            string prompt = BuildPrompt(context, history, userMessage, hint);

            StringAssert.Contains("Kim", prompt);
            StringAssert.Contains("UN//CUT-Redaktion", prompt);
            StringAssert.Contains(context, prompt);
            StringAssert.Contains(history, prompt);
            StringAssert.Contains(userMessage, prompt);
            StringAssert.Contains(hint, prompt);
            StringAssert.Contains("einzige Faktenquelle", prompt);
            StringAssert.Contains("15–35 Wörter", prompt);
            StringAssert.Contains("Erfinde keine Beweise", prompt);
            StringAssert.Contains("gib ausschließlich den Nachrichtentext aus", prompt);
        }

        [Test]
        public void DiscoveredContextIncludesOnlyDiscoveredEvidenceAndCompletedResearch()
        {
            object caseData = GetCase("c1");
            var caseEvidence = (IDictionary)caseData.GetType().GetField("evidence").GetValue(caseData);
            string discoveredTitle = ReadField(caseEvidence["viral"], "title");
            string hiddenTitle = ReadField(caseEvidence["memo"], "title");
            var archiveResearch = caseData.GetType().GetMethod("Research").Invoke(caseData, new object[] { "archive" });
            string completedResearchTitle = ReadField(archiveResearch, "title");
            var uncompletedResearch = caseData.GetType().GetMethod("Research").Invoke(caseData, new object[] { "staff" });
            string uncompletedResearchTitle = ReadField(uncompletedResearch, "title");

            string context = BuildDiscoveredContext(caseData, new[] { "viral" }, new[] { "archive" });

            StringAssert.Contains(discoveredTitle, context);
            StringAssert.Contains(completedResearchTitle, context);
            Assert.That(context, Does.Not.Contain(hiddenTitle));
            Assert.That(context, Does.Not.Contain(uncompletedResearchTitle));
        }

        [Test]
        public void ConversationHistoryIsBoundedAndContainsOnlyPlayerAndKimMessages()
        {
            var feedItemType = AdapterType.Assembly.GetType("Uncut.FeedItem", true);
            var items = Array.CreateInstance(feedItemType, 11);
            for (int i = 0; i < 10; i++)
                items.SetValue(CreateFeedItem(i % 2 == 0 ? "Du" : "Kim", "Nachricht " + i), i);
            items.SetValue(CreateFeedItem("Maya", "Nicht Teil des privaten Chats."), 10);

            string history = BuildConversationHistory(items);
            string[] lines = history.Split('\n');

            Assert.That(lines, Has.Length.EqualTo(8));
            Assert.That(history, Does.Contain("Nachricht 2"));
            Assert.That(history, Does.Contain("Nachricht 9"));
            Assert.That(history, Does.Not.Contain("Nachricht 0"));
            Assert.That(history, Does.Not.Contain("Maya"));
        }

        [Test]
        public void ContextAndHistorySnapshotsDoNotChangeGameplayState()
        {
            var stateType = AdapterType.Assembly.GetType("Uncut.UncutGameState", true);
            var state = Activator.CreateInstance(stateType, true);
            var stateMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var evidence = (IEnumerable)stateType.GetProperty("Evidence", stateMembers).GetValue(state);
            var researched = (IEnumerable)stateType.GetProperty("Researched", stateMembers).GetValue(state);
            var feed = (IList)stateType.GetProperty("Feed", stateMembers).GetValue(state);
            feed.Add(CreateFeedItem("Du", "Was wissen wir?"));

            BuildDiscoveredContext(
                GetCase("c1"),
                evidence.Cast<object>().Select(value => Convert.ToString(value)).ToArray(),
                researched.Cast<object>().Select(value => Convert.ToString(value)).ToArray());
            BuildConversationHistory(feed);

            Assert.That(stateType.GetProperty("Actions", stateMembers).GetValue(state), Is.EqualTo(3));
            Assert.That(stateType.GetProperty("Minutes", stateMembers).GetValue(state), Is.EqualTo(0));
            Assert.That(feed, Has.Count.EqualTo(1));
            CollectionAssert.AreEqual(new[] { "viral" }, evidence);
            Assert.That(researched.Cast<object>(), Is.Empty);
        }

        [Test]
        public void FreeChatRoutesHintAndSolutionRequestsToPaidHintInteraction()
        {
            var method = ContextType.GetMethod("IsPaidHintRequest", StaticMembers);

            Assert.That(method.Invoke(null, new object[] { "Gib mir einen Tipp." }), Is.True);
            Assert.That(method.Invoke(null, new object[] { "Was ist die Lösung?" }), Is.True);
            Assert.That(method.Invoke(null, new object[] { "Was haben wir bisher entdeckt?" }), Is.False);
        }

        [Test]
        public void ConversationRequestWithoutClientCompletesWithFailure()
        {
            var gameObject = new GameObject("OllamaDialogueAdapterTests");
            try
            {
                var adapter = gameObject.AddComponent(AdapterType);
                bool callbackCalled = false;
                string response = "not completed";
                LogAssert.Expect(LogType.Error, "[OLLAMA ERROR] No active OllamaClient is assigned.");

                AdapterType.GetMethod("GenerateConversationResponse").Invoke(adapter, new object[]
                {
                    "Akt 1; Phase: Recherche.",
                    string.Empty,
                    "Was wissen wir?",
                    (Action<string>)(value => { callbackCalled = true; response = value; })
                });

                Assert.That(callbackCalled, Is.True);
                Assert.That(response, Is.Null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void NovelGermanWordsAreNotRejectedByVocabularyRules()
        {
            const string response = "Beobachte Sekunden 1 bis 5: Lina gräbt sich ins Papier. Pausiere. Speichere.";

            string result = Validate(response, out string rejectionReason);

            Assert.That(rejectionReason, Is.Null);
            Assert.That(result, Is.EqualTo(response));
        }

        [Test]
        public void GeneratedMessageIsReturnedExactlyWithoutScriptedHintAppended()
        {
            const string generated = "Lina hat die Beweise entdeckt. Prüfe den nächsten Schritt.";
            const string scriptedHint = "Achte auf Sekunden 1 bis 5 im Clip.";

            string result = Validate(generated, out string rejectionReason);

            Assert.That(rejectionReason, Is.Null);
            Assert.That(result, Is.EqualTo(generated));
            Assert.That(result, Does.Not.Contain(scriptedHint));
        }

        [Test]
        public void EmptyResponseIsRejected()
        {
            Assert.That(Validate(null, out string nullReason), Is.Null);
            Assert.That(nullReason, Is.EqualTo("Response is empty or whitespace-only."));
            Assert.That(Validate(" \t ", out string whitespaceReason), Is.Null);
            Assert.That(whitespaceReason, Is.EqualTo("Response is empty or whitespace-only."));
        }

        [Test]
        public void MarkupAndControlCharactersAreRejected()
        {
            Assert.That(Validate("<b>Kim</b>", out string markupReason), Is.Null);
            Assert.That(markupReason, Is.EqualTo("Rich-text markup characters '<' or '>' are not allowed."));

            Assert.That(Validate("Kim\nsagt hallo", out string controlReason), Is.Null);
            StringAssert.Contains("unsupported control character", controlReason);
        }

        [Test]
        public void ExcessivelyLongResponsesAreRejected()
        {
            string fortyOneWords = string.Join(" ", Enumerable.Repeat("Wort", 41));
            string tooManyCharacters = new string('A', 601);

            Assert.That(Validate(fortyOneWords, out string wordReason), Is.Null);
            StringAssert.Contains("maximum is 40", wordReason);
            Assert.That(Validate(tooManyCharacters, out string characterReason), Is.Null);
            StringAssert.Contains("maximum is 600", characterReason);
        }
    }
}
