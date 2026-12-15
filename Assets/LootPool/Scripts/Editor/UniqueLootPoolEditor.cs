using System.Collections.Generic;
using UnityEditor;
using UnityEngine.UIElements;

namespace LootSystem
{
    [CustomEditor(typeof(UniqueLootPool))]
    public class UniqueLootPoolEditor : DependentLootPoolEditor
    {
        private IntegerField uniqueField;

        protected override void BuildExtraSimulationOptions(VisualElement container)
        {
            uniqueField = new IntegerField("Unique items per pull") { value = 2, tooltip="Number of unique items to pull on each simulation step" };
            container.Add(uniqueField);
        }

        protected override List<LootDrop> RunOneSimulation(bool useSeed, int seed)
        {
            int draws = uniqueField.value;
            return useSeed ? lootPool.PullLoot(draws, seed) : lootPool.PullLoot(draws);
        }
    }
}