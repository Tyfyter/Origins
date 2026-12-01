using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Origins.Items.Accessories {
	[AutoloadEquip(EquipType.HandsOn)]
	public class Excavators_Glove : ModItem {
		public override LocalizedText Tooltip => OriginExtensions.CombineTooltips(
			Mod.GetLocalization($"Items.{nameof(Blast_Miner_Glove)}.Tooltip"),
			Mod.GetLocalization($"Items.{nameof(Hazard_Charm)}.Tooltip")
		);
		public override void SetDefaults() {
			Item.DefaultToAccessory(42, 26);
			Item.rare = ItemRarityID.Orange;
			Item.value = Item.sellPrice(gold: 5);
		}
		public override void UpdateAccessory(Player player, bool hideVisual) {
			OriginPlayer oP = player.OriginPlayer();
			oP.ammoConsumptionChance *= 0.9f;
			oP.explosiveProjectileSpeed += 0.15f;
			oP.explosiveSelfDamage -= 0.2f;
			oP.trapCharm = true;
			player.lavaMax += 7 * 60;
		}
		public override void AddRecipes() {
			CreateRecipe()
			.AddIngredient<Blast_Miner_Glove>()
			.AddIngredient<Hazard_Charm>()
			.AddTile(TileID.TinkerersWorkbench)
			.Register();
		}
	}
}
