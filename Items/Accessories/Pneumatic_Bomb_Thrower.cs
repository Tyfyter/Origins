using Origins.Dev;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Origins.Items.Accessories {
	[AutoloadEquip(EquipType.HandsOn)]
	public class Pneumatic_Bomb_Thrower : ModItem, ICustomWikiStat {
		public string[] Categories => [
			WikiCategories.Combat,
			WikiCategories.ExplosiveBoostAcc
		];
		public override void SetStaticDefaults() {
			Origins.AddGlowMask(this);
		}
		public override void SetDefaults() {
			Item.DefaultToAccessory(30, 20);
			Item.value = Item.sellPrice(gold: 3);
			Item.rare = ItemRarityID.LightRed;
		}
		public override void UpdateEquip(Player player) {
			player.OriginPlayer().bombHandlingDevice = true;
			player.OriginPlayer().explosiveThrowSpeed += 0.5f;
		}

        public override void AddRecipes() {
            CreateRecipe()
			.AddIngredient<Air_Tank>()
            .AddIngredient<Bomb_Handling_Device>()
			.AddTile(TileID.TinkerersWorkbench)
            .Register();
        }
    }
}
