using System.Collections.Generic;
using UnityEngine;
using TypeStrike.Enemies;
using TypeStrike.Player;

namespace TypeStrike.Input
{
    /// <summary>
    /// Pure C# logic determining target eligibility and activation conditions for Charge Burst.
    /// Zero UnityEngine dependencies for 100% unit testability in EditMode.
    /// </summary>
    public static class ChargeBurstLogic
    {
        public const float LowerHalfThresholdY = 0.0f;

        public static bool CanExecuteBurst(int currentCharge) => currentCharge >= ChargeLogic.MaxCharge;

        /// <summary>
        /// Charge Burst rule: destroys all non-boss living ships in the lower half (Y <= 0).
        /// </summary>
        public static bool IsEligibleTarget(float yPosition, bool isBoss, bool isAlive)
        {
            return isAlive && !isBoss && yPosition <= LowerHalfThresholdY;
        }
    }

    /// <summary>
    /// Command triggered when Spacebar is pressed with full charge (C == 100).
    /// Destroys all living, non-boss enemy ships in the lower half of the screen (Y <= 0).
    /// Resets player charge to 0.
    /// </summary>
    public class ChargeBurstCommand : IGameCommand
    {
        public void Execute()
        {
            if (ChargeMeter.Instance == null || !ChargeMeter.Instance.IsCharged)
            {
                Debug.Log("[ChargeBurst] Burst unavailable: Charge is not 100%.");
                return;
            }

            Debug.Log("[ChargeBurst] CHARGE BURST ACTIVATED! Clearing lower-half non-boss ships.");

            // Create a snapshot list of active ships to avoid mutation during destruction
            var activeShips = new List<EnemyShip>(EnemyShip.ActiveShips);

            foreach (var ship in activeShips)
            {
                if (ship == null || !ship.IsAlive)
                    continue;

                bool isBoss = ship is OvermindBoss;
                float y = ship.transform.position.y;

                if (ChargeBurstLogic.IsEligibleTarget(y, isBoss, ship.IsAlive))
                {
                    ship.OnWordCompleted();
                }
            }

            // Reset charge to 0 per AGENTS.md
            ChargeMeter.Instance.ConsumeCharge();
        }
    }
}
