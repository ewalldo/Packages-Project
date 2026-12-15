using Codice.CM.Common;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace LootSystem
{
    [CustomEditor(typeof(DependentLootPool))]
    public class DependentLootPoolEditor : LootPoolEditor
    {
        private DependentLootPool dependentLootPool;

        protected override void OnWeightChanged(int index, float newWeight, VisualElement row)
        {
            EnsureTarget();

            // ValidateWeights redistributes the other items' weights and mutates the ScriptableObject directly bypassing the SerializedObject flow.
            // Record the object for undo and mark it dirty ourselves, otherwise the change is neither undoable or saved to disk.
            Undo.RecordObject(dependentLootPool, "Change Loot Drop Chance");
            dependentLootPool.ValidateWeights(index, newWeight);
            EditorUtility.SetDirty(dependentLootPool);
            serializedObject.Update();

            UpdatePercentLabel(row, dependentLootPool.LootPoolList[index].weight);
            RefreshVisualization();
            listView.schedule.Execute(() => listView.RefreshItems());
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

            List<PieChartElement.Slice>  slices = new List<PieChartElement.Slice>();
            float total = 0f;
            bool hasInvalid = false;

            for (int i = 0; i < items.Count; i++)
            {
                total += items[i].weight;

                LootReward reward = items[i].reward;
                if (reward == null || !reward.IsValid)
                {
                    hasInvalid = true;
                    continue;
                }

                if (items[i].weight <= 0f)
                    continue;

                slices.Add(new PieChartElement.Slice
                {
                    label = $"{reward.DisplayName}  ({items[i].weight * 100f:0.#}%)",
                    value = items[i].weight,
                    color = StyleUtils.GetItemColor(i)
                });
            }

            float noDrop = Mathf.Clamp01(1f - total);
            if (noDrop > 0.001f) // Ignore sub-0.1% remainders: they are almost always floating-point residue from weight redistribution
            {
                slices.Add(new PieChartElement.Slice
                {
                    label = $"No drop  ({noDrop * 100f:0.#}%)",
                    value = noDrop,
                    color = StyleUtils.NoDropColor
                });
            }

            PieChartElement pie = new PieChartElement();
            pie.SetSlices(slices);
            visualizationContainer.Add(pie);

            if (hasInvalid)
                visualizationContainer.Add(new HelpBox("One or more loot items have no reward configured and are excluded from the chart.", HelpBoxMessageType.Warning));

            if (total > 1.0001f)
                visualizationContainer.Add(new HelpBox($"Total drop chance is {total * 100f:0.#}%, over 100%. Chances are shown relative to the total.", HelpBoxMessageType.Warning));
        }

        protected override void BuildToolbar(VisualElement container)
        {
            container.style.flexDirection = FlexDirection.Row;
            container.style.justifyContent = Justify.Center;
            container.style.marginTop = 8;

            Button normalize = new Button(NormalizeWeights) { text = "Normalize to 100%", tooltip = "Adjusts all weights proportionally so they add up to 100%" };
            Button distribute = new Button(DistributeEvenly) { text = "Distribute evenly", tooltip = "Sets all weights to the same value so they add up to 100%" };

            distribute.style.marginLeft = 6;
            container.Add(normalize);
            container.Add(distribute);
        }

        private void NormalizeWeights()
        {
            EnsureTarget();

            IReadOnlyList<LootPoolItem> items = dependentLootPool.LootPoolList;
            float total = 0f;
            for (int i = 0; i < items.Count; i++)
                total += items[i].weight;

            if (total <= 0f)
            {
                DistributeEvenly();
                return;
            }

            if (total >= 1f)
                return;

            ApplyWeights(index => items[index].weight / total);
        }

        private void DistributeEvenly()
        {
            EnsureTarget();

            int count = dependentLootPool.LootPoolList.Count;
            if (count == 0)
                return;

            float even = 1f / count;
            ApplyWeights(_ => even);
        }

        private void ApplyWeights(System.Func<int, float> weightForIndex)
        {
            Undo.RecordObject(dependentLootPool, "Adjust Loot Weights");

            int count = dependentLootPool.LootPoolList.Count;
            for (int i = 0; i < count; i++)
                dependentLootPool.LootPoolList[i].weight = Mathf.Clamp01(weightForIndex(i));

            EditorUtility.SetDirty(dependentLootPool);
            serializedObject.Update();

            RefreshVisualization();
            listView.schedule.Execute(() => listView.RefreshItems());
        }

        private void EnsureTarget()
        {
            if (dependentLootPool == null)
                dependentLootPool = target as DependentLootPool;
        }

        protected override void RunSimulation(int pulls, bool useSeed, int seed)
        {
            simulationResults.Clear();

            pulls = Mathf.Clamp(pulls, 1, 1_000_000);

            // Keep track of how many times a specific reward was selected
            Dictionary<string, int> totalSelected = new Dictionary<string, int>();
            // Keep track of the amount for each specific reward
            Dictionary<string, int> totalAmount = new Dictionary<string, int>();
            // Keep track of how many times a pull resulted in no drops at all
            int noDropCount = 0;

            for (int i = 0; i < pulls; i++)
            {
                List<LootDrop> drops = RunOneSimulation(useSeed, seed);

                if (drops.Count == 0)
                {
                    noDropCount++;
                    continue;
                }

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
            }

            simulationResults.Add(new Label($"{pulls} pulls produced the following item(s).")
            {
                style = { marginBottom = 6, opacity = 0.75f, unityTextAlign = TextAnchor.MiddleCenter }
            });

            if (totalSelected.Count == 0)
            {
                simulationResults.Add(new HelpBox("No items dropped in this simulation.", HelpBoxMessageType.Info));
                return;
            }

            List<PieChartElement.Slice> slices = new List<PieChartElement.Slice>();
            for (int i = 0; i < lootPool.LootPoolList.Count; i++)
            {
                string name = lootPool.LootPoolList[i].reward.DisplayName;

                if (!totalSelected.ContainsKey(name))
                {
                    slices.Add(new PieChartElement.Slice
                    {
                        label = $"{name}  0/{pulls} (0%)",
                        value = 0,
                        color = StyleUtils.GetItemColor(i)
                    });
                }
                else
                {
                    float avgPerPull = (float)totalSelected[name] / pulls;
                    float amountPerPull = (float)totalAmount[name] / totalSelected[name];
                    slices.Add(new PieChartElement.Slice
                    {
                        label = $"{name}  {totalSelected[name]}/{pulls} ({avgPerPull * 100f:0.#}%) - ({amountPerPull:0.##}/pull)",
                        value = avgPerPull,
                        color = StyleUtils.GetItemColor(i)
                    });
                }
            }

            if (noDropCount > 0)
            {
                float noDropPercentage = (float)noDropCount / pulls;

                slices.Add(new PieChartElement.Slice
                {
                    label = $"No drop {noDropCount}/{pulls} ({noDropPercentage * 100f:0.#}%)",
                    value = noDropPercentage,
                    color = StyleUtils.NoDropColor
                });
            }

            PieChartElement pie = new PieChartElement();
            pie.SetSlices(slices);
            simulationResults.Add(pie);
        }

        protected virtual List<LootDrop> RunOneSimulation(bool useSeed, int seed)
        {
            return useSeed ? lootPool.PullLoot(1, seed) : lootPool.PullLoot(1);
        }
    }
}