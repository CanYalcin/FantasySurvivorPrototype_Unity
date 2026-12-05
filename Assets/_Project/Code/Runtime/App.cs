using System;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The single global access point to the application context (TECHNICAL_DESIGN.md, Section 4).
    /// </summary>
    /// <remarks>
    /// Only composition roots use <see cref="Services"/>. Do not add other static state, per-service
    /// singletons or registries here.
    /// </remarks>
    public static class App
    {
        private static AppServices s_Services;

        /// <summary>True once AppRoot has created the application context.</summary>
        public static bool IsInitialized => s_Services != null;

        /// <summary>
        /// The application context. Throws if accessed before AppRoot has initialized the application,
        /// so a failed bootstrap cannot go unnoticed.
        /// </summary>
        public static AppServices Services
        {
            get
            {
                if (s_Services == null)
                {
                    throw new InvalidOperationException(
                        "App.Services was accessed before AppRoot initialized the application. " +
                        "Check the Console for an earlier AppRoot error (missing Resources/AppRoot prefab " +
                        "or unassigned ContentCatalog reference).");
                }

                return s_Services;
            }
        }

        /// <summary>Called once by AppRoot. A second call is a programming error.</summary>
        internal static void Initialize(AppServices services)
        {
            if (services == null)
                throw new ArgumentNullException(nameof(services));

            if (s_Services != null)
                throw new InvalidOperationException("App is already initialized. Only one AppRoot may initialize the application.");

            s_Services = services;
        }

        /// <summary>
        /// Called by the owning AppRoot when it is destroyed, so the context never outlives its owner.
        /// Ignored unless <paramref name="services"/> is the current context.
        /// </summary>
        internal static void Shutdown(AppServices services)
        {
            if (services != null && ReferenceEquals(s_Services, services))
                s_Services = null;
        }

        // Explicit reset so no state survives between Play sessions if domain reload is disabled later.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_Services = null;
        }
    }
}
