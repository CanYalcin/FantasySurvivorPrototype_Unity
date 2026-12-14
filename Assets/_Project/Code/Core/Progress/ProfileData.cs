using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// What the game keeps between runs: the wallet and the best result of each stage (TECHNICAL_DESIGN.md, Section 10).
    /// </summary>
    /// <remarks>Public fields because <see cref="JsonUtility"/> writes them. Only ProgressionService changes a profile.</remarks>
    [Serializable]
    public sealed class ProfileData
    {
        public const int k_CurrentVersion = 1;

        // No initializer: text that is not a profile, such as "{}", reads as version 0 and is rejected.
        public int Version;
        public int Gold;
        public List<StageResult> Stages = new List<StageResult>();

        public static ProfileData Fresh(int gold) => new ProfileData { Version = k_CurrentVersion, Gold = gold };

        /// <summary>Reads and repairs a saved profile. Returns null when the text is not a usable profile.</summary>
        public static ProfileData Parse(string json)
        {
            ProfileData profile;
            try
            {
                profile = JsonUtility.FromJson<ProfileData>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }

            if (profile == null || profile.Version <= 0)
                return null;

            profile.Version = k_CurrentVersion; // what this build does not know is already gone
            profile.Gold = Math.Max(0, profile.Gold);
            var seen = new HashSet<string>();
            profile.Stages.RemoveAll(stage => string.IsNullOrEmpty(stage.StageId) || !seen.Add(stage.StageId));
            return profile;
        }

        public string ToJson() => JsonUtility.ToJson(this, true);

        /// <summary>The stage's best result; null before its first run.</summary>
        public StageResult ResultFor(string stageId) => Stages.Find(stage => stage.StageId == stageId);

        /// <summary>Takes a finished run in; see <see cref="StageResult.Record"/>.</summary>
        public bool Record(string stageId, bool won, int seconds)
        {
            StageResult result = ResultFor(stageId);
            if (result == null)
            {
                result = new StageResult { StageId = stageId };
                Stages.Add(result);
            }

            return result.Record(won, seconds);
        }
    }
}
