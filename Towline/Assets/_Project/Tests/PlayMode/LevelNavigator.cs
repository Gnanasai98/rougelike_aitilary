using Towline.Levels;
using Towline.Sandbox;
using UnityEngine;

namespace Towline.Tests
{
    /// <summary>Knows the player's way through a level, round its corners and over its bridges.</summary>
    internal sealed class LevelNavigator
    {
        private const float Margin = 1.4f;

        private readonly RouteService _routes;

        public LevelNavigator(LevelAreaComponent area)
        {
            _routes = new RouteService(area.HalfSize,
                position => !area.Routes.IsOpen(position) || !area.Contains(position, Margin));
        }

        public Vector3 Way(Vector3 from, Vector3 to)
        {
            _routes.SetGoal(to);
            return _routes.DirectionFrom(from);
        }

        public bool CanReach(Vector3 from, Vector3 to)
        {
            _routes.SetGoal(to);
            return _routes.CanReachGoal(_routes.NearestReachable(from)) && _routes.IsOpen(to)
                && (_routes.NearestReachable(from) - from).magnitude < 4f;
        }
    }
}
