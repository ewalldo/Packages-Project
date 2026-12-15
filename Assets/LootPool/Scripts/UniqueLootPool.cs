using System.Collections.Generic;
using UnityEngine;

namespace LootSystem
{
    [CreateAssetMenu(fileName = "UniqueLootPool", menuName = "Scriptable Objects/Loot System/Unique Loot Pool")]
    public class UniqueLootPool : DependentLootPool
    {
        protected override List<int> SelectHits(int numberOfPulls, IRandomProvider random)
        {
            HashSet<int> candidates = new HashSet<int>();
            for (int i = 0; i < lootPool.Count; i++)
                candidates.Add(i);

            List<int> hits = new List<int>();

            int draws = Mathf.Min(numberOfPulls, candidates.Count);
            for (int d = 0; d < draws; d++)
            {
                int pick = PickFromCandidates(candidates, random);
                if (pick < 0)
                    break;

                hits.Add(pick);
                candidates.Remove(pick);
            }


            return hits;
        }

        private int PickFromCandidates(HashSet<int> candidates, IRandomProvider rng)
        {
            if (candidates.Count == 0)
                return -1;

            float total = 0f;
            foreach (int c in candidates)
                total += lootPool[c].weight;

            if (total <= 0f)
                return rng.NextInt(0, candidates.Count);

            float roll = rng.NextFloat() * total;
            float sum = 0f;
            foreach (int c in candidates)
            {
                sum += lootPool[c].weight;
                if (roll < sum)
                    return c;
            }

            return -1;
        }
    }
}