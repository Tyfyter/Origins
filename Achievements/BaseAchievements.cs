using Terraria.Achievements;
using Terraria.ModLoader;

namespace Origins.Achievements {
	public abstract class SlayerAchievement<T> : ModAchievement where T : ModNPC {
		public override void SetStaticDefaults() {
			AddNPCKilledCondition(ModContent.NPCType<T>());
			Achievement.SetCategory(AchievementCategory.Slayer);
		}
	}
}