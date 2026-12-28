using UnityEngine;

namespace Towline.Sandbox
{
    /// <summary>Knows the way to the player from anywhere on the map.</summary>
    public interface IRouteService
    {
        /// <summary>Moves the place every route leads to.</summary>
        void SetGoal(Vector3 position);

        /// <summary>Whether a tank could stand here, going by what never moves.</summary>
        bool IsOpen(Vector3 position);

        /// <summary>Whether a tank standing here could drive all the way to the goal.</summary>
        bool CanReachGoal(Vector3 position);

        /// <summary>The closest place to this one that has a way to the goal.</summary>
        Vector3 NearestReachable(Vector3 position);

        /// <summary>Which way to drive from here. Zero once at the goal.</summary>
        Vector3 DirectionFrom(Vector3 position);
    }
}
