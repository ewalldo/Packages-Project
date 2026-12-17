using UnityEngine;

namespace LootSystem
{
	public static class StyleUtils
	{
        private static readonly Color noDropColor = new Color(0.45f, 0.45f, 0.45f, 1f);

        /// <summary>
        /// The color used to represent the "no drop" portion of graphs/charts in the editor
        /// </summary>
        public static Color NoDropColor => noDropColor;

        /// <summary>
        /// Returns a distinct, stable color for the loot item at the given index
        /// </summary>
        /// <param name="index">The index of the item in the loot pool list</param>
        /// <returns>A color to represent the item in the distribution charts</returns>
        public static Color GetItemColor(int index)
        {
            // Spread hues around the wheel using the golden ratio so adjacent items stay distinct
            float hue = Mathf.Repeat(index * 0.618033988749895f, 1f);
            return Color.HSVToRGB(hue, 0.6f, 0.9f);
        }
    }
}