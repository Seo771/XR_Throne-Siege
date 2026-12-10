using ThroneSiege.Combat;
using ThroneSiege.Player;
using TMPro;
using UnityEngine;

namespace ThroneSiege.UI
{
    [DisallowMultipleComponent]
    public sealed class BattleStartUI : MonoBehaviour
    {
        [SerializeField] private BattleManager battle;
        [SerializeField] private PlayerStats player;
        [SerializeField] private GameObject enemyHealthBar;
        [SerializeField] private TMP_Text banner;
        [SerializeField] private TimedHideUI bannerTimer;

        private void OnEnable()
        {
            if (battle == null) return;
            battle.StateChanged += Refresh;
            if (player != null) player.PhaseTwoEntered += ShowPhaseTwo;
            Refresh(battle.State);
        }

        private void OnDisable()
        {
            if (battle != null) battle.StateChanged -= Refresh;
            if (player != null) player.PhaseTwoEntered -= ShowPhaseTwo;
        }

        private void Refresh(BattleManager.BattleState state)
        {
            switch (state)
            {
                case BattleManager.BattleState.Waiting:
                    enemyHealthBar.SetActive(false);
                    ShowBanner("낫을 집으세요", new Color32(255, 213, 74, 255), false);
                    break;
                case BattleManager.BattleState.Fighting:
                    enemyHealthBar.SetActive(true);
                    ShowBanner("새로운 도전자들이 침입하였습니다", new Color32(255, 64, 64, 255), true);
                    break;
                default:
                    banner.gameObject.SetActive(false);
                    break;
            }
        }
        private void ShowPhaseTwo()
        {
            if (battle.State == BattleManager.BattleState.Fighting)
                ShowBanner("2페이즈 각성", new Color32(209, 149, 255, 255), true);
        }

        private void ShowBanner(string message, Color color, bool timed)
        {
            bannerTimer.enabled = false;
            banner.text = message;
            banner.color = color;
            banner.gameObject.SetActive(true);
            bannerTimer.enabled = timed;
        }
    }
}
