using System;
using System.Collections.Generic;
using System.Linq;

namespace Towline.Levels
{
    /// <summary>Sells the upgrades: what the next step costs, and whether the player can pay for it.</summary>
    public sealed class LevelShopService
    {
        private const int CoinStep = 5;

        private readonly LevelUpgradeConfig[] _upgrades;
        private readonly LevelProgressService _progress;
        private readonly LevelWalletService _wallet;

        public LevelShopService(LevelUpgradeConfig[] upgrades, LevelProgressService progress, LevelWalletService wallet)
        {
            _upgrades = upgrades;
            _progress = progress;
            _wallet = wallet;
        }

        public IReadOnlyList<LevelUpgradeConfig> Upgrades => _upgrades;
        /// <summary>All steps bought so far, of every upgrade together.</summary>
        public int StepsOwned => _upgrades.Sum(item => _progress.StepsOf(item.upgrade));

        public bool IsComplete(LevelUpgradeConfig item)
        {
            return _progress.StepsOf(item.upgrade) >= item.maximumSteps;
        }

        public int PriceOf(LevelUpgradeConfig item)
        {
            double exact = item.firstPrice * Math.Pow(item.priceGrowth, _progress.StepsOf(item.upgrade));
            int step = item.currency == LevelCurrency.Coin ? CoinStep : 1;
            return (int)Math.Round(exact / step) * step;
        }

        public bool CanBuy(LevelUpgradeConfig item)
        {
            return !IsComplete(item) && _wallet.Amount(item.currency) >= PriceOf(item);
        }

        public int CountAffordable(LevelUpgradeGroup? group = null)
        {
            return _upgrades.Count(item => (group == null || item.group == group) && CanBuy(item));
        }

        public bool TryBuy(LevelUpgradeConfig item)
        {
            if (IsComplete(item) || !_wallet.TrySpend(item.currency, PriceOf(item)))
            {
                return false;
            }

            _progress.AddStep(item.upgrade);
            return true;
        }
    }
}
