using UnityEngine;

namespace AkilaFPS.WaveSystem
{
    /// <summary>
    /// Interface for objects that can be pooled by the WaveManager.
    /// Any enemy prefab used in the wave system must implement this interface.
    /// </summary>
    public interface IPoolable
    {
        /// <summary>
        /// Called when the object is retrieved from the pool.
        /// Use this to reset the object to its initial state.
        /// </summary>
        /// <param name="spawnPosition">Position where the object should be spawned</param>
        /// <param name="spawnRotation">Rotation for the spawned object</param>
        /// <param name="difficultyMultiplier">Difficulty scaling multiplier</param>
        void OnSpawnedFromPool(Vector3 spawnPosition, Quaternion spawnRotation, float difficultyMultiplier);

        /// <summary>
        /// Called when the object is returned to the pool.
        /// Use this to clean up, disable components, etc.
        /// </summary>
        void OnReturnedToPool();

        /// <summary>
        /// Returns the GameObject associated with this poolable object.
        /// </summary>
        GameObject GetGameObject();
    }
}
