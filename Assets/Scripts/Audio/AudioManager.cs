using UnityEngine;
using TypeStrike.Core;
using TypeStrike.Enemies;
using TypeStrike.Input;
using TypeStrike.Player;
using TypeStrike.Waves;

namespace TypeStrike.Audio
{
    /// <summary>
    /// Sound cue identifiers across the entire game audio system.
    /// </summary>
    public enum SoundCue
    {
        None,
        LetterCorrect,
        LetterTypo,
        ShipExplosion,
        ShieldDeflect,
        AllyDestroyedAlert,
        PodDockedChime,
        WaveClearFanfare,
        BossPhaseTransition,
        VictoryFanfare,
        GameOverDrone,
        ChargeFullHum
    }

    /// <summary>
    /// Pure C# sound cue mapping logic.
    /// Contains zero UnityEngine dependencies for 100% unit testability in EditMode.
    /// </summary>
    public static class AudioFeedbackMap
    {
        public static SoundCue GetLetterCue(bool correct) =>
            correct ? SoundCue.LetterCorrect : SoundCue.LetterTypo;

        public static SoundCue GetChargeCue(int currentCharge) =>
            currentCharge >= ChargeLogic.MaxCharge ? SoundCue.ChargeFullHum : SoundCue.None;

        public static SoundCue GetBossPhaseCue(int phase) =>
            phase == (int)BossPhase.Defeated ? SoundCue.VictoryFanfare : SoundCue.BossPhaseTransition;
    }

    /// <summary>
    /// Central Audio Manager.
    /// Subscribes to gameplay events per AGENTS.md Observer architecture.
    /// Procedurally synthesizes sound effects and atmospheric ambient music if clips are not assigned in Inspector,
    /// ensuring punchy tactile arcade feedback out of the box with zero external audio assets.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource musicSource;

        [Header("SFX Audio Clips")]
        [SerializeField] private AudioClip letterCorrectClip;
        [SerializeField] private AudioClip letterTypoClip;
        [SerializeField] private AudioClip shipExplosionClip;
        [SerializeField] private AudioClip shieldDeflectClip;
        [SerializeField] private AudioClip allyDestroyedClip;
        [SerializeField] private AudioClip podDockedClip;
        [SerializeField] private AudioClip waveClearClip;
        [SerializeField] private AudioClip bossPhaseClip;
        [SerializeField] private AudioClip victoryClip;
        [SerializeField] private AudioClip gameOverClip;
        [SerializeField] private AudioClip chargeFullClip;

        private const int SampleRate = 44100;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            SetupAudioSources();
            EnsureProceduralAudioClips();
            StartAmbientMusic();
        }

        private void SetupAudioSources()
        {
            if (sfxSource == null)
            {
                sfxSource = gameObject.GetComponent<AudioSource>();
                if (sfxSource == null)
                {
                    sfxSource = gameObject.AddComponent<AudioSource>();
                }
                sfxSource.playOnAwake = false;
                sfxSource.volume = 0.75f;
            }

            if (musicSource == null)
            {
                // Create a secondary AudioSource on the same GameObject for music
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.playOnAwake = false;
                musicSource.loop = true;
                musicSource.volume = 0.35f;
            }
        }

        private void EnsureProceduralAudioClips()
        {
            if (letterCorrectClip == null) letterCorrectClip = CreateLaserChirpClip();
            if (letterTypoClip == null) letterTypoClip = CreateTypoBuzzClip();
            if (shipExplosionClip == null) shipExplosionClip = CreateExplosionClip();
            if (shieldDeflectClip == null) shieldDeflectClip = CreateShieldPingClip();
            if (allyDestroyedClip == null) allyDestroyedClip = CreateAlarmClip();
            if (podDockedClip == null) podDockedClip = CreatePodDockedClip();
            if (waveClearClip == null) waveClearClip = CreateFanfareClip();
            if (bossPhaseClip == null) bossPhaseClip = CreateFanfareClip();
            if (victoryClip == null) victoryClip = CreateVictoryClip();
            if (gameOverClip == null) gameOverClip = CreateGameOverClip();
            if (chargeFullClip == null) chargeFullClip = CreateChargeFullClip();
        }

        private void StartAmbientMusic()
        {
            if (musicSource != null && !musicSource.isPlaying)
            {
                musicSource.clip = CreateAmbientMusicClip();
                musicSource.Play();
            }
        }

        private void OnEnable()
        {
            TypingInput.OnLetterTyped += HandleLetterTyped;
            EnemyShip.OnShipDestroyed += HandleShipDestroyed;
            ShieldedCruiser.OnShotAbsorbed += HandleShotAbsorbed;
            EscortPod.OnAllyDestroyed += HandleAllyDestroyed;
            EscortPod.OnPodDocked += HandlePodDocked;
            ChargeMeter.OnChargeChanged += HandleChargeChanged;
            WaveDirector.OnWaveCleared += HandleWaveCleared;
            OvermindBoss.OnBossPhaseChanged += HandleBossPhaseChanged;
            GameManager.OnGameWon += HandleGameWon;
            GameManager.OnGameOver += HandleGameOver;
        }

        private void OnDisable()
        {
            TypingInput.OnLetterTyped -= HandleLetterTyped;
            EnemyShip.OnShipDestroyed -= HandleShipDestroyed;
            ShieldedCruiser.OnShotAbsorbed -= HandleShotAbsorbed;
            EscortPod.OnAllyDestroyed -= HandleAllyDestroyed;
            EscortPod.OnPodDocked -= HandlePodDocked;
            ChargeMeter.OnChargeChanged -= HandleChargeChanged;
            WaveDirector.OnWaveCleared -= HandleWaveCleared;
            OvermindBoss.OnBossPhaseChanged -= HandleBossPhaseChanged;
            GameManager.OnGameWon -= HandleGameWon;
            GameManager.OnGameOver -= HandleGameOver;
        }

        private void HandleLetterTyped(char c, bool correct) =>
            PlayClip(correct ? letterCorrectClip : letterTypoClip);

        private void HandleShipDestroyed(int points) =>
            PlayClip(shipExplosionClip);

        private void HandleShotAbsorbed() =>
            PlayClip(shieldDeflectClip);

        private void HandleAllyDestroyed() =>
            PlayClip(allyDestroyedClip);

        private void HandlePodDocked() =>
            PlayClip(podDockedClip);

        private void HandleChargeChanged(int charge)
        {
            if (charge >= ChargeLogic.MaxCharge)
            {
                PlayClip(chargeFullClip);
            }
        }

        private void HandleWaveCleared() =>
            PlayClip(waveClearClip);

        private void HandleBossPhaseChanged(int phase) =>
            PlayClip(bossPhaseClip);

        private void HandleGameWon()
        {
            if (musicSource != null) musicSource.Stop();
            PlayClip(victoryClip);
        }

        private void HandleGameOver()
        {
            if (musicSource != null) musicSource.Stop();
            PlayClip(gameOverClip);
        }

        public void PlayClip(AudioClip clip)
        {
            if (clip != null && sfxSource != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }

        // =====================================================================
        // Procedural Audio Synthesis (Zero external audio asset dependencies)
        // =====================================================================

        private AudioClip CreateLaserChirpClip()
        {
            float duration = 0.07f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float freq = Mathf.Lerp(880f, 320f, t / duration);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Exp(-t * 35f);
                data[i] = Mathf.Sin(phase) * env * 0.75f;
            }

            var clip = AudioClip.Create("LaserChirp_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateTypoBuzzClip()
        {
            float duration = 0.11f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                phase += 2f * Mathf.PI * 130f / SampleRate;
                float square = Mathf.Sign(Mathf.Sin(phase));
                float env = 1f - (t / duration);
                data[i] = square * env * 0.45f;
            }

            var clip = AudioClip.Create("TypoBuzz_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateExplosionClip()
        {
            float duration = 0.28f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];
            float last = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float white = Random.Range(-1f, 1f);
                last = Mathf.Lerp(last, white, 0.35f); // Low-pass noise filter
                float env = Mathf.Exp(-t * 12f);
                data[i] = last * env * 0.85f;
            }

            var clip = AudioClip.Create("ShipExplosion_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateShieldPingClip()
        {
            float duration = 0.16f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];
            float p1 = 0f, p2 = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                p1 += 2f * Mathf.PI * 1100f / SampleRate;
                p2 += 2f * Mathf.PI * 1750f / SampleRate;
                float env = Mathf.Exp(-t * 22f);
                data[i] = (Mathf.Sin(p1) * 0.6f + Mathf.Sin(p2) * 0.4f) * env * 0.65f;
            }

            var clip = AudioClip.Create("ShieldPing_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateAlarmClip()
        {
            float duration = 0.25f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float freq = (t < 0.12f) ? 350f : 240f;
                phase += 2f * Mathf.PI * freq / SampleRate;
                data[i] = Mathf.Sign(Mathf.Sin(phase)) * 0.5f;
            }

            var clip = AudioClip.Create("Alarm_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreatePodDockedClip()
        {
            float duration = 0.22f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float freq = (t < 0.11f) ? 587.33f : 880f; // D5 -> A5 ascending chime
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = 1f - (t / duration) * 0.5f;
                data[i] = Mathf.Sin(phase) * env * 0.6f;
            }

            var clip = AudioClip.Create("PodDocked_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateFanfareClip()
        {
            float duration = 0.42f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float freq;
                if (t < 0.14f) freq = 523.25f;       // C5
                else if (t < 0.28f) freq = 659.25f;  // E5
                else freq = 783.99f;                 // G5

                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = 1f - (t / duration) * 0.4f;
                data[i] = Mathf.Sin(phase) * env * 0.6f;
            }

            var clip = AudioClip.Create("Fanfare_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateVictoryClip()
        {
            float duration = 0.60f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float freq;
                if (t < 0.15f) freq = 523.25f;        // C5
                else if (t < 0.30f) freq = 659.25f;   // E5
                else if (t < 0.45f) freq = 783.99f;   // G5
                else freq = 1046.50f;                 // C6

                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = 1f - (t / duration) * 0.3f;
                data[i] = Mathf.Sin(phase) * env * 0.65f;
            }

            var clip = AudioClip.Create("Victory_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateGameOverClip()
        {
            float duration = 0.50f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float freq = Mathf.Lerp(180f, 55f, t / duration);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float saw = (phase % (2f * Mathf.PI)) / Mathf.PI - 1f;
                float env = 1f - (t / duration);
                data[i] = saw * env * 0.45f;
            }

            var clip = AudioClip.Create("GameOver_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateChargeFullClip()
        {
            float duration = 0.30f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float vibrato = 1f + 0.05f * Mathf.Sin(2f * Mathf.PI * 12f * t);
                phase += 2f * Mathf.PI * (220f * vibrato) / SampleRate;
                data[i] = Mathf.Sin(phase) * 0.5f;
            }

            var clip = AudioClip.Create("ChargeFull_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateAmbientMusicClip()
        {
            float duration = 4.0f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];
            float p1 = 0f, p2 = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float chorus = 1f + 0.012f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
                p1 += 2f * Mathf.PI * (65.41f * chorus) / SampleRate; // C2 drone
                p2 += 2f * Mathf.PI * 97.99f / SampleRate;            // G2 fifth

                float s1 = Mathf.Sin(p1) * 0.6f;
                float s2 = Mathf.Sin(p2) * 0.4f;
                data[i] = (s1 + s2) * 0.3f;
            }

            var clip = AudioClip.Create("SpaceAmbient_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
