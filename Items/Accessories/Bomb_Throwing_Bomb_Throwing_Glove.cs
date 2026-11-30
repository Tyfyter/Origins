using Origins.Dev;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Origins.Items.Accessories {
	[AutoloadEquip(EquipType.HandsOn)]
	public class Bomb_Throwing_Bomb_Throwing_Glove : ModItem, ICustomWikiStat {
		public string[] Categories => [
			WikiCategories.Combat
		];
        public override void SetDefaults() {
			Item.DefaultToAccessory(26, 34);
			Item.value = Item.sellPrice(gold: 2);
			Item.rare = ItemRarityID.Green;
			Item.damage = 10;
			Item.DamageType = DamageClasses.Explosive;
			Item.useTime = 5;
			Item.useAnimation = 5;
			Item.shootSpeed = 2;
			Item.useAmmo = ItemID.Grenade;
			Item.UseSound = SoundID.Item10;
        }
		public override bool? CanChooseAmmo(Item ammo, Player player) {
			if (ammo.ammo == ItemID.Bomb) return true;
			return null;
		}
		public override void UpdateEquip(Player player) {
			OriginPlayer oP = player.OriginPlayer();
			oP.gunGlove = true;
			oP.gunGloveItem = Item;
			oP.ammoConsumptionChance *= 0.9f;
			oP.explosiveProjectileSpeed += 0.15f;
		}
		public override void AddRecipes() {
			CreateRecipe()
			.AddIngredient<Blast_Miner_Glove>()
			.AddIngredient<Gun_Glove>()
			.AddTile(TileID.TinkerersWorkbench)
			.Register();
		}
	}
}
