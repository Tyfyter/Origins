using Microsoft.Xna.Framework.Graphics;
using ModLiquidLib.ID;
using ModLiquidLib.ModLoader;
using ModLiquidLib.Utils.Structs;
using Origins.Buffs;
using Origins.Dusts;
using Origins.Liquids.Waterfalls;
using Origins.Tiles.Ashen;
using Origins.Tiles.Other;
using PegasusLib.DynamicCode;
using PegasusLib.Graphics;
using System;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.Liquid;
using Terraria.Graphics;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Light;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace Origins.Liquids;
public class Oil : ModLiquid {
	public static int CanBurnBeBlockedThreshold => 191;
	public static int ID { get; private set; }
	public virtual Color MapColor => FromHexRGB(0x0A0A0A);
	public override void SetStaticDefaults() {
		LiquidRenderer.VISCOSITY_MASK[Type] = 50;
		LiquidRenderer.DEFAULT_OPACITY[Type] = 0.98f;
		LiquidRenderer.WATERFALL_LENGTH[Type] = 4;
		SlopeOpacity = 1f;
		LiquidfallOpacityMultiplier = 0.8f;
		WaterRippleMultiplier = 0.3f;
		SplashDustType = ModContent.DustType<White_Water_Dust>();
		SplashSound = SoundID.SplashWeak;
		FallDelay = 0;
		ChecksForDrowning = true;
		AllowEmitBreathBubbles = false;
		PlayerMovementMultiplier = 0.375f;
		StopWatchMPHMultiplier = PlayerMovementMultiplier;
		NPCMovementMultiplierDefault = PlayerMovementMultiplier;
		ProjectileMovementMultiplier = PlayerMovementMultiplier;
		ExtinguishesOnFireDebuffs = false;
		AddMapEntry(MapColor);
		if (GetType() == typeof(Oil)) ID = Type;
	}
	//ChooseWaterfallStyle allows for the selection of what waterfall style this liquid chooses when next to a slope.
	public override int ChooseWaterfallStyle(int i, int j) {
		return ModContent.GetInstance<Oil_Fall>().Slot;
	}
	//LiquidLightMaskMode is how the game decides what lightMaskMode to use when this liquid is over a tile
	//We set this to none, this is due to the liquid emitting light, needing no special lightMaskMode for its interaction with light.
	public override LightMaskMode LiquidLightMaskMode(int i, int j) {
		return LightMaskMode.Honey;
	}
	//Using EvaporatesInHell, we are able to choose whether this liquid evaporates in hell, based on a condition.
	//For custom evaporation, use UpdateLiquid override.
	public override bool EvaporatesInHell(int i, int j) {
		if (j > Main.UnderworldLayer) {
			Main.tile[i, j].SetLiquidType(Burning_Oil.ID);
		}
		return false;
	}
	//Using RetroDrawEffects, we can do stuff only during the rendering of liquids in the retro lighting style.
	//Here we set the opacity we want during retro lighting so that its consistant with the opacity of the liquid when not in the retro lighting style
	//NOTE: Despite being having RETRO in the name, this also applies to the "Trippy" Lighting style as well.
	public override void RetroDrawEffects(int i, int j, SpriteBatch spriteBatch, ref RetroLiquidDrawInfo drawData, float liquidAmountModified, int liquidGFXQuality) {
		drawData.liquidAlphaMultiplier *= 1.8f;
		if (drawData.liquidAlphaMultiplier > 1f) {
			drawData.liquidAlphaMultiplier = 1f;
		}
	}
	//Here we use the OnNPCCollision and OnPlayerCollision hooks to apply effects to both entities
	//Firstly, we apply the dryad's ward debuff to NPCs
	public override void OnNPCCollision(NPC npc) {
		//Make sure that the NPC can take damage, and the game is not a player on a server
		if (!npc.dontTakeDamage && !NetmodeActive.MultiplayerClient) npc.AddBuff(BuffID.Oiled, 15 * 60);
		if (npc.onFire || npc.onFire3) {
			foreach (Point pos in ContentExtensions.LiquidCollision(npc.position, npc.width, npc.height)) {
				Tile tile = Main.tile[pos];
				if (tile.LiquidType == Oil.ID) {
					tile.LiquidType = Burning_Oil.ID;
					UpdateAdjacentLiquids(pos.X, pos.Y);
				}
			}
		}
	}
	//Secondly, we apply the 2nd tier of Well Fed for 30 seconds
	public override void OnPlayerCollision(Player player) {
		player.AddBuff(ModContent.BuffType<Oiled_Debuff>(), 15 * 60);
		if (player.onFire || player.onFire3) {
			foreach (Point pos in ContentExtensions.LiquidCollision(player.position, player.width, player.height)) {
				Tile tile = Main.tile[pos];
				if (tile.LiquidType == Oil.ID) {
					tile.LiquidType = Burning_Oil.ID;
					UpdateAdjacentLiquids(pos.X, pos.Y);
				}
			}
		}
	}
	public override void OnProjectileCollision(Projectile proj) {
		if (OriginsSets.Projectiles.FireProjectiles[proj.type]) {
			Rectangle hitbox = proj.Hitbox;
			ProjectileLoader.ModifyDamageHitbox(proj, ref hitbox);
			foreach (Point pos in ContentExtensions.LiquidCollision(hitbox.TopLeft(), hitbox.Width, hitbox.Height)) {
				Tile tile = Main.tile[pos];
				if (tile.LiquidType == Oil.ID) {
					tile.LiquidType = Burning_Oil.ID;
					UpdateAdjacentLiquids(pos.X, pos.Y);
				}
			}
		}
	}
	//Here we animate our liquid seperately from other liquids in the game.
	//Instead of having our liquid animate normally, we animate it simiarly, except the liquid is animated almost half as slow
	public override void AnimateLiquid(GameTime gameTime, ref int frame, ref float frameState) {
		float frameSpeed = Main.windSpeedCurrent * 15f;
		frameSpeed = ((!(frameSpeed < 0f)) ? (frameSpeed + 5f) : (frameSpeed - 5f));
		frameSpeed = MathF.Abs(frameSpeed);
		frameState += frameSpeed * (float)gameTime.ElapsedGameTime.TotalSeconds;
		if (frameState < 0f)
			frameState += 16f;

		frameState %= 16f;

		frame = (int)frameState;
	}
	//These methods provide a way to edit the waves produced by a liquid
	//both modify the waves to be slightly larger and offset slightly less when moving through
	public override void NPCRippleModifier(NPC npc, ref float rippleStrength, ref float rippleOffset) {
		if (!npc.wet)
			rippleOffset = -1f;

		float factor = npc.wetCount / 9f;

		rippleStrength += 0.25f * factor;

		rippleStrength *= 0.5f;
	}

	public override void PlayerRippleModifier(Player player, ref float rippleStrength, ref float rippleOffset) {
		if (!player.wet)
			rippleOffset = -1f;

		float factor = player.wetCount / 9f;

		rippleStrength += 0.5f * factor;

		rippleStrength *= 0.75f;
	}
	public override int LiquidMerge(int i, int j, int otherLiquid) {
		switch (otherLiquid) {
			case LiquidID.Shimmer: return ModContent.TileType<Super_Sludge>();
		}
		return ModContent.TileType<Murky_Sludge>();
	}
	public override bool PreLiquidMerge(int liquidX, int liquidY, int tileX, int tileY, int otherLiquid) {
		switch (otherLiquid) {
			case LiquidID.Shimmer: return true;
		}
		if (Type == Burning_Oil.ID) {
			IgniteOil(tileX - 1, tileY);
			IgniteOil(tileX + 1, tileY);
			IgniteOil(tileX, tileY);
			IgniteOil(liquidX, liquidY);
		} else {
			switch (otherLiquid) {
				case LiquidID.Lava:
				IgniteOil(tileX, tileY);
				IgniteOil(liquidX, liquidY);
				break;

				default:
				if (otherLiquid == Burning_Oil.ID) goto case LiquidID.Lava;
				break;
			}
		}
		return false;
	}
	public static void IgniteOil(int i, int j) {
		Tile tile = Main.tile[i, j];
		if (tile.LiquidType == ID && (tile.LiquidAmount <= CanBurnBeBlockedThreshold || !BlocksIgniting(Main.tile[i, j - 1]))) {
			tile.LiquidType = Burning_Oil.ID;
			UpdateAdjacentLiquids(i, j);
		}
	}
	public static bool BlocksIgniting(Tile tile) {
		return (tile.HasTile && Main.tileSolid[tile.TileType]) || tile.LiquidAmount > CanBurnBeBlockedThreshold;
	}
	public static void UpdateAdjacentLiquids(int i, int j) {
		static void TileFrame(int i, int j) {
			if (Main.tile[i, j].LiquidAmount > 0) WorldGen.TileFrame(i, j);
		}
		TileFrame(i - 1, j - 1);
		TileFrame(i - 1, j);
		TileFrame(i - 1, j + 1);
		TileFrame(i, j - 1);
		TileFrame(i, j);
		TileFrame(i, j + 1);
		TileFrame(i + 1, j - 1);
		TileFrame(i + 1, j);
		TileFrame(i + 1, j + 1);
	}
	#region Splashing
	public void CreateDust(Entity entity) {
		int type = OriginsModIntegrations.CheckAprilFools() ? ModContent.DustType<Black_Smoke_Dust>() : SplashDustType;
		Color color = OriginsModIntegrations.CheckAprilFools() ? default : FromHexRGB(0x1B1B1B);
		Dust dust = Dust.NewDustDirect(new Vector2(entity.position.X - 6f, entity.position.Y + (entity.height / 2) - 8f), entity.width + 12, 24, type, newColor: color);
		dust.velocity.Y -= 1f;
		dust.velocity.X *= 2.5f;
		dust.scale = 1.3f;
		dust.alpha = 100;
		dust.noGravity = true;
	}
	public override bool OnPlayerSplash(Player player, bool isEnter) {
		for (int i = 0; i < 20; i++) {
			CreateDust(player);
		}
		SoundEngine.PlaySound(SplashSound, player.position);
		return false;
	}
	public override bool OnNPCSplash(NPC npc, bool isEnter) {
		for (int i = 0; i < 10; i++) {
			CreateDust(npc);
		}
		//only play the sound if the npc isnt a slime, mouse, tortoise, or if it has no gravity
		if (npc.aiStyle != NPCAIStyleID.Slime &&
				npc.type != NPCID.BlueSlime && npc.type != NPCID.MotherSlime && npc.type != NPCID.IceSlime && npc.type != NPCID.LavaSlime &&
				npc.type != NPCID.Mouse &&
				npc.aiStyle != Terraria.ID.NPCAIStyleID.GiantTortoise &&
				!npc.noGravity) {
			SoundEngine.PlaySound(SplashSound, npc.position);
		}
		return false;
	}

	public override bool OnProjectileSplash(Projectile proj, bool isEnter) {
		for (int i = 0; i < 10; i++) {
			CreateDust(proj);
		}
		SoundEngine.PlaySound(SplashSound, proj.position);
		return false;
	}

	public override bool OnItemSplash(Item item, bool isEnter) {
		for (int i = 0; i < 5; i++) {
			CreateDust(item);
		}
		SoundEngine.PlaySound(SplashSound, item.position);
		return false;
	}
	#endregion
}
public class Burning_Oil : Oil {
	public new static int ID { get; private set; }
	public static int DifficultyMult => Main.masterMode ? 3 : (Main.expertMode ? 2 : 1);
	public override Color MapColor => FromHexRGB(0x1C120D);
	public override void SetStaticDefaults() {
		base.SetStaticDefaults();
		LiquidID_TLmod.Sets.CountsAsLiquidSource[Type][Oil.ID] = true;
		UsesLavaCollisionForWet = true;
		ID = Type;
	}
	public override void ModifyNearbyTiles(int i, int j, int liquidX, int liquidY) {
		Tile tile = Framing.GetTileSafely(i, j);
		if (TileID.Sets.Grass[tile.TileType]) tile.TileType = TileID.Dirt;
		else if (TileID.Sets.GrassSpecial[tile.TileType]) tile.TileType = TileID.Mud;
		else if (TileID.Sets.NeedsGrassFraming[tile.TileType] && TileID.Sets.NeedsGrassFramingDirt[tile.TileType] != TileID.Ash) tile.TileType = (ushort)TileID.Sets.NeedsGrassFramingDirt[tile.TileType];
		else return;
		WorldGen.SquareTileFrame(i, j);
		if (NetmodeActive.Server) NetMessage.SendTileSquare(-1, i, j, 1);
	}
	public override int ChooseWaterfallStyle(int i, int j) {
		return ModContent.GetInstance<Burning_Oil_Fall>().Slot;
	}
	public override void OnNPCCollision(NPC npc) {
		if (!npc.dontTakeDamage && !NetmodeActive.MultiplayerClient) {
			npc.AddBuff(BuffID.Oiled, 15 * 60);
			npc.AddBuff(BuffID.OnFire3, 3 * 60);
		}
	}
	public override void OnPlayerCollision(Player player) {
		player.AddBuff(ModContent.BuffType<Oiled_Debuff>(), 15 * 60);
		player.AddBuff(BuffID.OnFire, 3 * 60);
	}
	public override void OnProjectileCollision(Projectile proj) { }
	public override bool UpdateLiquid(int i, int j, Liquid liquid) {
		Tile tile = Main.tile[i, j];
		if (tile.LiquidAmount > CanBurnBeBlockedThreshold && BlocksIgniting(Main.tile[i, j - 1]) && (Liquid.quickFall || Main.rand.NextBool(3))) {
			tile.LiquidType = Oil.ID;
		} else {
			const int rate = 2;
			if (tile.LiquidAmount > rate) {
				tile.LiquidAmount -= rate;
			} else {
				tile.LiquidAmount = 0;
			}
			if (Liquid.quickFall && tile.LiquidAmount > rate) tile.LiquidAmount = rate;
			UpdateAdjacentLiquids(i, j);
		}
		return base.UpdateLiquid(i, j, liquid);
	}
	public override void EmitEffects(int i, int j, LiquidRenderer.LiquidCache liquidCache) {
		int amount = Main.tile[i, j].LiquidAmount;
		if (amount == 0) return;
		if (Main.rand.NextBool(10000 / amount)) Dust.NewDustPerfect(new Vector2(i + Main.rand.NextFloat(), j + Main.rand.NextFloat() * (255 - amount)) * 16, DustID.Torch);
	}
	public override bool PreDraw(int i, int j, LiquidRenderer.LiquidDrawCache liquidDrawCache, Vector2 drawOffset, bool isBackgroundDraw) {
		if (isBackgroundDraw) return true;
		if (liquidDrawCache.IsSurfaceLiquid && liquidDrawCache.SourceRectangle.Width == 16) {
			Vector4 area = new((i << 4) + 8, (j << 4), 16, 16);
			Unsafe.As<Vector4, Vector2>(ref area) += drawOffset + liquidDrawCache.LiquidOffset;
			Main.tileBatch.Draw(
				TextureAssets.Flame.Value,
				area,
				null,
				white,
				TextureAssets.Flame.Value.Size() * 0.5f,
				SpriteEffects.None,
				MathF.Sin(i + (float)(Main.timeForVisualEffects * 0.1))
			);
			return true;
		}
		return base.PreDraw(i, j, liquidDrawCache, drawOffset, isBackgroundDraw);
	}
	static readonly VertexColors white = new(Color.White);
	public override void PostDraw(int i, int j, LiquidRenderer.LiquidDrawCache liquidDrawCache, Vector2 drawOffset, bool isBackgroundDraw) {
		if (isBackgroundDraw || OriginClientConfig.Instance.DisableCoolVisualEffects || liquidDrawCache.SourceRectangle.Width != 16) return;

		Vector2 area = new Vector2((i << 4) + 8, (j << 4) - 12) + drawOffset + liquidDrawCache.LiquidOffset;
		int maxLength = 8;
		float[] oldRot = new float[maxLength];
		Vector2[] oldPos = new Vector2[maxLength];
		float sectionLength = 8 + MathF.Sin(i + (float)(Main.timeForVisualEffects * 0.1)) * 2;
		ColorStart = Color.Goldenrod;
		ColorEnd = Color.OrangeRed * 0.5f;
		int liq = Main.tile[i, j].LiquidAmount - 24;
		if (liq < 64f) {
			float opacity = liq / 64f;
			ColorStart *= opacity;
			ColorEnd *= opacity;
			sectionLength -= (1 - opacity) * 4;
		}
		for (int k = 0; k < maxLength; k++) {
			oldRot[k] = MathHelper.PiOver2;
			oldPos[k] = area - Vector2.UnitY * sectionLength * (k - 2);
		}
		Burning_Oil_Overlay._vertexStrip.AddStrip(oldPos, oldRot, StripColors, _ => 32, default, maxLength, includeBacksides: false);
	}
	public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b) {
		float strength = 0.55f + (270 - Main.mouseTextColor) / 900f;
		Max(ref r, strength);
		Max(ref g, strength * 0.6f);
		Max(ref b, strength * 0.2f);
	}
	public Color ColorStart;
	public Color ColorEnd;

	private Color StripColors(float progressOnStrip) {
		Color result = Color.Lerp(ColorStart, ColorEnd, Utils.GetLerpValue(0f, 0.7f, progressOnStrip, clamped: true)) * (1f - Utils.GetLerpValue(0f, 0.98f, progressOnStrip, clamped: true));
		result.A /= 2;
		//result *= spriteDirections[Math.Max((int)(progressOnStrip * spriteDirections.Length) - 1, 0)];
		return result;
	}
}

public readonly struct VertexMultiStrip() {
	static readonly Action<VertexStrip, VertexStrip> _CopyVertices = PegasusLib.PegasusLib.Compile<Action<VertexStrip, VertexStrip>>("CopyVertices_Impl",
		OpCodes.Ldarg_0,
		Instr.LoadFieldA<VertexStrip>("_vertices"),
		OpCodes.Ldarg_0,
		Instr.LoadFieldA<VertexStrip>("_vertexAmountCurrentlyMaintained"),
		OpCodes.Ldarg_0,
		Instr.LoadFieldA<VertexStrip>("_indices"),
		OpCodes.Ldarg_0,
		Instr.LoadFieldA<VertexStrip>("_indicesAmountCurrentlyMaintained"),

		OpCodes.Ldarg_1,
		Instr.LoadField(typeof(VertexStrip), "_vertices"),
		OpCodes.Ldarg_1,
		Instr.LoadField(typeof(VertexStrip), "_vertexAmountCurrentlyMaintained"),
		OpCodes.Ldarg_1,
		Instr.LoadField(typeof(VertexStrip), "_indices"),
		OpCodes.Ldarg_1,
		Instr.LoadField(typeof(VertexStrip), "_indicesAmountCurrentlyMaintained"),
		(OpCodes.Call, ((Delegate)CopyVertices<int>).Method.GetGenericMethodDefinition().MakeGenericMethod(typeof(VertexStrip).GetNestedType("CustomVertexInfo", BindingFlags.Public | BindingFlags.NonPublic))),
		Instr.Ret
	);
	static readonly Action<VertexStrip> ClearStrip = PegasusLib.PegasusLib.Compile<Action<VertexStrip>>("ClearStrip",
		OpCodes.Ldarg_0,
		OpCodes.Ldc_I4_0,
		SetField<VertexStrip>("_vertexAmountCurrentlyMaintained"),
		OpCodes.Ldarg_0,
		OpCodes.Ldc_I4_0,
		SetField<VertexStrip>("_indicesAmountCurrentlyMaintained"),
		Instr.Ret
	);
	static Instr SetField<T>(string field) => SetField(typeof(T), field);
	static Instr SetField(Type type, string field) {
		FieldInfo fieldInfo = type.GetField(field, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);
		return new(fieldInfo.IsStatic ? OpCodes.Stsfld : OpCodes.Stfld, fieldInfo);
	}
	static void CopyVertices<TVertexInfo>(
		ref TVertexInfo[] targetVertices, ref int targetVertexAmountCurrentlyMaintained, ref short[] targetIndices, ref int targetIndicesAmountCurrentlyMaintained,
		TVertexInfo[] _vertices, int _vertexAmountCurrentlyMaintained, short[] _indices, int _indicesAmountCurrentlyMaintained
	) {
		int oldVertices = targetVertexAmountCurrentlyMaintained;
		int oldIndices = targetIndicesAmountCurrentlyMaintained;
		if (targetVertices.Length < targetVertexAmountCurrentlyMaintained + _vertexAmountCurrentlyMaintained) Array.Resize(ref targetVertices, targetVertexAmountCurrentlyMaintained + _vertexAmountCurrentlyMaintained);
		if (targetIndices.Length < targetIndicesAmountCurrentlyMaintained + _indicesAmountCurrentlyMaintained) Array.Resize(ref targetIndices, targetIndicesAmountCurrentlyMaintained + _indicesAmountCurrentlyMaintained);
		_vertices.CopyTo(targetVertices, oldVertices);
		for (int i = 0; i < _indices.Length; i++) targetIndices[i + oldIndices] = (short)(_indices[i] + targetVertexAmountCurrentlyMaintained);
		targetVertexAmountCurrentlyMaintained += _vertexAmountCurrentlyMaintained;
		targetIndicesAmountCurrentlyMaintained += _indicesAmountCurrentlyMaintained;
	}
	readonly VertexStrip workingStrip = new();
	readonly VertexStrip vertexStrip = new();
	public void AddStrip(Vector2[] positions, float[] rotations, VertexStrip.StripColorFunction colorFunction, VertexStrip.StripHalfWidthFunction widthFunction, Vector2 offsetForAllPositions = default, int? expectedVertexPairsAmount = null, bool includeBacksides = false) {
		workingStrip.PrepareStrip(positions, rotations, colorFunction, widthFunction, offsetForAllPositions, expectedVertexPairsAmount, includeBacksides);
		_CopyVertices(vertexStrip, workingStrip);
	}
	public void Clear() => ClearStrip(vertexStrip);
	public void DrawTrail() => vertexStrip.DrawTrail();
}
public class Burning_Oil_Overlay() : Overlay(EffectPriority.Medium, RenderLayers.ForegroundWater), ILoadable {
	public static VertexMultiStrip _vertexStrip = new();
	public override void Draw(SpriteBatch spriteBatch) {
		Matrix transformationMatrix = Main.GameViewMatrix.TransformationMatrix;
		transformationMatrix.Translation += new Vector3((Main.sceneWaterPos - Main.screenPosition) * Main.GameViewMatrix.Zoom, 0);
		using GraphicsExt.SpritebatchOverride _ = spriteBatch.OverrideState(SpriteSortMode.Immediate, transformMatrix: transformationMatrix);
		MiscShaderData miscShaderData = GameShaders.Misc["FlameLash"];
		miscShaderData.UseSaturation(-1f);
		miscShaderData.UseOpacity(4);
		miscShaderData.Apply();
		_vertexStrip.DrawTrail();
		Main.pixelShader.CurrentTechnique.Passes[0].Apply();
		if (Main.renderCount == 1) _vertexStrip.Clear();
	}
	public override void Update(GameTime gameTime) { }
	public override void Activate(Vector2 position, params object[] args) {
		Mode = OverlayMode.Active;
	}
	public override void Deactivate(params object[] args) { }
	public override bool IsVisible() => true;
	public static void ForceActive() {
		if (Overlays.Scene[typeof(Burning_Oil_Overlay).FullName].Mode != OverlayMode.Active) {
			Overlays.Scene.Activate(typeof(Burning_Oil_Overlay).FullName, default);
		}
	}
	public void Load(Mod mod) {
		Overlays.Scene[GetType().FullName] = this;
	}
	public void Unload() { }
}