using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    /// <summary>Opens the upgrades. A badge says how many the player can pay for right now.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class LevelUpgradeButtonComponent : MonoBehaviour
    {
        [SerializeField] private GameObject badge;
        [SerializeField] private Text badgeText;

        private LevelShopService _shop;

        private void Start()
        {
            LevelFlowService flow = ServiceLocator.Get<LevelFlowService>();
            _shop = ServiceLocator.Get<LevelShopService>();
            GetComponent<Button>().onClick.AddListener(flow.OpenUpgrades);
            flow.StateChanged += _ => Show();
            Show();
        }

        private void Show()
        {
            int count = _shop.CountAffordable();
            badge.SetActive(count > 0);
            badgeText.text = count.ToString();
        }
    }
}
