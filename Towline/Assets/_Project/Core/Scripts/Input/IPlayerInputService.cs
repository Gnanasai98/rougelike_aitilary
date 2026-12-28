using System;
using UnityEngine;

namespace Towline.Core
{
    public interface IPlayerInputService
    {
        /// <summary>Raised when the deploy key or button goes down.</summary>
        event Action DeployPressed;

        Vector2 Move { get; }
        Vector2 AimStick { get; }
        Vector2 CursorPosition { get; }
        bool UsesCursorAim { get; }
        bool FireAntiAir { get; }
        bool DeployHeld { get; }

        /// <summary>Off while a menu is open: driving, firing and deploying all read as let go.</summary>
        bool Enabled { get; set; }

        void SetDesktop(Vector2 move, Vector2 cursor, bool cursorActive, bool fireAntiAir);
        void SetTouchMove(Vector2 move);
        void SetTouchAim(Vector2 aim, bool held);
        void SetDeployHeld(bool held);
    }
}
