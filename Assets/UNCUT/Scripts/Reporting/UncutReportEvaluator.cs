using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Uncut
{
    internal static class UncutReportEvaluator
    {
        internal const int FactGoal = 5;

        const float W_ACCURACY = 0.55f;
        const float W_FAIRNESS = 0.3f;
        const float W_TEMPO = 0.15f;

        internal static bool TryPublish(CaseData data, UncutGameState state, string choice, out Outcome outcome)
        {
            outcome = null;
            if (state.Published || (choice == "report" && state.Report.Count == 0) || (choice == "delay" && state.Deadline))
                return false;
            if (choice != "report" && choice != "delay") return false;

            var report = choice == "report"
                ? Evaluate(data, state.Report, state.Researched.Count, state.Minutes, state.Harmed)
                : new ReportResult { accuracy = null, fairness = state.Harmed ? 25 : 40,
                    tempo = 0, total = state.Harmed ? 25 : 35, type = "delay" };
            outcome = data.outcomes[report.type];
            state.Result = report;
            switch (report.type)
            {
                case "claim":
                case "backfire": state.Rumor = 6; break;
                case "evidence": state.Rumor = 3; break;
                case "delay":
                case "rushed": state.Rumor = Math.Min(6, state.Rumor + 1); break;
                default: state.Rumor = Math.Max(2, state.Rumor - 1); break;
            }
            return true;
        }

        internal static ReportResult Evaluate(
            CaseData caseData,
            Dictionary<string, string> report,
            int researchedCount,
            int minutes,
            bool harmed)
        {
            var entries = caseData.claims
                .Where(claim => report.ContainsKey(claim.id))
                .Select(claim =>
                {
                    string proof = report[claim.id];
                    string verdict = claim.truth == "false" ? "false"
                        : claim.truth == "hedge" ? "hedge"
                        : claim.proof.Contains(proof) ? "backed"
                        : "unbacked";
                    return new ReportEntry { claim = claim, proof = proof, verdict = verdict };
                })
                .ToList();

            int Count(string verdict) => entries.Count(entry => entry.verdict == verdict);
            bool HasBacked(string id) => entries.Any(entry => entry.claim.id == id && entry.verdict == "backed");
            int Clamp(float value) => Mathf.Clamp(Mathf.RoundToInt(value), 0, 100);

            int backed = Count("backed");
            int falseClaims = Count("false");
            int unbacked = Count("unbacked");
            var exculpatoryClaimIds = caseData.exculpation.Select(pair => pair.Key).ToList();
            bool exculpated = exculpatoryClaimIds.All(HasBacked);
            float accuracy = 100f * Math.Min(backed, FactGoal) / FactGoal
                - 20 * unbacked
                - 40 * falseClaims;
            if (!exculpated) accuracy = Math.Min(accuracy, 60);
            if (falseClaims > 0) accuracy = Math.Min(accuracy, 20);
            int acc = Clamp(accuracy);
            int fairness = Clamp(30 + 30 * exculpatoryClaimIds.Count(HasBacked)
                + (HasBacked(caseData.contextClaim) ? 10 : 0)
                + (Count("hedge") > 0 && !exculpated ? 20 : 0)
                - 60 * falseClaims
                - (harmed ? 15 : 0));
            int pace = minutes <= 36 ? 100 : minutes <= 42 ? 80 : minutes < UncutProgression.Deadline ? 60 : 40;
            int tempo = Clamp(pace * acc / 100f);
            int total = Clamp(acc * W_ACCURACY + fairness * W_FAIRNESS + tempo * W_TEMPO);
            bool rushed = !exculpated
                && (researchedCount < 2 || backed < 3 || unbacked > backed);
            string type = exculpated ? "evidence" : rushed ? "rushed" : "cautious";
            if (falseClaims > 0)
                type = entries.Any(e => e.verdict == "false" && e.claim.triggersAccusation) ? "claim" : caseData.falseOutcome;
            var missing = exculpatoryClaimIds
                .Where(id => !entries.Any(entry => entry.claim.id == id))
                .Select(id => caseData.claims.First(claim => claim.id == id).text)
                .ToList();

            return new ReportResult
            {
                entries = entries,
                accuracy = acc,
                fairness = fairness,
                tempo = tempo,
                total = total,
                backed = backed,
                exculpated = exculpated,
                type = type,
                missing = missing
            };
        }
    }
}
