using Microsoft.Xna.Framework.Graphics;
using Origins.Core;
using Origins.Graphics;
using Origins.Items.Tools.Wiring;
using Origins.Items.Weapons.Ammo;
using Origins.World.BiomeData;
using PegasusLib.Networking;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;
using static Origins.Tiles.Ashen.Industrial_Door_TE_System;

namespace Origins.Tiles.Ashen {
	public class Industrial_Door : OriginTile, IComplexMineDamageTile, IGlowingModTile, IAshenWireTile {
		public override void Load() {
			new TileItem(this)
			.WithExtraStaticDefaults(this.DropTileItem)
			.WithOnAddRecipes(item => {
				Recipe.Create(item.type)
				.AddRecipeGroup(RecipeGroupID.IronBar)
				.AddIngredient<Scrap>(12)
				.AddTile<Metal_Presser>()
				.Register();
			}).RegisterItem();
			this.SetupGlowKeys();
		}
		public void FancyLightingGlowColor(Tile tile, int x, int y, ref Vector3 color) { }
		public override void SetStaticDefaults() {
			if (!Main.dedServ) GlowTexture = ModContent.Request<Texture2D>(Texture + "_Glow");
			// Properties
			TileID.Sets.CanBeSloped[Type] = false;
			Main.tileSolid[Type] = true;
			Main.tileLighted[Type] = true;
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Catwalk.OverrideTileNoAttach[Type] = false;
			Main.tileLavaDeath[Type] = false;
			TileID.Sets.IsAMechanism[Type] = true;
			TileID.Sets.DrawsWalls[Type] = true;
			TileID.Sets.HasOutlines[Type] = true;
			TileID.Sets.DrawTileInSolidLayer[Type] = true;
			TileID.Sets.CanBeClearedDuringGeneration[Type] = false;

			// Names
			AddMapEntry(FromHexRGB(0x756982), CreateMapEntryName());

			// Placement
			TileObjectData.newTile.CopyFrom(TileObjectData.Style2xX);
			TileObjectData.newTile.Direction = TileObjectDirection.PlaceRight;
			TileObjectData.newTile.FlattenAnchors = true;
			TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
			TileObjectData.newAlternate.Direction = TileObjectDirection.PlaceLeft;
			TileObjectData.addAlternate(1);
			TileObjectData.addTile(Type);
			HitSound = SoundID.Tink;
			DustType = Ashen_Biome.DefaultTileDust;

			TileID.Sets.Suffocate[Type] = true;
			BlockTileInteractions.TilesBlockInteraction[Type] = true;
			ForceHoik.ForceHoikDirection[Type] = GetHoik;
		}
		public override bool CanExplode(int i, int j) => false;
		public override bool Slope(int i, int j) => false;
		public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => Main.tile[i, j].TileFrameX < 18 * 4;
		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b) {
			r = 0.001f;
			g = 0.001f;
			b = 0.001f;
		}
		public override void KillTile(int i, int j, ref bool fail, ref bool effectOnly, ref bool noItem) {
			if (!fail) fail = AshenWireTile.DefaultIsPowered(i, j);
		}
		public override void HitWire(int i, int j) {
			UpdatePowerState(i, j, AshenWireTile.DefaultIsPowered(i, j));
			if (!Ashen_Wire_Data.HittingAshenWires) Toggle(i, j);
		}
		public void UpdatePowerState(int i, int j, bool powered) => AshenWireTile.DefaultUpdatePowerState(i, j, powered, tile => ref tile.TileFrameX, 18 * 4);
		public override bool RightClick(int i, int j) => Toggle(i, j);
		public override void PlaceInWorld(int i, int j, Item item) {
			FrameSurrounding(i, j, out int left, out int top);
			ModContent.GetInstance<Industrial_Door_TE_System>().AddTileEntity(new(left, top));
		}
		public override void DrawEffects(int i, int j, SpriteBatch spriteBatch, ref TileDrawInfo drawData) {
			this.ApplyTileGlow(i, j, ref drawData);
		}
		public CustomTilePaintLoader.CustomTileVariationKey GlowPaintKey { get; set; }
		public AutoCastingAsset<Texture2D> GlowTexture { get; private set; }
		public Color GlowColor => Color.White;
		public static bool Toggle(int i, int j, bool actuallyDo = true, bool? targetOpen = null) {
			TileObjectData data = TileObjectData.GetTileData(Main.tile[i, j]);
			TileUtils.GetMultiTileTopLeft(i, j, data, out int left, out int top);
			Door_Animation animation = Industrial_Door_TE_System.GetAnimation(new(left, top));
			if (animation.IsAnimating) return false;
			if (actuallyDo) new Industrial_Door_Action(new(left, top), targetOpen ?? !animation.TargetOpen).Perform();
			return true;
		}
		public static int GetHoik(int realSlope, Tile tile) => (tile.TileFrameX % 72 >= 36) ? SlopeID.TopRight : SlopeID.TopLeft;
	}
	public class Industrial_Door_Open : Industrial_Door {
		public override void Load() { }
		public override string Texture => typeof(Industrial_Door).GetDefaultTMLName();
		public override void SetStaticDefaults() {
			base.SetStaticDefaults();
			Main.tileSolidTop[Type] = true;
			TileID.Sets.Suffocate[Type] = false;
			TileID.Sets.DrawTileInSolidLayer[Type] = true;
			OriginsSets.Tiles.MultitileCollisionOffset[Type] = OffsetBookcaseCollision;
			RegisterItemDrop(TileItem.Get<Industrial_Door>().Type);
			BlockTileInteractions.TilesBlockInteraction[Type] = false;
			ForceHoik.ForceHoikDirection[Type] = null;
		}
		public override void PostSetDefaults() {
			Main.tileBlockLight[Type] = false;
			Main.tileNoSunLight[Type] = false;
			TileID.Sets.DrawsWalls[Type] = true;
		}
		static void OffsetBookcaseCollision(Tile tile, ref float y, ref int height) {
			height = -1600;
		}
	}
	public class Industrial_Door_TE_System : TESystem {
		Dictionary<Point16, Door_Animation> openDoors;
		static bool[] IsID;
		public override void SetStaticDefaults() => IsID = TileID.Sets.Factory.CreateBoolSet(ModContent.TileType<Industrial_Door>(), ModContent.TileType<Industrial_Door_Open>());
		public override void PreUpdateEntities() {
			openDoors ??= [];
			for (int i = 0; i < tileEntityLocations.Count; i++) {
				Point16 pos = tileEntityLocations[i];
				Tile tile = Main.tile[pos];
				if (tile.HasTile && IsID[tile.TileType]) {
					GetAnimation(pos).Update(pos);
				} else {
					tileEntityLocations.RemoveAt(i--);
				}
			}
			foreach (Point16 item in openDoors.Keys.Except(tileEntityLocations).ToArray()) {
				openDoors.Remove(item);
			}
		}
		public override void LoadWorldData(TagCompound tag) {
			base.LoadWorldData(tag);
			int closed = ModContent.TileType<Industrial_Door>();
			int open = ModContent.TileType<Industrial_Door_Open>();
			openDoors ??= [];
			foreach (Point16 pos in tileEntityLocations) {
				Tile tile = Main.tile[pos];
				TileObjectData data = TileObjectData.GetTileData(tile);
				if (data is null) continue;
				TileUtils.GetMultiTileTopLeft(pos.X, pos.Y, data, out int left, out int top);
				if (pos.X == left && pos.Y == top) {
					if (tile.TileType == open) {
						Door_Animation animation = GetAnimation(pos);
						animation.TargetOpen = true;
						animation.frame = Door_Animation.max_frame;
					} else if (tile.TileType == closed) {
						Door_Animation animation = GetAnimation(pos);
						animation.TargetOpen = false;
						animation.frame = 0;
					}
				}
			}
		}
		public static Door_Animation GetAnimation(Point16 position) {
			Dictionary<Point16, Door_Animation> openDoors = ModContent.GetInstance<Industrial_Door_TE_System>().openDoors;
			openDoors.TryAdd(position, new());
			return openDoors[position];
		}
		public class Door_Animation {
			public bool TargetOpen = false;
			public int frame = 0;
			public int frameCounter = 0;
			public bool IsAnimating => frame != TargetOpen.Mul(max_frame);
			public const int max_frame = 5;
			static int CrushPixels(int frame) {
				switch (frame) {
					case 0:
					return 48;
					case 1:
					return 42;
					case 2:
					return 36;
					case 3:
					return 30;
					case 4:
					return 22;
					case 5:
					return 0;
				}
				return 0;
			}
			static bool ShouldBlock(Tile tile) => tile.TileIsType<Door_Stopper>() && tile.TileFrameY == 0;
			public void Update(Point16 position) {
				if (TargetOpen) {
					if (Main.tile[position].TileFrameX >= 4 * 18) {
						TargetOpen = false;
						if (frame < max_frame) SoundEngine.PlaySound(Origins.Sounds.Alarm2.WithPitch(-1f), position.ToWorldCoordinates(16, 24));
					} else if (frame < max_frame && (ShouldBlock(Main.tile[position + new Point16(0, -1)]) || ShouldBlock(Main.tile[position + new Point16(1, -1)]))) {
						TargetOpen = false;
						SoundEngine.PlaySound(Origins.Sounds.Alarm2.WithPitch(-1f), position.ToWorldCoordinates(16, 24));
						SoundEngine.PlaySound(Origins.Sounds.Bonk.WithPitch(1.5f), position.ToWorldCoordinates(16, 24));
						SoundEngine.PlaySound(Origins.Sounds.MetalDoorClose.WithPitch(1.5f), position.ToWorldCoordinates(16, 24));
						SoundEngine.PlaySound(SoundID.Item37.WithPitch(-1.4f).WithVolume(1f), position.ToWorldCoordinates(16, 24));
						SoundEngine.PlaySound(SoundID.NPCHit4.WithPitch(-1.2f).WithVolume(1f), position.ToWorldCoordinates(16, 24));
					}
				}
				if (!IsAnimating) return;
				if (++frameCounter > 4) {
					frameCounter = 0;
					frame += TargetOpen.ToDirectionInt();
					ushort open = (ushort)ModContent.TileType<Industrial_Door_Open>();
					ushort closed = (ushort)ModContent.TileType<Industrial_Door>();
					TileObjectData data = TileObjectData.GetTileData(Main.tile[position]);
					TileUtils.GetMultiTileTopLeft(position.X, position.Y, data, out int left, out int top);
					int crush = CrushPixels(frame);
					if (!TargetOpen && crush > 0) {
						Rectangle hitbox = new(left * 16, top * 16, 16 * 2, crush);
						bool TryCrush(Entity entity) {
							if (!entity.Hitbox.Intersects(hitbox)) return false;
							float targetPush = top * 16 + crush - entity.position.Y;
							while (targetPush > 0) {
								float pushPart = float.Min(targetPush, 16);
								Vector2 push = new(0, pushPart);
								Vector4 slopeCollision = Collision.SlopeCollision(entity.position, push, entity.width, entity.height, fall: true);
								Vector2 position = slopeCollision.XY();
								push = slopeCollision.ZW();
								push = Collision.TileCollision(position, push, entity.width, entity.height, fallThrough: true, fall2: true);
								entity.position = position + push;
								if (push.Y != pushPart) return true;
								targetPush -= pushPart;
							}
							return false;
						}
						if (!NetmodeActive.Server) {
							Player player = Main.LocalPlayer;
							if (!player.shimmering) {
								if (TryCrush(player)) {
									player.Hurt(
										PlayerDeathReason.ByCustomReason(TextUtils.LanguageTree.Find("Mods.Origins.DeathMessage.Crushed").SelectFrom(player.name).ToNetworkText()),
										player.statLife / (frame + 1),
										0,
										cooldownCounter: -2,
										dodgeable: false,
										knockback: 0,
										scalingArmorPenetration: 1
									);
								}
							}
						}
						if (!NetmodeActive.MultiplayerClient) {
							foreach (NPC npc in Main.ActiveNPCs) {
								if (npc.noTileCollide || npc.boss || NPCID.Sets.ShouldBeCountedAsBoss[npc.type]) continue;
								if (TryCrush(npc)) {
									npc.SimpleStrikeNPC(npc.life / (frame + 1), 0, true, 0, noPlayerInteraction: true);
								}
							}
						}
					}
					bool updateWater = TargetOpen && !WorldGen.noLiquidCheck && !NetmodeActive.MultiplayerClient;
					for (int y = 0; y < data.Height; y++) {
						ushort tileType = (y * 16 + 8 >= crush) ? open : closed;
						for (int x = 0; x < data.Width; x++) {
							Tile tile = Main.tile[left + x, top + y];
							if (!IsID[tile.TileType]) continue;
							tile.TileType = tileType;
							tile.TileFrameY = (short)(frame * 3 * 18 + y * 18);
							if (tileType == open && TargetOpen && !NetmodeActive.MultiplayerClient && tile.LiquidAmount > 0 && !WorldGen.noLiquidCheck) {
								Liquid.AddWater(left + x, top + y);
							}
						}
						if (updateWater && (y * 16 + 8 >= crush) != (y * 16 + 8 >= CrushPixels(frame + 1))) {
							Tile tile = Main.tile[left - 1, top + y];
							if (tile.LiquidAmount > 0) Liquid.AddWater(left - 1, top + y);
							tile = Main.tile[left + 2, top + y];
							if (tile.LiquidAmount > 0) Liquid.AddWater(left + 2, top + y);
						}
					}
				}
			}
		}
		public record class Industrial_Door_Action(Point16 Position, bool Open) : SyncedAction {
			protected override bool ShouldPerform => GetAnimation(Position).TargetOpen != Open;
			public Industrial_Door_Action() : this(default, default) { }
			public override SyncedAction NetReceive(BinaryReader reader) => this with {
				Position = new(reader.ReadInt16(), reader.ReadInt16()),
				Open = reader.ReadBoolean()
			};
			public override void NetSend(BinaryWriter writer) {
				writer.Write((short)Position.X);
				writer.Write((short)Position.Y);
				writer.Write(Open);
			}
			protected override void Perform() {
				GetAnimation(Position).TargetOpen = Open;
				Vector2 soundPosition = Position.ToWorldCoordinates(16, 24);
				if (Open) {
					SoundEngine.PlaySound(Origins.Sounds.MetalDoorOpen.WithPitchRange(0.1f, 0.2f).WithVolume(0.8f), soundPosition);
				} else {
					SoundEngine.PlaySound(Origins.Sounds.MetalDoorClose.WithPitchRange(0.1f, 0.2f).WithVolume(0.8f), soundPosition);
				}
			}
		}
	}
}
