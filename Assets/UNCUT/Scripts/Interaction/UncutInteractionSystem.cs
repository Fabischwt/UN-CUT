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
        bool lastCaptured;
        UIDocument uiDocument;
        UncutFirstPerson firstPersonController;

        void Awake()
        {
            if (interactionCamera == null)
                interactionCamera = Camera.main;
            if (interactionCamera != null)
                firstPersonController = interactionCamera.GetComponent<UncutFirstPerson>();
            if (game != null)
                uiDocument = game.GetComponent<UIDocument>();
        }

        void Update()
        {
            var mouse = Mouse.current;
            bool captured = UnityEngine.Cursor.lockState == CursorLockMode.Locked;
            game?.UpdateExplorationHud(captured);
            if (mouse == null || interactionCamera == null || game == null || (!game.CanInteractWithEnvironment && !game.PhysicalBoardFocused))
            {
                SetHovered(null);
                return;
            }

            bool boardFocused = game.PhysicalBoardFocused;
            bool firstPerson = !boardFocused && captured;
            Vector2 pointerPosition = firstPerson ? interactionCamera.pixelRect.center : mouse.position.ReadValue();
            if (!firstPerson && IsPointerOverInteractiveUi(pointerPosition))
            {
                SetHovered(null);
                return;
            }

            Ray ray = interactionCamera.ScreenPointToRay(pointerPosition);
            if (boardFocused)
            {
                SetHovered(null);
                if (mouse.leftButton.wasPressedThisFrame &&
                    Physics.Raycast(ray, out var boardHit, 4f, interactionMask, QueryTriggerInteraction.Ignore) &&
                    boardHit.collider.TryGetComponent<UncutEvidenceCardTarget>(out var card))
                    game.SelectPhysicalEvidence(card.EvidenceId);
                return;
            }

            float reach = firstPersonController != null && firstPersonController.isActiveAndEnabled
                ? Mathf.Min(3.2f, maxDistance)
                : maxDistance;
            UncutInteractable target = Physics.Raycast(ray, out RaycastHit hit, reach, interactionMask, QueryTriggerInteraction.Ignore)
                ? hit.collider.GetComponentInParent<UncutInteractable>()
                : null;
            SetHovered(target, firstPerson);

            bool interact = firstPerson
                ? Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame
                : mouse.leftButton.wasPressedThisFrame;
            if (!interact)
                return;
            if (target != null)
                game.InteractWithEnvironment(target);
            else if (!firstPerson)
                firstPersonController?.ResumeLook();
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
                    element.ClassListContains("clickable") || element.ClassListContains("blocks-world-input") ||
                    element.focusable)
                    return true;
            }
            return false;
        }

        void SetHovered(UncutInteractable target, bool captured = false)
        {
            if (hovered == target && lastCaptured == captured)
                return;

            hovered = target;
            lastCaptured = captured;
            if (game != null)
                game.SetEnvironmentHover(target != null ? target.StationId : null, target != null ? target.DisplayName : null, captured);
        }

        internal static bool TryGetTab(UncutStation station, out string tab)
        {
            string id = UncutInteractable.IdFor(station);
            tab = id != "phone" && id.Length > 0 ? id : null;
            return tab != null;
        }
    }
}



