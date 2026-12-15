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
        public AppServices(ContentCatalog contentCatalog, LocalizationService localization, SettingsService settings, ProgressionService progression,
            AudioService audio, SceneFlow sceneFlow)
        {
            if (contentCatalog == null)
                throw new ArgumentNullException(nameof(contentCatalog));

            ContentCatalog = contentCatalog;
            Localization = localization ?? throw new ArgumentNullException(nameof(localization));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Audio = audio ?? throw new ArgumentNullException(nameof(audio));
            Progression = progression ?? throw new ArgumentNullException(nameof(progression));
            SceneFlow = sceneFlow ?? throw new ArgumentNullException(nameof(sceneFlow));
        }

        /// <summary>Sounds and music (TECHNICAL_DESIGN.md, Section 12).</summary>
        public AudioService Audio { get; }

        /// <summary>The player's language and volumes (TECHNICAL_DESIGN.md, Section 12).</summary>
        public SettingsService Settings { get; }

        /// <summary>The wallet and the best results (TECHNICAL_DESIGN.md, Section 10).</summary>
        public ProgressionService Progression { get; }

        /// <summary>Scene changes and the selected stage (TECHNICAL_DESIGN.md, Section 6).</summary>
        public SceneFlow SceneFlow { get; }

        /// <summary>Player-facing text by key; roots pass it to screens (TECHNICAL_DESIGN.md, Section 12).</summary>
        public LocalizationService Localization { get; }

        /// <summary>
        /// Authored, read-only game content. This is an asset reference, not a service:
        /// it has no behaviour or runtime state and is never modified.
        /// </summary>
        public ContentCatalog ContentCatalog { get; }
    }
}
