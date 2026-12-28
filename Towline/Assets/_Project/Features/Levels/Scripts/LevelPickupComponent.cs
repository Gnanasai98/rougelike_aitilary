using System;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>
    /// A coin or a diamond on the ground. It hops out of the wreck, turns on the spot, and flies to the player's unit once
    /// that comes near.
    /// </summary>
    public sealed class LevelPickupComponent : MonoBehaviour
    {
        private const float HopSeconds = 0.55f;
        private const float HopHeight = 4f;
        private const float HoverHeight = 1.1f;
        private const float DegreesPerSecond = 160f;
        private const float StartSpeed = 6f;
        private const float SpeedGain = 60f;
        private const float ReachDistance = 1.4f;

        [SerializeField] private Transform model;
        [Tooltip("How close the unit has to come.")]
        [SerializeField] private float pullDistance = 7f;

        private Transform _player;
        private Action<LevelPickupComponent> _onCollected;
        private Vector3 _from;
        private Vector3 _to;
        private float _hop;
        private float _speed;
        private bool _isPulled;

        public LevelCurrency Currency { get; private set; }
        public int Value { get; private set; }

        public void Begin(LevelCurrency currency, int value, Vector3 from, Vector3 to, Transform player,
            Action<LevelPickupComponent> onCollected)
        {
            Currency = currency;
            Value = value;
            _from = from;
            _to = to + Vector3.up * HoverHeight;
            _player = player;
            _onCollected = onCollected;
            _hop = 0f;
            _speed = StartSpeed;
            _isPulled = false;
            transform.position = from;
            gameObject.SetActive(true);
        }

        /// <summary>Comes to the player from wherever it is.</summary>
        public void Pull()
        {
            _isPulled = true;
        }

        private void Update()
        {
            model.Rotate(0f, DegreesPerSecond * Time.deltaTime, 0f, Space.World);
            if (_hop < 1f)
            {
                _hop = Mathf.Min(1f, _hop + Time.deltaTime / HopSeconds);
                transform.position = Vector3.Lerp(_from, _to, _hop) + Vector3.up * (4f * HopHeight * _hop * (1f - _hop));
                return;
            }

            Vector3 target = _player.position + Vector3.up * HoverHeight;
            Vector3 offset = target - transform.position;
            _isPulled |= offset.sqrMagnitude < pullDistance * pullDistance;
            if (!_isPulled)
            {
                return;
            }

            _speed += SpeedGain * Time.deltaTime;
            transform.position = Vector3.MoveTowards(transform.position, target, _speed * Time.deltaTime);
            if ((target - transform.position).sqrMagnitude < ReachDistance * ReachDistance)
            {
                gameObject.SetActive(false);
                _onCollected(this);
            }
        }
    }
}
