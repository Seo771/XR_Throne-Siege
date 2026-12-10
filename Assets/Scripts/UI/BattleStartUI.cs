using ThroneSiege.Combat;
using TMPro;
using UnityEngine;

namespace ThroneSiege.UI
{
    [DisallowMultipleComponent]
    public sealed class BattleStartUI : MonoBehaviour
    {
        [SerializeField] private BattleManager battle;
        [SerializeField] private GameObject enemyHealthBar;
        [SerializeField] private TMP_Text banner;
        [SerializeField] private TimedHideUI bannerTimer;

        private void OnEnable()
        {
            if (battle == null) return;
            battle.StateChanged += Refresh;
            Refresh(battle.State);
        }

        private void OnDisable()
        {
            if (battle != null) battle.StateChanged -= Refresh;
        }

        private void Refresh(BattleManager.BattleState state)
        {
            switch (state)
            {
                case BattleManager.BattleState.Waiting:
                    enemyHealthBar.SetActive(false);
                    bannerTimer.enabled = false;
                    banner.text = "낫을 집으세요";
                    banner.color = new Color32(255, 213, 74, 255);
                    banner.gameObject.SetActive(true);
                    break;
                case BattleManager.BattleState.Fighting:
                    enemyHealthBar.SetActive(true);
                    banner.text = "새로운 도전자들이 침입하였습니다";
                    banner.color = new Color32(255, 64, 64, 255);
                    banner.gameObject.SetActive(true);
                    bannerTimer.enabled = true;
                    break;
                default:
                    banner.gameObject.SetActive(false);
                    break;
            }
        }
    }
}
