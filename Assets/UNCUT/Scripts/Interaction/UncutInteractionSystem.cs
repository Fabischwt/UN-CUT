using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Uncut
{
    [DisallowMultipleComponent]
    public sealed class UncutInteractionSystem : MonoBehaviour
    {
        [SerializeField] Camera interactionCamera;
        [SerializeField] UncutGame game;
        [SerializeField, Min(0.1f)] float maxDistance = 25f;
        [SerializeField] LayerMask interactionMask = ~0;

        UncutInteractable hovered;
        UIDocument uiDocument;

        void Awake()
        {
            if (interactionCamera == null)
                interactionCamera = Camera.main;
            if (game != null)
                uiDocument = game.GetComponent<UIDocument>();
        }

        void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null || interactionCamera == null || game == null || !game.CanInteractWithEnvironment)
            {
                SetHovered(null);
                return;
            }

            Vector2 pointerPosition = mouse.position.ReadValue();
            if (IsPointerOverInteractiveUi(pointerPosition))
            {
                SetHovered(null);
                return;
            }

            Ray ray = interactionCamera.ScreenPointToRay(pointerPosition);
            UncutInteractable target = Physics.Raycast(ray, out RaycastHit hit, maxDistance, interactionMask, QueryTriggerInteraction.Ignore)
                ? hit.collider.GetComponentInParent<UncutInteractable>()
                : null;
            SetHovered(target);

            if (target != null && mouse.leftButton.wasPressedThisFrame)
                game.InteractWithEnvironment(target);
        }

        void OnDisable()
        {
            SetHovered(null);
        }

        bool IsPointerOverInteractiveUi(Vector2 screenPosition)
        {
            if (uiDocument == null)
                uiDocument = game.GetComponent<UIDocument>();

            var root = uiDocument != null ? uiDocument.rootVisualElement : null;
            if (root == null || root.panel == null)
                return false;

            // Camera raycasts use a bottom-left origin, while UI Toolkit picks from the top left.
            Vector2 topLeftPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(root.panel, topLeftPosition);
            for (VisualElement element = root.panel.Pick(panelPosition); element != null; element = element.parent)
            {
                if (element is Button || element is TextField || element is ScrollView ||
                    element.ClassListContains("clickable") || element.focusable)
                    return true;
            }
            return false;
        }

        void SetHovered(UncutInteractable target)
        {
            if (hovered == target)
                return;

            hovered = target;
            if (game != null)
                game.SetEnvironmentHover(target != null ? target.StationId : null, target != null ? target.DisplayName : null);
        }

        internal static bool TryGetTab(UncutStation station, out string tab)
        {
            string id = UncutInteractable.IdFor(station);
            tab = id != "phone" && id.Length > 0 ? id : null;
            return tab != null;
        }
    }
}
