using System;
using System.Collections.Generic;
using UnityEngine;

namespace LootSystem
{
    /// <summary>
    /// Concrete implementation of a LootReward.
    /// Drops a prefab as reward.
    /// </summary>
    [Serializable]
	public class PrefabReward : LootReward
	{
        /// <summary>
        /// The GameObject representing this item
        /// </summary>
		public GameObject prefab;
        /// <summary>
        /// The minimum amount of copies it should reward when pulled from the pool
        /// </summary>
        [Min(0)] public int minCountItem;
        /// <summary>
        /// The maximum amount of copies it should reward when pulled from the pool
        /// </summary>
        [Min(0)] public int maxCountItem;

        public override string DisplayName => prefab != null ? prefab.name : "(missing prefab)";

        public override bool IsValid => prefab != null;

        public override void ResolveReward(IRandomProvider random, int curDepth, List<LootDrop> output)
        {
            int amount = random.NextInt(minCountItem, maxCountItem + 1);
            output.Add(new LootDrop(this, amount));
        }
    }
}