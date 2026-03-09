# Wave System - Advanced Features Documentation

## Overview
This upgraded wave system includes 4 major features:
1. **Difficulty Curve System** - Dynamic enemy scaling based on level progress
2. **Enemy Budget System** - Cost-based spawn control
3. **Spawn Throttling** - Performance optimization for concurrent enemies
4. **Pool Safety** - Interface-based reset system for proper object pooling

---

## 1. Difficulty Curve System

### What is it?
Instead of manually setting enemy counts for each wave, use AnimationCurves to automatically scale difficulty as the level progresses.

### How to use:
1. Open your `LevelWaveSettings` asset in the Inspector
2. Enable **"Enable Difficulty Scaling"** in the **Difficulty Curve** section
3. Configure the **Count Multiplier Curve**:
   - X-axis: Wave progress (0 = first wave, 1 = last wave)
   - Y-axis: Multiplier (1.0 = base count, 2.0 = double enemies)
   - Example: Linear curve from 1.0 to 2.5 means final wave has 2.5x more enemies

### Example Curves:
```
Easy Ramp-up:
- Start: (0, 1.0)
- End: (1, 1.5)
Result: 50% more enemies in final wave

Hard Spike:
- Start: (0, 1.0)
- Mid: (0.5, 1.2)
- End: (1, 3.0)
Result: Gentle start, brutal finale

S-Curve (Recommended):
- Start: (0, 1.0)
- Quarter: (0.25, 1.1)
- Mid: (0.5, 1.5)
- Three-quarters: (0.75, 2.2)
- End: (1, 2.5)
Result: Smooth difficulty progression
```

### Benefits:
- ✓ Designer-friendly: Adjust one curve instead of 20+ wave counts
- ✓ Consistent scaling across all enemy types
- ✓ Separate curves for enemy counts and budgets
- ✓ Real-time preview in Inspector

---

## 2. Enemy Budget System

### What is it?
Each enemy type has a **Cost** value. Each wave has a **Total Budget**. The system automatically calculates how many enemies can spawn without exceeding the budget.

### Why use it?
- Prevents spawning too many expensive enemies (bosses, elites)
- Balances waves automatically
- Works with difficulty curves for exponential scaling

### Setup Steps:

#### Step 1: Implement IPoolableEnemy
Add this interface to your enemy scripts:

```csharp
using AkilaFPS.WaveSystem;

public class ZombieEnemy : MonoBehaviour, IPoolableEnemy
{
    [SerializeField] private int cost = 10;
    
    public int Cost => cost;
    
    public void OnPoolSpawn() { /* Reset state */ }
    public void OnPoolDespawn() { /* Cleanup */ }
}
```

**Cost Guidelines:**
- Basic enemies (zombies, grunts): 10-20
- Medium enemies (soldiers, dogs): 30-50
- Elite enemies (heavy units): 80-150
- Boss enemies: 200-500

#### Step 2: Configure Waves
1. Open your `LevelWaveSettings` asset
2. Expand a wave in the list
3. Enable **"Use Budget System"**
4. Set **"Total Budget"** (example: 500 for early waves, 2000 for late waves)
5. Enable **"Budget Overrides Count"** to auto-calculate spawn counts

#### Step 3: View Budget Status
The Inspector shows:
- **Total Budget Cost**: Sum of all spawn group costs
- **Budget Status**: ✓ Under Budget or ⚠ Over Budget warning

### Example Budget Allocation:
```
Wave 1 - Budget: 500
├─ Zombies (Cost: 10) × 30 = 300 points
├─ Dogs (Cost: 30) × 5 = 150 points
└─ Remaining: 50 points (unused)
TOTAL: 450/500 ✓

Wave 10 - Budget: 2000
├─ Zombies (Cost: 10) × 50 = 500 points
├─ Soldiers (Cost: 40) × 20 = 800 points
├─ Elite (Cost: 100) × 5 = 500 points
└─ Boss (Cost: 200) × 1 = 200 points
TOTAL: 2000/2000 ✓
```

### Combining with Difficulty Curves:
Enable both systems to get exponential scaling:
- **Base Budget**: 500
- **Budget Multiplier Curve** at wave 10: 2.5x
- **Final Budget**: 500 × 2.5 = 1250

---

## 3. Spawn Throttling

### What is it?
Performance optimization that limits how many enemies can be active simultaneously and controls spawn rate.

### Why use it?
- Prevents FPS drops from too many active enemies
- Avoids spawning 100 enemies in the same frame
- Queues spawn requests when limit is reached

### Configuration:
Open your `LevelWaveSettings` asset → **Spawn Throttling** section:

| Setting | Description | Recommended Value |
|---------|-------------|-------------------|
| **Enable Throttling** | Turn system on/off | ✓ Enabled |
| **Max Concurrent Enemies** | Max enemies alive at once | 50-100 (depends on target hardware) |
| **Min Spawn Interval** | Seconds between spawn operations | 0.1 (prevents frame spikes) |
| **Queue When Full** | Queue spawns or skip them | ✓ Enabled (for fairness) |
| **Max Queue Size** | Max queued spawn requests | 100 |

### Performance Impact:
```
Without Throttling:
Wave spawns 100 enemies → All spawn in 1 frame → FPS drops to 5

With Throttling (Max 50):
Wave spawns 100 enemies → 50 spawn immediately
→ Next 50 queue and spawn as enemies die
→ Smooth 60 FPS maintained
```

### Inspector Helpers:
- **Peak Concurrent Enemies**: Shows estimated max enemies per wave
- Warning if peak exceeds your throttling limit

---

## 4. Pool Safety (IPoolableEnemy Interface)

### The Problem:
Object pooling reuses GameObjects, but enemies retain old state:
- ❌ Health still at 50%
- ❌ NavMesh path pointing at old player
- ❌ Animator stuck in "Death" state
- ❌ Hitboxes disabled

### The Solution:
Implement `IPoolableEnemy` interface with proper reset logic.

### Interface Methods:

#### `OnPoolSpawn()` - Reset Everything!
Called when enemy is retrieved from pool. **MUST** reset all state:

```csharp
public void OnPoolSpawn()
{
    // 1. Reset Health
    damageable.health = damageable.maxHealth;
    damageable.DeadConfirmed = false;
    
    // 2. Reset NavMesh
    navAgent.enabled = true;
    navAgent.isStopped = false;
    navAgent.ResetPath();
    
    // 3. Reset Animator
    animator.Rebind();
    animator.Update(0f);
    
    // 4. Re-enable Colliders
    foreach (var col in colliders)
        col.enabled = true;
    
    // 5. Reset Custom State
    attackTarget = null;
    attackCooldown = 0f;
    
    gameObject.SetActive(true);
}
```

#### `OnPoolDespawn()` - Disable Expensive Components!
Called when enemy is returned to pool. **MUST** disable CPU-heavy components:

```csharp
public void OnPoolDespawn()
{
    // 1. Disable NavMesh (IMPORTANT: saves CPU)
    navAgent.isStopped = true;
    navAgent.enabled = false;
    
    // 2. Stop Coroutines
    StopAllCoroutines();
    
    // 3. Cleanup References
    attackTarget = null;
    
    // 4. Disable Audio/Particles
    audioSource.Stop();
    
    gameObject.SetActive(false);
}
```

### Critical Checklist:

**OnPoolSpawn - MUST RESET:**
- ✓ Damageable (health, DeadConfirmed, DamageSource)
- ✓ NavMeshAgent (enabled, path, velocity, isStopped)
- ✓ Animator (Rebind, reset parameters)
- ✓ Colliders (re-enable all)
- ✓ Audio/Particles (stop and reset)
- ✓ Custom AI state (target, cooldowns, flags)

**OnPoolDespawn - MUST DISABLE:**
- ✓ NavMeshAgent (enabled = false)
- ✓ Coroutines (StopAllCoroutines)
- ✓ Event subscriptions (unsubscribe)
- ✓ Audio/Particles (stop)
- ✓ Custom references (set to null)

### Testing Your Implementation:

1. **In Inspector:**
   - Select enemy prefab
   - Right-click component → "Test Pool Spawn"
   - Verify enemy resets correctly

2. **In Play Mode:**
   - Spawn enemy → Kill it → Wait for respawn
   - Check health bar (should be full)
   - Check movement (should work normally)
   - Check animations (should play correctly)

3. **Common Bugs:**
   ```
   Bug: Enemy spawns with 0 health
   Fix: Reset damageable.DeadConfirmed = false
   
   Bug: Enemy doesn't move
   Fix: navAgent.enabled = true in OnPoolSpawn
   
   Bug: Enemy stuck in death animation
   Fix: animator.Rebind() in OnPoolSpawn
   
   Bug: Can't hit enemy
   Fix: Re-enable all colliders in OnPoolSpawn
   ```

### Example Implementation:
See `ExampleZombieEnemy.cs` for a complete reference implementation.

---

## Inspector Validation Tools

### 1. Validate All Waves Button
**Location:** LevelWaveSettings → Validation section

**What it checks:**
- ✓ All waves have valid spawn groups
- ✓ All enemy prefabs are assigned
- ✓ Budget limits are respected
- ✓ Spawn point indices are valid
- ⚠ Throttling limits vs peak enemies

### 2. Check Enemy Pool Safety Button
**Location:** LevelWaveSettings → Pool Configuration section

**What it checks:**
- ✓ All enemy prefabs implement IPoolableEnemy
- ⚠ Lists enemies missing the interface
- Recommends adding interface to unsafe prefabs

### 3. Statistics Section
**Location:** LevelWaveSettings → Statistics (Read-Only)

**Shows:**
- Total waves count
- Total enemies (base and scaled)
- Total budget across all waves
- Estimated level duration
- Unique enemy types
- **Peak Concurrent Enemies** (compare vs MaxConcurrentEnemies)

---

## Best Practices

### Difficulty Curve
1. **Start Easy**: First wave multiplier = 1.0
2. **Ramp Gradually**: Mid-game = 1.5x to 2.0x
3. **Epic Finale**: Final waves = 2.5x to 3.0x
4. **Test Pacing**: Play through and adjust curve

### Budget System
1. **Cost Ratios**: Keep 1:3:10 ratio (basic:medium:elite)
2. **Budget Scaling**: Later waves should have 3-5x more budget
3. **Boss Waves**: Set budget exactly to boss cost + small adds
4. **Mixed Composition**: Don't fill budget with only one enemy type

### Spawn Throttling
1. **Target Hardware**: Mobile = 30 max, Console = 50 max, PC = 75-100 max
2. **Safety Margin**: Set max to 80% of your worst-case FPS target
3. **Test on Minimum Spec**: Always test on lowest target hardware

### Pool Safety
1. **Always Implement Interface**: Even if you don't use pooling yet
2. **Test Round-trip**: Spawn → Kill → Respawn and verify state
3. **Profile Performance**: NavMesh is expensive - disable when pooled!
4. **Clear References**: Prevent memory leaks from cached targets

---

## Common Issues & Solutions

### Issue: Difficulty doesn't scale
**Solution:** Enable "Use Difficulty Curve" in LevelWaveSettings

### Issue: Too many enemies spawn
**Solution:** 
1. Check "Budget Overrides Count" is enabled
2. Verify enemy Cost values are set correctly
3. Adjust wave TotalBudget

### Issue: FPS drops during waves
**Solution:**
1. Enable Spawn Throttling
2. Lower MaxConcurrentEnemies
3. Increase MinSpawnInterval

### Issue: Pooled enemies are broken
**Solution:**
1. Implement IPoolableEnemy interface
2. Reset ALL state in OnPoolSpawn
3. Disable NavMeshAgent in OnPoolDespawn
4. Use "Check Enemy Pool Safety" button to validate

### Issue: Budget warnings in console
**Solution:**
1. Increase wave TotalBudget
2. Reduce enemy counts
3. Lower enemy Cost values

---

## API Reference

### LevelWaveSettings Methods:
```csharp
// Get difficulty multiplier for specific wave
float GetDifficultyMultiplier(int waveIndex)

// Get scaled budget for specific wave
int GetScaledBudget(int waveIndex, int baseBudget)

// Get scaled spawn count
int GetScaledSpawnCount(int waveIndex, int baseCount)

// Validate at runtime
bool ValidateRuntime(int spawnPointCount)
```

### WaveData Methods:
```csharp
// Calculate affordable spawn counts based on budget
List<int> CalculateAffordableSpawnCounts()

// Validate wave configuration
bool IsValid(int maxSpawnPointIndex)
```

### SpawnGroup Methods:
```csharp
// Get cost of single enemy
int GetEnemyCost()

// Get total cost for this group
int GetTotalCost()

// Calculate how many enemies can spawn with given budget
int CalculateAffordableCount(int availableBudget)
```

### IPoolableEnemy Interface:
```csharp
int Cost { get; }               // Budget cost of this enemy
void OnPoolSpawn();             // Reset all state
void OnPoolDespawn();           // Cleanup and disable
```

---

## Quick Start Guide

### 1. Enable Difficulty Curves (5 minutes)
1. Open LevelWaveSettings asset
2. Enable "Use Difficulty Curve"
3. Adjust curve: Start at 1.0, end at 2.0
4. Click "Validate All Waves"
5. Play and observe scaling

### 2. Add Budget System (10 minutes)
1. Add IPoolableEnemy to one enemy prefab
2. Set Cost = 10
3. Open LevelWaveSettings
4. Enable "Use Budget System" on Wave 1
5. Set TotalBudget = 500
6. Enable "Budget Overrides Count"
7. Test spawn behavior

### 3. Enable Throttling (2 minutes)
1. Open LevelWaveSettings
2. Enable "Use Spawn Throttling"
3. Set MaxConcurrentEnemies = 50
4. Set MinSpawnInterval = 0.1
5. Play and monitor FPS

### 4. Implement Pool Safety (20 minutes per enemy)
1. Copy ExampleZombieEnemy.cs
2. Modify for your enemy type
3. Test using context menu
4. Verify state resets correctly
5. Use "Check Enemy Pool Safety" button

---

## Support & Troubleshooting

### Debug Logging
Enable debug mode in WaveManager for detailed logging:
```csharp
[SerializeField] private bool debugMode = true;
```

### Performance Profiling
1. Open Unity Profiler
2. Start game and spawn enemies
3. Check "Scripts" section
4. Look for NavMesh, Animator, Physics spikes
5. Verify enemies are disabled when pooled (Rendering = 0)

### Contact
For issues, check:
1. Validate All Waves button results
2. Check Enemy Pool Safety button results
3. Console warnings/errors
4. Statistics section for misconfiguration

---

**Version:** 2.0
**Last Updated:** 2026
**Author:** AI Assistant
**License:** Use freely in your projects
