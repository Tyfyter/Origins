using Microsoft.Xna.Framework.Graphics;
using Origins.Items.Materials;
using Origins.Items.Tools.Wiring;
using Origins.Journal;
using Origins.World.BiomeData;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using static Terraria.ModLoader.ModContent;

namespace Origins.Tiles.Ashen {
	public class Transistor : OriginTile, IAshenTile, IAshenPowerConduitTile, IGlowingModTile, IAshenWireTile {
		public virtual Color MapColor => FromHexRGB(0x7a391a);
		public AutoCastingAsset<Texture2D> GlowTexture { get; private set; }
		public Color GlowColor => Color.White;
		public sealed override void Load() => this.SetupGlowKeys();
		public Graphics.CustomTilePaintLoader.CustomTileVariationKey GlowPaintKey { get; set; }
		public void FancyLightingGlowColor(Tile tile, int x, int y, ref Vector3 color) {
			if (tile.TileFrameY >= 3 * 18) color.DoFancyGlow(new(1.05f, 0.75f, 0f), tile.TileColor);
		}
		public override void SetStaticDefaults() {
			if (!Main.dedServ) GlowTexture = Request<Texture2D>(Texture + "_Glow");
			Origins.PotType.Add(Type, (0, -1, -1));
			Origins.PileType.Add(Type, ((ushort)TileType<Ashen_Foliage>(), 0, 6));
			Main.tileFrameImportant[Type] = true;
			Main.tileSolid[Type] = false;
			Main.tileBlockLight[Type] = false;
			Main.tileMergeDirt[Type] = false;
			Catwalk.OverrideTileNoAttach[Type] = false;
			TileID.Sets.IsAMechanism[Type] = true;
			TileID.Sets.DrawTileInSolidLayer[Type] = true;
			TileID.Sets.CanBeClearedDuringGeneration[Type] = false;
			AddMapEntry(MapColor, CreateMapEntryName());

			MinPick = 65;
			MineResist = 2;
			HitSound = SoundID.Tink;
			DustType = Ashen_Biome.DefaultTileDust;
			RegisterItemDrop(ItemType<Transistor_Item>());
		}
		public override bool TileFrame(int i, int j, ref bool resetFrame, ref bool noBreak) {
			Tile tile = Main.tile[i, j];
			Point16 pos = new(i, j);
			Point16 direction = GetDirection(tile);
			bool IsInvalidConnecton(int offset) {
				Point16 position = pos + new Point16(direction.X * offset, direction.Y * offset);
				Tile other = Framing.GetTileSafely(position);
				if (!other.HasTile) return true;
				if (other.TileType != Type) return true;
				if (other.TileFrameX != tile.TileFrameX) return true;
				if ((other.TileFrameY % (3 * 18)) != (tile.TileFrameY % (3 * 18) + 18 * offset)) return true;
				return false;
			}
			switch ((tile.TileFrameY / 18) % 3) {
				case 0: {
					if (IsInvalidConnecton(1) || IsInvalidConnecton(2)) {
						WorldGen.KillTile(pos.X, pos.Y, noItem: true);
					}
					return false;
				}
				case 1: {
					if (IsInvalidConnecton(-1) || IsInvalidConnecton(1)) {
						WorldGen.KillTile(pos.X, pos.Y, noItem: true);
					}
					return false;
				}
				case 2: {
					if (IsInvalidConnecton(-2) || IsInvalidConnecton(-1)) {
						WorldGen.KillTile(pos.X, pos.Y, noItem: true);
					}
					return false;
				}
			}
			return base.TileFrame(i, j, ref resetFrame, ref noBreak);
		}
		public override void HitWire(int i, int j) {
			Tile tile = Main.tile[i, j];
			switch ((tile.TileFrameY / 18) % 3) {
				case 0: {
					Wiring.SkipWire(i, j);
					if (Ashen_Wire_Data.HittingAshenWires) UpdatePowerState(i, j, IsPowered(i, j));
					/*if (tile.TileFrameY.TrySet((short)(tile.Get<Ashen_Wire_Data>().AnyPower ? 18 * 3 : 0))) {
						Wiring.SkipWire(i, j);
						UpdateTransistor(new(i, j));
					}*/
					break;
				}
				case 1: {
					tile.TileFrameY = (short)((tile.TileFrameY + 3 * 18) % (6 * 18));
					Wiring.SkipWire(i, j);
					UpdateTransistor(new Point16(i, j) - GetDirection(tile));
					break;
				}
			}
		}
		public override void DrawEffects(int i, int j, SpriteBatch spriteBatch, ref TileDrawInfo drawData) {
			drawData.glowColor = GlowColor;
			drawData.glowSourceRect = new(drawData.tileFrameX, drawData.tileFrameY, 16, 16);
			drawData.glowTexture = this.GetGlowTexture(drawData.tileCache.TileColor);
		}
		public void UpdatePowerState(int i, int j, bool powered) {
			Tile tile = Main.tile[i, j];
			if ((tile.TileFrameY / 18) % 3 != 0) return;
			SetTilePowerFrame(i, j, powered);
			UpdateTransistor(new(i, j));
		}
		public bool IsPowered(int i, int j) {
			Tile tile = Main.tile[i, j];
			if ((tile.TileFrameY / 18) % 3 != 0) return false;
			Point16 pos = new(i, j);
			bool inputPower = false;
			if (tile.Get<Ashen_Wire_Data>().AnyPower) {
				using IAshenPowerConduitTile.WalkedConduitOutput _ = new(pos);
				inputPower = IAshenPowerConduitTile.FindValidPowerSource(pos, 0)
						|| IAshenPowerConduitTile.FindValidPowerSource(pos, 1)
						|| IAshenPowerConduitTile.FindValidPowerSource(pos, 2);
			}
			return inputPower;
		}
		public static void UpdateTransistor(Point16 pos) {
			Tile input = Main.tile[pos];
			Point16 dir = GetDirection(input);

			pos += dir;
			Tile @switch = Main.tile[pos];
			pos += dir;
			Tile output = Main.tile[pos];

			bool power = @switch.TileFrameY >= 3 * 18 && input.TileFrameY >= 3 * 18;
			Ashen_Wire_Data.SetTilePowered(pos.X, pos.Y, power);
			SetTilePowerFrame(pos.X, pos.Y, power);
		}
		static void SetTilePowerFrame(int i, int j, bool on) {
			Tile tile = Main.tile[i, j];
			if (tile.TileFrameY.TrySet((short)((tile.TileFrameY + 3 * 18) % (3 * 18) + on.ToInt() * 3 * 18)))
				NetSyncTile(i, j);
		}
		static void NetSyncTile(int i, int j) {
			NetMessage.SendData(MessageID.TileSquare, Main.myPlayer, -1, null, i, j, 1, 1);
		}
		public static Point16 GetDirection(Tile tile) {
			switch (tile.TileFrameX / 18) {
				case 0:
				return new(0, 1);
				case 1:
				return new(0, -1);
				case 2:
				return new(-1, 0);
				case 3:
				return new(1, 0);

				default:
				throw new ArgumentException($"Invalid frame {tile.TileFrameX}");
			}
		}
		public bool TryPlace(int i, int j) {
			return TryGetPlacement(new(i, j), out IEnumerable<(Point pos, Point frame)> placement) && TryPlace(placement);
		}
		public bool TryPlace(Point position, Point direction) => TryPlace(GetPlacement(position, direction));
		public bool TryPlace(IEnumerable<(Point pos, Point frame)> placement) {
			placement = placement.ToArray();
			if (placement.Count() != 3) throw new ArgumentException($"Invalid placement [{string.Join(", ", placement)}], must have 3 positions");
			foreach ((Point pos, _) in placement) {
				Tile tile = Framing.GetTileSafely(pos);
				if (tile.HasTile && !(Main.tileCut[tile.TileType] || TileID.Sets.BreakableWhenPlacing[tile.TileType])) {
					return false;
				}
			}
			Point? first = null;
			foreach ((Point pos, Point frame) in placement) {
				Tile tile = Framing.GetTileSafely(pos);
				if (tile.HasTile) WorldGen.KillTile(pos.X, pos.Y);
				tile.HasTile = true;
				tile.TileType = Type;
				tile.TileFrameX = (short)frame.X;
				tile.TileFrameY = (short)frame.Y;
				NetSyncTile(pos.X, pos.Y);
				first ??= pos;
			}
			(int i, int j) = first.Value;
			UpdatePowerState(i, j, IsPowered(i, j));
			UpdateTransistor(new(first.Value));
			return true;
		}
		public static bool TryGetPlacement(Point pos, out IEnumerable<(Point pos, Point frame)> placement) {
			int mouseX = Main.mouseX;
			int mouseY = Main.mouseY;
			int lastMouseX = Main.lastMouseX;
			int lastMouseY = Main.lastMouseY;
			try {
				PlayerInput.SetZoom_MouseInWorld();
				Vector2 diff = Main.MouseWorld - pos.ToWorldCoordinates();
				if (diff == default || diff.HasNaNs()) diff = -Vector2.UnitY;
				Point direction;
				if (Math.Abs(diff.X) >= Math.Abs(diff.Y)) {
					direction = new(Math.Sign(diff.X), 0);
				} else {
					direction = new(0, Math.Sign(diff.Y));
				}
				placement = GetPlacement(pos, direction);
			} finally {
				Main.mouseX = mouseX;
				Main.mouseY = mouseY;
				Main.lastMouseX = lastMouseX;
				Main.lastMouseY = lastMouseY;
			}
			return true;
		}
		public static IEnumerable<(Point pos, Point frame)> GetPlacement(Point pos, Point direction) {
			if (Math.Abs(direction.X) + Math.Abs(direction.Y) != 1) throw new ArgumentException($"Invalid direction {direction}, direction must have a magnitude of 1", nameof(direction));
			Point frame = new();
			switch (direction) {
				case (0, 1):
				frame.X = 0 * 18;
				break;
				case (0, -1):
				frame.X = 1 * 18;
				break;
				case (-1, 0):
				frame.X = 2 * 18;
				break;
				case (1, 0):
				frame.X = 3 * 18;
				break;

				default:
				throw new ArgumentException($"Invalid direction {direction}, direction must have a magnitude of 1", nameof(direction));
			}
			for (int i = 0; i < 3; i++) {
				yield return (pos, frame);
				pos += direction;
				frame.Y += 18;
			}
		}

		public bool ShouldCountAsPowerSource(Point16 position, int forWireType) {
			using IAshenPowerConduitTile.WalkedConduitOutput _ = new(position);
			Point16 dir = GetDirection(Main.tile[position]);
			position -= dir + dir;
			return IAshenPowerConduitTile.FindValidPowerSource(position, 0)
				|| IAshenPowerConduitTile.FindValidPowerSource(position, 1)
				|| IAshenPowerConduitTile.FindValidPowerSource(position, 2);
		}
	}
	public class Transistor_Item : ModItem, ISpecialTilePreviewItem {
		public override void SetStaticDefaults() {
			Item.ResearchUnlockCount = 100;
			SprockeyEntry.AddEntryOnUse<Transistor_Entry>(this);
		}
		public override void SetDefaults() {
			Item.DefaultToPlaceableTile(TileType<Transistor>());
			Item.placeStyle = Item.createTile;
			Item.createTile = -1;
			Item.mech = true;
		}
		public override void AddRecipes() {
			CreateRecipe(2)
			.AddIngredient(ItemID.Wire, 4)
			.AddRecipeGroup(ALRecipeGroups.CopperBars)
			.AddIngredient<Silicon_Bar>()
			.AddTile<Metal_Presser>()
			.Register();
		}
		public override bool? UseItem(Player player) {
			if (player.whoAmI != Main.myPlayer || !player.ItemAnimationJustStarted || TileLoader.GetTile(Item.placeStyle) is not Transistor transistor) return false;
			if (!transistor.TryPlace(Player.tileTargetX, Player.tileTargetY)) return false;
			SoundEngine.PlaySound(SoundID.Dig, new Vector2(Player.tileTargetX * 16 + 8, Player.tileTargetY * 16 + 8));
			return true;
		}
		public void DrawPreview() {
			if (Item.placeStyle == -1) return;
			if (!Transistor.TryGetPlacement(new(Player.tileTargetX, Player.tileTargetY), out IEnumerable<(Point pos, Point frame)> placement)) return;
			Color color = Color.White;
			foreach ((Point pos, _) in placement) {
				Tile tile = Framing.GetTileSafely(pos);
				if (tile.HasTile && !(Main.tileCut[tile.TileType] || TileID.Sets.BreakableWhenPlacing[tile.TileType])) {
					color = Color.Red * 0.7f;
					break;
				}
			}
			color *= 0.5f;
			Texture2D texture = TextureAssets.Tile[Item.placeStyle].Value;
			foreach ((Point pos, Point frame) in placement) {
				Main.spriteBatch.Draw(
					texture,
					pos.ToWorldCoordinates(0, 0) - Main.screenPosition,
					new Rectangle(frame.X, frame.Y, 16, 16),
					color
				);
			}
		}
	}
}
