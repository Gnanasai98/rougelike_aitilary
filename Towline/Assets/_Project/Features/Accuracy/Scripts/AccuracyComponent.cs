using System;
using Towline.Core;
using UnityEngine;

namespace Towline.Accuracy
{
    /// <summary>Feeds the unit's movement and deployment into the accuracy rules each frame.</summary>
    [DefaultExecutionOrder(-20)]
    public sealed class AccuracyComponent : MonoBehaviour
    {
        private IAccuracyService _accuracy;
        private Func<bool> _isMoving;
        private Func<bool> _isDeployed;

        public void Bind(Func<bool> isMoving, Func<bool> isDeployed)
        {
            _isMoving = isMoving;
            _isDeployed = isDeployed;
        }

        private void Start()
        {
            _accuracy = ServiceLocator.Get<IAccuracyService>();
        }

        private void Update()
        {
            _accuracy.Tick(Time.deltaTime, _isMoving(), _isDeployed());
        }
    }
}
