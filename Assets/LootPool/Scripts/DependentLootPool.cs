using System.Collections.Generic;
using UnityEngine;

namespace LootSystem
{
    [CreateAssetMenu(fileName = "DependentLootPool", menuName = "Scriptable Objects/Loot System/Dependent Loot Pool")]
    public class DependentLootPool : LootPool
    {
        protected override List<int> SelectHits(int numberOfPulls, IRandomProvider random)
        {
            List<int> hits = new List<int>();

            for (int n = 0; n < numberOfPulls; n++)
            {
                float value = random.NextFloat();
                float curSum = 0;

                for (int i = 0; i < lootPool.Count; i++)
                {
                    curSum += lootPool[i].weight;
                    if (curSum >= value)
                    {
                        hits.Add(i);
                        break;
                    }
                }
            }

            return hits;
        }

        /// <summary>
        /// Validate the weights of the dependent pool list
        /// </summary>
        /// <param name="changedIndex">The index of the item which had the weight changed</param>
        /// <param name="newWeight">The new weight value of the item</param>
        public void ValidateWeights(int changedIndex, float newWeight)
        {
            float maxAllowed = CalculateMaxAllowed(changedIndex);

            lootPool[changedIndex].weight = newWeight;

            if (newWeight > maxAllowed)
            {
                float diff = newWeight - maxAllowed;
                AdjustOtherWeights(changedIndex, diff);
            }
        }

        /// <summary>
        /// Calculate the max value which a weight should be allowed to change
        /// </summary>
        /// <param name="changedIndex">The index of the item which had the weight changed</param>
        /// <returns>The max allowed value for the weight in the <paramref name="changedIndex"/> index</returns>
        protected float CalculateMaxAllowed(int changedIndex)
        {
            float maxAllowed = 1f;

            for (int i = 0; i < lootPool.Count; i++)
            {
                if (changedIndex == i)
                    continue;

                maxAllowed -= lootPool[i].weight;
            }

            return maxAllowed;
        }

        /// <summary>
        /// Adjust the weight of the other indexes in the dependent list
        /// </summary>
        /// <param name="changedIndex">The index of the item which had the weight changed</param>
        /// <param name="amountToSubtract">The total amount which the other weights has to be adjusted</param>
        protected void AdjustOtherWeights(int changedIndex, float amountToSubtract)
        {
            int validIndexCount = ValidIndexCount(changedIndex);
            if (validIndexCount == 0)
                return;

            float amountForEach = amountToSubtract / validIndexCount;
            float remaining = 0f;

            for (int i = 0; i < lootPool.Count; i++)
            {
                if (changedIndex == i || lootPool[i].weight <= 0f)
                    continue;

                lootPool[i].weight -= amountForEach;

                if (lootPool[i].weight < 0f)
                {
                    remaining += Mathf.Abs(lootPool[i].weight);
                    lootPool[i].weight = 0f;
                }
            }

            if (remaining > 0f)
                AdjustOtherWeights(changedIndex, remaining);
        }

        /// <summary>
        /// Calculate how many items in the dependent list can have their weight changed
        /// </summary>
        /// <param name="changedIndex">The index of the item which had the weight changed</param>
        /// <returns>The number of the items which can have their weight changed</returns>
        protected int ValidIndexCount(int changedIndex)
        {
            int count = 0;

            for (int i = 0; i < lootPool.Count; i++)
            {
                if (changedIndex == i || lootPool[i].weight <= 0f)
                    continue;

                count++;
            }

            return count;
        }
    }
}
