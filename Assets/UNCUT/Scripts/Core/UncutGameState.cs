using System.Collections.Generic;

namespace Uncut
{
    internal sealed class UncutGameState
    {
        internal const int InitialActionCount = 3;

        internal int Actions { get; set; }
        internal List<string> Evidence { get; private set; }
        internal List<string> Researched { get; private set; }
        internal List<string[]> Connections { get; private set; }
        internal int WrongStreak { get; set; }
        internal int BoardStreak { get; set; }
        internal HashSet<string> KimFlags { get; private set; }
        internal int Minutes { get; set; }
        internal bool Deadline { get; set; }
        internal bool Harmed { get; set; }
        internal Dictionary<string, string> Report { get; private set; }
        internal ReportResult Result { get; set; }
        internal Dictionary<int, string> Timeline { get; private set; }
        internal bool TimelineCorrect { get; set; }
        internal int Rumor { get; set; }
        internal List<FeedItem> Feed { get; private set; }
        internal string Ending => Result?.type;
        internal bool Published => Result != null;
        internal string VideoVersion { get; set; }
        internal float VideoTime { get; set; }
        internal List<Clue> VideoClues { get; private set; }
        internal int Act { get; set; }
        internal bool KimErrorSaid { get; set; }
        internal bool KimErrorCorrected { get; set; }

        internal UncutGameState()
        {
            Reset();
        }

        internal void Reset(int researchBudget = InitialActionCount)
        {
            Actions = researchBudget;
            Evidence = new List<string> { "viral" };
            Researched = new List<string>();
            Connections = new List<string[]>();
            WrongStreak = 0;
            BoardStreak = 0;
            KimFlags = new HashSet<string>();
            Minutes = 0;
            Deadline = false;
            Harmed = false;
            Report = new Dictionary<string, string>();
            Result = null;
            Timeline = new Dictionary<int, string>();
            TimelineCorrect = false;
            Rumor = 1;
            Feed = new List<FeedItem>();
            VideoVersion = "viral";
            VideoTime = 0;
            VideoClues = new List<Clue>();
            Act = 1;
            KimErrorSaid = false;
            KimErrorCorrected = false;
        }
    }
}
