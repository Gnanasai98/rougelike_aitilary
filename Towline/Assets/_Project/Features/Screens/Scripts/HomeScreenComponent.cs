using Towline.Core;
using Towline.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Screens
{
    public sealed class HomeScreenComponent : MonoBehaviour
    {
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Text bestText;
        [SerializeField] private SettingsScreenComponent settings;

        private GameFlowService _flow;

        private void Start()
        {
            _flow = ServiceLocator.Get<GameFlowService>();
            _flow.StateChanged += OnStateChanged;
            playButton.onClick.AddListener(_flow.Play);
            settingsButton.onClick.AddListener(settings.Open);
            OnStateChanged(_flow.State);
        }

        private void Update()
        {
            playButton.transform.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(Time.unscaledTime * 3.2f));
        }

        private void OnStateChanged(GameState state)
        {
            bestText.text = _flow.BestScore > 0 ? $"BEST  {_flow.BestScore:N0}" : "NO SCORE YET";
        }
    }
}
