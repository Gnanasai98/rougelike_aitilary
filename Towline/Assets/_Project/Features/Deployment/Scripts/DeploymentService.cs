using System;
using UnityEngine;

namespace Towline.Deployment
{
    /// <summary>Towing → Deploying → Deployed → Undeploying → Towing. Movement is locked in every state but Towing.</summary>
    public sealed class DeploymentService : IDeploymentService
    {
        private const float InputLetGo = 0.3f;

        private readonly DeploymentConfig _config;
        private bool _moveInputLetGo;
        private bool _isIdle;
        private float _idleSeconds;

        public DeploymentService(DeploymentConfig config)
        {
            _config = config;
        }

        public event Action<DeploymentState> StateChanged;

        public DeployMode Mode { get; set; }
        public DeploymentState State { get; private set; } = DeploymentState.Towing;
        public float Progress { get; private set; }
        public bool LocksMovement => State != DeploymentState.Towing;

        private DeploymentState LiftedState => Progress > 0f ? DeploymentState.Undeploying : DeploymentState.Towing;
        private bool IsPlanting => State == DeploymentState.Deployed || State == DeploymentState.Deploying;

        /// <summary>Plants at once, braking first if needed. Hold mode only listens to the held key instead.</summary>
        public void Plant()
        {
            if (Mode == DeployMode.Automatic && !IsPlanting)
            {
                _moveInputLetGo = false;
                SetState(DeploymentState.Deploying);
            }
        }

        /// <summary>
        /// In automatic mode a full push packs up. Input still held from before planting does not count until it is
        /// let go once, otherwise planting while driving would cancel itself.
        /// </summary>
        public void ReportInput(float moveAmount, bool deployHeld)
        {
            _moveInputLetGo |= moveAmount < InputLetGo;
            _isIdle = moveAmount < InputLetGo;
            if (Mode == DeployMode.Hold)
            {
                if (deployHeld != IsPlanting)
                {
                    SetState(deployHeld ? DeploymentState.Deploying : LiftedState);
                }
            }
            else if (IsPlanting && _moveInputLetGo && moveAmount >= _config.moveInputToRelease)
            {
                SetState(DeploymentState.Undeploying);
            }
        }

        public void Tick(float deltaTime, float vehicleSpeed)
        {
            PlantWhenIdle(deltaTime, vehicleSpeed);
            if (State == DeploymentState.Deploying && vehicleSpeed <= _config.maxSpeedToPlant)
            {
                Progress = Mathf.MoveTowards(Progress, 1f, deltaTime / Mathf.Max(0.01f, _config.deploySeconds));
                if (Progress >= 1f)
                {
                    SetState(DeploymentState.Deployed);
                }
            }
            else if (State == DeploymentState.Undeploying)
            {
                Progress = Mathf.MoveTowards(Progress, 0f, deltaTime / Mathf.Max(0.01f, _config.undeploySeconds));
                if (Progress <= 0f)
                {
                    SetState(DeploymentState.Towing);
                }
            }
        }

        public void Reset()
        {
            Progress = 0f;
            _idleSeconds = 0f;
            SetState(DeploymentState.Towing);
        }

        private void PlantWhenIdle(float deltaTime, float vehicleSpeed)
        {
            bool waiting = Mode == DeployMode.Automatic && State == DeploymentState.Towing
                && _isIdle && vehicleSpeed <= _config.maxSpeedToPlant;
            _idleSeconds = waiting ? _idleSeconds + deltaTime : 0f;
            if (_idleSeconds >= _config.idleSecondsToPlant)
            {
                Plant();
            }
        }

        private void SetState(DeploymentState state)
        {
            if (State == state)
            {
                return;
            }

            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
