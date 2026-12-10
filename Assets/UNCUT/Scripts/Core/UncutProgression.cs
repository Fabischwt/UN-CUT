using System;
using System.Collections.Generic;
using System.Linq;

namespace Uncut
{
    [Serializable]
    public sealed class ProgressionConditions
    {
        public int researchActions = UncutGameState.InitialActionCount;
        public int researchForEarlyReport = 2;
        public int connectionsForEarlyReport = 1;
    }

    internal static class UncutProgression
    {
        internal const int Deadline = 48;
        internal const int LateWarningMinute = 38;

        internal static bool StationUnlocked(UncutGameState state, string station)
        {
            if (state.Deadline && !state.Published) return station == "publish";
            if (station == "video") return true;
            return state.Act >= (station == "publish" ? 3 : 2);
        }

        internal static bool ReadyForReport(UncutGameState state, ProgressionConditions conditions) =>
            state.Actions == 0 || state.Minutes >= LateWarningMinute ||
            (state.Researched.Count >= conditions.researchForEarlyReport &&
             state.Connections.Count >= conditions.connectionsForEarlyReport);

        internal static int AutomaticAct(UncutGameState state)
        {
            if (state.Act == 1 && state.VideoClues.Count > 0) return 2;
            if (state.Act < 3 && (state.Deadline || state.Actions == 0)) return 3;
            return state.Act;
        }

        internal static bool TryAdvanceAct(UncutGameState state, int target)
        {
            if (target <= state.Act || target > 3) return false;
            state.Act = target;
            return true;
        }

        internal static bool TrySpendTime(UncutGameState state, CaseData data, int cost, out List<ClockEvent> events)
        {
            events = null;
            if (state.Published || state.Deadline) return false;
            int before = state.Minutes;
            state.Minutes = Math.Min(Deadline, before + cost);
            events = data.clockEvents.Where(e => e.at > before && e.at <= state.Minutes).ToList();
            foreach (var ev in events)
            {
                if (ev.deadline) state.Deadline = true;
                else state.Rumor = Math.Min(6, state.Rumor + 1);
                if (ev.harm) state.Harmed = true;
            }
            return true;
        }
    }
}
