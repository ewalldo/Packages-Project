using System;
using System.Collections.Generic;

namespace LootSystem
{
    /// <summary>
    /// The payload of a loot pool item to indicate what actually drops.
    /// Extend this class to add your own reward types.
    /// </summary>
	[Serializable]
	public abstract class LootReward
	{
        /// <summary>
        /// A short human-readable name for the specif reward type
        /// </summary>
        public abstract string DisplayName { get; }

        /// <summary>
        /// Whether the reward is fully configured or not (e.g. a prefab has been assigned to a reward that requires a prefab)
        /// </summary>
        public abstract bool IsValid { get; }

        /// <summary>
        /// How this particularly reward resolve itself when it is selected from the loot pool and added to a drop list
        /// </summary>
        /// <param name="random">The source for the random number generator</param>
        /// <param name="curDepth">The current depth when resolving rewards, avoids infinite looping when a pool keep selecting another pool as reward</param>
        /// <param name="output">The list to be added to when the reward is resolved</param>
        public abstract void ResolveReward(IRandomProvider random, int curDepth, List<LootDrop> output);
	}
}