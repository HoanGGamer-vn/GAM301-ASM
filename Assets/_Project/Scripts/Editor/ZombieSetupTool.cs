using UnityEngine;
using UnityEditor;

/// <summary>
/// Simple tool: Select zombie prefab → Right-click → Setup For Tower Targeting
/// </summary>
public class ZombieSetupTool : Editor
{
    [MenuItem("GameObject/Tower Defense/Setup Zombie For Tower Targeting", false, 0)]
    private static void SetupZombie()
    {
        GameObject zombie = Selection.activeGameObject;
        
        if (zombie == null)
        {
            EditorUtility.DisplayDialog("Error", "Hãy chọn Zombie prefab trước!", "OK");
            return;
        }

        // 1. Add Rigidbody
        Rigidbody rb = zombie.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = zombie.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            Debug.Log("✅ Added Rigidbody");
        }

        // 2. Add CapsuleCollider for tower targeting
        CapsuleCollider col = zombie.GetComponent<CapsuleCollider>();
        if (col == null)
        {
            col = zombie.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 1f, 0);
            col.radius = 0.4f;
            col.height = 2f;
            col.isTrigger = false;
            Debug.Log("✅ Added CapsuleCollider");
        }

        // 3. Add ZombieTargetAdapter
        ZombieTargetAdapter adapter = zombie.GetComponent<ZombieTargetAdapter>();
        if (adapter == null)
        {
            adapter = zombie.AddComponent<ZombieTargetAdapter>();
            Debug.Log("✅ Added ZombieTargetAdapter");
            Debug.LogWarning("⚠️ Nhớ assign Enemy.asset vào Enemy Alignment field!");
        }

        EditorUtility.SetDirty(zombie);
        
        EditorUtility.DisplayDialog("Complete!", 
            "Setup xong!\n\n" +
            "Nhớ làm 1 việc cuối:\n" +
            "▶ Assign Enemy.asset vào ZombieTargetAdapter\n" +
            "   (Enemy Alignment field)\n\n" +
            "Path: Assets/UnityTechnologies/TowerDefenseTemplate/Data/Alignments/Enemy.asset", 
            "OK");
    }

    [MenuItem("GameObject/Tower Defense/Setup Zombie For Tower Targeting", true)]
    private static bool ValidateSetupZombie()
    {
        return Selection.activeGameObject != null;
    }
}
