using UnityEngine;
using ActionGameFramework.Health;

/// <summary>
/// Debug script to test tower targeting system.
/// Add this to a zombie to see what's happening.
/// </summary>
public class TowerTargetingDebug : MonoBehaviour
{
    [Header("Debug Info")]
    [SerializeField] private bool showLogs = true;
    
    private ZombieTargetAdapter targetAdapter;
    private Collider[] colliders;

    private void Start()
    {
        targetAdapter = GetComponent<ZombieTargetAdapter>();
        colliders = GetComponents<Collider>();

        if (showLogs)
        {
            Debug.Log($"=== ZOMBIE SETUP CHECK: {gameObject.name} ===");
            Debug.Log($"Layer: {gameObject.layer} ({LayerMask.LayerToName(gameObject.layer)})");
            Debug.Log($"ZombieTargetAdapter: {(targetAdapter != null ? "✅ Found" : "❌ Missing")}");
            
            if (targetAdapter != null && targetAdapter.configuration != null)
            {
                var alignment = targetAdapter.configuration.alignmentProvider;
                Debug.Log($"Alignment: {(alignment != null ? "✅ Has Enemy alignment" : "❌ No alignment")}");
            }

            Debug.Log($"Colliders: {colliders.Length}");
            foreach (var col in colliders)
            {
                Debug.Log($"  - {col.GetType().Name}: isTrigger={col.isTrigger}, enabled={col.enabled}");
            }
            Debug.Log("==================");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (showLogs)
        {
            Debug.Log($"[{gameObject.name}] OnTriggerEnter with: {other.gameObject.name} (Layer: {other.gameObject.layer})");
            
            // Check if it's a tower
            var targetter = other.GetComponent<TowerDefense.Targetting.Targetter>();
            if (targetter != null)
            {
                Debug.Log($"✅ Entered TOWER trigger! Tower alignment: {targetter.alignment}");
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (showLogs)
        {
            Debug.Log($"[{gameObject.name}] OnCollisionEnter with: {collision.gameObject.name}");
        }
    }
}
