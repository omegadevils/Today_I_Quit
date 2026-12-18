using UnityEngine;
using TodayIQuit.Player;

namespace TodayIQuit.Gameplay
{
    /// <summary>
    /// 茶水間打翻咖啡區域：玩家進入時套用移動減速效果，離開後恢復正常速度。
    /// </summary>
    public class CoffeeSpillZone : MonoBehaviour
    {
        [Header("減速效果設定")]
        [SerializeField]
        [Range(0.1f, 1f)]
        [Tooltip("玩家踩到打翻咖啡區域時的移動速度倍率")]
        private float _slowMultiplier = 0.55f;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                player.SetSpeedMultiplier(_slowMultiplier);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                player.SetSpeedMultiplier(1f);
            }
        }
    }
}
