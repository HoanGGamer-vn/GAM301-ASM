# Migration Guide: Upgrading to Wave System 2.0

## Overview
This guide helps you upgrade from the basic wave system to the advanced version with:
- ✓ Difficulty Curves
- ✓ Budget System
- ✓ Spawn Throttling
- ✓ Pool Safety

**Estimated Time:** 30-60 minutes  
**Difficulty:** Intermediate  
**Breaking Changes:** Minimal (mostly additions)

---

## Step 1: Backup Your Project (5 minutes)

### Before You Start:
1. **Commit to version control** (Git recommended)
2. **Or create a backup copy** of your Assets folder
3. **Test that your current system works** before upgrading

```bash
# If using Git:
git add .
git commit -m "Before Wave System 2.0 upgrade"
git branch backup-before-wave-upgrade
```

---

## Step 2: Update Scripts (10 minutes)

### Files That Changed:
- ✓ `LevelWaveSettings.cs` - New features added (backward compatible)
- ✓ `WaveData.cs` - Budget system added (backward compatible)
- ✓ `SpawnGroup.cs` - Cost field added (backward compatible)
- ➕ `IPoolableEnemy.cs` - NEW interface file
- ➕ `ExampleZombieEnemy.cs` - NEW example implementation

### What to Do:
1. **Replace the 3 core files** with upgraded versions
2. **Add the 2 new files** to your Scripts folder
3. **Verify compilation** - No errors should appear

### Expected Changes:
```
✓ LevelWaveSettings: +150 lines (new features)
✓ WaveData: +80 lines (budget system)
✓ SpawnGroup: +50 lines (cost calculation)
➕ IPoolableEnemy: New file
➕ ExampleZombieEnemy: New file
```

---

## Step 3: Update Existing LevelWaveSettings Assets (5 minutes)

### Your Existing Assets Are Safe!
All existing `LevelWaveSettings` assets will continue to work with **default disabled** for new features.

### Check Each Asset:
1. Open each existing `LevelWaveSettings` asset
2. You'll see **new sections** (collapsed by default):
   - Difficulty Curve (disabled)
   - Spawn Throttling (disabled)
   - Pool Configuration
3. Your existing wave configurations are **unchanged**

### Optional: Enable New Features
To use the new systems on existing levels:

```
Option A: Keep as-is
- Leave all new features disabled
- Everything works exactly as before
- No changes needed

Option B: Enable gradually
1. Enable Spawn Throttling first (performance win)
   - Set MaxConcurrentEnemies = 50
   - Test and adjust
2. Then enable Difficulty Curves (easier balancing)
   - Start with linear 1.0 → 2.0
   - Test and adjust
3. Finally add Budget System (advanced)
   - Convert one wave at a time
```

---

## Step 4: Implement IPoolableEnemy on Enemies (15-30 minutes)

### Why This is Important:
Even if you don't use object pooling now, implementing this interface prevents bugs:
- ✓ Ensures proper state reset
- ✓ Prevents health/NavMesh/animation issues
- ✓ Required for WaveManager integration
- ✓ Future-proofs your enemies

### For Each Enemy Prefab:

#### 1. Open Enemy Script
```csharp
// OLD:
public class Zombie : MonoBehaviour
{
    // ...
}

// NEW:
using AkilaFPS.WaveSystem;

public class Zombie : MonoBehaviour, IPoolableEnemy
{
    [Header("Pool Settings")]
    [SerializeField] private int enemyCost = 10;
    
    public int Cost => enemyCost;
    
    public void OnPoolSpawn() { /* Implement */ }
    public void OnPoolDespawn() { /* Implement */ }
    
    // ... rest of your code
}
```

#### 2. Implement OnPoolSpawn
**COPY THIS TEMPLATE:**
```csharp
private Damageable damageable;
private NavMeshAgent navAgent;
private Animator animator;

private void Awake()
{
    damageable = GetComponent<Damageable>();
    navAgent = GetComponent<NavMeshAgent>();
    animator = GetComponent<Animator>();
}

public void OnPoolSpawn()
{
    // Reset Health
    if (damageable != null)
    {
        damageable.health = damageable.maxHealth;
        damageable.DeadConfirmed = false;
        damageable.DamageSource = null;
    }
    
    // Reset NavMesh
    if (navAgent != null)
    {
        navAgent.enabled = true;
        navAgent.isStopped = false;
        navAgent.velocity = Vector3.zero;
        navAgent.ResetPath();
    }
    
    // Reset Animator
    if (animator != null)
    {
        animator.Rebind();
        animator.Update(0f);
    }
    
    // Re-enable colliders
    var colliders = GetComponentsInChildren<Collider>();
    foreach (var col in colliders)
        col.enabled = true;
    
    // ADD YOUR CUSTOM RESET HERE
    // attackTarget = null;
    // attackCooldown = 0f;
    // etc.
    
    gameObject.SetActive(true);
}
```

#### 3. Implement OnPoolDespawn
**COPY THIS TEMPLATE:**
```csharp
public void OnPoolDespawn()
{
    // CRITICAL: Disable NavMesh to save CPU
    if (navAgent != null)
    {
        navAgent.isStopped = true;
        navAgent.enabled = false;
    }
    
    // Stop all coroutines
    StopAllCoroutines();
    
    // Cleanup audio/particles
    var audioSource = GetComponent<AudioSource>();
    if (audioSource != null)
        audioSource.Stop();
    
    // ADD YOUR CUSTOM CLEANUP HERE
    // attackTarget = null;
    // Unsubscribe from events
    // etc.
    
    gameObject.SetActive(false);
}
```

#### 4. Set Enemy Cost
Choose appropriate cost based on enemy strength:
```csharp
// Weak enemies
[SerializeField] private int enemyCost = 10;

// Medium enemies
[SerializeField] private int enemyCost = 40;

// Strong enemies
[SerializeField] private int enemyCost = 100;

// Boss enemies
[SerializeField] private int enemyCost = 500;
```

#### 5. Test Each Enemy
1. Add enemy to scene
2. Right-click on component → "Test Pool Spawn"
3. Verify it resets correctly
4. Right-click → "Test Pool Despawn"
5. Verify it disables correctly

### Repeat for All Enemy Types
- [ ] Zombie
- [ ] Dog
- [ ] Soldier
- [ ] Elite
- [ ] Boss
- [ ] (Your other enemies)

---

## Step 5: Validate Everything (5 minutes)

### Run Validation Tools:

#### 1. Check Pool Safety
1. Open each `LevelWaveSettings` asset
2. Expand "Pool Configuration" section
3. Click **"Check Enemy Pool Safety"** button
4. Fix any enemies missing `IPoolableEnemy`

#### 2. Validate Waves
1. Click **"Validate All Waves"** button
2. Fix any errors in console
3. Check warnings (yellow) - they're optional but recommended

#### 3. Test in Play Mode
```
Test Checklist:
- [ ] Waves spawn correctly
- [ ] Enemies behave normally
- [ ] No console errors
- [ ] FPS is stable
- [ ] Enemies reset properly when killed
```

---

## Step 6: Enable New Features (Optional, 10 minutes)

### Gradually Enable Features:

#### Phase 1: Spawn Throttling (Immediate benefit)
```
LevelWaveSettings:
├─ Enable Throttling: ✓
├─ Max Concurrent Enemies: 50
├─ Min Spawn Interval: 0.1
└─ Queue When Full: ✓

Expected: Better FPS, smoother spawning
```

#### Phase 2: Difficulty Curves (Easier balancing)
```
LevelWaveSettings:
├─ Enable Difficulty Scaling: ✓
├─ Count Multiplier Curve: Linear 1.0 → 2.0
└─ Budget Multiplier Curve: Linear 1.0 → 2.0

Expected: Automatic difficulty scaling
```

#### Phase 3: Budget System (Advanced control)
```
WaveData:
├─ Use Budget System: ✓
├─ Total Budget: 500 (early), 1500 (late)
└─ Budget Overrides Count: ✓

Expected: Balanced enemy composition
```

---

## Common Migration Issues

### Issue: "IPoolableEnemy not found"
**Solution:** Make sure you added `IPoolableEnemy.cs` to your project

### Issue: Existing waves spawn wrong counts
**Solution:** Disable "Use Difficulty Curve" on those levels

### Issue: Budget warnings in console
**Solution:** Increase wave budgets or disable budget system

### Issue: Enemies still have old bugs
**Solution:** Verify you implemented `OnPoolSpawn` correctly with all resets

### Issue: Performance worse after upgrade
**Solution:** 
1. Enable Spawn Throttling
2. Lower MaxConcurrentEnemies
3. Ensure `navAgent.enabled = false` in `OnPoolDespawn`

---

## Rollback Plan (If Needed)

If you encounter critical issues:

### Option A: Disable New Features
```
LevelWaveSettings:
├─ Use Difficulty Curve: ✗
├─ Use Spawn Throttling: ✗

WaveData:
└─ Use Budget System: ✗

Result: System behaves like old version
```

### Option B: Revert Files
```bash
# If using Git:
git checkout backup-before-wave-upgrade
git checkout master LevelWaveSettings.cs
git checkout master WaveData.cs
git checkout master SpawnGroup.cs
```

### Option C: Full Rollback
Restore your backup folder from Step 1.

---

## Testing Checklist

After migration, verify:

### Functionality Tests:
- [ ] All existing levels load without errors
- [ ] Waves spawn at correct times
- [ ] Enemy counts are correct (if curves disabled)
- [ ] Enemies behave normally
- [ ] Enemies die and respawn correctly
- [ ] UI updates properly

### Performance Tests:
- [ ] FPS stable in heavy waves
- [ ] No frame spikes during spawns
- [ ] Memory usage reasonable
- [ ] No pooling memory leaks

### New Features Tests:
- [ ] Difficulty curves scale correctly
- [ ] Budget system calculates properly
- [ ] Throttling prevents over-spawn
- [ ] Pool safety button reports correctly

---

## Post-Migration Optimization

### Week 1: Monitor and Adjust
1. Play through all levels
2. Watch console for warnings
3. Note FPS issues
4. Adjust throttling settings

### Week 2: Enable Features Gradually
1. Enable throttling on all levels
2. Test with real players
3. Gather feedback on difficulty
4. Adjust curves as needed

### Week 3: Fine-Tune Budgets
1. Convert one wave at a time to budget system
2. Balance enemy composition
3. Test edge cases
4. Document optimal settings

---

## Getting Help

### Debug Checklist:
1. Check console for errors/warnings
2. Use "Validate All Waves" button
3. Use "Check Enemy Pool Safety" button
4. Enable debug logging in WaveManager
5. Profile with Unity Profiler

### Common Debug Commands:
```csharp
// In WaveManager:
[SerializeField] private bool debugMode = true;

// Logs:
// - Wave start/end events
// - Spawn operations
// - Budget calculations
// - Throttling status
```

---

## Success Metrics

You've successfully migrated when:
- ✓ All levels load without errors
- ✓ FPS is stable or improved
- ✓ "Check Enemy Pool Safety" shows all green
- ✓ "Validate All Waves" passes
- ✓ Gameplay feels as good or better
- ✓ New features work as expected (if enabled)

---

## Timeline Summary

| Task | Time | Priority |
|------|------|----------|
| Backup Project | 5 min | Critical |
| Update Scripts | 10 min | Critical |
| Check Assets | 5 min | Critical |
| Implement Interface | 30 min | Critical |
| Validate | 5 min | Critical |
| Enable Features | 10 min | Optional |
| **Total (Minimum)** | **55 min** | |
| **Total (Full)** | **65 min** | |

---

## Next Steps

After successful migration:
1. Read `WAVE_SYSTEM_GUIDE.md` for full feature documentation
2. Experiment with difficulty curves on a test level
3. Try budget system on a new level
4. Share your settings with the team
5. Document your optimal configurations

---

**Questions?** Check `QUICK_REFERENCE.md` for common solutions.

**Need Examples?** See `ExampleZombieEnemy.cs` for reference implementation.
