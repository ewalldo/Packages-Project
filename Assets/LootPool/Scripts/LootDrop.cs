namespace LootSystem
{
	public readonly struct LootDrop
	{
        /// <summary>
        /// The reward that was dropped
        /// </summary>
		public readonly LootReward Reward;

        /// <summary>
        /// The amount of the <see cref="Reward"/> that was dropped.
        /// </summary>
		public readonly int Amount;

        public LootDrop(LootReward reward, int amount)
        {
            Reward = reward;
            Amount = amount;
        }
    }
}