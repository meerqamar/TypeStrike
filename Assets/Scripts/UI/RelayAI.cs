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
        }

        private void OnDisable()
        {
            ShieldedCruiser.OnShotAbsorbed -= HandleShotAbsorbed;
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
        /// Broadcasts a dialogue message to the player HUD.
        /// </summary>
        public void Broadcast(string message, float duration = -1f)
        {
            if (string.IsNullOrEmpty(message))
                return;

            if (dialogueText != null)
            {
                dialogueText.text = $"[RELAY AI] {message}";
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
