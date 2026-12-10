using System;
using System.Collections.Generic;
using System.Linq;

namespace Uncut
{
    internal static class UncutResearch
    {
        internal const int BaseCost = 12;

        internal static int Cost(UncutGameState state) => state.BoardStreak >= 3 ? BaseCost - 4 : BaseCost;

        internal static ResearchAction AvailableAction(CaseData data, UncutGameState state, string id)
        {
            if (state.Actions <= 0 || state.Published || state.Deadline || state.Researched.Contains(id))
                return null;
            return data.Research(id);
        }

        internal static (ResearchAction action, List<string> evidence, FeedLine story) Complete(
            CaseData data, UncutGameState state, string id)
        {
            var action = AvailableAction(data, state, id);
            if (action == null) return default;

            state.Actions--;
            state.Researched.Add(id);
            var added = action.gives.Where(evidenceId => !state.Evidence.Contains(evidenceId)).ToList();
            state.Evidence.AddRange(added);
            state.Rumor = Math.Min(6, state.Rumor + 1);

            int storyIndex = state.Researched.Count - 1;
            if (storyIndex >= data.story.Count)
                return (action, added, new FeedLine("Ben", "ben", "Die Kommentare werden lauter. Was schreiben wir dazu?"));

            var beat = data.story[storyIndex];
            if (beat.rumor) state.Rumor = Math.Min(6, state.Rumor + 1);
            return (action, added, beat.feed);
        }
    }
}
