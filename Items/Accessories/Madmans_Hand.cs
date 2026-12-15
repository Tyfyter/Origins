using Origins.Dev;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Origins.Items.Accessories {
	[AutoloadEquip(EquipType.HandsOff, EquipType.HandsOn)]
	public class Madmans_Hand : ModItem, ICustomWikiStat {
		public string[] Categories => [
			WikiCategories.Combat,
			WikiCategories.MeleeBoostAcc,
			WikiCategories.ExplosiveBoostAcc
		];
		public override LocalizedText Tooltip => OriginExtensions.CombineTooltips(
			Mod.GetLocalization($"Items.{nameof(Blast_Miner_Glove)}.Tooltip"),
			Mod.GetLocalization($"Items.{nameof(Hazard_Charm)}.Tooltip"),
			Mod.GetLocalization($"Items.{nameof(Prankster_Glove)}.Tooltip")
		);
		public override void SetDefaults() {
			Item.DefaultToAccessory(30, 28);
			Item.value = Item.sellPrice(gold: 2);
			Item.rare = ItemRarityID.Orange;
		}
		public override void UpdateEquip(Player player) {
			OriginPlayer oP = player.OriginPlayer();
			player.autoReuseGlove = true;
			oP.resizingGlove = true;
			oP.resizingGloveAffectedClasses.UnionWith([DamageClass.Melee, DamageClass.SummonMeleeSpeed, DamageClasses.Explosive]);
			oP.magicTripwire = true;
			oP.ammoConsumptionChance *= 0.9f;
			oP.explosiveProjectileSpeed += 0.15f;
			oP.explosiveSelfDamage -= 0.2f;
			oP.trapCharm = true;
			player.lavaMax += 7 * 60;
		}
		public override void AddRecipes() {
			CreateRecipe()
			.AddIngredient<Excavators_Glove>()
			.AddIngredient<Prankster_Glove>()
			.AddTile(TileID.TinkerersWorkbench)
			.Register();
		}
	}
}
