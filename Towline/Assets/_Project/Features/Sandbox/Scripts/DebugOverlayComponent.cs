using Towline.Accuracy;
using Towline.Core;
using Towline.Deployment;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Sandbox
{
    /// <summary>Always-visible readout of the stance, accuracy percentage and deploy button state.</summary>
    public sealed class DebugOverlayComponent : MonoBehaviour
    {
        [SerializeField] private Text stanceText;
        [SerializeField] private Text accuracyText;
        [SerializeField] private Image accuracyFill;
        [SerializeField] private Text deployLabel;

        private IAccuracyService _accuracy;
        private IDeploymentService _deployment;

        private void Start()
        {
            _accuracy = ServiceLocator.Get<IAccuracyService>();
            _deployment = ServiceLocator.Get<IDeploymentService>();
        }

        private void Update()
        {
            Color color = ColorFor(_accuracy.Stance);
            stanceText.text = _accuracy.Stance.ToString().ToUpperInvariant();
            stanceText.color = color;
            accuracyText.text = Mathf.RoundToInt(_accuracy.Accuracy * 100f) + "%";
            accuracyFill.rectTransform.anchorMax = new Vector2(_accuracy.Accuracy, 1f);
            accuracyFill.color = color;
            deployLabel.text = LabelFor(_deployment.State);
        }

        private static string LabelFor(DeploymentState state)
        {
            switch (state)
            {
                case DeploymentState.Towing: return "DEPLOY";
                case DeploymentState.Deploying: return "PLANTING";
                case DeploymentState.Deployed: return "PLANTED";
                default: return "LIFTING";
            }
        }

        private static Color ColorFor(CombatStance stance)
        {
            switch (stance)
            {
                case CombatStance.Moving: return Palette.Danger;
                case CombatStance.Idle: return Palette.Accent;
                default: return Palette.Good;
            }
        }
    }
}
