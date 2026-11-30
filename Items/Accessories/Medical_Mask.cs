using Origins.Dev;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Origins.Items.Accessories {
	[AutoloadEquip(EquipType.Beard)]
	public class Medical_Mask : ModItem, ICustomWikiStat {
		public string[] Categories => [
			WikiCategories.Misc
		];
		public override void SetStaticDefaults() {
			Item.ResearchUnlockCount = 1;
		}
		public override void SetDefaults() {
			Item.DefaultToAccessory(36, 26);
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 60);
		}
		public override void UpdateAccessory(Player player, bool hideVisual) => ApplyEffect(player);
		public static void ApplyEffect(Player player) {
			OriginPlayer originPlayer = player.OriginPlayer();
			originPlayer.medicalMask = true;
			originPlayer.medicalMaskAlly = false;
			foreach (Player other in player.FriendlyPlayers()) {
				if (other == player) continue;
				OriginPlayer otherOP = other.OriginPlayer();
				if (!otherOP.medicalMask) otherOP.medicalMaskAlly = true;
			}
		}
	}
}
