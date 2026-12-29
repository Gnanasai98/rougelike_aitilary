using System;
using System.Collections.Generic;
using System.Linq;
using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    /// <summary>Three groups of upgrades, one tab each: armour, gun and speed.</summary>
    public sealed class LevelUpgradeScreenComponent : MonoBehaviour
    {
        private const float CardDelay = 0.2f;

        private static readonly string[] Explanations =
        {
            "ARMOUR: stay alive for longer", "GUN: destroy enemies faster", "SPEED: move, plant and aim faster"
        };

        [Tooltip("In the order of LevelUpgradeGroup.")]
        [SerializeField] private Button[] tabs;
        [SerializeField] private Sprite chosenTab;
        [SerializeField] private Sprite otherTab;
        [SerializeField] private GameObject[] badges;
        [SerializeField] private Text[] badgeTexts;
        [SerializeField] private Text explanationText;
        [SerializeField] private LevelUpgradeCardComponent[] cards;
        [SerializeField] private Button homeButton;
        [SerializeField] private Button playButton;
        [SerializeField] private Text playText;

        private LevelFlowService _flow;
        private LevelShopService _shop;
        private LevelProgressService _progress;
        private LevelUpgradeService _unit;

        public LevelUpgradeGroup Group { get; private set; }

        private void Start()
        {
            _flow = ServiceLocator.Get<LevelFlowService>();
            _shop = ServiceLocator.Get<LevelShopService>();
            _progress = ServiceLocator.Get<LevelProgressService>();
            _unit = ServiceLocator.Get<LevelUpgradeService>();
            for (int i = 0; i < tabs.Length; i++)
            {
                LevelUpgradeGroup group = (LevelUpgradeGroup)i;
                tabs[i].onClick.AddListener(() => Choose(group));
            }

            foreach (LevelUpgradeCardComponent card in cards)
            {
                card.Bind(_shop, Buy);
            }

            homeButton.onClick.AddListener(_flow.GoHome);
            playButton.onClick.AddListener(_flow.PlayUpcoming);
            _flow.StateChanged += state =>
            {
                if (state == LevelState.Upgrades)
                {
                    Show();
                    Appear();
                }
            };
            Show();
        }

        public void Choose(LevelUpgradeGroup group)
        {
            Group = group;
            Show();
            Appear();
        }

        /// <summary>The cards come in one after another.</summary>
        private void Appear()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].Appear(i * CardDelay);
            }
        }

        private void Buy(LevelUpgradeConfig item)
        {
            if (_shop.TryBuy(item))
            {
                Show();
            }
        }

        private void Show()
        {
            foreach (LevelUpgradeGroup group in Enum.GetValues(typeof(LevelUpgradeGroup)))
            {
                int index = (int)group;
                int count = _shop.CountAffordable(group);
                tabs[index].image.sprite = group == Group ? chosenTab : otherTab;
                badges[index].SetActive(count > 0);
                badgeTexts[index].text = count.ToString();
            }

            explanationText.text = Explanations[(int)Group];
            List<LevelUpgradeConfig> items = _shop.Upgrades.Where(item => item.group == Group).ToList();
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].gameObject.SetActive(i < items.Count);
                if (i < items.Count)
                {
                    cards[i].Show(items[i], _progress, _unit);
                }
            }

            playText.text = "PLAY LEVEL " + (_flow.Upcoming + 1);
        }
    }
}
