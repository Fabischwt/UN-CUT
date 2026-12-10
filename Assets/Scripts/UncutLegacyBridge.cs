using UnityEngine;
using UnityEngine.UI;

public sealed partial class UncutGame
{
    private void AddLaboratoryReturn()
    {
        UncutLab lab = Object.FindFirstObjectByType<UncutLab>(FindObjectsInactive.Include);
        if (lab == null) return;
        Button button = MakeButton(introScreen.transform, "Return to laboratory", "←  ZUM LABOR",
            842f, 790f, 300f, 58f, Hex("#405360"), Hex("#e8efeb"), 16, TextAnchor.MiddleCenter);
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(lab.ReturnFromLegacy);
    }
}
