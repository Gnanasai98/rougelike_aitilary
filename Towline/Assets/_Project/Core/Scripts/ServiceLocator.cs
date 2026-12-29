using System;
using System.Collections.Generic;
using UnityEngine;

namespace Towline.Core
{
    /// <summary>Holds the services created by the scene's bootstrap so features never look each other up directly.</summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> Services = new Dictionary<Type, object>();

        public static void Register<T>(T service) where T : class
        {
            Services[typeof(T)] = service ?? throw new ArgumentNullException(nameof(service));
        }

        public static T Get<T>() where T : class
        {
            if (Services.TryGetValue(typeof(T), out object service))
            {
                return (T)service;
            }

            throw new InvalidOperationException(
                $"{typeof(T).Name} is not registered. Is there a SandboxBootstrapComponent in the scene?");
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            service = Services.TryGetValue(typeof(T), out object found) ? (T)found : null;
            return service != null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            Services.Clear();
        }
    }
}
