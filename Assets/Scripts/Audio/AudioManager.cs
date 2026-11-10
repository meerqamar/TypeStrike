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
    /// Features an energetic procedural Synthwave / Arcade soundtrack with drums, bassline, and melody.
    /// Also supports dragging any external .mp3 or .wav soundtrack into customMusicClip.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource musicSource;

        [Header("Custom Background Music (Optional MP3/WAV)")]
        [Tooltip("Optional custom MP3/WAV soundtrack. If left empty, an energetic procedural synthwave theme plays automatically.")]
        [SerializeField] private AudioClip customMusicClip;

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
            StartArcadeMusic();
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
                sfxSource.volume = 0.8f;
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

                musicSource.volume = 0.45f;
                musicSource.loop = true;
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
        // Procedural Audio & Music Synthesizers
        // =====================================================================

        /// <summary>
        /// Synthesizes an 8-measure high-energy retro synthwave arcade soundtrack (120 BPM).
        /// Features driving 4-on-the-floor kick, snapping snare, 16th-note rolling bass,
        /// catchy arpeggiated sci-fi melody, and warm synth pads. Loops seamlessly!
        /// </summary>
        private AudioClip CreateSynthwaveThemeClip()
        {
            float duration = 16.0f;
            int samples = (int)(SampleRate * duration);
            float[] data = new float[samples];

            float bpm = 120f;
            float beatDur = 60f / bpm; // 0.5s per beat
            float sixteenthDur = beatDur / 4f; // 0.125s per 16th note

            // Driving D-minor chord progression roots (D2, D2, Bb1, Bb1, C2, C2, A1, D2)
            float[] chordRoots = { 73.42f, 73.42f, 58.27f, 58.27f, 65.41f, 65.41f, 55.00f, 73.42f };

            // Catchy D minor pentatonic lead melody notes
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

                // Current measure (0 to 7)
                int measure = (int)(t / 2.0f) % 8;
                float rootFreq = chordRoots[measure];

                // 1. Kick Drum (Punchy 4-on-the-floor)
                float beatTime = t % beatDur;
                float kick = 0f;
                if (beatTime < 0.15f)
                {
                    float kickFreq = Mathf.Lerp(130f, 42f, beatTime / 0.15f);
                    float kickPhase = 2f * Mathf.PI * kickFreq * beatTime;
                    kick = Mathf.Sin(kickPhase) * Mathf.Exp(-beatTime * 22f) * 0.42f;
                }

                // 2. Snare / Clap (Beats 2 and 4 of every measure)
                int beatInMeasure = (int)(t / beatDur) % 4;
                float snare = 0f;
                if ((beatInMeasure == 1 || beatInMeasure == 3) && beatTime < 0.18f)
                {
                    float noise = Random.Range(-1f, 1f);
                    float snareTone = Mathf.Sin(2f * Mathf.PI * 180f * beatTime);
                    snare = (noise * 0.75f + snareTone * 0.25f) * Mathf.Exp(-beatTime * 18f) * 0.32f;
                }

                // 3. Closed Hi-Hat (Every 8th note off-beat)
                float eighthTime = t % (beatDur * 0.5f);
                float hihat = 0f;
                if (eighthTime < 0.04f)
                {
                    hihat = Random.Range(-1f, 1f) * Mathf.Exp(-eighthTime * 70f) * 0.12f;
                }

                // 4. Rolling 16th-note Synthwave Bassline (Root & Octave)
                float sixteenthTime = t % sixteenthDur;
                int sixteenthIndex = (int)(t / sixteenthDur) % 4;
                float bassNoteFreq = (sixteenthIndex == 1 || sixteenthIndex == 3) ? rootFreq * 2f : rootFreq;
                bassPhase += 2f * Mathf.PI * bassNoteFreq / SampleRate;

                float saw = (bassPhase % (2f * Mathf.PI)) / Mathf.PI - 1f;
                float bassEnv = Mathf.Exp(-sixteenthTime * 14f);
                float bass = saw * bassEnv * 0.26f;

                // 5. Catchy Retro Synth Lead (Melody Riff)
                int step32 = (int)(t / (sixteenthDur * 2f)) % 32;
                float leadNoteFreq = melodyScale[melodyPattern[step32] % melodyScale.Length];
                leadPhase += 2f * Mathf.PI * leadNoteFreq / SampleRate;
                float stepTime = t % (sixteenthDur * 2f);
                float leadEnv = Mathf.Exp(-stepTime * 5.5f);
                float lead = Mathf.Sign(Mathf.Sin(leadPhase)) * leadEnv * 0.14f;

                // 6. Warm Atmospheric Synth Pad
                padPhase1 += 2f * Mathf.PI * (rootFreq * 4f) / SampleRate;
                padPhase2 += 2f * Mathf.PI * (rootFreq * 4f * 1.5f) / SampleRate;
                float pad = (Mathf.Sin(padPhase1) + Mathf.Sin(padPhase2)) * 0.07f;

                // Master Mix with soft limiter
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
                if (t < 0.15f) freq = 523.25f;
                else if (t < 0.30f) freq = 659.25f;
                else if (t < 0.45f) freq = 783.99f;
                else freq = 1046.50f;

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
    }
}
