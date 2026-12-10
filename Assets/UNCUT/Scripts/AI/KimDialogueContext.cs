using System;
using System.Collections.Generic;
using System.Linq;

namespace Uncut
{
    internal static class KimDialogueContext
    {
        const int KIM_CHAT_HISTORY_LIMIT = 8, KIM_CHAT_MESSAGE_LIMIT = 240;

        internal static string BuildDiscoveredContext(CaseData caseData, IEnumerable<string> discoveredEvidenceIds, IEnumerable<string> completedResearchIds)
        {
            if (caseData == null) return string.Empty;
            var facts = new List<string>();
            foreach (string id in discoveredEvidenceIds ?? Enumerable.Empty<string>())
            {
                if (string.IsNullOrEmpty(id) || !caseData.evidence.TryGetValue(id, out var item)) continue;
                facts.Add($"Entdeckter Beleg: {item.title} — {item.summary}");
            }
            foreach (string id in completedResearchIds ?? Enumerable.Empty<string>())
            {
                var action = caseData.Research(id);
                if (action == null) continue;
                facts.Add($"Abgeschlossene Recherche: {action.title} — {action.detail}");
            }
            return string.Join("\n", facts);
        }

        internal static string BuildConversationHistory(IEnumerable<FeedItem> messages)
        {
            var history = (messages ?? Enumerable.Empty<FeedItem>())
                .Where(item => item != null && (item.who == "Du" || item.who == "Kim") && !string.IsNullOrWhiteSpace(item.text))
                .Select(item => $"{(item.who == "Du" ? "Spieler" : "Kim")}: {LimitConversationMessage(item.text)}")
                .ToList();
            if (history.Count > KIM_CHAT_HISTORY_LIMIT)
                history = history.Skip(history.Count - KIM_CHAT_HISTORY_LIMIT).ToList();
            return string.Join("\n", history);
        }

        static string LimitConversationMessage(string message)
        {
            string singleLine = message.Replace('\r', ' ').Replace('\n', ' ');
            return singleLine.Length <= KIM_CHAT_MESSAGE_LIMIT
                ? singleLine
                : singleLine.Substring(0, KIM_CHAT_MESSAGE_LIMIT);
        }

        internal static bool IsPaidHintRequest(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return false;
            string normalized = new string(message.ToLowerInvariant()
                .Select(character => char.IsLetterOrDigit(character) ? character : ' ')
                .ToArray());
            string padded = " " + string.Join(" ", normalized.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)) + " ";
            string[] restrictedTerms =
            {
                "tipp", "tip", "hinweis", "hint", "lösung", "loesung", "solution", "solve", "spoiler",
                "was soll ich tun", "what should i do", "what next", "next step", "wer war", "who did it", "wer ist schuldig"
            };
            return restrictedTerms.Any(term => padded.Contains(" " + term + " "));
        }
    }
}
