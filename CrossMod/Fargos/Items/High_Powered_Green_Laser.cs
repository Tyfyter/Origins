using Microsoft.Xna.Framework.Graphics;
using MonoMod.Utils;
using Origins.NPCs.Ashen;
using Origins.World;
using Origins.World.BiomeData;
using PegasusLib.Networking;
using System;
using System.IO;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Origins.CrossMod.Fargos.Items; 
public class High_Powered_Green_Laser : ModItem {
	public override bool IsLoadingEnabled(Mod mod) => ModLoader.HasMod("Fargowiltas");
	public override void SetStaticDefaults() {
		ItemID.Sets.SortingPriorityBossSpawns[Type] = 5;
		Item.ResearchUnlockCount = 3;
	}
	public override void SetDefaults() {
		Item.CloneDefaults(ItemID.WormFood);
		Item.useStyle = ItemUseStyleID.Shoot;
		Item.UseSound = SoundID.Item157;
		Item.shootSpeed = 1f;
		Item.width = 26;
		Item.height = 18;
		Item.useTime = 36;
		Item.useAnimation = 36;
		Item.rare = ItemRarityID.Blue;
		Item.shoot = ModContent.ProjectileType<High_Powered_Green_Laser_P>();
		Item.autoReuse = false;
		Item.channel = true;
		Item.consumable = false;
	}
	public override bool ModifyItemDraw(ref PlayerDrawSet drawInfo, ref DrawData drawData, ref DrawData? coloredDrawData, ref DrawData? glowMaskDrawData) {
		drawData.rotation += (drawInfo.itemEffect.Has(SpriteEffects.FlipVertically) ^ drawInfo.itemEffect.Has(SpriteEffects.FlipHorizontally)).ToDirectionInt() * 2.6f;
		drawData.origin = drawInfo.itemEffect.ApplyToOrigin(new(28, -4), drawData.sourceRect ?? drawData.texture.Bounds);
		return base.ModifyItemDraw(ref drawInfo, ref drawData, ref coloredDrawData, ref glowMaskDrawData);
	}
}
public class High_Powered_Green_Laser_P : ModProjectile {
	public override string Texture => typeof(High_Powered_Green_Laser).GetDefaultTMLName();
	public override LocalizedText DisplayName => Language.GetText("Mods.Origins.Items.High_Powered_Green_Laser.DisplayName");
	public float ChargeTime => Projectile.localAI[0] * 2;
	public override void SetStaticDefaults() {
		ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1600 + 64;
		Origins.HomingEffectivenessMultiplier[Type] = 0;
	}
	public override void SetDefaults() {
		Projectile.DamageType = DamageClasses.ExplosiveVersion[DamageClass.Magic];
		Projectile.width = 0;
		Projectile.height = 0;
		Projectile.friendly = false;
		Projectile.tileCollide = false;
		DrawHeldProjInFrontOfHeldItemAndArms = true;
	}
	public override bool ShouldUpdatePosition() => false;
	public Vector2 TargetPos {
		get => new(Projectile.ai[0], Projectile.ai[1]);
		set => (Projectile.ai[0], Projectile.ai[1]) = value;
	}
	public override void OnSpawn(IEntitySource source) {
		if (source is EntitySource_Parent { Entity: Player player }) Projectile.localAI[0] = player.itemAnimationMax;
		Projectile.velocity = Projectile.velocity.Normalized(out Projectile.localAI[1]);
	}
	public override void AI() {
		Player player = Main.player[Projectile.owner];
		player.heldProj = Projectile.whoAmI;
		if (!player.channel) {
			if (Projectile.IsLocallyOwned()) Projectile.Kill();
		} else {
			player.SetDummyItemTime(5);
			if (Projectile.IsLocallyOwned()) {
				Vector2 simpleDir = Main.MouseWorld - player.MountedCenter;
				simpleDir.Y *= player.gravDir;
				float aimDownFix = simpleDir.Y < 0 ? simpleDir.Normalized(out _).Y * -4 : 0;
				Vector2 position = player.MountedCenter - new Vector2(aimDownFix * player.direction, 2f * player.gravDir);
				Vector2 direction = Main.MouseWorld - position;

				Vector2 velocity = Vector2.Normalize(direction);
				if (velocity.HasNaNs()) velocity = -Vector2.UnitY;
				if (Projectile.velocity != velocity) {
					Projectile.velocity = velocity;
					Projectile.netUpdate = true;
				}
				Projectile.position = position + velocity * (28 - aimDownFix);
			}
			float dist = Raymarch(Projectile.position, Projectile.velocity, ProjectileID.Sets.DrawScreenCheckFluff[Type] - 64);
			Vector2 newTarget = Projectile.position + Projectile.velocity * dist;
			float add = 1;
			if (dist < 1200 || newTarget.Y + 300 >= Projectile.position.Y || !player.InModBiome<Ashen_Biome>() || Framing.GetTileSafely(newTarget).WallType != WallID.None) add = 0;
			else if (TargetPos != default) add += float.Abs(Projectile.ai[0] - newTarget.X) * 0.03f;
			TargetPos = newTarget;
			player.ChangeDir(Math.Sign(Projectile.velocity.X));
			player.itemRotation = Projectile.velocity.ToRotation();
			if (player.direction == -1) player.itemRotation = MathHelper.WrapAngle(player.itemRotation + MathHelper.Pi);
			if (NPC.npcsFoundForCheckActive[ModContent.NPCType<HA_24>()]) {
				Projectile.ai[2] = 0;
				return;
			}
			Projectile.ai[2] += add;
			if (Projectile.IsLocallyOwned() && Main.rand.Next((int)Projectile.ai[2]) > 60 * 10) {
				new Summon_Action(TargetPos).Perform();
				Projectile.ai[2] = 0;
			}
		}
	}
	public override void SendExtraAI(BinaryWriter writer) {
		writer.Write((float)Projectile.localAI[0]);
	}
	public override void ReceiveExtraAI(BinaryReader reader) {
		Projectile.localAI[0] = reader.ReadSingle();
	}
	public override bool PreDraw(ref Color lightColor) {
		if (!Collision.CheckAABBvLineCollision(Main.screenPosition, Main.ScreenSize.ToVector2(), Projectile.position, TargetPos)) return false;
		Vector2 diff = TargetPos - Projectile.position;
		Vector2 position = Projectile.position;
		position -= Main.screenPosition;
		position = position.Floor();
		float rotation = diff.ToRotation();
		float dist = diff.Length();
		const float scale = 1f / 256f;
		DrawData data = new(
			TextureAssets.Extra[ExtrasID.RainbowRodTrailShape].Value,//TextureAssets.MagicPixel.Value,
			position,
			null,
			new(0, 255, 0, 0),
			rotation,
			Vector2.UnitY * 128,
			new Vector2(dist * scale, 8 * scale),
			0
		);
		data.Draw(Main.spriteBatch);
		return false;
	}
	public float Raymarch(Vector2 position, Vector2 direction, float maxLength = float.PositiveInfinity) {
		float dist = CollisionExt.Raymarch(position, direction, maxLength);
		foreach (NPC npc in Main.ActiveNPCs) {
			if (dist < 16) return dist;
			if (npc.friendly) continue;
			if (position.Clamp(npc.Hitbox).DistanceSQ(position) >= dist * dist) continue;
			float collisionPoint = 1;
			if (Collision.CheckAABBvLineCollision(npc.position, npc.Size, position, position + direction * dist, 1, ref collisionPoint)) {
				Min(ref dist, collisionPoint);
			}
		}
		Player owner = Main.player[Projectile.owner];
		if (owner.hostile) {
			foreach (Player player in Main.ActivePlayers) {
				if (dist < 16) return dist;
				if (player.whoAmI == Projectile.owner) continue;
				if (!player.InOpposingTeam(owner)) continue;
				if (position.Clamp(player.Hitbox).DistanceSQ(position) >= dist * dist) continue;
				float collisionPoint = 1;
				if (Collision.CheckAABBvLineCollision(player.position, player.Size, position, position + direction * dist, 1, ref collisionPoint)) {
					Min(ref dist, collisionPoint);
				}
			}
		}
		return dist;
	}
	public readonly record struct Summon_Action(Vector2 Position, NetResponseKey ResponseKey) : IAutoSyncedAction {
		public Summon_Action(Vector2 Position) : this(Position, NetResponseKey.ConsumeItemsByte(Main.LocalPlayer, Main.LocalPlayer.HeldItem)) { }
		[SendingPlayer]
		public Player Player { get; init; } = Main.LocalPlayer;
		bool ISyncedAction.ServerOnly => true;
		readonly void ISyncedAction.Perform() {
			Origins.instance.Logger.Info($"{Player.name}: {Position}, {ResponseKey}");
			if (Player.HeldItem.ModItem is not High_Powered_Green_Laser) {
				ResponseKey.Respond(Player, 0);
				return;
			}

			NPC npc = NPC.NewNPCDirect(NPC.GetBossSpawnSource(Player.whoAmI), Position, ModContent.NPCType<HA_24>());
			ChatHelper.BroadcastChatMessage(NetworkText.FromKey("Announcement.HasAwoken", npc.FullName), new Color(175, 75, 255));
			ResponseKey.Respond(Player, 1);
		}
	}
}
