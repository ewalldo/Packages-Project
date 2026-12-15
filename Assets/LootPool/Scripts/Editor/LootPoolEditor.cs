using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace LootSystem
{
    public abstract class LootPoolEditor : Editor
    {
        protected LootPool lootPool;
        protected SerializedProperty lootListProperty;

        protected ListView listView;
        protected VisualElement visualizationContainer;
        protected VisualElement simulationResults;

        private static List<Type> rewardTypes;
        private static List<string> rewardTypeNames;

        public override VisualElement CreateInspectorGUI()
        {
            lootPool = target as LootPool;
            lootListProperty = serializedObject.FindProperty(LootPool.GetNameOfLootPool);

            EnsureRewardTypes();

            VisualElement root = new VisualElement();
            root.style.paddingTop = 4;

            root.Add(BuildHeader());
            root.Add(BuildListView());

            VisualElement toolbar = new VisualElement();
            root.Add(toolbar);
            BuildToolbar(toolbar);

            root.Add(BuildVisualizationSection());
            root.Add(BuildSimulationSection());

            RefreshVisualization();

            return root;
        }

        private VisualElement BuildHeader()
        {
            VisualElement header = new VisualElement();
            header.style.marginBottom = 10;

            Label subtitle = new Label(ObjectNames.NicifyVariableName(target.GetType().Name));
            subtitle.style.unityTextAlign = TextAnchor.MiddleCenter;
            subtitle.style.fontSize = 11;
            subtitle.style.opacity = 0.6f;
            header.Add(subtitle);

            Label title = new Label(lootPool.name);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.fontSize = 18;
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            header.Add(title);

            return header;
        }

        private ListView BuildListView()
        {
            listView = new ListView()
            {
                bindingPath = LootPool.GetNameOfLootPool,
                headerTitle = "Loot Pool",
                showFoldoutHeader = true,
                showAddRemoveFooter = true,
                showBorder = true,
                reorderable = true,
                reorderMode = ListViewReorderMode.Animated,
                selectionType = SelectionType.Single,
                virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight,
                makeItem = MakeRow,
                bindItem = BindRow,
                unbindItem = UnbindRow
            };

            listView.itemsAdded += OnItemsAdded;
            listView.itemsRemoved += _ => ScheduleRefresh();
            listView.itemIndexChanged += (_, __) => ScheduleRefresh();

            return listView;
        }

        private VisualElement MakeRow()
        {
            VisualElement row = new VisualElement();
            row.style.paddingTop = 4;
            row.style.paddingBottom = 6;
            row.style.paddingLeft = 4;
            row.style.paddingRight = 4;

            EnsureRewardTypes();

            DropdownField rewardTypeDropdown = new DropdownField("Reward", rewardTypeNames, -1) { name = "rewardType" };
            rewardTypeDropdown.RegisterValueChangedCallback(evt =>
            {
                if (row.userData is int index)
                    OnRewardTypeChanged(index, evt.newValue, row);
            });
            row.Add(rewardTypeDropdown);

            VisualElement rewardFields = new VisualElement { name = "rewardFields" };
            rewardFields.style.marginBottom = 2;
            row.Add(rewardFields);

            VisualElement weightRow = new VisualElement();
            weightRow.style.flexDirection = FlexDirection.Row;
            weightRow.style.alignItems = Align.Center;
            weightRow.style.marginTop = 4;

            Label weightLabel = new Label("Drop chance");
            weightLabel.style.width = 76;
            weightRow.Add(weightLabel);

            Slider slider = new Slider(0f, 1f) { name = "weight", showInputField = true };
            slider.style.flexGrow = 1;
            slider.RegisterValueChangedCallback(evt =>
            {
                if (row.userData is int index)
                    OnWeightChanged(index, Mathf.Clamp01(evt.newValue), row);
            });
            weightRow.Add(slider);

            Label percent = new Label("0%") { name = "percent" };
            percent.style.width = 52;
            percent.style.unityTextAlign = TextAnchor.MiddleRight;
            weightRow.Add(percent);

            row.Add(weightRow);

            return row;
        }

        private void BindRow(VisualElement row, int index)
        {
            row.userData = index;

            UnbindRow(row, index);

            SerializedProperty element = lootListProperty.GetArrayElementAtIndex(index);

            SerializedProperty rewardProperty = element.FindPropertyRelative(nameof(LootPoolItem.reward));
            DropdownField rewardTypeDropdown = row.Q<DropdownField>("rewardType");
            rewardTypeDropdown.SetValueWithoutNotify(CurrentRewardTypeName(rewardProperty));
            BuildRewardFields(row.Q<VisualElement>("rewardFields"), rewardProperty);

            float weight = element.FindPropertyRelative(nameof(LootPoolItem.weight)).floatValue;
            row.Q<Slider>("weight").SetValueWithoutNotify(weight);
            UpdatePercentLabel(row, weight);
        }

        private void UnbindRow(VisualElement row, int index)
        {
            VisualElement rewardFields = row.Q<VisualElement>("rewardFields");

            if (rewardFields != null)
            {
                foreach (PropertyField field in rewardFields.Query<PropertyField>().ToList())
                    field.Unbind();
                rewardFields.Clear();
            }
        }

        private void OnItemsAdded(IEnumerable<int> indices)
        {
            serializedObject.Update();

            // Newly added array elements copy the previous element's values; reset them to sane defaults
            // and default the reward to a PrefabReward (the most common case).
            foreach (int index in indices)
            {
                SerializedProperty element = lootListProperty.GetArrayElementAtIndex(index);
                element.FindPropertyRelative(nameof(LootPoolItem.weight)).floatValue = 0f;
                element.FindPropertyRelative(nameof(LootPoolItem.reward)).managedReferenceValue = new PrefabReward();
            }

            serializedObject.ApplyModifiedProperties();

            ScheduleRefresh();
            listView.schedule.Execute(() => listView.RefreshItems());
        }

        protected void ScheduleRefresh()
        {
            if (listView != null)
                listView.schedule.Execute(RefreshVisualization);
            else
                RefreshVisualization();
        }

        protected virtual void BuildToolbar(VisualElement container) { }

        private VisualElement BuildVisualizationSection()
        {
            VisualElement section = new VisualElement();
            section.style.marginTop = 12;

            Label heading = new Label("Loot Distribution");
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.fontSize = 13;
            heading.style.marginBottom = 6;
            heading.style.unityTextAlign = TextAnchor.MiddleCenter;
            section.Add(heading);

            visualizationContainer = new VisualElement();
            section.Add(visualizationContainer);

            return section;
        }

        private void BuildRewardFields(VisualElement container, SerializedProperty rewardProperty)
        {
            container.Clear();

            if (rewardProperty == null || rewardProperty.managedReferenceValue == null)
                return;

            // Draw each field of the concrete reward type directly (no managed-reference foldout wrapper)
            SerializedProperty end = rewardProperty.GetEndProperty();
            SerializedProperty iterator = rewardProperty.Copy();
            bool enterChildren = true;

            while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, end))
            {
                enterChildren = false;
                PropertyField field = new PropertyField();
                field.BindProperty(iterator.Copy());
                field.RegisterValueChangeCallback(_ => ScheduleRefresh());
                container.Add(field);
            }
        }

        protected abstract void RefreshVisualization();

        protected abstract void OnWeightChanged(int index, float newWeight, VisualElement row);

        private void OnRewardTypeChanged(int index, string typeName, VisualElement row)
        {
            int typeIndex = rewardTypeNames.IndexOf(typeName);
            if (typeIndex < 0)
                return;

            Type type = rewardTypes[typeIndex];
            SerializedProperty rewardProperty = lootListProperty.GetArrayElementAtIndex(index).FindPropertyRelative(nameof(LootPoolItem.reward));

            // Nothing to do if the type is already what the dropdown says.
            if (rewardProperty.managedReferenceValue != null && rewardProperty.managedReferenceValue.GetType() == type)
                return;

            rewardProperty.managedReferenceValue = Activator.CreateInstance(type);
            serializedObject.ApplyModifiedProperties();
            serializedObject.Update();

            SerializedProperty refreshed = lootListProperty.GetArrayElementAtIndex(index).FindPropertyRelative(nameof(LootPoolItem.reward));
            BuildRewardFields(row.Q<VisualElement>("rewardFields"), refreshed);

            ScheduleRefresh();
            listView.schedule.Execute(() => listView.RefreshItems());
        }

        private VisualElement BuildSimulationSection()
        {
            VisualElement section = new VisualElement();
            section.style.marginTop = 14;
            section.style.paddingTop = 8;
            section.style.borderTopWidth = 1;
            section.style.borderTopColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);

            Label heading = new Label("Simulation");
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.fontSize = 13;
            heading.style.marginBottom = 6;
            heading.style.unityTextAlign = TextAnchor.MiddleCenter;
            section.Add(heading);

            VisualElement controls = new VisualElement();

            Toggle seedToggle = new Toggle("Use fixed seed?");
            controls.Add(seedToggle);

            IntegerField seedField = new IntegerField("Seed") { value = 0 };
            seedField.style.marginLeft = 10;
            seedField.SetEnabled(false);
            seedToggle.RegisterValueChangedCallback(evt => seedField.SetEnabled(evt.newValue));
            controls.Add(seedField);

            IntegerField pullsField = new IntegerField("Pulls to simulate") { value = 1000 };
            controls.Add(pullsField);

            BuildExtraSimulationOptions(controls);

            Button simulateButton = new Button(() => RunSimulation(pullsField.value, seedToggle.value, seedField.value))
            {
                text = "Simulate"
            };
            simulateButton.style.marginTop = 14;
            simulateButton.style.width = 120;
            simulateButton.style.alignSelf = Align.Center;
            controls.Add(simulateButton);

            section.Add(controls);

            simulationResults = new VisualElement();
            simulationResults.style.marginTop = 8;
            section.Add(simulationResults);

            return section;
        }

        protected virtual void BuildExtraSimulationOptions(VisualElement container) { }

        protected abstract void RunSimulation(int pulls, bool useSeed, int seed);
        //private void RunSimulation(int pulls, bool useSeed, int seed)
        //{
        //    simulationResults.Clear();

        //    pulls = Mathf.Clamp(pulls, 1, 1_000_000);
        //    List<LootDrop> drops = useSeed ? lootPool.PullLoot(pulls, seed) : lootPool.PullLoot(pulls);

        //    Dictionary<string, int> totals = new Dictionary<string, int>();
        //    List<string> order = new List<string>();
        //    int grandTotal = 0;

        //    foreach (LootDrop drop in drops)
        //    {
        //        string name = drop.Reward != null ? drop.Reward.DisplayName : "(none)";
        //        if (!totals.ContainsKey(name))
        //        {
        //            totals[name] = 0;
        //            order.Add(name);
        //        }
        //        totals[name] += drop.Amount;
        //        grandTotal += drop.Amount;
        //    }

        //    simulationResults.Add(new Label($"{pulls} pulls produced {grandTotal} item(s).")
        //    {
        //        style = { marginBottom = 6, opacity = 0.75f }
        //    });

        //    if (grandTotal == 0)
        //    {
        //        simulationResults.Add(new HelpBox("No items dropped in this simulation.", HelpBoxMessageType.Info));
        //        return;
        //    }

        //    int max = 0;
        //    foreach (string name in order)
        //        max = Mathf.Max(max, totals[name]);

        //    order.Sort((a, b) => totals[b].CompareTo(totals[a]));

        //    for (int i = 0; i < order.Count; i++)
        //    {
        //        string name = order[i];
        //        float perPull = (float)totals[name] / pulls;
        //        float fraction = max > 0 ? (float)totals[name] / max : 0f;
        //        simulationResults.Add(BuildBar(name, fraction, $"{totals[name]}  ({perPull:0.##}/pull)", StyleUtils.GetItemColor(i)));
        //    }
        //}

        private static void EnsureRewardTypes()
        {
            if (rewardTypes != null)
                return;

            rewardTypes = new List<Type>();
            rewardTypeNames = new List<string>();

            foreach (Type type in TypeCache.GetTypesDerivedFrom<LootReward>())
            {
                if (type.IsAbstract)
                    continue;

                rewardTypes.Add(type);
                rewardTypeNames.Add(ObjectNames.NicifyVariableName(type.Name));
            }
        }

        private static string CurrentRewardTypeName(SerializedProperty rewardProperty)
        {
            object value = rewardProperty.managedReferenceValue;
            if (value == null)
                return null;

            int index = rewardTypes.IndexOf(value.GetType());
            return index >= 0 ? rewardTypeNames[index] : null;
        }

        protected static void UpdatePercentLabel(VisualElement row, float weight)
        {
            Label percent = row.Q<Label>("percent");
            if (percent != null)
                percent.text = $"{weight * 100f:0.#}%";
        }

        protected static VisualElement BuildBar(string label, float fraction, string valueText, Color color)
        {
            VisualElement container = new VisualElement();
            container.style.marginBottom = 6;

            VisualElement labelRow = new VisualElement();
            labelRow.style.flexDirection = FlexDirection.Row;
            labelRow.style.justifyContent = Justify.SpaceBetween;
            labelRow.Add(new Label(label));
            labelRow.Add(new Label(valueText));
            container.Add(labelRow);

            VisualElement track = new VisualElement();
            track.style.height = 10;
            track.style.marginTop = 2;
            track.style.backgroundColor = new Color(0f, 0f, 0f, 0.2f);
            SetRadius(track, 3);

            VisualElement fill = new VisualElement();
            fill.style.height = 10;
            fill.style.width = Length.Percent(Mathf.Clamp01(fraction) * 100f);
            fill.style.backgroundColor = color;
            SetRadius(fill, 3);
            track.Add(fill);

            container.Add(track);
            return container;
        }

        protected static void SetRadius(VisualElement element, float radius)
        {
            element.style.borderTopLeftRadius = radius;
            element.style.borderTopRightRadius = radius;
            element.style.borderBottomLeftRadius = radius;
            element.style.borderBottomRightRadius = radius;
        }
    }
}