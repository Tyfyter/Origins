using Microsoft.Xna.Framework.Graphics;
using Origins.Graphics;
using Origins.Tiles.Ashen;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.Drawing;
using Terraria.Graphics;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using static Origins.Tiles.ComplexFrameTile;
using static Origins.Tiles.ComplexFrameTile.MultiTileMergeOverlay.TextureData;
using CustomTileVariationKey = Origins.Graphics.CustomTilePaintLoader.CustomTileVariationKey;

namespace Origins.Tiles; 
public abstract class OriginTile : ModTile {
	public static List<OriginTile> IDs { get; internal set; }
	public static List<int> DefiledTiles { get; internal set; }
	internal static List<Action> LateSetupActions { get; set; } = [];
	public int mergeID = -1;
	public override void Load() {
		if (IDs != null) {
			IDs.Add(this);
		} else {
			IDs = new List<OriginTile>() { this };
		}
		if (this is IDefiledTile) {
			if (DefiledTiles != null) {
				DefiledTiles.Add(Type);
			} else {
				DefiledTiles = [Type];
			}
		}
	}
	public static void FrameSurrounding(int i, int j, out int left, out int top) {
		TileObjectData data = TileObjectData.GetTileData(Main.tile[i, j]);
		if (data is null) {
#if DEBUG
			Tile tile = Main.tile[i, j];
			if (WorldGen.gen) {
				ModContent.GetInstance<Error_TE_System>().AddTileEntity(new(i, j));
			} else {
				throw new Exception("Please hover over tile & send a screenshot if you encounter this");
			}
#else
			ModContent.GetInstance<Error_TE_System>().AddTileEntity(new(i, j));
#endif
			left = i;
			top = j;
			return;
		}
		TileUtils.GetMultiTileTopLeft(i, j, data, out left, out top);
		for (int x = 0; x < data.Width; x++) {
			for (int y = 0; y < data.Height; y++) {
				WorldGen.SquareTileFrame(left + x, top + y);
			}
		}
	}
}
public class Error_TE_System : TESystem {
	public override string DisplayText => "Error";
}
public interface IDefiledTile {
	public bool CountsForSpawns(NPCSpawnInfo spawnInfo) => true;
}
public interface IRivenTile {
	public bool CountsForSpawns(NPCSpawnInfo spawnInfo) => true;
}
public interface IAshenTile {
	public bool CountsForSpawns(NPCSpawnInfo spawnInfo) => true;
}
/// <summary>
/// exists solely to let a class override SetStaticDefaults without replacing base functionality provided by ComplexFrameTile
/// </summary>
public abstract class BufferBaseTile : OriginTile {
	public sealed override void SetStaticDefaults() {
		SetDefaults();
	}
	protected virtual void SetDefaults() { }

}
public abstract class ComplexFrameTile : BufferBaseTile {
	public const string merge = "Origins/Tiles/Overlays/Merge/";
	TileOverlay[] overlays;
	static string currentTileName;
	protected sealed override void SetDefaults() {
		using ScopedOverride<string> _ = new(ref currentTileName, Name);
		overlays = [..GetOverlays()];
		SetStaticDefaults();
		for (int i = 0; i < overlays.Length; i++) {
			TileOverlay tileOverlay = overlays[i];
			tileOverlay.SetupTexture();
			LateSetupActions.Add(() => tileOverlay.SetupOther(Type));
		}
	}
	protected virtual IEnumerable<TileOverlay> GetOverlays() {
		yield break;
	}
	public new virtual void SetStaticDefaults() { }
	public static void DrawVertexLit(int i, int j) {
		Tile tileCache = Main.tile[i, j];
		ushort typeCache = tileCache.TileType;
		bool IsSameHalfBlock(Tile tile) => tile.HasTile && tile.IsHalfBlock && tile.TileType == typeCache;
		bool IsSameBottom(Tile tile) => tile.HasTile && tile.TileType == typeCache && !tile.BottomSlope;
		short tileFrameX = tileCache.TileFrameX;
		short tileFrameY = tileCache.TileFrameY;
		int tileTop = 0;
		int tileWidth = 16;
		int tileHeight = 16;
		int addFrY = Main.tileFrame[typeCache] * 38;
		int addFrX = 0;
		SpriteEffects tileSpriteEffect = SpriteEffects.None;
		TileLoader.SetSpriteEffects(i, j, typeCache, ref tileSpriteEffect);
		TileLoader.SetDrawPositions(i, j, ref tileWidth, ref tileTop, ref tileHeight, ref tileFrameX, ref tileFrameY);
		TileLoader.SetAnimationFrame(typeCache, i, j, ref addFrX, ref addFrY);
		if (tileCache.BlockType == BlockType.Solid && !TileID.Sets.Platforms[typeCache] && !TileID.Sets.IgnoresNearbyHalfbricksWhenDrawn[typeCache] && Main.tileSolid[typeCache] && !TileID.Sets.NotReallySolid[typeCache]) {
			bool left = IsSameHalfBlock(Main.tile[i - 1, j]);
			bool right = IsSameHalfBlock(Main.tile[i + 1, j]);
			if (left || right) {
				Vector2 pos = new Vector2(i * 16, j * 16) - Main.screenPosition;
				if (!Main.drawToScreen) {
					pos.X += Main.offScreenRange;
					pos.Y += Main.offScreenRange;
				}
				Texture2D texture = Main.instance.TilesRenderer.GetTileDrawTexture(tileCache, i, j);
				Lighting.GetCornerColors(i, j, out VertexColors vertices);
				BlockType blockType = tileCache.BlockType;
				DrawVertexLit(blockType, texture, new(IsSameBottom(Main.tile[i, j - 1]) ? 90 : 126 + addFrX, addFrY, tileWidth, 8), new(pos, tileWidth, 8), vertices);
				pos.Y += 8;
				tileFrameY += 8;
				DrawVertexLit(blockType, texture, new(tileFrameX + addFrX, tileFrameY + addFrY, tileWidth, 8), new(pos, tileWidth, 8), vertices);
				return;
			}
		}
		DrawVertexLit(i, j, Main.instance.TilesRenderer.GetTileDrawTexture(tileCache, i, j), new(tileFrameX + addFrX, tileFrameY + addFrY, tileWidth, tileHeight), tileWidth, tileHeight);
	}
	public static void DrawVertexLit(int i, int j, Texture2D texture, Rectangle frame, float width = 16, float height = 16) {
		Vector2 pos = new Vector2(i * 16, j * 16) - Main.screenPosition;
		if (!Main.drawToScreen) {
			pos.X += Main.offScreenRange;
			pos.Y += Main.offScreenRange;
		}
		Lighting.GetCornerColors(i, j, out VertexColors vertices);
		DrawVertexLit(Main.tile[i, j].BlockType, texture, frame, new(pos, width, height), vertices);
	}
	public static void DrawVertexLit(BlockType blockType, Texture2D texture, Rectangle frame, Vector4 destination, VertexColors vertices) {
		switch (blockType) {
			case BlockType.Solid:
			Main.tileBatch.Draw(
				texture,
				destination,
				frame,
				vertices
			);
			break;
			case BlockType.HalfBlock:
			frame.Height -= 12;
			destination.Y += 8;
			destination.W -= 12;
			Main.tileBatch.Draw(
				texture,
				destination,
				frame,
				vertices
			);
			frame.Y += 8;
			destination.Y += 4;
			Main.tileBatch.Draw(
				texture,
				destination,
				frame,
				vertices
			);
			break;
			case BlockType.SlopeDownLeft:
			DrawSlope(false, true);
			break;
			case BlockType.SlopeDownRight:
			DrawSlope(true, true);
			break;
			case BlockType.SlopeUpLeft:
			DrawSlope(false, false);
			break;
			case BlockType.SlopeUpRight:
			DrawSlope(true, false);
			break;
		}
		void Cull(int left = 0, int right = 0, int top = 0, int bottom = 0) {
			destination.X += left;
			destination.Z -= left;
			frame.X += left;
			frame.Width -= left;

			destination.Z -= right;
			frame.Width -= right;

			destination.Y += top;
			destination.W -= top;
			frame.Y += top;
			frame.Height -= top;

			destination.W -= bottom;
			frame.Height -= bottom;

			(vertices.TopLeftColor, vertices.TopRightColor, vertices.BottomLeftColor, vertices.BottomRightColor) = (
				Color.Lerp(vertices.TopLeftColor, vertices.TopRightColor, left / 16f),
				Color.Lerp(vertices.TopRightColor, vertices.TopLeftColor, right / 16f),
				Color.Lerp(vertices.BottomLeftColor, vertices.BottomRightColor, left / 16f),
				Color.Lerp(vertices.BottomRightColor, vertices.BottomLeftColor, right / 16f)
			);

			(vertices.TopLeftColor, vertices.BottomLeftColor, vertices.TopRightColor, vertices.BottomRightColor) = (
				Color.Lerp(vertices.TopLeftColor, vertices.BottomLeftColor, top / 16f),
				Color.Lerp(vertices.BottomLeftColor, vertices.TopLeftColor, bottom / 16f),
				Color.Lerp(vertices.TopRightColor, vertices.BottomRightColor, top / 16f),
				Color.Lerp(vertices.BottomRightColor, vertices.TopRightColor, bottom / 16f)
			);
		}
		void DrawSlope(bool right, bool bottom) {
			VertexColors _vertices = vertices;
			Vector4 _destination = destination;
			Rectangle _source = frame;
			for (int i = 2; i <= 12; i += 2) {
				vertices = _vertices;
				destination = _destination;
				frame = _source;
				int _left = (right ? 16 - i : i) - 2;
				int _right = right ? i - 2 : 16 - i;
				int _top = bottom ? i : 0;
				int _bottom = bottom ? 0 : i;
				if (bottom) _top = int.Max(_top, 4);
				else _bottom = int.Max(_bottom, 4);
				Cull(_left, _right, _top, _bottom);
				Main.tileBatch.Draw(
					texture,
					destination,
					frame,
					vertices
				);
			}
		}
	}
	public override void PostDraw(int i, int j, SpriteBatch spriteBatch) {
		if (OriginClientConfig.Instance.DisableTileOverlays) return;
		Tile tile = Framing.GetTileSafely(i, j);
		if (!TileDrawing.IsVisible(tile)) return;
		TileMergeOverlay.ResetSkipMask();
		for (int k = 0; k < overlays.Length; k++) {
			overlays[k].Draw(i, j, tile, spriteBatch);
		}
	}
	//down:╷
	//up:╵
	//left:╴
	//right:╶
	// ┼ │ ─ ┌┐ └┘ ├ ┤ ┬ ┴
	static readonly Dictionary<char, Direction> directionsByDirection = new() {
		['╷'] = Direction.Down,
		['╵'] = Direction.Up,
		['╴'] = Direction.Left,
		['╶'] = Direction.Right,
		['┼'] = Direction.Down | Direction.Up | Direction.Left | Direction.Right,
		['│'] = Direction.Down | Direction.Up,
		['─'] = Direction.Left | Direction.Right,
		['┌'] = Direction.Down | Direction.Right,
		['┐'] = Direction.Down | Direction.Left,
		['└'] = Direction.Up | Direction.Right,
		['┘'] = Direction.Up | Direction.Left,
		['├'] = Direction.Down | Direction.Up | Direction.Right,
		['┤'] = Direction.Down | Direction.Up | Direction.Left,
		['┬'] = Direction.Down | Direction.Left | Direction.Right,
		['┴'] = Direction.Up | Direction.Left | Direction.Right
	};
	static readonly string[] directionSymbolsByFrame = [
		"├┬┬┬┤│╷╷╷╶┼┼╴───",
		"├┼┼┼┤│┼┼┼╶┼┼╴───",
		"├┴┴┴┤│┼┼┼╶┼┼╴│││",
		"┌┐┌┐┌┐╵╵╵    │││",
		"└┘└┘└┘───       ",
		"┼┼┌┐└┘ ╵┴┴┴╷╶   ",
		"┼┼└┘└┘ ╵┬┬┬╷╶   ",
		"┼┼┌┐└┘ ╵┤├│╷╶   ",
		"┼┼└┘┌┐ ╷┤├│╵╴   ",
		"┼┼┌┐┌┐ ╷┤├│╵╴   ",
		"┼┼└┘┌┐ ╷───╵╴   ",
		"┌┌┌┐┐┐          ",
		"└└└┘┘┘          ",
		"                ",
		"                "
	];
	static Direction[,] directionsByFrame;
	public static Direction GetDirectionsByFrame(int frameX, int frameY) {
		if (directionsByFrame is null) {
			directionsByFrame = new Direction[directionSymbolsByFrame[0].Length, directionSymbolsByFrame.Length];
			for (int j = 0; j < directionSymbolsByFrame.Length; j++) {
				for (int i = 0; i < directionSymbolsByFrame[j].Length; i++) {
					directionsByDirection.TryGetValue(directionSymbolsByFrame[j][i], out directionsByFrame[i, j]);
				}
			}
		}
		return directionsByFrame[frameX, frameY];
	}
	[Flags]
	public enum Direction : byte {
		Down = 1 << 0,
		Up = 1 << 1,
		Left = 1 << 2,
		Right = 1 << 3
	}
	public abstract class TileOverlay {
		protected abstract string TexturePath { get; }
		protected Asset<Texture2D> Texture { get; private set; }
		protected TreePaintingSettings settings;
		protected CustomTilePaintLoader.CustomTileVariationKey PaintKey { get; private set; }
		public virtual void SetupTexture() {
			Texture = ModContent.Request<Texture2D>(TexturePath);
			PaintKey = CustomTilePaintLoader.CreateKey();
		}
		public Texture2D GetPaintedTexture(int paintColor) => CustomTilePaintLoader.TryGetTileAndRequestIfNotReady(PaintKey, paintColor, Texture);
		public virtual void SetupOther(int type) { }
		public virtual void TileFrame(int i, int j) { }
		public abstract void Draw(int i, int j, Tile tile, SpriteBatch spriteBatch);
	}
	[Obsolete("Severely unoptimized, replaced by MultiTileMergeOverlay")]
	public class TileMergeOverlay : TileOverlay {
		struct ObsoleteChecker : IBroken {
			static string IBroken.BrokenReason => $"{nameof(TileMergeOverlay)} obsolete warning still prevents uploading Origins (do not remove until no uses are present in Origins)";
		}
		public TileMergeOverlay(string texturePath, bool[] tileTypes, int parentFrameHeight = 270) {
			this.texturePath = texturePath;
			this.tileTypes = tileTypes;
			this.parentFrameHeight = parentFrameHeight;
			ModContent.GetInstance<Origins>().Logger.Warn($"{currentTileName} is still using {nameof(TileMergeOverlay)}");
			IBroken.BrokenReasons.Add($"{currentTileName} is still using {nameof(TileMergeOverlay)}");
		}

		public TileMergeOverlay(string texturePath, int tileType, int parentFrameHeight = 270) : this(texturePath, [tileType], parentFrameHeight) { }
		public TileMergeOverlay(string texturePath, int[] tileTypes, int parentFrameHeight = 270) : this(texturePath, TileID.Sets.Factory.CreateBoolSet(tileTypes), parentFrameHeight) { }
		protected override string TexturePath => texturePath;
		public override void SetupOther(int type) {
			for (int i = 0; i < tileTypes.Length; i++) {
				if (!tileTypes[i]) continue;
				Main.tileMerge[type][i] = true;
				Main.tileMerge[i][type] = true;
			}
		}
		public override void Draw(int i, int j, Tile tile, SpriteBatch spriteBatch) {
			Vector2 offset = new(Main.offScreenRange, Main.offScreenRange);
			if (Main.drawToScreen) {
				offset = Vector2.Zero;
			}
			Vector2 position = new Vector2(i * 16f, j * 16f) + offset - Main.screenPosition;
			Color color = GetColor(Lighting.GetColor(i, j));
			Rectangle frame = new(0, 0, 16, 16);
			void Do(Enumerators.Flags<Direction> directions) {
				foreach (Direction direction in directions) {
					Tile blendTile;
					switch (direction) {
						case Direction.Down:
						blendTile = Framing.GetTileSafely(i, j + 1);
						if (blendTile.TopSlope || blendTile.IsHalfBlock) continue;
						break;
						case Direction.Up:
						blendTile = Framing.GetTileSafely(i, j - 1);
						if (blendTile.BottomSlope) continue;
						break;
						case Direction.Left:
						blendTile = Framing.GetTileSafely(i - 1, j);
						if (blendTile.RightSlope || blendTile.IsHalfBlock) continue;
						break;
						case Direction.Right:
						blendTile = Framing.GetTileSafely(i + 1, j);
						if (blendTile.LeftSlope || blendTile.IsHalfBlock) continue;
						break;
						default:
						continue;
					}
					if (!blendTile.HasTile || !tileTypes[blendTile.TileType]) continue;
					int dirIndex = 0;
					int dir = (int)direction;
					while (dir > 1) {
						dirIndex++;
						dir >>= 1;
					}
					frame.X = dirIndex * 18;
					frame.Y = blendTile.TileFrameNumber * 18;
					Texture2D texture = GetPaintedTexture(blendTile.TileColor);
					spriteBatch.Draw(texture, position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
					skipMask &= ~direction;
				}
			}
			Direction directions = GetDirectionsByFrame(tile.TileFrameX / 18, (tile.TileFrameY % parentFrameHeight) / 18) & skipMask;
			Do(directions.EnumerateFlags());
			if (Texture.Width() > 72) {
				bool down = directions.HasFlag(Direction.Down);
				bool up = directions.HasFlag(Direction.Up);
				bool left = directions.HasFlag(Direction.Left);
				bool right = directions.HasFlag(Direction.Right);
				if (down && right) {
					Tile blendTile = Framing.GetTileSafely(i + 1, j + 1);
					if (blendTile.HasTile && tileTypes[blendTile.TileType] && blendTile.BlockType is BlockType.Solid or BlockType.SlopeUpLeft) {
						frame.X = 4 * 18;
						frame.Y = blendTile.TileFrameNumber * 18;
						Texture2D texture = GetPaintedTexture(blendTile.TileColor);
						spriteBatch.Draw(texture, position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
					}
				}
				if (down && left) {
					Tile blendTile = Framing.GetTileSafely(i - 1, j + 1);
					if (blendTile.HasTile && tileTypes[blendTile.TileType] && blendTile.BlockType is BlockType.Solid or BlockType.SlopeUpLeft) {
						frame.X = 5 * 18;
						frame.Y = blendTile.TileFrameNumber * 18;
						Texture2D texture = GetPaintedTexture(blendTile.TileColor);
						spriteBatch.Draw(texture, position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
					}
				}
				if (up && right) {
					Tile blendTile = Framing.GetTileSafely(i + 1, j - 1);
					if (blendTile.HasTile && tileTypes[blendTile.TileType] && blendTile.Slope is SlopeType.Solid or SlopeType.SlopeDownLeft) {
						frame.X = 6 * 18;
						frame.Y = blendTile.TileFrameNumber * 18;
						Texture2D texture = GetPaintedTexture(blendTile.TileColor);
						spriteBatch.Draw(texture, position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
					}
				}
				if (up && left) {
					Tile blendTile = Framing.GetTileSafely(i - 1, j - 1);
					if (blendTile.HasTile && tileTypes[blendTile.TileType] && blendTile.Slope is SlopeType.Solid or SlopeType.SlopeDownRight) {
						frame.X = 7 * 18;
						frame.Y = blendTile.TileFrameNumber * 18;
						Texture2D texture = GetPaintedTexture(blendTile.TileColor);
						spriteBatch.Draw(texture, position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
					}
				}
			}
		}
		public virtual Color GetColor(Color color) => color;
		public static void ResetSkipMask() {
			skipMask = ~(Direction)0;
		}
		static Direction skipMask;
		private readonly string texturePath;
		private readonly bool[] tileTypes;
		private readonly int parentFrameHeight;
	}
	public readonly struct MergeKey {
		public readonly Kind kind;
		readonly int tileType;
		readonly bool[] tileArray;

		MergeKey(int tile) {
			tileType = tile;
			kind = Kind.Int;
		}
		MergeKey(bool[] tile) {
			tileArray = tile;
			kind = Kind.BoolSet;
		}

		public enum Kind : byte {
			Invalid,
			Int,
			BoolSet
		}

		public static implicit operator MergeKey(int value) => new(value);
		public static implicit operator MergeKey(bool[] value) => new(value);
		public static explicit operator int(MergeKey value) => value.kind == Kind.Int ? value.tileType : throw new InvalidOperationException($"Attempted to get {Kind.Int} value from union when kind is {value.kind}");
		public static explicit operator bool[](MergeKey value) => value.kind == Kind.BoolSet ? value.tileArray : throw new InvalidOperationException($"Attempted to get {Kind.Int} value from union when kind is {value.kind}");
	}
	public class MultiTileMergeOverlay : TileOverlay {
		public readonly TextureData[] overlayTextures = TileID.Sets.Factory.CreateCustomSet<TextureData>(default);
		protected override string TexturePath { get; }
		internal readonly TextureData[] textures;
		readonly int parentFrameHeight;
		internal List<(bool[] tiles, string texture)> something = [];
		public MultiTileMergeOverlay(params (MergeKey tileType, string texture)[] overlays) : this(270, overlays) { }
		public MultiTileMergeOverlay(int parentFrameHeight, params (MergeKey tileType, string texture)[] overlays) {
			this.parentFrameHeight = parentFrameHeight;
			textures = TileID.Sets.Factory.CreateCustomSet<TextureData>(default);
			for (int i = 0; i < overlays.Length; i++) {
				switch (overlays[i].tileType.kind) {
					case MergeKey.Kind.Int: {
						textures[(int)overlays[i].tileType] = new(overlays[i].texture);
						break;
					}

					case MergeKey.Kind.BoolSet: {
						something.Add(((bool[])overlays[i].tileType, overlays[i].texture));
						break;
					}
				}
			}
		}
		public override void SetupTexture() {
			for (int i = 0; i < textures.Length; i++) {
				textures[i].SetupPaintKey();
			}
		}
		public override void SetupOther(int type) {
			for (int i = 0; i < something.Count; i++) {
				for (int j = 0; j < something[i].tiles.Length; j++) {
					if (!textures[j].Exists) continue;
					if (something[i].tiles[j]) textures[j] = new(something[i].texture);
				}
			}
			something = null;
			for (int i = 0; i < textures.Length; i++) {
				if (!textures[i].Exists) continue;
				Main.tileMerge[type][i] = true;
				Main.tileMerge[i][type] = true;
			}
		}
		public override void Draw(int i, int j, Tile tile, SpriteBatch spriteBatch) {
			Vector2 offset = new(Main.offScreenRange, Main.offScreenRange);
			if (Main.drawToScreen) offset = Vector2.Zero;
			Vector2 position = new Vector2(i * 16f, j * 16f) + offset - Main.screenPosition;
			Color color = Lighting.GetColor(i, j);
			const int threshold = 15;
			bool wasTooDark = color.R + color.G + color.B < threshold;
			color = GetColor(color);
			if (wasTooDark && color.R + color.G + color.B < threshold) return;
			tile.Get<Merge_Tile_Data>().Draw(spriteBatch, position, color, textures);
			return;
			Rectangle frame = new(0, 0, 16, 16);
			Direction directions = GetDirectionsByFrame(tile.TileFrameX / 18, (tile.TileFrameY % parentFrameHeight) / 18);
			Asset<Texture2D>[] cornerMergeTypes = new Asset<Texture2D>[4];
			for (int dirIndex = 0; dirIndex < 4; dirIndex++) {
				Tile blendTile;
				switch ((Direction)(1 << dirIndex) & directions) {
					case Direction.Down:
					blendTile = Framing.GetTileSafely(i, j + 1);
					if (blendTile.TopSlope || blendTile.IsHalfBlock) continue;
					break;
					case Direction.Up:
					blendTile = Framing.GetTileSafely(i, j - 1);
					if (blendTile.BottomSlope) continue;
					break;
					case Direction.Left:
					blendTile = Framing.GetTileSafely(i - 1, j);
					if (blendTile.RightSlope || blendTile.IsHalfBlock) continue;
					break;
					case Direction.Right:
					blendTile = Framing.GetTileSafely(i + 1, j);
					if (blendTile.LeftSlope || blendTile.IsHalfBlock) continue;
					break;
					default:
					continue;
				}
				if (!blendTile.HasTile) continue;
				TextureData texture = textures[blendTile.TileType];
				if (!texture.Exists) continue;
				if (texture.HasCorners) cornerMergeTypes[dirIndex] = texture.Texture;
				frame.X = dirIndex * 18;
				frame.Y = blendTile.TileFrameNumber * 18;
				spriteBatch.Draw(texture.GetTexture(blendTile.TileColor), position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
			}
			if (cornerMergeTypes[0] is not null) {
				if (cornerMergeTypes[0] == cornerMergeTypes[3]) {
					Tile blendTile = Framing.GetTileSafely(i + 1, j + 1);
					if (blendTile.HasTile && blendTile.BlockType is BlockType.Solid or BlockType.SlopeUpLeft) {
						TextureData texture = textures[blendTile.TileType];
						if (cornerMergeTypes[0] == texture.Texture) {
							frame.X = 4 * 18;
							frame.Y = blendTile.TileFrameNumber * 18;
							spriteBatch.Draw(texture.GetTexture(blendTile.TileColor), position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
						}
					}
				}
				if (cornerMergeTypes[0] == cornerMergeTypes[2]) {
					Tile blendTile = Framing.GetTileSafely(i - 1, j + 1);
					if (blendTile.HasTile && blendTile.BlockType is BlockType.Solid or BlockType.SlopeUpLeft) {
						TextureData texture = textures[blendTile.TileType];
						if (cornerMergeTypes[0] == texture.Texture) {
							frame.X = 5 * 18;
							frame.Y = blendTile.TileFrameNumber * 18;
							spriteBatch.Draw(texture.GetTexture(blendTile.TileColor), position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
						}
					}
				}
			}
			if (cornerMergeTypes[1] is not null) {
				if (cornerMergeTypes[1] == cornerMergeTypes[3]) {
					Tile blendTile = Framing.GetTileSafely(i + 1, j - 1);
					if (blendTile.HasTile && blendTile.Slope is SlopeType.Solid or SlopeType.SlopeDownLeft) {
						TextureData texture = textures[blendTile.TileType];
						if (cornerMergeTypes[1] == texture.Texture) {
							frame.X = 6 * 18;
							frame.Y = blendTile.TileFrameNumber * 18;
							spriteBatch.Draw(texture.GetTexture(blendTile.TileColor), position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
						}
					}
				}
				if (cornerMergeTypes[1] == cornerMergeTypes[2]) {
					Tile blendTile = Framing.GetTileSafely(i - 1, j - 1);
					if (blendTile.HasTile && blendTile.Slope is SlopeType.Solid or SlopeType.SlopeDownRight) {
						TextureData texture = textures[blendTile.TileType];
						if (cornerMergeTypes[1] == texture.Texture) {
							frame.X = 7 * 18;
							frame.Y = blendTile.TileFrameNumber * 18;
							spriteBatch.Draw(texture.GetTexture(blendTile.TileColor), position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
						}
					}
				}
			}
		}
		public override void TileFrame(int i, int j) {
			Main.tile[i, j].Get<Merge_Tile_Data>().TileFrame(i, j, parentFrameHeight, textures);
		}
		public virtual Color GetColor(Color color) => color;
		public record struct TextureData(Asset<Texture2D> Texture, PaintHolder PaintKey) {
			static readonly Dictionary<Asset<Texture2D>, PaintHolder> paintKeys = [];
			public TextureData(string texturePath) : this(ModContent.Request<Texture2D>(texturePath), default) { }
			public readonly bool Exists => Texture is not null;
			public readonly bool HasCorners => Texture.Width() > 72;
			public void SetupPaintKey() {
				if (!Exists) return;
				if (!paintKeys.TryGetValue(Texture, out PaintHolder paintKey)) paintKeys[Texture] = paintKey = new();
				PaintKey = paintKey;
			}
			public readonly Texture2D GetTexture(int paintColor) => PaintKey.GetTexture(Texture, paintColor);
			public class PaintHolder {
				CustomTileVariationKey key = CustomTilePaintLoader.CreateKey();
				readonly Texture2D[] textures = new Texture2D[PaintID.NegativePaint];
				public Texture2D GetTexture(Asset<Texture2D> Texture, int paintColor) {
					if (paintColor == PaintID.None) return Texture.Value;
					paintColor--;
					if (textures[paintColor] is null || textures[paintColor] == Asset<Texture2D>.DefaultValue) {
						textures[paintColor] = CustomTilePaintLoader.TryGetTileAndRequestIfNotReady(key, paintColor + 1, Texture);
					}
					return textures[paintColor];
				}
			}
		}
		/*struct Merge_Tile_Data : ITileData {
			public byte down;
			public byte up;
			public byte left;
			public byte right;
			public byte this[int index] {
				get => Unsafe.Add(ref down, index * 2);
				set => Unsafe.Add(ref down, index * 2) = value;
			}
		}*/
		struct Merge_Tile_Data : ITileData {
			static Rectangle frame = new(0, 0, 16, 16);
			public MergeTile down;
			public MergeTile up;
			public MergeTile left;
			public MergeTile right;
			public BitsByte cornerMask;
			public void TileFrame(int i, int j, int parentFrameHeight, TextureData[] textures) {
				cornerMask.ClearAll();
				Tile tile = Main.tile[i, j];
				Direction directions = GetDirectionsByFrame(tile.TileFrameX / 18, (tile.TileFrameY % parentFrameHeight) / 18);
				Tile blendTile;
				bool doCorners = false;
				for (int dirIndex = 0; dirIndex < 4; dirIndex++) {
					MergeTile dir = Unsafe.Add(ref down, i);
					dir.paintColor = 0;
					switch ((Direction)(1 << dirIndex) & directions) {
						case Direction.Down:
						blendTile = Framing.GetTileSafely(i, j + 1);
						if (blendTile.TopSlope || blendTile.IsHalfBlock) continue;
						break;
						case Direction.Up:
						blendTile = Framing.GetTileSafely(i, j - 1);
						if (blendTile.BottomSlope) continue;
						break;
						case Direction.Left:
						blendTile = Framing.GetTileSafely(i - 1, j);
						if (blendTile.RightSlope || blendTile.IsHalfBlock) continue;
						break;
						case Direction.Right:
						blendTile = Framing.GetTileSafely(i + 1, j);
						if (blendTile.LeftSlope || blendTile.IsHalfBlock) continue;
						break;
						default:
						continue;
					}
					if (!blendTile.HasTile) continue;
					if (!textures[blendTile.TileType].Exists) continue;
					doCorners |= textures[blendTile.TileType].HasCorners;
					dir.tileType = tile.TileType;
					dir.paintColor = (sbyte)tile.TileColor;
					dir.frameX = (byte)dirIndex;
					dir.frameY = (byte)blendTile.TileFrameNumber;
					dir.paintColor++;
				}
				ProcessCorner(i - 1, j + 1, 0, BlockType.SlopeUpRight);
				ProcessCorner(i + 1, j + 1, 1, BlockType.SlopeUpLeft);
				ProcessCorner(i - 1, j - 1, 2, BlockType.SlopeDownRight);
				ProcessCorner(i + 1, j - 1, 3, BlockType.SlopeDownLeft);
			}
			void ProcessCorner(int i, int j, int index, BlockType ok) {
				switch (index) {
					case 0:
					if (down.Empty) return;
					if (down != right) return;
					break;
					case 1:
					if (down.Empty) return;
					if (down != left) return;
					break;
					case 2:
					if (up.Empty) return;
					if (up != right) return;
					break;
					case 3:
					if (up.Empty) return;
					if (up != left) return;
					break;
				}
				if (Framing.GetTileSafely(i, j) is { HasTile: true } tile && (tile.BlockType == BlockType.Solid || tile.BlockType == ok)) cornerMask[index] = true;
			}
			public void Draw(SpriteBatch spriteBatch, Vector2 position, Color color, TextureData[] textures) {
				for (int i = 0; i < 4; i++) {
					MergeTile tile = Unsafe.Add(ref down, i);
					if (tile.Empty) continue;
					TextureData texture = textures[tile.tileType];
					if (!texture.Exists) continue;
					frame.X = tile.frameX * 18;
					frame.Y = tile.frameY * 18;
					spriteBatch.Draw(texture.GetTexture(tile.paintColor - 1), position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
				}
				if (cornerMask[1]) {
					frame.X = 4 * 18;
					frame.Y = down.frameY * 18;
					spriteBatch.Draw(textures[down.tileType].GetTexture(down.paintColor - 1), position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
				}
				if (cornerMask[0]) {
					frame.X = 5 * 18;
					frame.Y = down.frameY * 18;
					spriteBatch.Draw(textures[down.tileType].GetTexture(down.paintColor - 1), position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
				}
				if (cornerMask[3]) {
					frame.X = 6 * 18;
					frame.Y = up.frameY * 18;
					spriteBatch.Draw(textures[up.tileType].GetTexture(up.paintColor - 1), position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
				}
				if (cornerMask[2]) {
					frame.X = 7 * 18;
					frame.Y = up.frameY * 18;
					spriteBatch.Draw(textures[up.tileType].GetTexture(up.paintColor - 1), position, frame, color, 0f, default, 1f, SpriteEffects.None, 0f);
				}
			}
			public struct MergeTile {
				public ushort tileType;
				public sbyte paintColor;
				public byte frameX;
				public byte frameY;
				public readonly bool Empty => paintColor <= 0;
				public static bool operator ==(MergeTile left, MergeTile right) => left.tileType == right.tileType && left.paintColor == right.paintColor;
				public static bool operator !=(MergeTile left, MergeTile right) => !(left == right);
				public override readonly bool Equals(object obj) => obj is MergeTile other && this == other;
				public override readonly int GetHashCode() => HashCode.Combine(tileType, paintColor);
			}
		}
	}
	public class CornerMergeOverlay(ModTile tile, string textureOverride = null, int parentFrameHeight = 270) : TileOverlay {
		protected override string TexturePath => textureOverride ?? (tile.Texture + "_Inverse_Edges");
		public override void Draw(int i, int j, Tile tile, SpriteBatch spriteBatch) {
			Direction directions = GetDirectionsByFrame(tile.TileFrameX / 18, (tile.TileFrameY % parentFrameHeight) / 18);
			bool ShouldMerge(int i, int j) {
				Tile corner = Main.tile[i, j];
				if (!corner.HasTile) return false;
				return (tile.TileType == corner.TileType) || Main.tileMerge[tile.TileType][corner.TileType];
			}
			bool upLeft = directions.HasFlag(Direction.Up) && directions.HasFlag(Direction.Left) && !ShouldMerge(i - 1, j - 1);
			bool upRight = directions.HasFlag(Direction.Up) && directions.HasFlag(Direction.Right) && !ShouldMerge(i + 1, j - 1);
			bool downLeft = directions.HasFlag(Direction.Down) && directions.HasFlag(Direction.Left) && !ShouldMerge(i - 1, j + 1);
			bool downRight = directions.HasFlag(Direction.Down) && directions.HasFlag(Direction.Right) && !ShouldMerge(i + 1, j + 1);
			switch ((upLeft, upRight, downRight, downLeft)) {
				case (true, true, false, false):
				upLeft = upRight = false;
				break;
				case (false, true, true, false):
				upRight = downRight = false;
				break;
				case (false, false, true, true):
				downRight = downLeft = false;
				break;
				case (true, false, false, true):
				downLeft = upLeft = false;
				break;
			}
			if (!(upLeft || upRight || downRight || downLeft)) return;
			Vector2 pos = new Vector2(i * 16, j * 16) - Main.screenPosition;
			if (!Main.drawToScreen) {
				pos.X += Main.offScreenRange;
				pos.Y += Main.offScreenRange;
			}
			Lighting.GetCornerColors(i, j, out VertexColors vertices);
			Vector4 destination = new(pos, 16, 16);
			Texture2D texture = GetPaintedTexture(tile.TileColor);
			if (upLeft) Main.tileBatch.Draw(
				texture,
				destination,
				new Rectangle(0, 0, 16, 16),
				vertices
			);
			if (upRight) Main.tileBatch.Draw(
				texture,
				destination,
				new Rectangle(18, 0, 16, 16),
				vertices
			);
			if (downLeft) Main.tileBatch.Draw(
				texture,
				destination,
				new Rectangle(0, 18, 16, 16),
				vertices
			);
			if (downRight) Main.tileBatch.Draw(
				texture,
				destination,
				new Rectangle(18, 18, 16, 16),
				vertices
			);
		}
	}
}
[ReinitializeDuringResizeArrays]
internal class VanillaTileOverlays : GlobalTile {
	static readonly ComplexFrameTile.TileOverlay[][] forcedTileOverlays = TileID.Sets.Factory.CreateCustomSet<ComplexFrameTile.TileOverlay[]>(null);
	internal static void AddMergeOverlay(int type, int parentFrameHeight, params (MergeKey tileType, string texture)[] overlays) {
		ComplexFrameTile.TileOverlay[] forcedOverlays = forcedTileOverlays[type];
		forcedOverlays ??= [];
		MultiTileMergeOverlay mergeOverlay = null;
		for (int i = 0; i < forcedOverlays.Length; i++) {
			if (forcedOverlays[i] is MultiTileMergeOverlay overlay) {
				mergeOverlay = overlay;
				break;
			}
		}
		if (mergeOverlay is null) {
			mergeOverlay = new();
			Array.Resize(ref forcedOverlays, forcedOverlays.Length + 1);
			forcedOverlays[^1] = mergeOverlay;
			OriginTile.LateSetupActions.Add(() => mergeOverlay.SetupOther(type));
		}
		for (int i = 0; i < overlays.Length; i++) {
			switch (overlays[i].tileType.kind) {
				case MergeKey.Kind.Int: {
					mergeOverlay.textures[(int)overlays[i].tileType] = new(overlays[i].texture);
					break;
				}

				case MergeKey.Kind.BoolSet: {
					mergeOverlay.something.Add(((bool[])overlays[i].tileType, overlays[i].texture));
					break;
				}
			}
		}
		mergeOverlay.SetupTexture();
		forcedTileOverlays[type] = forcedOverlays;
	}
	internal static void AddOverlay(int type, ComplexFrameTile.TileOverlay overlay) {
		ComplexFrameTile.TileOverlay[] overlays = forcedTileOverlays[type];
		overlays ??= [];
		Array.Resize(ref overlays, overlays.Length + 1);
		overlays[^1] = overlay;
		overlay.SetupTexture();
		OriginTile.LateSetupActions.Add(() => overlay.SetupOther(type));
		forcedTileOverlays[type] = overlays;
	}
	public override void PostDraw(int i, int j, int type, SpriteBatch spriteBatch) {
		if (OriginClientConfig.Instance.DisableTileOverlays) return;
		if (forcedTileOverlays[type] is not ComplexFrameTile.TileOverlay[] overlays) return;
		Tile tile = Framing.GetTileSafely(i, j);
		if (!TileDrawing.IsVisible(tile)) return;
		TileMergeOverlay.ResetSkipMask();
		for (int k = 0; k < overlays.Length; k++) {
			overlays[k].Draw(i, j, tile, spriteBatch);
		}
	}
	public override bool TileFrame(int i, int j, int type, ref bool resetFrame, ref bool noBreak) {
		if (OriginClientConfig.Instance.DisableTileOverlays || WorldGen.gen) return true;
		if (forcedTileOverlays[type] is not ComplexFrameTile.TileOverlay[] overlays) return true;
		for (int k = 0; k < overlays.Length; k++) overlays[k].TileFrame(i, j);
		return true;
	}
}
