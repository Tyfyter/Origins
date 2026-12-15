using Origins.Dev;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Origins.Items.Accessories {
	[AutoloadEquip(EquipType.HandsOff)]
	public class Prankster_Glove : ModItem, ICustomWikiStat {
		public string[] Categories => [
			WikiCategories.Combat,
			WikiCategories.MeleeBoostAcc,
			WikiCategories.ExplosiveBoostAcc
		];
		public override void SetDefaults() {
			Item.DefaultToAccessory(28, 26);
			Item.value = Item.sellPrice(gold: 2);
			Item.rare = ItemRarityID.Orange;
		}
		public override void UpdateEquip(Player player) {
			OriginPlayer oP = player.OriginPlayer();
			player.autoReuseGlove = true;
			oP.resizingGlove = true;
			oP.resizingGloveAffectedClasses.UnionWith([DamageClass.Melee, DamageClass.SummonMeleeSpeed, DamageClasses.Explosive]);
			oP.magicTripwire = true;
		}
		public override void AddRecipes() {
			CreateRecipe()
			.AddIngredient<ACME_Crate>()
			.AddIngredient<Resizing_Glove>()
			.AddTile(TileID.TinkerersWorkbench)
			.Register();
		}
	}
}
