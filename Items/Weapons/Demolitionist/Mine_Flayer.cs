#define ANIMATED
using Origins.Items.Materials;
using Origins.Items.Weapons.Ammo.Canisters;
using Origins.NPCs.Ashen;
using Origins.Tiles.Other;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Origins.Items.Weapons.Demolitionist {
	public class Mine_Flayer : ModItem, IOilableItem {
		public int MaxOilCount => 120;
		public int OilCount { get; set; }
		public override void SetDefaults() {
			Item.CloneDefaults(ItemID.TerraBlade);
			Item.shootsEveryUse = false;
			Item.damage = 48;
			Item.DamageType = DamageClasses.ExplosiveVersion[DamageClass.Melee];
			Item.useStyle = ItemUseStyleID.Swing;
			Item.useTime = 5;
			Item.useAnimation = 40;
			Item.knockBack = 4f;
			Item.useAmmo = ModContent.ItemType<Resizable_Mine_Wood>();
			Item.shoot = ModContent.ProjectileType<Mine_Flayer_P>();
			Item.shootSpeed = 9f;
			Item.rare = ItemRarityID.Pink;
			Item.value = Item.sellPrice(gold: 5);
			Item.reuseDelay = 60;
			Item.autoReuse = false;
			Item.UseSound = null;
			Item.ArmorPenetration += 2;
		}
		public override void UseStyle(Player player, Rectangle heldItemFrame) {
			if (player.reuseDelay == 0) {
				Item.useStyle = ItemUseStyleID.RaiseLamp;
			} else {
				Item.useStyle = ItemUseStyleID.Swing;
			}
		}
		public override void UseItemFrame(Player player) {
			if (player.HeldItem.type != Type) return;
			if (player.itemAnimation == player.itemTime) {
				switch ((player.itemAnimation / 4) % 3) {
					case 0:
					player.bodyFrame.Y = player.bodyFrame.Height * 3;
					break;

					case 1:
					player.bodyFrame.Y = player.bodyFrame.Height * 2;
					break;

					case 2:
					player.bodyFrame.Y = player.bodyFrame.Height;
					break;
				}
				return;
			}
		}
		public override bool CanConsumeAmmo(Item ammo, Player player) {
			return !Main.rand.NextBool(3, 5);
		}
		public override void AddRecipes() {
			Recipe.Create(Type)
			.AddIngredient(ModContent.ItemType<Busted_Servo>(), 30)
			.AddIngredient(ModContent.ItemType<Power_Core>())
			.AddIngredient(ModContent.ItemType<Rotor>(), 8)
			.AddTile(ModContent.TileType<Fabricator>())
			.Register();
		}
		public override bool? UseItem(Player player) {
			Vector2 position = player.itemLocation;
			SoundEngine.PlaySound(SoundID.Item61.WithPitch(0.25f), position);
			return null;
		}
		public override float UseSpeedMultiplier(Player player) => this.OilApplied() ? 1.25f : 1;
		public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback) {
			float spread = 3.5f;
			if (this.OilApplied()) spread *= 0.857f;
			velocity = (Vector2.UnitY * -player.gravDir)
				.RotatedBy(player.direction * (1 - player.itemAnimation / (float)player.itemAnimationMax - 0.15f) * spread)
				* velocity.Length();
			type = Item.shoot;
			this.ConsumeOil();
		}
	}
	public class Mine_Flayer_P : ModProjectile, ICanisterProjectile {
		public override string Texture => "Terraria/Images/Item_1";
		public static AutoLoadingTexture outerTexture = ICanisterProjectile.base_texture_path + "Resizable_Mine_Outer";
		public static AutoLoadingTexture innerTexture = ICanisterProjectile.base_texture_path + "Resizable_Mine_Inner";
		public AutoLoadingTexture OuterTexture => outerTexture;
		public AutoLoadingTexture InnerTexture => innerTexture;
		public override void SetStaticDefaults() {
			Origins.MagicTripwireRange[Type] = 40;
			Defensive_Turret.TargetProjectilesLow[Type] = true;
		}
		public override void SetDefaults() {
			Projectile.CloneDefaults(ProjectileID.ProximityMineI);
			Projectile.DamageType = DamageClasses.ExplosiveVersion[DamageClass.Melee];
			Projectile.timeLeft = 420;
			Projectile.scale = 0.5f;
			Projectile.penetrate = 1;
			Projectile.appliesImmunityTimeOnSingleHits = true;
			Projectile.usesIDStaticNPCImmunity = true;
			Projectile.idStaticNPCHitCooldown = 5;
		}
		public override void AI() {
			Projectile.velocity.Y -= 0.2f;
			this.DoGravity(0.2f);
		}
	}
}
