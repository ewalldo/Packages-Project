using UnityEngine;

namespace LootSystem
{
    /// <summary>
    /// Class to hold reference to one entry in the LootPool.
    /// It contains information about their drop chance, the specific reward, and how many of the reward the pool should give if selected
    /// </summary>
    [System.Serializable]
    public class LootPoolItem
    {
        /// <summary>
        /// The chance of this item being pulled from the pool
        /// </summary>
        [Range(0f, 1f)] public float weight;
        /// <summary>
        /// What this item drops (a prefab, a nested pool, a custom reward, ...)
        /// </summary>
        [SerializeReference] public LootReward reward;

        /// <summary>
        /// Instantiate a new loot item with the default values
        /// </summary>
        public LootPoolItem()
            : this(0, null) { }

        /// <summary>
        /// Instantiate a new loot item
        /// </summary>
        /// <param name="weight">The chance of this item being pulled from the pool</param>
        /// <param name="reward">Which reward this item drops</param>
        public LootPoolItem(float weight, LootReward reward)
        {
            this.weight = Mathf.Clamp01(weight);
            this.reward = reward;
        }
    }
}
