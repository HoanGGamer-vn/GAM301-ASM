using System;

/// <summary>
/// Global event bus for decoupled communication between game systems.
/// Uses the Observer Pattern to prevent tight coupling between components.
/// </summary>
public static class GameEvents
{
    /// <summary>
    /// Invoked when an enemy is killed and player earns a reward.
    /// Parameter: rewardAmount (int)
    /// </summary>
    public static Action<int> OnEnemyRewardEarned;

    /// <summary>
    /// Invoked when player's total money changes (gained or spent).
    /// Parameter: newMoneyAmount (int)
    /// </summary>
    public static Action<int> OnMoneyChanged;
}
