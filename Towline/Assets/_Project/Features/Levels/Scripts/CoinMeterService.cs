using System;

namespace Towline.Levels
{
    /// <summary>
    /// Fills up with every coin picked up in a level. A full meter repairs a part of the armour and starts again. It
    /// waits while there is nothing worth repairing.
    /// </summary>
    public sealed class CoinMeterService
    {
        /// <summary>Share of the whole armour that a full meter gives back.</summary>
        public const float RepairShare = 0.15f;

        private const float WorthRepairing = 0.92f;

        private int _coins;
        private int _size = 1;

        /// <summary>Raised when a full meter is used.</summary>
        public event Action Used;

        public float Fraction => Math.Min(1f, (float)_coins / _size);
        public bool IsFull => _coins >= _size;

        /// <param name="size">How many coins fill it.</param>
        public void Begin(int size)
        {
            _size = Math.Max(1, size);
            _coins = 0;
        }

        public void Add(int coins)
        {
            _coins = Math.Min(_coins + coins, _size * 2 - 1);
        }

        /// <summary>Empties a full meter if the armour needs it, and keeps the coins beyond its size.</summary>
        /// <param name="armour">What is left of the armour, from 0 to 1.</param>
        public bool TryUse(float armour)
        {
            if (!IsFull || armour <= 0f || armour > WorthRepairing)
            {
                return false;
            }

            _coins -= _size;
            Used?.Invoke();
            return true;
        }
    }
}
