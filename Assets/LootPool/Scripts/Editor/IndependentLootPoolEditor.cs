using System.Collections.Generic;
using UnityEditor;
using UnityEngine.UIElements;

namespace LootSystem
{
    [CustomEditor(typeof(IndependentLootPool))]
    public class IndependentLootPoolEditor : LootPoolEditor
    {
        protected override void OnWeightChanged(int index, float newWeight, VisualElement row)
        {
            // On an Independent Loot Pool, weights are unrelated to each other, so write the value straight back.
            SerializedProperty element = lootListProperty.GetArrayElementAtIndex(index);
            element.FindPropertyRelative(nameof(LootPoolItem.weight)).floatValue = newWeight;
            serializedObject.ApplyModifiedProperties();

            UpdatePercentLabel(row, newWeight);
            RefreshVisualization();
        }

        protected override void RefreshVisualization()
        {
            if (visualizationContainer == null)
                return;

            visualizationContainer.Clear();

            IReadOnlyList<LootPoolItem> items = lootPool.LootPoolList;

            if (items.Count == 0)
            {
                visualizationContainer.Add(new HelpBox("The loot pool is currently empty.", HelpBoxMessageType.Info));
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                LootReward reward = items[i].reward;
                if (reward == null || !reward.IsValid)
                {
                    visualizationContainer.Add(new HelpBox($"Loot item at index {i}: reward not configured.", HelpBoxMessageType.Warning));
                    continue;
                }

                visualizationContainer.Add(BuildBar(reward.DisplayName, items[i].weight, $"{items[i].weight * 100f:0.#}%", StyleUtils.GetItemColor(i)));
            }

            visualizationContainer.Add(new HelpBox("Each item rolls independently, so the chances do not need to add up to 100%.", HelpBoxMessageType.Info));
        }
    }
}