using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using TypeStrike.Enemies;

namespace TypeStrike.UI
{
    /// <summary>
    /// Pure C# state machine and evaluator for RelayAI contextual hints.
    /// Tracks absorbed hits per ship and first-time encounters with zero UnityEngine dependencies.
    /// 100% unit testable in EditMode.
    /// </summary>
    public class RelayAILogic
    {
        public const string ThreeHitsHint = "Shield absorbs shots while active! Check shield cycle or charge to 100%.";
        public const string FiveHitsReminder = "Rule 1: Vulnerable = !S || C. Fire when Shield is DOWN or Charge is 100%!";
        public const string CruiserEncounterTip = "Shielded Cruiser detected! Shields cycle 3s UP / 1.5s DOWN.";
        public const string EscortPodEncounterTip = "Allied Escort Pod detected! Rule 3: !W || !A. Do NOT destroy allies!";

        private readonly Dictionary<int, int> _absorbedHitsPerShip = new Dictionary<int, int>();
        private bool _cruiserSeen;
        private bool _escortPodSeen;

        public bool CruiserSeen => _cruiserSeen;
        public bool EscortPodSeen => _escortPodSeen;

        public int GetAbsorbedHits(int shipId) =>
            _absorbedHitsPerShip.TryGetValue(shipId, out int count) ? count : 0;

        /// <summary>
        /// Registers an absorbed hit on a specific ship.
        /// Returns a contextual message on hits 3 and 5, or null otherwise.
        /// </summary>
        public string RegisterAbsorbedHit(int shipId)
        {
            if (!_absorbedHitsPerShip.ContainsKey(shipId))
            {
                _absorbedHitsPerShip[shipId] = 0;
            }

            _absorbedHitsPerShip[shipId]++;
            int currentHits = _absorbedHitsPerShip[shipId];

            if (currentHits == 3)
            {
                return ThreeHitsHint;
            }
            if (currentHits == 5)
            {
                return FiveHitsReminder;
            }

            return null;
        }

        /// <summary>
        /// Called when a Shielded Cruiser is encountered for the first time.
        /// </summary>
        public string RegisterCruiserEncounter()
        {
            if (!_cruiserSeen)
            {
                _cruiserSeen = true;
                return CruiserEncounterTip;
            }
            return null;
        }

        /// <summary>
        /// Called when an Escort Pod is encountered for the first time.
        /// </summary>
        public string RegisterEscortPodEncounter()
        {
            if (!_escortPodSeen)
            {
                _escortPodSeen = true;
                return EscortPodEncounterTip;
            }
            return null;
        }

        /// <summary>
        /// Resets all tracked ship hits and encounter history.
        /// </summary>
        public void Reset()
        {
            _absorbedHitsPerShip.Clear();
            _cruiserSeen = false;
            _escortPodSeen = false;
        }
    }

    /// <summary>
    /// Runtime Relay AI providing tactical communications and rule advice to the player.
    /// Observes combat events and displays timed dialogue on the HUD.
    /// </summary>
    public class RelayAI : MonoBehaviour
    {
        public static RelayAI Instance { get; private set; }

        [Header("UI Reference")]
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private float defaultDuration = 4.0f;

        private readonly RelayAILogic _logic = new RelayAILogic();
        private float _displayTimer;
        private bool _isDisplaying;

        /// <summary>
        /// Global event raised whenever RelayAI broadcasts a message: (string message).
        /// </summary>
        public static event Action<string> OnMessageBroadcast;

        public RelayAILogic Logic => _logic;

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
            ShieldedCruiser.OnShotAbsorbed += HandleShotAbsorbed;
            OvermindBoss.OnShotAbsorbed += HandleShotAbsorbed;
        }

        private void OnDisable()
        {
            ShieldedCruiser.OnShotAbsorbed -= HandleShotAbsorbed;
            OvermindBoss.OnShotAbsorbed -= HandleShotAbsorbed;
        }

        private void Update()
        {
            if (_isDisplaying)
            {
                _displayTimer -= Time.deltaTime;
                if (_displayTimer <= 0f)
                {
                    ClearDialogue();
                }
            }
        }

        private void HandleShotAbsorbed()
        {
            // For runtime, track global active cruiser or ship 0
            string message = _logic.RegisterAbsorbedHit(0);
            if (!string.IsNullOrEmpty(message))
            {
                Broadcast(message);
            }
        }

        /// <summary>
        /// Scrambles a small fraction of characters as Halo-9 Hull drops (Proposal Sec 1.5 & CRC Card #23).
        /// </summary>
        public static string ApplyHullScramble(string message, int currentHull, int maxHull)
        {
            if (string.IsNullOrEmpty(message) || maxHull <= 0 || currentHull > maxHull / 2)
                return message;

            // Only scramble noticeably when Hull <= 4 (50%): mild at 4, stronger at 1-2
            float severity = Mathf.Clamp01((float)(maxHull / 2 - currentHull + 1) / (maxHull / 2f + 1f)) * 0.22f;
            char[] chars = message.ToCharArray();
            char[] glitchChars = { '#', '*', '~', '/' };
            for (int i = 0; i < chars.Length; i++)
            {
                if (char.IsLetter(chars[i]) && ((i * 37 + currentHull * 13) % 100) < severity * 100f)
                {
                    chars[i] = glitchChars[(i + currentHull) % glitchChars.Length];
                }
            }
            return new string(chars);
        }

        /// <summary>
        /// Broadcasts a dialogue message to the player HUD.
        /// </summary>
        public void Broadcast(string message, float duration = -1f)
        {
            if (string.IsNullOrEmpty(message))
                return;

            int hull = Core.GameManager.Instance != null ? Core.GameManager.Instance.CurrentHull : 8;
            int maxHull = Core.GameManager.Instance != null ? Core.GameManager.Instance.MaxHull : 8;
            string rendered = ApplyHullScramble(message, hull, maxHull);

            if (dialogueText != null)
            {
                var uiFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF");
                if (uiFont != null) dialogueText.font = uiFont;
                dialogueText.fontSize = 18f;
                dialogueText.color = hull <= 2 ? new Color(1f, 0.55f, 0.65f, 1f) : new Color(0.45f, 0.90f, 1f, 1f);
                dialogueText.text = $"[RELAY] {rendered}";
                dialogueText.gameObject.SetActive(true);
            }

            _displayTimer = duration > 0f ? duration : defaultDuration;
            _isDisplaying = true;

            OnMessageBroadcast?.Invoke(message);
            Debug.Log($"[RelayAI] Broadcast: \"{message}\"");
        }

        public void NotifyCruiserSpawned()
        {
            string tip = _logic.RegisterCruiserEncounter();
            if (!string.IsNullOrEmpty(tip))
            {
                Broadcast(tip);
            }
        }

        public void NotifyEscortPodSpawned()
        {
            string tip = _logic.RegisterEscortPodEncounter();
            if (!string.IsNullOrEmpty(tip))
            {
                Broadcast(tip);
            }
        }

        private void ClearDialogue()
        {
            _isDisplaying = false;
            if (dialogueText != null)
            {
                dialogueText.text = string.Empty;
                dialogueText.gameObject.SetActive(false);
            }
        }
    }
}
