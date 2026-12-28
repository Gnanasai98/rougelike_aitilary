using System;
using UnityEngine;

namespace Towline.Combat
{
    public struct AimRequest
    {
        public Vector3 WeaponPosition;
        /// <summary>Where the barrel goes when there is nothing to shoot at. For the artillery, the player's aim.</summary>
        public Vector3 Direction;
        /// <summary>The camera. Only needed when the player gives the direction.</summary>
        public Vector3 ViewPosition;
        public TargetKind Preferred;
        public float ProjectileSpeed;
        public float Range;
        /// <summary>Optional. Only targets at positions it accepts are chosen.</summary>
        public Predicate<Vector3> CanSee;
    }
}
