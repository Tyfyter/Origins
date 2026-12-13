using MonoMod.Cil;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Core;
using Terraria.ObjectData;

namespace Origins.Core {
	public interface IMultiTypeMultiTile {
		public bool IsValidTile(Tile tile, int left, int top, int style);
		public bool ShouldBlockPlacement(Tile tile, int left, int top, int style) => MultiTypeMultiTile.NormallyBlocksPlacement(tile);
		/// <summary>
		/// Called for each tile of the multitile's type in the area of the multitile when it's broken
		/// Return false to prevent the tile being broken
		/// </summary>
		public bool ShouldBreak(int x, int y, int left, int top, int style) => true;
		/// <summary>
		/// Controls which part of a multitile handles things which should only happen for one tile in the multitile
		/// Defaults to 0, 0, which means that <see cref="MultiTypeMultiTile.IsMainTile"/> will function identically to <see cref="TileObjectData.IsTopLeft"/>
		/// </summary>
		public Point MainTileOffset => default;
		public void OnPlaceTile(int i, int j, int left, int top, int style) { }
	}
	public class MultiTypeMultiTile : ILoadable {
		static bool forcePlace = false;
		public static ScopedOverride<bool> ForcePlace() => forcePlace.ScopedOverride(true);
		struct Move : IMoveToPegFlag;
		public delegate bool ShouldPlacePartCheck(int i, int j, int style);
		public delegate ushort? PlacePartCheck(int i, int j, int style);
		public static PlacementHook PlaceWhereTrue(ShouldPlacePartCheck placeCheck, ushort type) => Place((i, j, style) => placeCheck(i, j, style) ? type : null);
		public static PlacementHook Place(ShapeMapTile[,,] shapeMap, Dictionary<char, ushort?> key) {
			ArgumentNullException.ThrowIfNull(shapeMap);
			ArgumentNullException.ThrowIfNull(key);
			HashSet<ShapeMapTile> chars = [..shapeMap];
			key[' '] = null;
			LoaderUtils.ForEachAndAggregateExceptions(chars, @char => {
				if (!key.ContainsKey(@char)) throw new ArgumentException($"{nameof(key)} must contain all characters present in {nameof(shapeMap)} except ' ', missing {@char.Value}");
			});
			return Place((i, j, style) => key[shapeMap[style, i, j]]);
		}
		public static PlacementHook Place(PlacePartCheck placeCheck) => new((x, y, type, style, _, alternate) => {
			int num2 = 0;
			int num3 = 0;
			TileObjectData tileData = TileObjectData.GetTileData(type, style, alternate);
			int num4 = style = tileData.CalculatePlacementStyle(style, alternate, toBePlaced.random);
			int num5 = 0;
			if (tileData.StyleWrapLimit > 0) {
				num5 = num4 / tileData.StyleWrapLimit * tileData.StyleLineSkip;
				num4 %= tileData.StyleWrapLimit;
			}
			if (tileData.StyleHorizontal) {
				num2 = tileData.CoordinateFullWidth * num4;
				num3 = tileData.CoordinateFullHeight * num5;
			} else {
				num2 = tileData.CoordinateFullWidth * num5;
				num3 = tileData.CoordinateFullHeight * num4;
			}
			for (int i = 0; i < tileData.Width; i++) {
				for (int j = 0; j < tileData.Height; j++) {
					if (placeCheck(i, j, style) is null) continue;
					Tile tileSafely = Framing.GetTileSafely(x + i, y + j);
					if (tileSafely.HasTile && tileSafely.TileType != TileID.RollingCactus && (Main.tileCut[tileSafely.TileType] || TileID.Sets.BreakableWhenPlacing[tileSafely.TileType])) {
						WorldGen.KillTile(x + i, y + j);
						if (!Main.tile[x + i, y + j].HasTile && !NetmodeActive.SinglePlayer) {
							NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, 0, x + i, y + j);
						}
					}
				}
			}
			bool[,] toFrame = new bool[tileData.Width, tileData.Height];
			for (int i = 0; i < tileData.Width; i++) {
				int num8 = num2 + i * (tileData.CoordinateWidth + tileData.CoordinatePadding);
				int num9 = num3;
				for (int j = 0; j < tileData.Height; j++) {
					if (placeCheck(i, j, style) is ushort tileType) {
						Tile tile = Framing.GetTileSafely(x + i, y + j);
						if (forcePlace || !tile.HasTile) {
							tile.SetActive(true);
							tile.BlockType = BlockType.Solid;
							tile.TileFrameX = (short)num8;
							tile.TileFrameY = (short)num9;
							toFrame[i, j] = true;
							tile.TileType = tileType;
						}
					}
					num9 += tileData.CoordinateHeights[j] + tileData.CoordinatePadding;
				}
			}
			for (int i = 0; i < tileData.Width; i++) {
				for (int j = 0; j < tileData.Height; j++) {
					if (toFrame[i, j]) {
						Tile tile = Framing.GetTileSafely(x + i, y + j);
						if (TileLoader.GetTile(tile.TileType) is IMultiTypeMultiTile multiTile) multiTile.OnPlaceTile(x + i, y + j, x, y, style);
						if (!Main.tileFrameImportant[tile.TileType]) WorldGen.TileFrame(x + i, y + j);
					}
				}
			}
			return 0;
		}, -1, 0, true);
		public record struct ShapeMapTile(char Value) {
			public static implicit operator ShapeMapTile(char value) => new(value);
			public static implicit operator char(ShapeMapTile value) => value.Value;
			public static implicit operator bool(ShapeMapTile value) => value.Value != ' ';
			public readonly bool Equals(char other) => other == Value;
			public readonly override int GetHashCode() => Value;
			public static bool operator ==(ShapeMapTile left, char right) => left.Equals(right);
			public static bool operator !=(ShapeMapTile left, char right) => !(left == right);
			public static bool operator ==(char left,  ShapeMapTile right) => left.Equals(right);
			public static bool operator !=(char left,  ShapeMapTile right) => !(left == right);
		}
		public readonly struct ShapeMap {
			private readonly Dictionary<char, ushort?> key;
			private readonly ShapeMapTile[,,] shape;
			public readonly int Styles => shape.GetLength(0);
			public readonly int Width => shape.GetLength(1);
			public readonly int Height => shape.GetLength(2);
			public readonly ShapeMapTile this[int i, int j, int style] => shape.IndexInRange(style, i, j) ? shape[style, i, j] : ' ';
			public readonly ushort? GetType(int i, int j, int style) => GetType(this[i, j, style]);
			public readonly ushort? GetType(ShapeMapTile tile) {
				key.TryGetValue(tile.Value, out ushort? value);
				return value;
			}
			public ShapeMap(Dictionary<char, ushort?> key, ShapeMapTile[,,] shape) {
				if (key.ContainsValue(0)) return;
				this.shape = shape;
				this.key = key;
			}
			public ShapeMap(Dictionary<char, ushort?> key, params string[] map) {
				if (key.ContainsValue(0)) return;
				try {
					shape = GenerateShapeMap(map);
				} catch (ArgumentException) {
					shape = null;
					return;
				}
				this.key = key;
			}
			readonly bool IsValid => shape is not null && key is not null;
			public readonly PlacementHook Place => Place(shape, key);
			public readonly bool Matches(Tile tile, int left, int top, int style) {
				(int i, int j) = tile.GetTilePosition();
				i -= left;
				j -= top;
				ushort? expected = key[shape[style, i, j]];
				if (!expected.HasValue) return true;
				if (expected.Value != tile.TileType) return false;
				if (!Main.tileFrameImportant[expected.Value]) return true;
				return tile.TileFrameX == style * shape.GetLength(1) + i * 18 && tile.TileFrameY == j * 18;
			}
			public static bool operator true(ShapeMap x) => x.IsValid;
			public static bool operator false(ShapeMap x) => !x.IsValid;
			public static ShapeMap operator |(ShapeMap left, ShapeMap right) => left.IsValid ? left : right;
			public static ShapeMap operator &(ShapeMap left, ShapeMap right) => left.IsValid ? right : left;
		}
		public static ShapeMapTile[,,] GenerateShapeMap(params string[] map) {
			int height = map.Length;
			int width = map[0].Length;
			for (int i = 0; i < height; i++) {
				if (map[i].Length != width) throw new ArgumentException("All lines must have equal length", nameof(map));
			}
			int styleWidth = width;
			for (int i = 0; i < width; i++) {
				if (map[0][i] == '|') {
					styleWidth = i;
					break;
				}
			}
			ShapeMapTile[,,] shapes = new ShapeMapTile[width / styleWidth, styleWidth, height];
			for (int y = 0; y < height; y++) {
				int style = 0;
				int inStyleIndex = 0;
				for (int x = 0; x < width; x++) {
					bool shouldBeBreak = map[y][x] == '|';
					if (shouldBeBreak != (inStyleIndex == styleWidth)) throw new ArgumentException("All styles must have equal length", nameof(map));
					if (shouldBeBreak) {
						inStyleIndex = 0;
						style++;
					} else {
						shapes[style, inStyleIndex, y] = map[y][x];
						inStyleIndex++;
					}
				}
			}
			return shapes;
		} 
		void ILoadable.Load(Mod mod) {
			try {
				MonoModHooks.Modify(typeof(TileLoader).GetMethod(nameof(TileLoader.CheckModTile)), IL_TileLoader_CheckModTile);
			} catch (Exception e) {
				if (Origins.LogLoadingILError(nameof(IL_TileLoader_CheckModTile), e)) throw;
			}
			try {
				IL_TileObject.CanPlace += IL_TileObject_CanPlace;
			} catch (Exception e) {
				if (Origins.LogLoadingILError(nameof(IL_TileObject_CanPlace), e)) throw;
			}
			On_TileObject.Place += On_TileObject_Place;
		}
		static TileObject toBePlaced;
		static bool On_TileObject_Place(On_TileObject.orig_Place orig, TileObject toBePlaced) {
			MultiTypeMultiTile.toBePlaced = toBePlaced;
			return orig(toBePlaced);
		}
		public static bool NormallyBlocksPlacement(Tile tile) => tile.HasTile && (!Main.tileCut[tile.TileType] || tile.TileType == TileID.RollingCactus || tile.TileType == TileID.TNTBarrel) && !TileID.Sets.BreakableWhenPlacing[tile.TileType];
		static void IL_TileObject_CanPlace(ILContext il) {
			ILCursor c = new(il);
			List<(int x, int y)> coordinateSets = [];
			int alternateData = -1;
			c.GotoNext(
				i => i.MatchLdloc(out _),
				i => i.MatchCall<TileObjectData>(nameof(TileObjectData.GetTileData)),
				i => i.MatchStloc(out alternateData)
			);
			c.Index = 0;
			//IL_001a: ldarg.0
			//IL_001b: ldloc.0
			//IL_001c: callvirt instance valuetype Terraria.DataStructures.Point16 Terraria.ObjectData.TileObjectData::get_Origin()
			//IL_0021: ldfld int16 Terraria.DataStructures.Point16::X
			//IL_0026: sub
			//IL_0027: stloc.1
			//IL_0028: ldarg.1
			//IL_0029: ldloc.0
			//IL_002a: callvirt instance valuetype Terraria.DataStructures.Point16 Terraria.ObjectData.TileObjectData::get_Origin()
			//IL_002f: ldfld int16 Terraria.DataStructures.Point16::Y
			//IL_0034: sub
			//IL_0035: stloc.2
			int curX = -1;
			int curY = -1;
			while (c.TryGotoNext(
				i => i.MatchLdarg(0),
				i => i.MatchLdloc(out _),
				i => i.MatchCallvirt<TileObjectData>("get_" + nameof(TileObjectData.Origin)),
				i => i.MatchLdfld<Point16>(nameof(Point16.X)),
				i => i.MatchSub(),
				i => i.MatchStloc(out curX),
				i => i.MatchLdarg(1),
				i => i.MatchLdloc(out _),
				i => i.MatchCallvirt<TileObjectData>("get_" + nameof(TileObjectData.Origin)),
				i => i.MatchLdfld<Point16>(nameof(Point16.Y)),
				i => i.MatchSub(),
				i => i.MatchStloc(out curY)
			)) {
				coordinateSets.Add((curX, curY));
			}
			c = new(il);
			//IL_05c0: ldsfld bool[] Terraria.Main::tileCut
			//IL_05c5: ldloca.s 38
			//IL_05c7: call instance uint16& Terraria.Tile::get_type()
			//IL_05cc: ldind.u2
			//IL_05cd: ldelem.u1
			//IL_05ce: brfalse.s IL_05ee
			ILLabel label = default;
			int tile = -1;
			int shouldBlock = -1;
			c.GotoNext(MoveType.AfterLabel,
				i => i.MatchStloc(out shouldBlock),
				i => i.MatchLdloca(out tile),
				i => i.MatchCall<Tile>($"active"),
				i => i.MatchBrfalse(out label),
				i => i.MatchLdsfld<Main>(nameof(Main.tileCut)),
				i => i.MatchLdloca(tile),
				i => i.MatchCall<Tile>($"get_type"),
				i => i.MatchLdindU2(),
				i => i.MatchLdelemU1()
			);
			int correctIndex = -1;

			//IL_055d: ldloc.s 12
			//IL_055f: ldloc.s 36
			//IL_0561: add
			//IL_0562: ldloc.s 13
			//IL_0564: ldloc.s 37
			//IL_0566: add
			//IL_0567: call valuetype Terraria.Tile Terraria.Framing::GetTileSafely(int32, int32)
			//IL_056c: stloc.s 38
			c.FindPrev(out _,
				i => i.MatchLdloc(coordinateSets[correctIndex].x),
				i => i.MatchLdloc(out _),
				i => i.MatchAdd(),
				i => {
					if (i.MatchLdloc(out int rightY)) {
						for (int j = 0; j < coordinateSets.Count; j++) {
							correctIndex = j;
							if (coordinateSets[j].y == rightY) break;
						}
						return true;
					}
					return false;
				},
				i => i.MatchLdloc(out _),
				i => i.MatchAdd(),
				i => i.MatchCall<Framing>(nameof(Framing.GetTileSafely)),
				i => i.MatchStloc(tile)
			);
			c.GotoLabel(label, MoveType.AfterLabel);
			c.EmitLdloca(shouldBlock);
			c.EmitLdarg2();
			c.EmitLdloc(tile);
			c.EmitLdloc(coordinateSets[correctIndex].x);
			c.EmitLdloc(coordinateSets[correctIndex].y);
			c.EmitLdarg3();
			c.EmitLdloc(alternateData);
			c.EmitLdarg(8);
			c.EmitDelegate((ref bool shouldBlock, int tileType, Tile tile, int left, int top, int style, TileObjectData alternateData, bool checkStay) => {
				if (checkStay) return;
				if (TileLoader.GetTile(tileType) is IMultiTypeMultiTile multiTypeMultiTile) {
					shouldBlock = multiTypeMultiTile.ShouldBlockPlacement(tile, left, top, alternateData.Style + style);
				}
			});
		}
		public static bool IsMainTile(int i, int j) {
			Tile tile = Main.tile[i, j];
			if (!tile.HasTile) return false;
			TileObjectData tileData = TileObjectData.GetTileData(tile);
			if (tileData == null) return false;
			int partFrameX = tile.TileFrameX % tileData.CoordinateFullWidth;
			int partFrameY = tile.TileFrameY % tileData.CoordinateFullHeight;
			Point mainTile = TileLoader.GetTile(tile.TileType) is IMultiTypeMultiTile multiTile ? multiTile.MainTileOffset : default;
			return partFrameX == mainTile.X * 18 && partFrameY == mainTile.Y * 18;
		}
		public static void GetMainTile(int i, int j, out int x, out int y) {
			x = i;
			y = j;
			Tile tile = Main.tile[i, j];
			if (!tile.HasTile) return;
			TileObjectData tileData = TileObjectData.GetTileData(tile);
			if (tileData == null) return;
			Point mainTile = TileLoader.GetTile(tile.TileType) is IMultiTypeMultiTile multiTile ? multiTile.MainTileOffset : default;
			TileUtils.GetMultiTileTopLeft(i, j, tileData, out x, out y);
			x += mainTile.X;
			y += mainTile.Y;
		}
		static void IL_TileLoader_CheckModTile(ILContext il) {
			ILCursor c = new(il);
			ILLabel label = default;
			int x = -1;
			int y = -1;
			int style = -1;
			c.GotoNext(MoveType.AfterLabel,
				i => i.MatchCallOrCallvirt<TileObjectData>("get_" + nameof(TileObjectData.StyleMultiplier)),
				i => i.MatchDiv(),
				i => i.MatchStloc(out style)
			);
			c.GotoNext(MoveType.AfterLabel,
				i => i.MatchLdloca(out _),
				i => i.MatchCall<Tile>($"get_type"),
				i => i.MatchLdindU2(),
				i => i.MatchLdarg2(),
				i => i.MatchBeq(out label)
			);
			c.GotoPrev(MoveType.AfterLabel,
				i => i.MatchLdsflda<Main>(nameof(Main.tile)),
				i => i.MatchLdloc(out x),
				i => i.MatchLdloc(out y),
				i => i.MatchCall<Tilemap>("get_Item"),
				i => i.MatchStloc(out _),
				i => i.MatchLdloca(out _),
				i => i.MatchCall<Tile>("active"),
				i => i.MatchBrfalse(out _)
			);
			c.EmitLdarg2();
			c.EmitLdloc(x);
			c.EmitLdloc(y);
			c.EmitLdarg(il.Method.Parameters.First(p => p.Name == "i"));
			c.EmitLdarg(il.Method.Parameters.First(p => p.Name == "j"));
			c.EmitLdloc(style);
			c.EmitDelegate((int tileType, int x, int y, int left, int top, int style) => {
				return TileLoader.GetTile(tileType) is IMultiTypeMultiTile multiTypeMultiTile && multiTypeMultiTile.IsValidTile(Main.tile[x, y], left, top, style);
			});
			c.EmitBrtrue(label);

			c.GotoNext(MoveType.Before,
				i => i.MatchBrfalse(out label),

				i => i.MatchLdloc(out x),
				i => i.MatchLdloc(out y),
				i => i.MatchLdcI4(0),
				i => i.MatchLdcI4(0),
				i => i.MatchLdcI4(0),
				i => i.MatchCall<WorldGen>(nameof(WorldGen.KillTile))
			);
			c.EmitBrfalse(label);
			c.EmitLdarg2();
			c.EmitLdloc(x);
			c.EmitLdloc(y);
			c.EmitLdarg(il.Method.Parameters.First(p => p.Name == "i"));
			c.EmitLdarg(il.Method.Parameters.First(p => p.Name == "j"));
			c.EmitLdloc(style);
			c.EmitDelegate((int tileType, int x, int y, int left, int top, int style) => {
				if (TileLoader.GetTile(tileType) is IMultiTypeMultiTile multiTypeMultiTile) return multiTypeMultiTile.ShouldBreak(x, y, left, top, style);
				return true;
			});
		}
		void ILoadable.Unload() { }
	}
}
