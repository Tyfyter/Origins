using Microsoft.Xna.Framework.Graphics;
using Origins.Buffs;
using Origins.Gores;
using Origins.Items.Accessories;
using Origins.Items.Armor.Ashen;
using Origins.Items.Materials;
using Origins.Items.Other.Consumables.Food;
using Origins.Items.Other.Consumables.Medicine;
using Origins.Items.Weapons.Ammo;
using Origins.Items.Weapons.Demolitionist;
using Origins.LootConditions;
using Origins.Projectiles;
using Origins.World;
using Origins.World.BiomeData;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Origins.NPCs.Ashen;
public class HA_24 : Glowing_Mod_NPC, IAshenEnemy {
	public static int TransformTime => 32;
	public static int ID { get; private set; }
	AutoLoadingTexture transformTexture;
	AutoLoadingTexture transformGlowTexture;
	public float patrolMin;
	public float patrolMax;
	public override void SetStaticDefaults() {
		this.SetIDProp();
		NPCID.Sets.UsesNewTargetting[Type] = true;
		if (Type != ID) return;
		Main.npcFrameCount[NPC.type] = 10;
		NPCID.Sets.NPCBestiaryDrawOffset[Type] = new() {
			Scale = 0.85f,
			PortraitScale = 1,
			Position = new Vector2(20, 70),
			PortraitPositionXOverride = -3,
			PortraitPositionYOverride = 60
		};
	}
	public override void SetDefaults() {
		NPC.aiStyle = NPCAIStyleID.ActuallyNone;
		NPC.lifeMax = 1750;
		NPC.defense = 16;
		NPC.damage = 35;
		NPC.width = 74;
		NPC.height = 152;
		NPC.knockBackResist = 0f;
		NPC.value = 20000;
		NPC.noGravity = false;
		NPC.noTileCollide = false;
		NPC.HitSound = SoundID.NPCHit4.WithPitchOffset(-2f);
		SpawnModBiomes = [
			ModContent.GetInstance<Ashen_Biome>().Type
		];
		transformTexture = Texture + "_Mode_Switch";
		transformGlowTexture = Texture + "_Mode_Switch_Glow";
	}
	public override void OnSpawn(IEntitySource source) {
		if (NPC.ai[0] == 0) {
			patrolMin = NPC.Center.X - 16 * 100;
			patrolMax = NPC.Center.X + 16 * 100;
		} else {
			patrolMin = NPC.ai[0];
			patrolMax = NPC.ai[1];
		}
		NPC.ai[0] = 0;
		NPC.ai[1] = 0;
	}
	public override void ModifyNPCLoot(NPCLoot npcLoot) {
		npcLoot.Add(ItemDropRule.ByCondition(new Conditions.IsHardmode(), ModContent.ItemType<Phoenum>(), 1, 5, 11));
		npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<Morphine>(), 1, 4, 18));
		npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<Exo_Weapon_Mount>()));
		npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<Tank_Rifle>(), 3));
		npcLoot.Add(new CommonDrop(ModContent.ItemType<Armor_Piercing_Bullet>(), 1, 230, 400));
		npcLoot.Add(new CommonDrop(ModContent.ItemType<Biocomponent10>(), 1, 11, 48));
		npcLoot.Add(ScavengerBonus.Scrap(amountDroppedMinimum: 25, amountDroppedMaximum: 130));
		npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<BBQ_Skewer>(), 8));
		npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<Ashen2_Helmet>(), 40));
		npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<Ashen2_Breastplate>(), 40));
		npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<Ashen2_Greaves>(), 40));
	}
	public override void AI() {
		NPC.noGravity = false;
		NPCAimedTarget target = NPC.GetTargetData();
		Vector2 gunPos = NPC.Center - new Vector2(NPC.direction * -19, 8);
		switch (NPC.aiAction) {
			case -1: {
				NPC.noGravity = true;
				NPC.velocity *= 0.93f;
				if (NPC.localAI[0].CycleUp(TransformTime)) Transform(HA_24_Flying.ID);
				break;
			}
			case -2: {
				NPC.aiAction = Main.rand.NextBool(5).ToInt();
				NPC.netUpdate = true;
				NPC.ai[2] = 0;
				break;
			}
			case 0:
			switch ((int)++NPC.ai[2]) {
				case 5:
				case 15:
				NPC.SpawnProjectile(NPC.GetSource_FromAI(),
					gunPos,
					gunPos.DirectionTo(target.Center) * 8,
					ModContent.ProjectileType<HA_24_Missile>(),
					(int)(20 * ContentExtensions.DifficultyDamageMultiplier),
					4
				);
				break;
			}
			if (NPC.ai[2] >= 40) goto case -2;
			break;

			case 1:
			switch ((int)++NPC.ai[2]) {
				case 10:
				Vector2 vel;
				if (GeometryUtils.AngleToTarget(target.Center - gunPos, 8, 0.08f) is float a) vel = a.ToRotationVector2();
				else vel = gunPos.DirectionTo(target.Center);
				NPC.SpawnProjectile(NPC.GetSource_FromAI(),
					gunPos,
					vel * 8,
					ModContent.ProjectileType<HA_24_Grenade>(),
					(int)(25 * ContentExtensions.DifficultyDamageMultiplier),
					4
				);
				break;
			}
			if (NPC.ai[2] >= 40) goto case -2;
			break;
		}

		if (NPC.aiAction != -1 && target.Invalid) {
			NPC.aiAction = -1;
			NPC.velocity.Y = -7;
			NPC.netUpdate = true;
		}
	}
	public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
		NPC.KillsCountTowardsNPC<HA_24_Flying>(bestiaryEntry);

		bestiaryEntry.AddTags(
			this.GetBestiaryFlavorText()
		);
	}
	public override void FindFrame(int frameHeight) {
		NPC.DoFrames(7, NPC.velocity.X);
	}
	public override void HitEffect(NPC.HitInfo hit) {
		if (NPC.life <= 0) {
			OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic[0]);
			OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic[1]);
			OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic[2]);
			OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic[3]);
			for (int i = 0; i < 7; i++) {
				OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic);
			}
		} else if (Main.rand.NextBool(5)) {
			OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic);
		}
	}
	public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
		if (NPC.localAI[0] > 0) {
			SpriteEffects spriteEffects = SpriteEffects.None;
			if (NPC.spriteDirection == 1) spriteEffects = SpriteEffects.FlipHorizontally;
			Rectangle frame = transformTexture.Frame(verticalFrames: 5, frameY: (int)(NPC.localAI[0] * 5f / TransformTime));
			spriteBatch.DrawGlowingNPCPart(
				transformTexture,
				transformGlowTexture,
				NPC.Center - screenPos,
				frame,
				drawColor,
				GetGlowColor(drawColor),
				NPC.rotation,
				frame.Size() * 0.5f,
				NPC.scale,
				spriteEffects
			);
			return false;
		}
		return base.PreDraw(spriteBatch, screenPos, drawColor);
	}
	public override void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
		if (NPC.localAI[0] > 0) return;
		using ScopedOverride<bool> _ = NPC.oiled.ScopedOverride(false);
		Texture2D glowTexture = GlowTexture;
		SpriteEffects spriteEffects = SpriteEffects.None;
		if (NPC.spriteDirection == 1) spriteEffects = SpriteEffects.FlipHorizontally;
		Vector2 halfSize = new(glowTexture.Width / 2, glowTexture.Height / Main.npcFrameCount[NPC.type] / 2);
		spriteBatch.Draw(
			glowTexture,
			new Vector2(NPC.position.X - screenPos.X + (NPC.width / 2) - glowTexture.Width * NPC.scale / 2f + halfSize.X * NPC.scale, NPC.position.Y - screenPos.Y + NPC.height - glowTexture.Height * NPC.scale / Main.npcFrameCount[NPC.type] + 4f + halfSize.Y * NPC.scale + Main.NPCAddHeight(NPC) + NPC.gfxOffY),
			NPC.frame,
			GetGlowColor(drawColor),
			NPC.rotation,
			halfSize,
			NPC.scale,
			spriteEffects,
		0);
	}
	public override void SendExtraAI(BinaryWriter writer) {
		writer.Write(NPC.aiAction);
	}
	public override void ReceiveExtraAI(BinaryReader reader) {
		NPC.aiAction = reader.ReadInt32();
	}
	protected void Transform(int targetType) {
		Vector2 center = NPC.Center;
		NPC.aiAction = 0;
		NPC.Transform(targetType);
		NPC.Center = center;
		if (NPC.ModNPC is HA_24 ha24) {
			ha24.patrolMin = patrolMin;
			ha24.patrolMax = patrolMax;
		}
	}
	public sealed override void OnKill() {
		if (NPC.AnyInteractions()) ProgressFlags.DownedHA24.Set();
	}
}
public class HA_24_Flying : HA_24, IPlatformNPC {
	public static new int ID { get; private set; }
	public Vector2 PlatformOffset => new(26 + 12 * NPC.direction, 0);
	public float PlatformWidth => 172;
	Vector2 IPlatformNPC.OldPlatformPosition { get; set; }
	public override void SetStaticDefaults() {
		base.SetStaticDefaults();
		Main.npcFrameCount[NPC.type] = 4;
		NPCID.Sets.NPCBestiaryDrawOffset[Type] = NPCExtensions.HideInBestiary;
	}
	readonly float[] dists = new float[8];
	Vector2 LaserStartPos => NPC.Center + new Vector2(NPC.direction * 66 - 4, 0);
	public override void SetDefaults() {
		base.SetDefaults();
		NPC.defense = 0;
		NPC.damage = 35;
		NPC.width = 224;
		NPC.height = 38;
		NPC.noGravity = true;
	}
	public override void ModifyNPCLoot(NPCLoot npcLoot) {
	}
	public override void AI() {
		Blind_Debuff_Global blindGlobal = NPC.GetGlobalNPC<Blind_Debuff_Global>();
		blindGlobal.blindable = true;
		if (NPC.direction == 0) NPC.direction = -1;
		switch (NPC.aiAction) {
			case -1: {
				NPC.velocity *= 0.93f;
				if (NPC.localAI[0].CycleUp(TransformTime)) Transform(HA_24.ID);
				break;
			}
			case 0: {
				NPC.velocity.X += NPC.direction * 0.25f;
				NPC.velocity *= 0.97f;
				Vector2 originalPos = LaserStartPos;
				Vector2 laserPos = originalPos;
				Rectangle basicCheck = new((int)laserPos.X, (int)laserPos.Y, dists.Length, 0);
				for (int i = 0; i < dists.Length; i++) {
					dists[i] = CollisionExt.Raymarch(laserPos, Vector2.UnitY, 16 * 256);
					Max(ref basicCheck.Height, (int)dists[i]);
					laserPos.X++;
				}
				if (blindGlobal.blinded) break;
				int newTarget = -1;
				foreach (Player player in Main.ActivePlayers) {
					if (player.dead || player.invis || player.stealth <= 0) continue;
					Rectangle hitbox = player.Hitbox;
					if (!hitbox.Intersects(basicCheck)) continue;
					int maxIndex = dists.Length - (int)float.Max(laserPos.X - hitbox.Right, 0);
					for (int i = (int)float.Max(originalPos.X - hitbox.X, 0); i < maxIndex; i++) {
						if (hitbox.Y <= originalPos.Y + dists[i]) {
							newTarget = player.whoAmI;
							goto foundTarget;
						}
					}
				}
				foreach (NPC other in Main.ActiveNPCs) {
					if (!other.chaseable || other.ModNPC is IAshenEnemy || OriginsSets.NPCs.TargetDummies[other.type]) continue;
					Rectangle hitbox = other.Hitbox;
					if (!hitbox.Intersects(basicCheck)) continue;
					int maxIndex = dists.Length - (int)float.Max(laserPos.X - hitbox.Right, 0);
					for (int i = (int)float.Max(originalPos.X - hitbox.X, 0); i < maxIndex; i++) {
						if (hitbox.Y <= originalPos.Y + dists[i]) {
							newTarget = other.WhoAmIToTargettingIndex;
							goto foundTarget;
						}
					}
				}
				foundTarget:
				if (newTarget != -1) {
					NPC.target = newTarget;
					NPC.aiAction = 1;
					NPC.netUpdate = true;
					if (!NPC.GetGlobalNPC<OriginGlobalNPC>().silencedDebuff) {
						int packhunter = ModContent.NPCType<Packhunter>();
						Rectangle target = NPC.GetTargetData().Hitbox;
						foreach (NPC npc in Main.ActiveNPCs) {
							if (npc.type == packhunter && npc.aiAction is 0 or 3 && !npc.confused && npc.IsWithin(NPC.targetRect, 112 * 16)) {
								npc.direction = (target.Center.X > npc.Center.X).ToDirectionInt();
								npc.targetRect = target;
								npc.aiAction = 5;
								npc.ai[0] = 0;
								npc.netUpdate = true;
							}
						}
					}
				}
				if (patrolMin != 0 && NPC.direction < 0 && LaserStartPos.X < patrolMin) NPC.direction *= -1;
				else if (patrolMax != 0 && NPC.direction > 0 && LaserStartPos.X > patrolMax) NPC.direction *= -1;
				else {
					Vector2 checkPos = NPC.Center + new Vector2(NPC.direction * NPC.width * 0.5f, 0);
					if ((NPC.collideX && Math.Sign(NPC.oldVelocity.X) == NPC.direction) || !CollisionExt.CanHitRay(checkPos, checkPos + new Vector2(NPC.direction * 16 * 10, 0))) {
						if (LaserStartPos.X < patrolMin) patrolMin = 0;
						if (LaserStartPos.X > patrolMax) patrolMax = 0;
						NPC.direction *= -1;
					}
				}
				break;
			}
			case 1: {
				NPCAimedTarget target = NPC.GetTargetData();
				if (target.Invalid) {
					NPC.aiAction = 0;
					NPC.netUpdate = true;
					break;
				}
				Vector2 dir = (target.Center - NPC.Center).Normalized(out float dist);
				NPC.velocity += dir * 0.25f;
				NPC.velocity *= 0.97f;
				if (dist < 16 * 30) {
					NPC.aiAction = -1;
					NPC.netUpdate = true;
				}
				break;
			}
		}
		NPC.spriteDirection = NPC.direction;
	}
	public override bool CheckActive() => false;
	public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) { }
	public override void FindFrame(int frameHeight) {
		NPC.DoFrames(4);
	}
	public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
		if (!base.PreDraw(spriteBatch, screenPos, drawColor)) return false;
		switch (NPC.aiAction) {
			case 0:
			Vector2 laserPos = LaserStartPos + Main.screenPosition - screenPos;
			laserPos.X += 2;
			for (int i = 2; i < dists.Length - 2; i++) {
				spriteBatch.DrawLine(
					Color.OrangeRed * 0.8f,
					laserPos,
					laserPos + new Vector2(0, dists[i]),
					1
				);
				laserPos.X++;
			}
			break;
		}
		return base.PreDraw(spriteBatch, screenPos, drawColor);
	}
	public override void HitEffect(NPC.HitInfo hit) {
		if (NPC.life <= 0) {
			OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic[0]);
			OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic[1]);
			OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic[2]);
			OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic[3]);
			for (int i = 0; i < 7; i++) {
				OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic);
			}
		} else if (Main.rand.NextBool(5)) {
			OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic);
		}
	}
}
public class HA_24_Missile : ModProjectile {
	public override void SetStaticDefaults() {
		ProjectileID.Sets.DontAttachHideToAlpha[Type] = true;
		Main.projFrames[Type] = 3;
	}
	public override void SetDefaults() {
		Projectile.width = 34;
		Projectile.height = 34;
		Projectile.aiStyle = -1;
		Projectile.hostile = true;
		Projectile.penetrate = -1;
		Projectile.timeLeft = 360;
		Projectile.extraUpdates = 1;
		Projectile.hide = false;
	}
	public override void AI() {
		Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.Pi;
		if (Projectile.frameCounter.CycleUp(4)) Projectile.frame.CycleUp(Main.projFrames[Type]);
		const int HalfSpriteWidth = 52 / 2;
		const int HalfSpriteHeight = 20 / 2;

		int HalfProjWidth = Projectile.width / 2;
		int HalfProjHeight = Projectile.height / 2;

		// Vanilla configuration for "hitbox in middle of sprite"
		DrawOriginOffsetX = 0;
		DrawOffsetX = -(HalfSpriteWidth - HalfProjWidth);
		DrawOriginOffsetY = -(HalfSpriteHeight - HalfProjHeight);
	}
	public override void OnKill(int timeLeft) {
		ExplosiveGlobalProjectile.DoExplosion(Projectile, 96, sound: SoundID.Item14, hostile: true);
	}
	public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) {
		if (Projectile.hide) behindNPCs.Add(index);
	}
}
public class HA_24_Grenade : ModProjectile {
	public override void SetStaticDefaults() {
		ProjectileID.Sets.DontAttachHideToAlpha[Type] = true;
	}
	public override void SetDefaults() {
		Projectile.width = 34;
		Projectile.height = 34;
		Projectile.aiStyle = -1;
		Projectile.hostile = true;
		Projectile.penetrate = -1;
		Projectile.timeLeft = 360;
		Projectile.extraUpdates = 1;
		Projectile.hide = false;
	}
	public override void AI() {
		Projectile.rotation += Projectile.direction * 0.25f;
		Projectile.velocity.Y += 0.08f;
		const int HalfSpriteWidth = 20 / 2;
		const int HalfSpriteHeight = 8 / 2;

		int HalfProjWidth = Projectile.width / 2;
		int HalfProjHeight = Projectile.height / 2;

		// Vanilla configuration for "hitbox in middle of sprite"
		DrawOriginOffsetX = 0;
		DrawOffsetX = -(HalfSpriteWidth - HalfProjWidth);
		DrawOriginOffsetY = -(HalfSpriteHeight - HalfProjHeight);
	}
	public override void OnKill(int timeLeft) {
		ExplosiveGlobalProjectile.DoExplosion(Projectile, 112, sound: SoundID.Item14, hostile: true);
	}
	public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) {
		if (Projectile.hide) behindNPCs.Add(index);
	}
}