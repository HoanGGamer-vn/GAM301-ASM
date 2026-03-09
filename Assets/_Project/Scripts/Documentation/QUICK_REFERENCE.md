# Wave System - Quick Reference Card

## 🎯 For Designers: 5-Minute Setup

### Setup New Level
1. **Create Level Wave Settings**
   - Right-click in Project → Create → Akila FPS → Level Wave Settings
   - Name it: `Level_XX_Waves`

2. **Configure Basic Settings**
   ```
   Level Name: "Desert Assault"
   Enable Difficulty Scaling: ✓
   Difficulty Curve: Start 1.0 → End 2.0
   ```

3. **Add First Wave**
   - Click "+" button in Waves list
   - Wave Name: "Wave 1"
   - Add spawn groups with enemy prefabs

### Budget System Quick Guide

**Enemy Costs (Guidelines):**
```
Basic Zombie:    10 points
Fast Runner:     15 points
Dog:             30 points
Soldier:         40 points
Heavy Gunner:    80 points
Elite Soldier:   120 points
Mini-Boss:       200 points
Boss:            500 points
```

**Wave Budgets (Guidelines):**
```
Early Waves (1-3):     300-500 points
Mid Waves (4-7):       700-1200 points
Late Waves (8-10):     1500-2500 points
Boss Waves:            Match boss cost + some adds
```

**Example Wave Setup:**
```
Wave 5 - Budget: 1000
├─ Basic Zombies (10) × 40 = 400
├─ Fast Runners (15) × 20 = 300
├─ Soldiers (40) × 5 = 200
└─ Heavy Gunner (80) × 1 = 80
TOTAL: 980/1000 ✓
```

### Difficulty Curve Presets

**Easy Mode:**
```
Wave 1: 1.0x enemies
Wave 10: 1.5x enemies
Curve: Linear or slight S-curve
```

**Normal Mode:**
```
Wave 1: 1.0x enemies
Wave 10: 2.0x enemies
Curve: S-curve (slow start, ramp up)
```

**Hard Mode:**
```
Wave 1: 1.2x enemies
Wave 10: 3.0x enemies
Curve: Exponential (brutal finale)
```

### Spawn Throttling Settings

**For Mobile:**
```
Max Concurrent Enemies: 30
Min Spawn Interval: 0.15s
```

**For Console:**
```
Max Concurrent Enemies: 50
Min Spawn Interval: 0.10s
```

**For PC:**
```
Max Concurrent Enemies: 75-100
Min Spawn Interval: 0.08s
```

### Inspector Buttons

**Validate All Waves** - Check for errors before testing  
**Check Enemy Pool Safety** - Verify all enemies have proper reset  
**Clear All Waves** - Delete all waves (use with caution!)

---

## 🔧 For Programmers: Implementation Checklist

### Enemy Script Requirements
```csharp
using AkilaFPS.WaveSystem;

public class MyEnemy : MonoBehaviour, IPoolableEnemy
{
    [SerializeField] private int cost = 10;
    private Damageable damageable;
    private NavMeshAgent navAgent;
    private Animator animator;
    
    public int Cost => cost;
    
    public void OnPoolSpawn()
    {
        // RESET EVERYTHING:
        damageable.health = damageable.maxHealth;
        damageable.DeadConfirmed = false;
        navAgent.enabled = true;
        navAgent.ResetPath();
        animator.Rebind();
        gameObject.SetActive(true);
    }
    
    public void OnPoolDespawn()
    {
        // DISABLE EXPENSIVE COMPONENTS:
        navAgent.enabled = false;
        StopAllCoroutines();
        gameObject.SetActive(false);
    }
}
```

### Critical: NavMeshAgent Pooling
```csharp
// ❌ WRONG: Agent stays active when pooled = CPU waste
OnPoolDespawn() { }  // Does nothing

// ✓ CORRECT: Agent disabled to save CPU
OnPoolDespawn() 
{ 
    navAgent.enabled = false;  // Essential!
    navAgent.isStopped = true;
}
```

### Testing Checklist
- [ ] Enemy spawns with full health
- [ ] Enemy moves correctly
- [ ] Enemy animations play
- [ ] Enemy can be damaged
- [ ] Enemy dies properly
- [ ] Enemy resets when respawned
- [ ] No console errors
- [ ] FPS stays stable with max enemies

---

## 📊 Common Configurations

### Horde Mode (Endless waves)
```
Difficulty Curve: Exponential (0,1) → (1,5)
Budget Scaling: Aggressive
Each wave: +200 budget
Max Concurrent: 100
```

### Boss Rush Mode
```
Difficulty Curve: Flat 1.0
Budget: Exactly boss cost per wave
Boss Cost: 500-1000 each
Max Concurrent: 20 (just bosses)
```

### Survival Mode
```
Difficulty Curve: Linear (0,1) → (1,2)
Budget: Fixed 1000 per wave
Throttling: Strict (Max 40)
Focus: Long-term sustainability
```

### Mixed Assault
```
Difficulty Curve: S-Curve
Budget: Variable per wave type
Wave Types: Swarm → Elite → Mixed → Boss
Max Concurrent: 60
```

---

## 🐛 Quick Troubleshooting

| Problem | Solution |
|---------|----------|
| Enemies spawn with 0 HP | Reset `DeadConfirmed = false` in `OnPoolSpawn` |
| Enemies don't move | Enable `navAgent` in `OnPoolSpawn` |
| FPS drops | Lower `MaxConcurrentEnemies` or increase `MinSpawnInterval` |
| Too many enemies | Enable Budget System and set lower budgets |
| Budget warnings | Increase wave budget or lower enemy costs |
| Enemies stuck in death pose | Call `animator.Rebind()` in `OnPoolSpawn` |
| Can't hit enemies | Re-enable all colliders in `OnPoolSpawn` |

---

## 📈 Statistics at a Glance

**Check These in Inspector:**
- **Total Enemies (Scaled)** - See how difficulty curve affects totals
- **Peak Concurrent Enemies** - Must be < MaxConcurrentEnemies
- **Est. Total Duration** - Level playtime estimate
- **Budget Status** - ✓ Under Budget or ⚠ Over Budget

---

## 💡 Pro Tips

1. **Start Conservative**: Begin with low budgets and scale up after testing
2. **Test on Min Spec**: Always test on your minimum target hardware
3. **Use Budget Validation**: Click "Validate All Waves" after every change
4. **Profile First**: Use Unity Profiler to find actual bottlenecks
5. **Iterate Quickly**: Difficulty curves let you tweak without manual edits
6. **Pool Safety Critical**: Always implement `IPoolableEnemy` - no exceptions!
7. **Leave Budget Headroom**: Don't use exactly 100% of budget (leave ~10%)
8. **Test Pool Rounds**: Spawn → Kill → Respawn and verify state

---

## 🔗 Related Files

- **LevelWaveSettings.cs** - Main configuration asset
- **WaveData.cs** - Individual wave configuration
- **SpawnGroup.cs** - Spawn group with budget system
- **IPoolableEnemy.cs** - Interface for pool safety
- **ExampleZombieEnemy.cs** - Reference implementation
- **WAVE_SYSTEM_GUIDE.md** - Full documentation

---

**Quick Help:**
1. Select LevelWaveSettings asset
2. Click "Validate All Waves" button
3. Click "Check Enemy Pool Safety" button
4. Fix any red errors in console
5. Test in Play Mode

**Need More Help?** Read the full guide: `WAVE_SYSTEM_GUIDE.md`
