using System;
using Towline.Core;
using UnityEngine;

namespace Towline.Deployment
{
    /// <summary>Passes the deploy input to the service and plays the outrigger animation from its progress.</summary>
    [DefaultExecutionOrder(-30)]
    public sealed class DeploymentComponent : MonoBehaviour
    {
        [SerializeField] private Transform[] legs;
        [Tooltip("Degrees each leg is folded up when towing. Zero is planted.")]
        [SerializeField] private float stowedAngle = 78f;
        [SerializeField] private ParticleSystem plantDust;

        private IPlayerInputService _input;
        private IDeploymentService _deployment;
        private Func<float> _vehicleSpeed;
        private Quaternion[] _planted;

        public void Bind(Func<float> vehicleSpeed)
        {
            _vehicleSpeed = vehicleSpeed;
        }

        private void Start()
        {
            _input = ServiceLocator.Get<IPlayerInputService>();
            _deployment = ServiceLocator.Get<IDeploymentService>();
            _input.DeployPressed += _deployment.Plant;
            _deployment.StateChanged += OnStateChanged;

            _planted = new Quaternion[legs.Length];
            for (int i = 0; i < legs.Length; i++)
            {
                _planted[i] = legs[i].localRotation;
            }
        }

        private void OnDestroy()
        {
            if (_input != null)
            {
                _input.DeployPressed -= _deployment.Plant;
                _deployment.StateChanged -= OnStateChanged;
            }
        }

        private void Update()
        {
            _deployment.ReportInput(_input.Move.magnitude, _input.DeployHeld);
            _deployment.Tick(Time.deltaTime, _vehicleSpeed());

            // Accelerates into the ground so the legs land with weight.
            float eased = _deployment.Progress * _deployment.Progress;
            Quaternion fold = Quaternion.Euler(-stowedAngle * (1f - eased), 0f, 0f);
            for (int i = 0; i < legs.Length; i++)
            {
                legs[i].localRotation = _planted[i] * fold;
            }
        }

        private void OnStateChanged(DeploymentState state)
        {
            if (state == DeploymentState.Deployed)
            {
                plantDust.Play();
            }
        }
    }
}
