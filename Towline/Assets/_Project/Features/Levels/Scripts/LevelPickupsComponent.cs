using System;
using System.Collections.Generic;
using Towline.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Towline.Levels
{
    /// <summary>Puts coins and diamonds into the level and hands them in when the player's unit has them.</summary>
    public sealed class LevelPickupsComponent : MonoBehaviour
    {
        private const int MostCoinsPerDrop = 6;
        private const float ScatterDistance = 2.6f;

        [SerializeField] private LevelPickupComponent coin;
        [SerializeField] private LevelPickupComponent diamond;
        [SerializeField] private Transform player;

        private readonly List<LevelPickupComponent> _lying = new List<LevelPickupComponent>();
        private readonly Stack<LevelPickupComponent>[] _spare =
        {
            new Stack<LevelPickupComponent>(), new Stack<LevelPickupComponent>()
        };

        public event Action<LevelCurrency, int> Collected;

        public IReadOnlyList<LevelPickupComponent> Lying => _lying;

        /// <summary>Scatters the money round the nearest place the player can drive to.</summary>
        public void Drop(LevelAreaComponent area, Vector3 from, int coins, int diamonds)
        {
            Vector3 center = area.NearestForPlayer(from);
            int pieces = Mathf.Min(coins, MostCoinsPerDrop);
            for (int i = 0; i < pieces; i++)
            {
                // The rest of the division goes to the first ones, so nothing is lost.
                Place(coin, LevelCurrency.Coin, coins / pieces + (i < coins % pieces ? 1 : 0), from, center, area);
            }

            for (int i = 0; i < diamonds; i++)
            {
                Place(diamond, LevelCurrency.Diamond, 1, from, center, area);
            }
        }

        /// <summary>Brings everything that still lies about to the player.</summary>
        public void PullAll()
        {
            foreach (LevelPickupComponent pickup in _lying)
            {
                pickup.Pull();
            }
        }

        public void Clear()
        {
            foreach (LevelPickupComponent pickup in _lying)
            {
                PutAway(pickup);
            }

            _lying.Clear();
        }

        private void Place(LevelPickupComponent prefab, LevelCurrency currency, int value, Vector3 from, Vector3 center,
            LevelAreaComponent area)
        {
            Stack<LevelPickupComponent> spare = _spare[(int)currency];
            LevelPickupComponent pickup = spare.Count > 0 ? spare.Pop() : Instantiate(prefab, transform);
            Vector2 scatter = Random.insideUnitCircle * ScatterDistance;
            Vector3 to = center + new Vector3(scatter.x, 0f, scatter.y);
            to = ServiceLocator.Get<IGroundService>().OnGround(area.Routes.IsOpen(to) ? to : center);
            _lying.Add(pickup);
            pickup.Begin(currency, value, from, to, player, OnCollected);
        }

        private void OnCollected(LevelPickupComponent pickup)
        {
            _lying.Remove(pickup);
            PutAway(pickup);
            Collected?.Invoke(pickup.Currency, pickup.Value);
        }

        private void PutAway(LevelPickupComponent pickup)
        {
            pickup.gameObject.SetActive(false);
            _spare[(int)pickup.Currency].Push(pickup);
        }
    }
}
