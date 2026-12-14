using System.Collections.Generic;
using ThroneSiege.Combat;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using Unity.XR.CoreUtils;

namespace ThroneSiege.UI
{
    [DisallowMultipleComponent]
    public sealed class BattleResultUI : MonoBehaviour
    {
        [SerializeField] private BattleManager battle;
        [SerializeField] private GameObject result;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject defeatPanel;
        [SerializeField] private GameObject xrPlayer;
        [SerializeField] private GameObject combatHud;
        [SerializeField] private TeleportationArea arenaTeleportArea;

        private const float ResultDistance = 1.65f;
        private const float ResultHeightOffset = 0.1f;

        private Button[] restartButtons;
        private XROrigin xrOrigin;
        private LocomotionSystem locomotion;
        private XROrigin suspendedOrigin;
        private bool showingXrResult;
        private bool restoreHud;
        private bool restoreTeleportArea;

        private Camera defeatCamera;
        private int previousCameraMask;
        private CameraClearFlags previousClearFlags;
        private Color previousBackgroundColor;
        private readonly Dictionary<XRRayInteractor, (LayerMask mask, bool blocksUi)> resultRaySettings =
            new Dictionary<XRRayInteractor, (LayerMask, bool)>();
        private readonly Dictionary<GameObject, int> defeatVisualLayers = new Dictionary<GameObject, int>();
        private readonly List<XRDirectInteractor> suspendedResultDirectHands = new List<XRDirectInteractor>();

        private void Awake()
        {
            if (xrPlayer == null || result == null) return;
            xrOrigin = xrPlayer.GetComponent<XROrigin>();
            locomotion = xrPlayer.GetComponentInChildren<LocomotionSystem>();
            if (xrOrigin != null && result.TryGetComponent(out Canvas resultCanvas))
                resultCanvas.worldCamera = xrOrigin.Camera;
        }

        private void OnEnable()
        {
            if (battle == null || result == null) return;
            battle.StateChanged += Refresh;
            restartButtons = result.GetComponentsInChildren<Button>(true);
            foreach (Button button in restartButtons) button.onClick.AddListener(Restart);
            Refresh(battle.State);
        }

        private void OnDisable()
        {
            if (battle != null) battle.StateChanged -= Refresh;
            if (restartButtons != null)
                foreach (Button button in restartButtons)
                    if (button != null) button.onClick.RemoveListener(Restart);
            RestoreXrPresentation();
        }

        private void Refresh(BattleManager.BattleState state)
        {
            bool victory = state == BattleManager.BattleState.Victory;
            bool defeat = state == BattleManager.BattleState.Defeat;
            bool showResult = victory || defeat;
            if (showResult && !showingXrResult && xrOrigin != null)
                BeginXrPresentation(defeat);
            else if (!showResult && state != BattleManager.BattleState.Restarting)
                RestoreXrPresentation();

            if (victoryPanel != null) victoryPanel.SetActive(victory);
            if (defeatPanel != null) defeatPanel.SetActive(defeat);
            if (result != null) result.SetActive(showResult);
        }

        private void BeginXrPresentation(bool defeat)
        {
            Camera headCamera = xrOrigin.Camera;
            if (headCamera == null) return;

            Transform head = headCamera.transform;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f)
                forward = Vector3.ProjectOnPlane(xrOrigin.transform.forward, Vector3.up);
            forward.Normalize();

            result.transform.SetPositionAndRotation(
                head.position + forward * ResultDistance - Vector3.up * ResultHeightOffset,
                Quaternion.LookRotation(forward, Vector3.up));

            showingXrResult = true;
            if (locomotion != null)
            {
                suspendedOrigin = locomotion.xrOrigin;
                locomotion.xrOrigin = null;
            }

            restoreTeleportArea = arenaTeleportArea != null && arenaTeleportArea.enabled;
            if (restoreTeleportArea) arenaTeleportArea.enabled = false;

            restoreHud = combatHud != null && combatHud.activeSelf;
            if (restoreHud) combatHud.SetActive(false);

            PrepareResultInteraction();
            if (defeat) ShowDefeatOnly(headCamera);
        }

        private void PrepareResultInteraction()
        {
            // 승패 모두 무기를 잡은 상태에서도 기존 XR 레이로 재도전을 선택한다.
            foreach (var ray in xrPlayer.GetComponentsInChildren<XRRayInteractor>(true))
            {
                resultRaySettings.Add(ray, (ray.raycastMask, ray.blockUIOnInteractableSelection));
                ray.raycastMask = 1 << result.layer; // XRI의 물리 레이와 UI 레이어 필터가 같은 마스크를 사용한다.
                ray.blockUIOnInteractableSelection = false;
            }

            foreach (var hand in xrPlayer.GetComponentsInChildren<XRDirectInteractor>(true))
            {
                if (!hand.enabled) continue;
                suspendedResultDirectHands.Add(hand);
                hand.enabled = false;
            }
        }

        private void ShowDefeatOnly(Camera headCamera)
        {
            int uiLayer = result.layer;
            defeatCamera = headCamera;
            previousCameraMask = headCamera.cullingMask;
            previousClearFlags = headCamera.clearFlags;
            previousBackgroundColor = headCamera.backgroundColor;
            headCamera.cullingMask = 1 << uiLayer;
            headCamera.clearFlags = CameraClearFlags.SolidColor;
            headCamera.backgroundColor = Color.black;

            foreach (var controller in xrPlayer.GetComponentsInChildren<XRBaseController>(true))
            {
                if (controller.model == null) continue;
                foreach (var renderer in controller.model.GetComponentsInChildren<Renderer>(true))
                    ShowDefeatVisual(renderer.gameObject, uiLayer);
            }

            foreach (var pointer in xrPlayer.GetComponentsInChildren<XRInteractorLineVisual>(true))
                ShowDefeatVisual(pointer.gameObject, uiLayer);
        }

        private void ShowDefeatVisual(GameObject visual, int uiLayer)
        {
            if (defeatVisualLayers.ContainsKey(visual)) return;

            defeatVisualLayers.Add(visual, visual.layer);
            visual.layer = uiLayer;
        }

        private void RestoreResultPresentation()
        {
            if (defeatCamera != null)
            {
                defeatCamera.cullingMask = previousCameraMask;
                defeatCamera.clearFlags = previousClearFlags;
                defeatCamera.backgroundColor = previousBackgroundColor;
            }
            defeatCamera = null;

            foreach (var entry in resultRaySettings)
            {
                if (entry.Key == null) continue;
                entry.Key.raycastMask = entry.Value.mask;
                entry.Key.blockUIOnInteractableSelection = entry.Value.blocksUi;
            }
            resultRaySettings.Clear();

            foreach (var hand in suspendedResultDirectHands)
                if (hand != null) hand.enabled = true;
            suspendedResultDirectHands.Clear();

            foreach (var entry in defeatVisualLayers)
                if (entry.Key != null) entry.Key.layer = entry.Value;
            defeatVisualLayers.Clear();
        }

        private void RestoreXrPresentation()
        {
            if (!showingXrResult) return;
            showingXrResult = false;
            RestoreResultPresentation();

            if (locomotion != null && locomotion.xrOrigin == null && suspendedOrigin != null)
                locomotion.xrOrigin = suspendedOrigin;
            suspendedOrigin = null;

            if (restoreTeleportArea && arenaTeleportArea != null) arenaTeleportArea.enabled = true;
            if (restoreHud && combatHud != null) combatHud.SetActive(true);
        }

        private void Restart()
        {
            if (battle != null && (battle.State == BattleManager.BattleState.Victory ||
                battle.State == BattleManager.BattleState.Defeat)) battle.RestartBattle();
        }
    }
}
