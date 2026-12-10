using UnityEngine;

namespace Uncut
{
    public enum UncutStation
    {
        Monitor,
        Laptop,
        InvestigationBoard,
        Timeline,
        Typewriter,
        Smartphone
    }

    [DisallowMultipleComponent]
    public sealed class UncutInteractable : MonoBehaviour
    {
        [SerializeField] UncutStation station;
        [SerializeField] string displayName;

        public UncutStation Station => station;

        public string StationId => IdFor(station);

        internal static string IdFor(UncutStation station)
        {
            switch (station)
            {
                case UncutStation.Monitor: return "video";
                case UncutStation.Laptop: return "research";
                case UncutStation.InvestigationBoard: return "board";
                case UncutStation.Timeline: return "timeline";
                case UncutStation.Typewriter: return "publish";
                case UncutStation.Smartphone: return "phone";
                default: return string.Empty;
            }
        }

        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? StationId : displayName;
    }
}
