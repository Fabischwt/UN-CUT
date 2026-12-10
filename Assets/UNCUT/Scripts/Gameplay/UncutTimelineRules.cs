using System.Collections.Generic;
using System.Linq;

namespace Uncut
{
    internal enum TimelineResult { Locked, Incomplete, Incorrect, Correct }

    internal static class UncutTimelineRules
    {
        internal const int WrongSequenceCost = 5;

        internal static List<TimelineEvent> Unlocked(CaseData data, UncutGameState state) =>
            data.timeline.Where(e => state.Evidence.Contains(e.evidence)).ToList();

        internal static bool Place(CaseData data, UncutGameState state, string eventId, int slot)
        {
            var unlocked = Unlocked(data, state);
            if (slot < 0 || slot >= unlocked.Count || !unlocked.Any(e => e.id == eventId)) return false;

            var previouslyPlaced = state.Timeline
                .Where(pair => pair.Value == eventId)
                .Select(pair => (int?)pair.Key).FirstOrDefault();
            if (previouslyPlaced.HasValue) state.Timeline.Remove(previouslyPlaced.Value);
            if (state.Timeline.TryGetValue(slot, out var displaced))
            {
                int empty = Enumerable.Range(0, unlocked.Count).First(index => !state.Timeline.ContainsKey(index));
                state.Timeline[empty] = displaced;
            }
            state.Timeline[slot] = eventId;
            state.TimelineCorrect = false;
            return true;
        }

        internal static void Clear(UncutGameState state)
        {
            state.Timeline.Clear();
            state.TimelineCorrect = false;
        }

        internal static TimelineResult Check(CaseData data, UncutGameState state)
        {
            var unlocked = Unlocked(data, state);
            if (unlocked.Count < 3) return TimelineResult.Locked;

            state.TimelineCorrect = false;
            int previous = 0;
            bool ordered = true;
            for (int slot = 0; slot < unlocked.Count; slot++)
            {
                if (!state.Timeline.TryGetValue(slot, out var id)) return TimelineResult.Incomplete;
                var entry = unlocked.FirstOrDefault(e => e.id == id);
                if (entry == null) return TimelineResult.Incomplete;
                if (slot > 0 && entry.order <= previous) ordered = false;
                previous = entry.order;
            }
            state.TimelineCorrect = ordered;
            return ordered ? TimelineResult.Correct : TimelineResult.Incorrect;
        }
    }
}
