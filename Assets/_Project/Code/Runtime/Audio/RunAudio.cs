using Game.Core;

namespace Game.Runtime
{
    /// <summary>Turns one run's events into sounds and music (TECHNICAL_DESIGN.md, Section 12). Created by <see cref="StageRoot"/>.</summary>
    public sealed class RunAudio
    {
        private readonly AudioService m_Audio;
        private readonly SoundCatalog m_Sounds;
        private readonly RunSession m_Run;
        private readonly PauseController m_Pause;
        private readonly LowHealthCue m_LowHealth = new LowHealthCue();
        private bool m_CardsAreOpen;

        public RunAudio(AudioService audio, RunSession run, LevelUpFlow levelUp, PauseController pause)
        {
            m_Audio = audio;
            m_Sounds = audio.Sounds;
            m_Run = run;
            m_Pause = pause;

            run.PlayerHealth.Damaged += _ => audio.Play(m_Sounds.PlayerHurt);
            run.PlayerHealth.HealthChanged += (current, maximum) =>
            {
                if (m_LowHealth.Update(current, maximum))
                    audio.Play(m_Sounds.LowHealth);
            };
            run.Events.HealthCollected += () => audio.Play(m_Sounds.HealthPickup);
            run.Events.EnemyKilled += (enemy, _) => audio.Play(enemy.Role == EnemyRole.Ordinary ? m_Sounds.EnemyDeath : m_Sounds.BossDeath);
            if (run.Effects != null)
                run.Effects.Exploded += () => audio.Play(m_Sounds.Explosion);
            if (run.Spawner != null)
                run.Spawner.BossSpawned += OnBossSpawned;

            foreach (SkillInstance skill in run.Skills.Instances)
                Listen(skill);
            run.Skills.Added += Listen;
            run.Skills.Replaced += (_, evolved) => Listen(evolved);

            levelUp.ChoicesChanged += OnChoicesChanged;
            levelUp.Closed += () => m_CardsAreOpen = false;
            levelUp.Chosen += choice => audio.Play(choice.Kind == LevelUpChoiceKind.Evolve ? m_Sounds.Evolution : m_Sounds.CardChosen);

            pause.PausedChanged += audio.HoldEffects;
            pause.Changed += () => audio.IsMusicDucked = pause.Has(PauseReason.PauseMenu);
            run.Controller.Ended += OnEnded;
            audio.PlayMusic(m_Sounds.FightMusic);
        }

        public void Tick()
        {
            // The calm before the stage boss is silent; its music starts with it.
            if (m_Run.Spawner != null && m_Run.Spawner.IsStageBossWaiting)
                m_Audio.PlayMusic(null);
        }

        /// <summary>The scene is closing: nothing may stay held or quiet, and the last sound must not run into the menu's music.</summary>
        public void End()
        {
            m_Pause.PausedChanged -= m_Audio.HoldEffects;
            m_Audio.StopEffects();
            m_Audio.IsMusicDucked = false;
        }

        private void Listen(SkillInstance skill)
        {
            SoundDefinition sound = skill.Definition.Sound;
            if (sound != null)
                skill.Activated += (direction, reach, angle, seconds) => m_Audio.Play(sound);
        }

        private void OnBossSpawned(Enemy boss)
        {
            m_Audio.Play(m_Sounds.BossArrival);
            if (boss.Definition.Role == EnemyRole.StageBoss)
                m_Audio.PlayMusic(m_Sounds.BossMusic);
        }

        // Once for several levels in a row, and not for a reroll.
        private void OnChoicesChanged()
        {
            if (!m_CardsAreOpen)
                m_Audio.Play(m_Sounds.LevelUp);
            m_CardsAreOpen = true;
        }

        private void OnEnded(RunOutcome outcome)
        {
            m_Audio.HoldEffects(false); // the boss's last cry goes on behind the Results screen
            m_Audio.PlayMusic(null);
            m_Audio.Play(outcome == RunOutcome.Victory ? m_Sounds.Victory : m_Sounds.Defeat);
        }
    }
}
