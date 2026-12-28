using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    /// <summary>Shows the player's coins and diamonds. A number jumps when it changes and counts to its new value.</summary>
    public sealed class LevelWalletComponent : MonoBehaviour
    {
        private const float CountSeconds = 0.5f;
        private const float JumpScale = 0.35f;

        [Tooltip("Coins, then diamonds.")]
        [SerializeField] private Text[] amounts;

        private readonly float[] _shown = new float[2];
        private readonly float[] _jump = new float[2];
        private LevelWalletService _wallet;

        private void Start()
        {
            _wallet = ServiceLocator.Get<LevelWalletService>();
            for (int i = 0; i < amounts.Length; i++)
            {
                _shown[i] = _wallet.Amount((LevelCurrency)i);
            }
        }

        private void Update()
        {
            for (int i = 0; i < amounts.Length; i++)
            {
                float amount = _wallet.Amount((LevelCurrency)i);
                if (!Mathf.Approximately(_shown[i], amount))
                {
                    float speed = Mathf.Max(8f, Mathf.Abs(amount - _shown[i])) / CountSeconds;
                    _shown[i] = Mathf.MoveTowards(_shown[i], amount, speed * Time.unscaledDeltaTime);
                    _jump[i] = 1f;
                }

                _jump[i] = Mathf.MoveTowards(_jump[i], 0f, Time.unscaledDeltaTime * 4f);
                amounts[i].text = Mathf.RoundToInt(_shown[i]).ToString();
                amounts[i].transform.localScale = Vector3.one * (1f + JumpScale * _jump[i]);
            }
        }
    }
}
