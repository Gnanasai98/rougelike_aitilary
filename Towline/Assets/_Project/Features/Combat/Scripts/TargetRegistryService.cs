using System.Collections.Generic;

namespace Towline.Combat
{
    public sealed class TargetRegistryService : ITargetRegistryService
    {
        private readonly List<ITarget> _targets = new List<ITarget>();

        public IReadOnlyList<ITarget> Targets => _targets;

        public void Add(ITarget target)
        {
            if (!_targets.Contains(target))
            {
                _targets.Add(target);
            }
        }

        public void Remove(ITarget target)
        {
            _targets.Remove(target);
        }
    }
}
