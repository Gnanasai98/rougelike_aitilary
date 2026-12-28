using System;

namespace Towline.Levels
{
    /// <summary>The coins and diamonds the player owns. They are kept after a loss and between sessions.</summary>
    public sealed class LevelWalletService
    {
        private const string Key = "levels.wallet.";

        private readonly Func<string, int> _load;
        private readonly Action<string, int> _save;
        private readonly int[] _earned = new int[2];

        public LevelWalletService(Func<string, int> load, Action<string, int> save)
        {
            _load = load;
            _save = save;
        }

        public event Action Changed;

        public int Amount(LevelCurrency currency)
        {
            return _load(Key + (int)currency);
        }

        /// <summary>How much was picked up since the level began.</summary>
        public int EarnedInLevel(LevelCurrency currency)
        {
            return _earned[(int)currency];
        }

        public void BeginLevel()
        {
            Array.Clear(_earned, 0, _earned.Length);
        }

        public void Earn(LevelCurrency currency, int amount)
        {
            if (amount > 0)
            {
                _earned[(int)currency] += amount;
                Set(currency, Amount(currency) + amount);
            }
        }

        public bool TrySpend(LevelCurrency currency, int amount)
        {
            if (amount > Amount(currency))
            {
                return false;
            }

            Set(currency, Amount(currency) - amount);
            return true;
        }

        private void Set(LevelCurrency currency, int amount)
        {
            _save(Key + (int)currency, amount);
            Changed?.Invoke();
        }
    }
}
