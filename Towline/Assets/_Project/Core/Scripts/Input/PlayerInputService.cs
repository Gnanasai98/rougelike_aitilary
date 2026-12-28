using System;
using UnityEngine;

namespace Towline.Core
{
    /// <summary>Merges keyboard/mouse and on-screen controls into one set of player intentions.</summary>
    public sealed class PlayerInputService : IPlayerInputService
    {
        private Vector2 _desktopMove;
        private Vector2 _touchMove;
        private bool _desktopFireAntiAir;
        private bool _cursorActive;
        private bool _touchAimHeld;
        private bool _deployHeld;

        public event Action DeployPressed;

        public bool Enabled { get; set; } = true;

        public Vector2 Move => Enabled
            ? Vector2.ClampMagnitude(_touchMove.sqrMagnitude > 0f ? _touchMove : _desktopMove, 1f)
            : Vector2.zero;
        public Vector2 AimStick { get; private set; }
        public Vector2 CursorPosition { get; private set; }
        public bool UsesCursorAim => Enabled && _cursorActive && !_touchAimHeld;
        public bool FireAntiAir => Enabled && (_touchAimHeld || _desktopFireAntiAir);
        public bool DeployHeld => Enabled && _deployHeld;

        public void SetDesktop(Vector2 move, Vector2 cursor, bool cursorActive, bool fireAntiAir)
        {
            _desktopMove = move;
            CursorPosition = cursor;
            _cursorActive = cursorActive;
            _desktopFireAntiAir = fireAntiAir;
        }

        public void SetTouchMove(Vector2 move)
        {
            _touchMove = move;
        }

        public void SetTouchAim(Vector2 aim, bool held)
        {
            AimStick = held ? aim : Vector2.zero;
            _touchAimHeld = held;
        }

        public void SetDeployHeld(bool held)
        {
            bool pressed = held && !_deployHeld;
            _deployHeld = held;
            if (pressed && Enabled)
            {
                DeployPressed?.Invoke();
            }
        }
    }
}
