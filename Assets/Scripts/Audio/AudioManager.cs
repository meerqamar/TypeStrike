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
    /// Supports custom drag-and-drop MP3/WAV files for Background Music, Game Over, and Game Won.
    /// Synthesizes high-energy procedural fallback audio out of the box with zero external dependencies.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource musicSource;

        [Header("Custom Soundtrack (Optional MP3/WAV)")]
        [Tooltip("Optional custom background music (.mp3/.wav). If left empty, built-in synthwave theme plays.")]
        [SerializeField] private AudioClip customMusicClip;

        [Header("Custom End-Game Sounds (Optional MP3/WAV)")]
        [Tooltip("Custom Game Over sound (defeat drone, sad horns, crash). Drag any .mp3/.wav here.")]
        [SerializeField] private AudioClip gameOverClip;

        [Tooltip("Custom Victory fanfare / level clear sound. Drag any .mp3/.wav here.")]
        [SerializeField] private AudioClip victoryClip;

        [Header("Tactile Gameplay SFX Clips")]
        [Tooltip("Played when an enemy ship breaches the base line (deals hull damage).")]
        [SerializeField] private AudioClip baseBreachClip;
        [SerializeField] private AudioClip letterCorrectClip;
        [SerializeField] private AudioClip letterTypoClip;
        [SerializeField] private AudioClip shipExplosionClip;
        [SerializeField] private AudioClip shieldDeflectClip;
        [SerializeField] private AudioClip allyDestroyedClip;
        [SerializeField] private AudioClip podDockedClip;
        [SerializeField] private AudioClip waveClearClip;
        [SerializeField] private AudioClip bossPhaseClip;
        [SerializeField] private AudioClip chargeFullClip;

        private const int SampleRate = 44100;

        // Persisted player audio preferences
        private const string MusicVolKey = "TypeStrike_MusicVol";
        private const string SfxVolKey = "TypeStrike_SfxVol";
        private const string MutedKey = "TypeStrike_Muted";
        public const float DefaultMusicVolume = 0.45f;
        public const float DefaultSfxVolume = 0.85f;

        public float MusicVolume { get; private set; } = DefaultMusicVolume;
        public float SfxVolume { get; private set; } = DefaultSfxVolume;
        public bool IsMuted { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            LoadAudioSettings();
            SetupAudioSources();
            EnsureProceduralAudioClips();
            StartArcadeMusic();
            ApplyAudioSettings();
        }

        private void LoadAudioSettings()
        {
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolKey, DefaultMusicVolume));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolKey, DefaultSfxVolume));
            IsMuted = PlayerPrefs.GetInt(MutedKey, 0) == 1;
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicVolKey, MusicVolume);
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxVolKey, SfxVolume);
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }

        public void ResetAudioSettings()
        {
            MusicVolume = DefaultMusicVolume;
            SfxVolume = DefaultSfxVolume;
            IsMuted = false;
            PlayerPrefs.SetFloat(MusicVolKey, MusicVolume);
            PlayerPrefs.SetFloat(SfxVolKey, SfxVolume);
            PlayerPrefs.SetInt(MutedKey, 0);
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }

        public void PlaySfxPreview()
        {
            if (!IsMuted && letterCorrectClip != null)
            {
                PlayClip(letterCorrectClip);
            }
        }

        private void ApplyAudioSettings()
        {
            if (musicSource != null)
            {
                musicSource.volume = IsMuted ? 0f : MusicVolume;
                musicSource.mute = IsMuted;
            }
            if (sfxSource != null)
            {
                sfxSource.volume = IsMuted ? 0f : SfxVolume;
                sfxSource.mute = IsMuted;
            }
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
                sfxSource.volume = 0.85f;
            }

            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.playOnAwake = false;
                musicSource.loop = true;
                musicSource.volume = 0.45f;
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
            if (baseBreachClip == null) baseBreachClip = CreateBaseBreachClip();
        }

        private void StartArcadeMusic()
        {
            if (musicSource != null && !musicSource.isPlaying)
            {
                if (customMusicClip != null)
                {
                    musicSource.clip = customMusicClip;
                }
                else
                {
                    musicSource.clip = CreateSynthwaveThemeClip();
                }

                musicSource.volume = IsMuted ? 0f : MusicVolume;
                musicSource.mute = IsMuted;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        private void OnEnable()
        {
            TypingInput.OnLetterTyped += HandleLetterTyped;
            EnemyShip.OnShipDestroyed += HandleShipDestroyed;
            EnemyShip.OnReachedBase += HandleReachedBase;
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
            EnemyShip.OnReachedBase -= HandleReachedBase;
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

        private void HandleReachedBase(int damage) =>
            PlayClip(baseBreachClip);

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
        // Procedural Audio & Music Synthesizers
        // =====================================================================

        /// <summary>
        /// Synthesizes an 8-measure high-energy retro synthwave arcade soundtrack (120 BPM).
        /// </summary>
        private AudioClip CreateSynthwaveThemeClip()
        {
            float duration = 16.0f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];

            float bpm = 120f;
            float beatDur = 60f / bpm;
            float sixteenthDur = beatDur / 4f;

            float[] chordRoots = { 73.42f, 73.42f, 58.27f, 58.27f, 65.41f, 65.41f, 55.00f, 73.42f };
            float[] melodyScale = { 293.66f, 349.23f, 392.00f, 440.00f, 523.25f, 587.33f };
            int[] melodyPattern = {
                0, 3, 2, 1,   0, 4, 3, 2,   1, 3, 2, 0,   3, 4, 5, 4,
                3, 2, 1, 2,   3, 0, 1, 2,   4, 3, 2, 1,   2, 0, 1, 0
            };

            float bassPhase = 0f;
            float leadPhase = 0f;
            float padPhase1 = 0f, padPhase2 = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                int measure = (int)(t / 2.0f) % 8;
                float rootFreq = chordRoots[measure];

                // 1. Kick Drum
                float beatTime = t % beatDur;
                float kick = 0f;
                if (beatTime < 0.15f)
                {
                    float kickFreq = Mathf.Lerp(130f, 42f, beatTime / 0.15f);
                    float kickPhase = 2f * Mathf.PI * kickFreq * beatTime;
                    kick = Mathf.Sin(kickPhase) * Mathf.Exp(-beatTime * 22f) * 0.42f;
                }

                // 2. Snare / Clap
                int beatInMeasure = (int)(t / beatDur) % 4;
                float snare = 0f;
                if ((beatInMeasure == 1 || beatInMeasure == 3) && beatTime < 0.18f)
                {
                    float noise = Random.Range(-1f, 1f);
                    float snareTone = Mathf.Sin(2f * Mathf.PI * 180f * beatTime);
                    snare = (noise * 0.75f + snareTone * 0.25f) * Mathf.Exp(-beatTime * 18f) * 0.32f;
                }

                // 3. Closed Hi-Hat
                float eighthTime = t % (beatDur * 0.5f);
                float hihat = 0f;
                if (eighthTime < 0.04f)
                {
                    hihat = Random.Range(-1f, 1f) * Mathf.Exp(-eighthTime * 70f) * 0.12f;
                }

                // 4. Rolling 16th-note Synthwave Bassline
                float sixteenthTime = t % sixteenthDur;
                int sixteenthIndex = (int)(t / sixteenthDur) % 4;
                float bassNoteFreq = (sixteenthIndex == 1 || sixteenthIndex == 3) ? rootFreq * 2f : rootFreq;
                bassPhase += 2f * Mathf.PI * bassNoteFreq / SampleRate;

                float saw = (bassPhase % (2f * Mathf.PI)) / Mathf.PI - 1f;
                float bassEnv = Mathf.Exp(-sixteenthTime * 14f);
                float bass = saw * bassEnv * 0.26f;

                // 5. Retro Synth Lead
                int step32 = (int)(t / (sixteenthDur * 2f)) % 32;
                float leadNoteFreq = melodyScale[melodyPattern[step32] % melodyScale.Length];
                leadPhase += 2f * Mathf.PI * leadNoteFreq / SampleRate;
                float stepTime = t % (sixteenthDur * 2f);
                float leadEnv = Mathf.Exp(-stepTime * 5.5f);
                float lead = Mathf.Sign(Mathf.Sin(leadPhase)) * leadEnv * 0.14f;

                // 6. Warm Atmospheric Pad
                padPhase1 += 2f * Mathf.PI * (rootFreq * 4f) / SampleRate;
                padPhase2 += 2f * Mathf.PI * (rootFreq * 4f * 1.5f) / SampleRate;
                float pad = (Mathf.Sin(padPhase1) + Mathf.Sin(padPhase2)) * 0.07f;

                float mix = kick + snare + hihat + bass + lead + pad;
                data[i] = Mathf.Clamp(mix, -0.92f, 0.92f);
            }

            var clip = AudioClip.Create("SynthwaveArcadeTheme_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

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
                last = Mathf.Lerp(last, white, 0.35f);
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
                float freq = (t < 0.11f) ? 587.33f : 880f;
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
                if (t < 0.14f) freq = 523.25f;
                else if (t < 0.28f) freq = 659.25f;
                else freq = 783.99f;

                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = 1f - (t / duration) * 0.4f;
                data[i] = Mathf.Sin(phase) * env * 0.6f;
            }

            var clip = AudioClip.Create("Fanfare_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Triumphant 5-tone ascending victory fanfare (1.5 seconds) with harmonic sparkle.
        /// </summary>
        private AudioClip CreateVictoryClip()
        {
            float duration = 1.50f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;
            float shimmerPhase = 0f;

            // C5, E5, G5, C6, G6
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f, 1567.98f };

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                int noteIndex = Mathf.Clamp((int)(t / 0.25f), 0, notes.Length - 1);
                float freq = notes[noteIndex];

                phase += 2f * Mathf.PI * freq / SampleRate;
                shimmerPhase += 2f * Mathf.PI * (freq * 2.01f) / SampleRate;

                float noteTime = t % 0.25f;
                if (noteIndex == notes.Length - 1) noteTime = t - 1.0f; // Hold final chord

                float env = Mathf.Exp(-noteTime * 2.5f);
                float tone = (Mathf.Sin(phase) * 0.6f + Mathf.Sin(shimmerPhase) * 0.25f) * env * 0.7f;
                data[i] = Mathf.Clamp(tone, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("Victory_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Dramatic system shutdown / defeat descending drone with hollow crash (1.5 seconds).
        /// </summary>
        private AudioClip CreateGameOverClip()
        {
            float duration = 1.50f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;
            float noiseAccum = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                // Exponential frequency dive from 240Hz down to 35Hz
                float freq = Mathf.Lerp(240f, 35f, Mathf.Pow(t / duration, 0.6f));
                phase += 2f * Mathf.PI * freq / SampleRate;

                // Distortion saw wave
                float saw = (phase % (2f * Mathf.PI)) / Mathf.PI - 1f;
                float env = Mathf.Exp(-t * 2.2f);

                // Initial metallic crash impact
                float crash = 0f;
                if (t < 0.4f)
                {
                    float white = Random.Range(-1f, 1f);
                    noiseAccum = Mathf.Lerp(noiseAccum, white, 0.4f);
                    crash = noiseAccum * Mathf.Exp(-t * 8f) * 0.6f;
                }

                float mix = (saw * 0.45f + crash) * env;
                data[i] = Mathf.Clamp(mix, -0.95f, 0.95f);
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

        /// <summary>
        /// Heavy hull breach alarm thud when an enemy ship crosses the base line.
        /// </summary>
        private AudioClip CreateBaseBreachClip()
        {
            float duration = 0.38f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;
            float alarmPhase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;

                // 1. Heavy low-frequency sub thud (150Hz -> 38Hz)
                float thudFreq = Mathf.Lerp(150f, 38f, t / duration);
                phase += 2f * Mathf.PI * thudFreq / SampleRate;
                float thud = Mathf.Sin(phase) * Mathf.Exp(-t * 10f) * 0.7f;

                // 2. Harsh warning buzzer / klaxon alert tone (220Hz square wave)
                alarmPhase += 2f * Mathf.PI * 220f / SampleRate;
                float buzzer = Mathf.Sign(Mathf.Sin(alarmPhase)) * Mathf.Exp(-t * 6f) * 0.35f;

                data[i] = Mathf.Clamp(thud + buzzer, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create("BaseBreach_Proc", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
