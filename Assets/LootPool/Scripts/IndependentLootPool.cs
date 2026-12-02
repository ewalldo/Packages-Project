using System.Collections.Generic;
using UnityEngine;

namespace LootSystem
{
    [CreateAssetMenu(fileName = "IndependentLootPool", menuName = "Scriptable Objects/Loot System/Independent Loot Pool")]
    public class IndependentLootPool : LootPool
    {
        protected override List<int> SelectHits(List<LootPoolItem> lootItems, IRandomProvider random)
        {
            List<int> hits = new List<int>();

            for (int i = 0; i < lootItems.Count; i++)
            {
                float value = random.NextFloat();

                if (value <= lootItems[i].weight)
                    hits.Add(i);
            }

            return hits;
        }
    }
}
