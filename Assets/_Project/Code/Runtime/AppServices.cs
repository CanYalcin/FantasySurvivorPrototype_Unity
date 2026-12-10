using System;
using Game.Core;

namespace Game.Runtime
{
    /// <summary>
    /// The application-lifetime context, created by <see cref="AppRoot"/> and exposed through <see cref="App.Services"/>.
    /// </summary>
    /// <remarks>
    /// Only composition roots (AppRoot, MenuRoot, StageRoot) read from this context; every other class
    /// receives its dependencies explicitly. Application services are added here as they are implemented,
    /// in the order defined in TECHNICAL_DESIGN.md, Section 4.
    /// </remarks>
    public sealed class AppServices
    {
        public AppServices(ContentCatalog contentCatalog, LocalizationService localization)
        {
            if (contentCatalog == null)
                throw new ArgumentNullException(nameof(contentCatalog));

            ContentCatalog = contentCatalog;
            Localization = localization ?? throw new ArgumentNullException(nameof(localization));
        }

        /// <summary>Player-facing text by key; roots pass it to screens (TECHNICAL_DESIGN.md, Section 12).</summary>
        public LocalizationService Localization { get; }

        /// <summary>
        /// Authored, read-only game content. This is an asset reference, not a service:
        /// it has no behaviour or runtime state and is never modified.
        /// </summary>
        public ContentCatalog ContentCatalog { get; }
    }
}
