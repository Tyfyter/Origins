using Origins.Dev;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Origins.Items.Accessories {
	[AutoloadEquip(EquipType.Front)]
	public class Demolisher_Jacket : ModItem, ICustomWikiStat {
		public const int max_active_time = 10;
		public string[] Categories => [
			WikiCategories.Combat
		];
		public override void SetStaticDefaults() {
			OriginsSets.Armor.Front.DrawsInNeckLayer[Item.frontSlot] = true;
		}
		public override void SetDefaults() {
			Item.DefaultToAccessory(20, 34);
			Item.damage = 81;
			Item.knockBack = 4f;
			Item.defense = 3;
			Item.shoot = ModContent.ProjectileType<Flak_Jacket_Explosion>();
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(gold: 1);
			Item.ArmorPenetration += 3;
		}
		public override void UpdateAccessory(Player player, bool hideVisual) {
			OriginPlayer oP = player.OriginPlayer();
			player.endurance += (1 - player.endurance) * 0.05f;
			oP.flakJacketItem = Item;
			oP.demoJacket = true;
			oP.demoJacketItem = Item;
			oP.magicTripwire = true;
		}
		public override bool WeaponPrefix() => true;
		public override void AddRecipes() {
			CreateRecipe()
			.AddIngredient<Flak_Jacket>()
			.AddIngredient<Magic_Tripwire>()
			.AddTile(TileID.TinkerersWorkbench)
			.Register();
		}
	}
}
