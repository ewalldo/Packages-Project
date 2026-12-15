using System;
using System.Collections.Generic;
using UnityEngine;

namespace LootSystem
{
    public abstract class LootPool : ScriptableObject
    {
        [SerializeField] protected List<LootPoolItem> lootPool = new List<LootPoolItem>();

        /// <summary>
        /// Safety limit for recursion through nested loot pools.
        /// </summary>
        public const int MaxNestingDepth = 10;

        public IReadOnlyList<LootPoolItem> LootPoolList => lootPool;

        /// <summary>
        /// Pull loot from the loot pool using a unseeded random source
        /// </summary>
        /// <param name="numberOfPulls">How many times it should pull from the pool</param>
        /// <returns>List of LootDrop containing the pulled loot information</returns>
        public List<LootDrop> PullLoot(int numberOfPulls)
        {
            return PullLoot(numberOfPulls, UnityRandomProvider.Shared);
        }

        /// <summary>
        /// Pull loot from the loot pool using a fixed seed. The same seed always produces the same result.
        /// </summary>
        /// <param name="numberOfPulls">How many times it should pull from the pool</param>
        /// <param name="seed">The seed value for the random number generator</param>
        /// <returns>List of LootDrop containing the pulled loot information</returns>
        public List<LootDrop> PullLoot(int numberOfPulls, int seed)
        {
            return PullLoot(numberOfPulls, new SeededRandomProvider(seed));
        }

        /// <summary>
        /// Pull loot from the loot pool using the supplied random source
        /// </summary>
        /// <param name="numberOfPulls">How many times it should pull from the pool</param>
        /// <param name="random">The source for the random number generator, defaults to <see cref="UnityRandomProvider"/> when null</param>
        /// <returns>List of LootDrop containing the pulled loot information</returns>
        public List<LootDrop> PullLoot(int numberOfPulls, IRandomProvider random)
        {
            if (numberOfPulls <= 0)
                throw new ArgumentException(nameof(numberOfPulls), "Number of pulls should be a value greater than zero.");

            List<LootDrop> pulledLoot = new List<LootDrop>();
            IRandomProvider rng = random ?? UnityRandomProvider.Shared;

            PullInto(numberOfPulls, rng, 0, pulledLoot);

            return pulledLoot;
        }

        /// <summary>
        /// Pulls and spawn the loot directly from the loot pool. Prefab rewards are instantiated, while other rewards are ignored.
        /// The offset is applied uniformly to all axes.
        /// </summary>
        /// <param name="numberOfPulls">How many times it should pull from the loot list</param>
        /// <param name="spawnPosition">The central position where the loot will be spawned</param>
        /// <param name="offsetRange">The offset range from the <paramref name="spawnPosition"/> (calculated independent for each item)</param>
        /// <param name="rotation">The rotation for the spawned loot. When null, the prefab's own rotation is kept</param>
        /// <param name="spawnParent">The transform parent for the spawned loot</param>
        /// <param name="random">The source for the random number generator, defaults to <see cref="UnityRandomProvider"/> when null</param>
        public List<GameObject> SpawnDrop(int numberOfPulls, Vector3 spawnPosition, float offsetRange, Quaternion? rotation = null, Transform spawnParent = null, IRandomProvider random = null)
        {
            return SpawnDrop(numberOfPulls, spawnPosition, new Vector3(offsetRange, offsetRange, offsetRange), rotation, spawnParent, random);
        }

        /// <summary>
        /// Pulls and spawn the loot directly from the loot pool. Prefab rewards are instantiated, while other rewards are ignored.
        /// No offset is applied.
        /// </summary>
        /// <param name="numberOfPulls">How many times it should pull from the loot list</param>
        /// <param name="spawnPosition">The central position where the loot will be spawned</param>
        /// <param name="rotation">The rotation for the spawned loot. When null, the prefab's own rotation is kept</param>
        /// <param name="spawnParent">The transform parent for the spawned loot</param>
        /// <param name="random">The source for the random number generator, defaults to <see cref="UnityRandomProvider"/> when null</param>
        public List<GameObject> SpawnDrop(int numberOfPulls, Vector3 spawnPosition, Quaternion? rotation = null, Transform spawnParent = null, IRandomProvider random = null)
        {
            return SpawnDrop(numberOfPulls, spawnPosition, Vector3.zero, rotation, spawnParent, random);
        }

        /// <summary>
        /// Pulls and spawn the loot directly from the loot pool. Prefab rewards are instantiated, while other rewards are ignored.
        /// </summary>
        /// <param name="numberOfPulls">How many times it should pull from the loot list</param>
        /// <param name="spawnPosition">The central position where the loot will be spawned</param>
        /// <param name="offsetRange">The offset range from the <paramref name="spawnPosition"/> (calculated independent for each item)</param>
        /// <param name="rotation">The rotation for the spawned loot. When null, the prefab's own rotation is kept</param>
        /// <param name="spawnParent">The transform parent for the spawned loot</param>
        /// <param name="random">The source for the random number generator, defaults to <see cref="UnityRandomProvider"/> when null</param>
        /// <returns>The list of spawned instances of the loot</returns>
        public List<GameObject> SpawnDrop(int numberOfPulls, Vector3 spawnPosition, Vector3 offsetRange, Quaternion? rotation = null, Transform spawnParent = null, IRandomProvider random = null)
        {
            IRandomProvider rng = random ?? UnityRandomProvider.Shared;

            List<LootDrop> pulledLoot = PullLoot(numberOfPulls, rng);
            List<GameObject> spawned = new List<GameObject>();

            foreach (LootDrop drop in pulledLoot)
            {
                if (drop.Reward is PrefabReward prefabReward && prefabReward != null)
                {
                    for (int i = 0; i < drop.Amount; i++)
                    {
                        GameObject spawnedLoot = Instantiate(prefabReward.prefab, spawnParent);
                        spawnedLoot.transform.position = new Vector3(
                            spawnPosition.x + rng.NextFloat(-offsetRange.x, offsetRange.x),
                            spawnPosition.y + rng.NextFloat(-offsetRange.y, offsetRange.y),
                            spawnPosition.z + rng.NextFloat(-offsetRange.z, offsetRange.z));

                        if (rotation.HasValue)
                            spawnedLoot.transform.rotation = rotation.Value;

                        spawned.Add(spawnedLoot);
                    }
                }
            }

            return spawned;
        }

        protected void ResolveReward(LootReward reward, IRandomProvider random, int curDepth, List<LootDrop> output)
        {
            if (reward == null || !reward.IsValid)
                return;

            reward.ResolveReward(random, curDepth, output);
        }

        internal void PullInto(int numberOfPulls, IRandomProvider random, int curDepth, List<LootDrop> output)
        {
            List<int> hits = SelectHits(numberOfPulls, random);

            foreach (int hit in hits)
            {
                LootPoolItem pulledItem = lootPool[hit];
                ResolveReward(pulledItem.reward, random, curDepth + 1, output);
            }
        }

        private void OnValidate()
        {
            ValidateMinMax(lootPool);
        }

        /// <summary>
        /// Validate changes on the min/max of each item (number can't be negative and min can be larger than max)
        /// </summary>
        /// <param name="lootItems">The list of pool items to validate</param>
        private void ValidateMinMax(List<LootPoolItem> lootItems)
        {
            foreach (LootPoolItem item in lootItems)
            {
                if (item.reward is PrefabReward prefabReward)
                {
                    if (prefabReward.minCountItem < 0)
                        prefabReward.minCountItem = 0;
                    if (prefabReward.maxCountItem < 0)
                        prefabReward.maxCountItem = 0;

                    if (prefabReward.minCountItem > prefabReward.maxCountItem)
                    {
                        prefabReward.maxCountItem = prefabReward.minCountItem;
                    }
                }
            }
        }

        /// <summary>
        /// Selects the item indices that dropped for the specified number of pulls
        /// </summary>
        /// <returns>List containing the selected item indices</returns>
        protected abstract List<int> SelectHits(int numberOfPulls, IRandomProvider random);

        public static string GetNameOfLootPool => nameof(lootPool);
    }
}
