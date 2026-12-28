using System.Collections.Generic;

namespace Towline.Combat
{
    public interface ITargetRegistryService
    {
        IReadOnlyList<ITarget> Targets { get; }

        void Add(ITarget target);
        void Remove(ITarget target);
    }
}
