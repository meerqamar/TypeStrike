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
    /// Runtime central Audio Manager.
    /// Acts strictly as an Observer subscribing to static events per AGENTS.md.
    /// Unsubscribes in OnDisable to prevent dangling listeners across scene reloads.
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

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            // Subscribe to all game events per AGENTS.md Observer architecture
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
            // CRITICAL: Always unsubscribe in OnDisable to avoid memory leaks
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

        private void HandleGameWon() =>
            PlayClip(victoryClip);

        private void HandleGameOver() =>
            PlayClip(gameOverClip);

        public void PlayClip(AudioClip clip)
        {
            if (clip != null && sfxSource != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }
    }
}
