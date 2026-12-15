using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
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

        protected override void RunSimulation(int pulls, bool useSeed, int seed)
        {
            simulationResults.Clear();

            pulls = Mathf.Clamp(pulls, 1, 1_000_000);
            List<LootDrop> drops = useSeed ? lootPool.PullLoot(pulls, seed) : lootPool.PullLoot(pulls);

            // Keep track of how many times a specific reward was selected
            Dictionary<string, int> totalSelected = new Dictionary<string, int>();
            // Keep track of the amount for each specific reward
            Dictionary<string, int> totalAmount = new Dictionary<string, int>();

            foreach (LootDrop drop in drops)
            {
                string name = drop.Reward != null ? drop.Reward.DisplayName : "(none)";
                if (!totalSelected.ContainsKey(name))
                {
                    totalSelected[name] = 0;
                    totalAmount[name] = 0;
                }
                totalSelected[name]++;
                totalAmount[name] += drop.Amount;
            }

            simulationResults.Add(new Label($"{pulls} pulls produced the following item(s).")
            {
                style = { marginBottom = 6, opacity = 0.75f, unityTextAlign = TextAnchor.MiddleCenter }
            });

            if (drops.Count == 0)
            {
                simulationResults.Add(new HelpBox("No items dropped in this simulation.", HelpBoxMessageType.Info));
                return;
            }

            for (int i = 0; i < lootPool.LootPoolList.Count; i++)
            {
                string name = lootPool.LootPoolList[i].reward.DisplayName;

                if (!totalSelected.ContainsKey(name))
                {
                    simulationResults.Add(BuildBar(name, 0f, $"Pulled 0/{pulls}", StyleUtils.GetItemColor(i)));
                }
                else
                {
                    float avgPerPull = (float)totalSelected[name] / pulls;
                    float amountPerPull = (float)totalAmount[name] / totalSelected[name];
                    simulationResults.Add(BuildBar(name, avgPerPull, $"{totalSelected[name]}/{pulls} - ({amountPerPull:0.##}/pull)", StyleUtils.GetItemColor(i)));
                }
            }
        }
    }
}