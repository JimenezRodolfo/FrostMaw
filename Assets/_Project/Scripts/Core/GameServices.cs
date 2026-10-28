using System;
using System.Collections.Generic;

namespace Abyss.Core
{
    /// <summary>Small session-scoped registry for independently assembled systems.</summary>
    public sealed class GameServices
    {
        private readonly Dictionary<Type, object> services = new Dictionary<Type, object>(16);
        /// <summary>Registers one service contract for this session.</summary>
        public void Register<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            services[typeof(T)] = service;
        }
        /// <summary>Resolves an optional service without throwing.</summary>
        public bool TryGet<T>(out T service) where T : class
        {
            if (services.TryGetValue(typeof(T), out object value)) { service = (T)value; return true; }
            service = null;
            return false;
        }
        /// <summary>Removes a service only if it still belongs to the caller.</summary>
        public void Unregister<T>(T service) where T : class
        {
            if (services.TryGetValue(typeof(T), out object current) && ReferenceEquals(current, service))
                services.Remove(typeof(T));
        }
    }
}
