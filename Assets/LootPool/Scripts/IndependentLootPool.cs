using System.Collections.Generic;
using UnityEngine;

namespace LootSystem
{
    [CreateAssetMenu(fileName = "IndependentLootPool", menuName = "Scriptable Objects/Loot System/Independent Loot Pool")]
    public class IndependentLootPool : LootPool
    {
        protected override List<int> SelectHits(int numberOfPulls, IRandomProvider random)
        {
            List<int> hits = new List<int>();

            for (int n = 0; n < numberOfPulls; n++)
            {
                for (int i = 0; i < lootPool.Count; i++)
                {
                    float value = random.NextFloat();

                    if (value <= lootPool[i].weight)
                        hits.Add(i);
                }
            }

            return hits;
        }
    }
}
