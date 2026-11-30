using Origins.Dev;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
namespace Origins.Items.Accessories {
	[AutoloadEquip(EquipType.HandsOn)]
	public class Missile_Armcannon : ModItem, ICustomWikiStat {
		public string[] Categories => [
			WikiCategories.Combat,
			WikiCategories.ExplosiveBoostAcc
		];
		public override void SetStaticDefaults() {
			AmmoID.Sets.SpecificLauncherAmmoProjectileFallback[Type] = ItemID.RocketLauncher;
			Origins.AddGlowMask(this);
        }
        public override void SetDefaults() {
			Item.DefaultToAccessory(38, 20);
			Item.value = Item.sellPrice(gold: 5);
			Item.rare = ItemRarityID.LightRed;
			Item.damage = 10;
			Item.DamageType = DamageClasses.Explosive;
			Item.useTime = 15;
			Item.useAnimation = 15;
			Item.shootSpeed = 5;
			Item.useAmmo = AmmoID.Rocket;
			Item.UseSound = SoundID.Item61;
        }
		public override void AddRecipes() {
			CreateRecipe()
            .AddIngredient(ItemID.TitanGlove)
            .AddIngredient<Destructive_Claws>()
			.AddIngredient<Gun_Glove>()
            .AddTile(TileID.TinkerersWorkbench)
			.Register();
		}
		public override void UpdateEquip(Player player) {
			OriginPlayer originPlayer = player.OriginPlayer();
			player.GetAttackSpeed(DamageClasses.Explosive) += 0.1f;
			player.GetKnockback(DamageClasses.Explosive) += 0.2f;
            originPlayer.explosiveBlastRadius += 0.15f;
            originPlayer.explosiveThrowSpeed += 0.25f;
            originPlayer.destructiveClaws = true;
			originPlayer.gunGlove = true;
			originPlayer.gunGloveItem = Item;
		}
	}
}
