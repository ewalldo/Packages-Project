namespace LootSystem
{
	public readonly struct LootDrop
	{
		public readonly LootReward Reward;

		public readonly int Amount;

        public LootDrop(LootReward reward, int amount)
        {
            Reward = reward;
            Amount = amount;
        }
    }
}