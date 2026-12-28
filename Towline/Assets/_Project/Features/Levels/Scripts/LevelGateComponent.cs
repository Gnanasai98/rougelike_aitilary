using UnityEngine;

namespace Towline.Levels
{
    /// <summary>Where ground enemies drive in. It points into the level.</summary>
    public sealed class LevelGateComponent : MonoBehaviour
    {
        [SerializeField] private LevelSide side;

        public LevelSide Side => side;

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, 2f);
            Gizmos.DrawRay(transform.position, transform.forward * 6f);
        }
    }
}
