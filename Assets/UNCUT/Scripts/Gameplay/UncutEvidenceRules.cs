using System.Linq;

namespace Uncut
{
    internal enum ConnectionResult { Existing, Supported, Unsupported }

    internal static class UncutEvidenceRules
    {
        internal const int WrongConnectionCost = 5;

        internal static bool SamePair(string a, string b, string first, string second) =>
            (a == first && b == second) || (a == second && b == first);

        internal static bool AlreadyConnected(UncutGameState state, string a, string b) =>
            state.Connections.Any(pair => SamePair(a, b, pair[0], pair[1]));

        internal static Connection FindConnection(CaseData data, string a, string b) =>
            data.connections.FirstOrDefault(pair => SamePair(a, b, pair.a, pair.b));

        internal static ConnectionResult Connect(CaseData data, UncutGameState state, string a, string b)
        {
            if (AlreadyConnected(state, a, b)) return ConnectionResult.Existing;
            if (FindConnection(data, a, b) == null)
            {
                state.WrongStreak++;
                state.BoardStreak = 0;
                return ConnectionResult.Unsupported;
            }

            state.Connections.Add(new[] { a, b });
            state.WrongStreak = 0;
            state.BoardStreak++;
            return ConnectionResult.Supported;
        }

        internal static void RecordClue(UncutGameState state, Clue clue)
        {
            state.VideoClues.Add(clue);
            if (!state.Evidence.Contains(clue.evidence)) state.Evidence.Add(clue.evidence);
        }
    }
}
