using System.Linq;
using Towline.Combat;
using Towline.Core;
using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Lifts its boom for enemy vehicles and closes behind them.</summary>
    public sealed class LevelGateComponent : MonoBehaviour
    {
        private const float OpenDistance = 15f;
        private const float DegreesPerSecond = 110f;

        [SerializeField] private Transform arm;
        [SerializeField] private float openDegrees = 72f;

        private ITargetRegistryService _targets;
        private float _angle;

        private void Start()
        {
            _targets = ServiceLocator.Get<ITargetRegistryService>();
        }

        private void Update()
        {
            bool wanted = _targets.Targets.Any(target => target.Kind == TargetKind.Ground && target.IsAlive
                && (target.Position - transform.position).WithoutHeight().sqrMagnitude < OpenDistance * OpenDistance);
            _angle = Mathf.MoveTowards(_angle, wanted ? openDegrees : 0f, DegreesPerSecond * Time.deltaTime);
            arm.localRotation = Quaternion.Euler(0f, 0f, _angle);
        }
    }
}
