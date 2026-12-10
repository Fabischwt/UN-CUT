using System;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Uncut
{
    public partial class UncutGame
    {
        readonly UncutNarrativePlayer narrative = new UncutNarrativePlayer();
        bool globalNarrativeSeen;
        readonly System.Collections.Generic.HashSet<string> narrativeEvents = new System.Collections.Generic.HashSet<string>();
        void NarrativeEvent(string trigger)
        {
            if (!narrativeEvents.Add(trigger)) return;
            var data = Resources.Load<TextAsset>("UNCUT/Narrative/" + trigger);
            if (data == null) return;
            var shot = JsonUtility.FromJson<NarrativeShot>(data.text);
            ShowToast(shot.title + " · " + shot.subtitle);
        }
        NarrativeSequence GlobalNarrative() => JsonUtility.FromJson<NarrativeSequence>(Resources.Load<TextAsset>("UNCUT/Narrative/global").text);
        NarrativeSequence CaseNarrative() => new NarrativeSequence { id = "case-" + C.id, shots = new[] {
            new NarrativeShot { image = "UNCUT/Narrative/intro-1", title = C.label, subtitle = "Im Netz kursiert die Behauptung: „" + C.intro.preview + "“", duration = 7 },
            new NarrativeShot { image = "UNCUT/Narrative/intro-2", title = "KIM · REDAKTION", subtitle = C.kimIntro, duration = 8 },
            new NarrativeShot { image = "UNCUT/" + C.poster, title = "DEIN AUFTRAG", subtitle = C.text.videoIntro, duration = 8 }
        }};
        void PlayNarrative(NarrativeSequence sequence, Action completion = null)
        {
            var configured = Resources.Load<TextAsset>("UNCUT/Narrative/" + sequence.id);
            if (configured != null) sequence = JsonUtility.FromJson<NarrativeSequence>(configured.text);
            PauseVideo(); HoldNotifications(60);
            narrative.Play(rootEl, sequence, () => { holdUntil = 0; completion?.Invoke(); });
        }
        void PlayGlobalNarrative() => PlayNarrative(GlobalNarrative());
        void StartGame()
        {
            if (narrative.Playing) { narrative.Skip(); return; }
            if (currentScreen == "game") return;
            PlayNarrative(CaseNarrative(), BeginInvestigation);
        }
        void NarrativeEnding(Outcome outcome)
        {
            PlayNarrative(new NarrativeSequence { id = "ending-" + C.id + "-" + ending, shots = new[] {
                new NarrativeShot { image = "UNCUT/Narrative/intro-5", title = outcome.title, subtitle = outcome.subtitle, duration = 7 },
                new NarrativeShot { image = "UNCUT/Narrative/intro-4", title = "WAS DEIN BERICHT AUSLÖST", subtitle = outcome.text, duration = 10 }
            }});
        }
    }
}



