using System.Linq;
using UnityEngine;

namespace Uncut
{
    internal enum ClueStatus { NeedsMark, WrongMoment, AlreadyRecorded, MarkTooLarge, WrongRegion, Recorded }

    internal static class UncutVideoInvestigation
    {
        internal const int WrongMarkCost = 2;

        internal static ClueStatus Inspect(CaseData data, UncutGameState state, Rect? mark, out Clue clue)
        {
            var inTime = data.clues.Where(c => c.windows.TryGetValue(state.VideoVersion, out var span)
                && state.VideoTime >= span.x && state.VideoTime < span.y).ToList();
            clue = inTime.FirstOrDefault(c => !state.VideoClues.Any(v => v.id == c.id)) ?? inTime.FirstOrDefault();
            if (clue == null) return mark.HasValue ? ClueStatus.WrongMoment : ClueStatus.NeedsMark;
            string clueId = clue.id;
            if (state.VideoClues.Any(v => v.id == clueId)) return ClueStatus.AlreadyRecorded;
            if (clue.regions.TryGetValue(state.VideoVersion, out var region))
            {
                if (!mark.HasValue) return ClueStatus.NeedsMark;
                var rect = mark.Value;
                if (rect.width * rect.height > 0.42f) return ClueStatus.MarkTooLarge;
                if (!RegionHit(rect, region)) return ClueStatus.WrongRegion;
            }
            UncutEvidenceRules.RecordClue(state, clue);
            return ClueStatus.Recorded;
        }

        internal static bool RegionHit(Rect mark, Rect region)
        {
            float ix = Mathf.Max(0, Mathf.Min(mark.xMax, region.xMax) - Mathf.Max(mark.xMin, region.xMin));
            float iy = Mathf.Max(0, Mathf.Min(mark.yMax, region.yMax) - Mathf.Max(mark.yMin, region.yMin));
            return ix * iy >= 0.3f * mark.width * mark.height || region.Contains(mark.center);
        }
    }
}
