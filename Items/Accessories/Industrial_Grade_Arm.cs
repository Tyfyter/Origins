using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Origins.Items.Accessories {
	[AutoloadEquip(EquipType.HandsOn)]
	public class Industrial_Grade_Arm : ModItem {
		public override void SetStaticDefaults() {
			Origins.AddGlowMask(this);
		}
		public override void SetDefaults() {
			Item.DefaultToAccessory(46, 30);
			Item.rare = ItemRarityID.Pink;
			Item.value = Item.sellPrice(gold: 9);
		}
		public override void UpdateAccessory(Player player, bool hideVisual) {
			OriginPlayer oP = player.OriginPlayer();
			oP.bombHandlingDevice = true;
			oP.explosiveThrowSpeed += 0.5f;
			oP.ammoConsumptionChance *= 0.9f;
			oP.explosiveProjectileSpeed += 0.15f;
			oP.explosiveSelfDamage -= 0.2f;
			oP.trapCharm = true;
			player.lavaMax += 7 * 60;
		}
		public override void AddRecipes() {
			CreateRecipe()
			.AddIngredient<Excavators_Glove>()
			.AddIngredient<Pneumatic_Bomb_Thrower>()
			.AddTile(TileID.TinkerersWorkbench)
			.Register();
		}
	}
}
