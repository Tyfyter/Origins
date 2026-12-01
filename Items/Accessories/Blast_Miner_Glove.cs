using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Origins.Items.Accessories {
	[AutoloadEquip(EquipType.HandsOn)]
	public class Blast_Miner_Glove : ModItem {
		public override void SetDefaults() {
			Item.DefaultToAccessory(42, 26);
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(gold: 1);
		}
		public override void UpdateAccessory(Player player, bool hideVisual) {
			OriginPlayer oP = player.OriginPlayer();
			oP.ammoConsumptionChance *= 0.9f;
			oP.explosiveProjectileSpeed += 0.15f;
		}
	}
}
