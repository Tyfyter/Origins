using AltLibrary.Core;
using Humanizer;
using Microsoft.Xna.Framework.Graphics;
using ModLiquidLib.ModLoader;
using Origins.Items.Tools.Wiring;
using Origins.LootConditions;
using Origins.Tiles.Ashen;
using Origins.Tiles.Dev;
using PegasusLib;
using PegasusLib.Content;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Terraria;
using Terraria.Enums;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using static Origins.Core.SpecialChest;

namespace Origins.Core.Structures; 
public class PaintTile : SerializableTileDescriptor {
	readonly TileDescriptor[] descriptors = new TileDescriptor[PaintID.IlluminantPaint];
	public override void Load() {
		AddSerializer(tile => tile.TileColor == PaintID.None ? null : $"PaintTile({PaintID.Search.GetName(tile.TileColor)})");
	}
	protected override TileDescriptor Create(string[] parameters, string originalText) {
		if (!parameters[0].EndsWith("Paint")) parameters[0] += "Paint";
		byte paintType = (byte)PaintID.Search.GetId(parameters[0]);
		return descriptors[paintType] ??= new((_, _, i, j) => {
			Tile tile = Main.tile[i, j];
			tile.TileColor = paintType;
		}, Parts: Initial(parameters));
	}
}
public class PaintWall : SerializableTileDescriptor {
	readonly TileDescriptor[] descriptors = new TileDescriptor[PaintID.IlluminantPaint];
	public override void Load() {
		AddSerializer(tile => tile.WallColor == PaintID.None ? null : $"PaintWall({PaintID.Search.GetName(tile.TileColor)})");
	}
	protected override TileDescriptor Create(string[] parameters, string originalText) {
		if (!parameters[0].EndsWith("Paint")) parameters[0] += "Paint";
		byte paintType = (byte)PaintID.Search.GetId(parameters[0]);
		return descriptors[paintType] ??= new((_, _, i, j) => {
			Tile tile = Main.tile[i, j];
			tile.WallColor = paintType;
		}, Parts: Initial(parameters));
	}
}
public class PlaceWire : SerializableTileDescriptor {
	public interface IIgnore;
	public override void Load() {
		AddSerializer(tile => {
			StringBuilder builder = new();
			foreach (WireMode mode in ModContent.GetContent<WireMode>()) {
				if (mode is IIgnore) continue;
				(int i, int j) = tile.GetTilePosition();
				if (mode.GetWire(i, j)) {
					if (builder.Length > 0) builder.Append(',');
					builder.Append(mode.Mod is PegasusLib.PegasusLib ? mode.Name : mode.FullName);
				}
			}
			if (builder.Length <= 0) return null;
			return $"PlaceWire({builder})";
		});
	}
	protected override TileDescriptor Create(string[] parameters, string originalText) {
		WireMode[] wireModes = parameters.Select(n => ModContent.TryFind(n, out WireMode wireMode) ? wireMode : ModContent.Find<WireMode>("PegasusLib/" + n)).ToArray();
		return new((_, _, i, j) => {
			for (int k = 0; k < wireModes.Length; k++) {
				wireModes[k].SetWire(i, j, true);
			}
		}, Parts: Initial(parameters));
	}
	public override IEnumerable<(string name, Color color)> GetDisplayLayers(string[] parameters) {
		foreach (WireMode mode in ModContent.GetContent<WireMode>()) {
			if (parameters.Contains(mode.Name) || parameters.Contains(mode.FullName)) {
				yield return (mode.FullName, mode.MiniWireMenuColor);
			}
		}
	}
	public override void Draw(SpriteBatch spriteBatch, Rectangle destination, Color color, bool[,] map, int x, int y, string name) {
		if (ModContent.Find<WireMode>(name["PlaceWire_".Length..]).IsExtra) {
			spriteBatch.Draw(
				TextureAssets.WireUi[11].Value,
				destination,
				color
			);
		} else {
			Rectangle wireFrame = new(0, 0, 16, 16);
			if (map.GetIfInRange(x, y - 1)) wireFrame.X += 18;
			if (map.GetIfInRange(x + 1, y)) wireFrame.X += 36;
			if (map.GetIfInRange(x, y + 1)) wireFrame.X += 72;
			if (map.GetIfInRange(x - 1, y)) wireFrame.X += 144;
			spriteBatch.Draw(
				TextureAssets.Projectile[ProjectileID.WireKite].Value,
				destination,
				wireFrame,
				color
			);
		}
	}
	public override bool CanOverlap(string[] parameters, SerializableTileDescriptor otherSource, string[] otherParameters) => true;
}
public class ConditionalTile : PlaceTile {
	public override void Load() { }
	protected override TileDescriptor Create(string[] parameters, string originalText) {
		Accumulator<HashSet<char>, bool> condition = null;
		bool isInverted = false;
		for (int i = 0; i < parameters[0].Length; i++) {
			char socket = parameters[0][i];
			switch (socket) {
				case '!':
				isInverted ^= true;
				break;
				default:
				condition += (HashSet<char> connectedSockets, ref bool canGenerate) => {
					if (!canGenerate) return;
					canGenerate = connectedSockets.Contains(socket) == isInverted;
				};
				break;
			}
		}
		CachedTileType type = new(parameters[1]);
		return new((_, connectedSockets, i, j) => {
			if (condition.Accumulate(connectedSockets, true)) {
				Tile tile = Main.tile[i, j];
				tile.HasTile = true;
				tile.TileType = type;
			}
		}, Parts: Initial(parameters));
	}
}
[ReinitializeDuringResizeArrays]
public class PlaceTile : SerializableTileDescriptor {
	public static Type[] IndividualTileDescriptors = TileID.Sets.Factory.CreateCustomSet<Type>(null);
	readonly ConcurrentDictionary<string, TileDescriptor> descriptors = [];
	protected static Type GetDescriptorType(Tile tile) {
		if (tile.HasTile && IndividualTileDescriptors[tile.TileType] is Type individual) return individual;
		if (PlaceSpecialChest.TryGetSpecialChestPos(tile, out _, out _, out _)) return typeof(PlaceSpecialChest);
		if (Main.tileContainer[tile.TileType]) return typeof(PlaceChest);
		if (TileObjectData.GetTileData(tile) is not null) return typeof(PlaceSpecialTile);
		if (Main.tileFrameImportant[tile.TileType]) return typeof(PlaceFramedTile);
		return typeof(PlaceTile);
	}
	protected static new void AddSerializer(Func<Tile, string> serializer) => AddBaseSerializer(serializer);
	public override void Load() {
		AddSerializer(tile => {
			if (tile.HasTile && GetDescriptorType(tile) == typeof(PlaceTile)) {
				if (Main.tileFrameImportant[tile.TileType]) return null;
				if (TileObjectData.GetTileData(tile) is not null) return null;
				return $"PlaceTile({TileID.Search.GetName(tile.TileType)})";
			}
			return null;
		});
	}
	protected override TileDescriptor Create(string[] parameters, string originalText) {
		return descriptors.GetOrAdd(parameters[0], parameter => {
			CachedTileType type = new(parameter);
			return new((_, _, i, j) => {
				Tile tile = Main.tile[i, j];
				if (tile.TileType == ModContent.TileType<Door_Stopper>()) return;
				tile.HasTile = true;
				tile.BlockType = BlockType.Solid;
				tile.TileType = type;
			}, Parts: Initial(parameters));
		});
	}
	public class CachedTileType(string name) {
		readonly string name = name;
		ushort? id;
		public ushort Value => id ??= (ushort)TileID.Search.GetId(name);
		public static implicit operator ushort(CachedTileType type) => type.Value;
	}
	public override IEnumerable<(string name, Color color)> GetDisplayLayers(string[] parameters) {
		yield return (parameters[0].ToString(), Color.White);
	}
	public override void Draw(SpriteBatch spriteBatch, Rectangle destination, Color color, bool[,] map, int x, int y, string name) {
		if (!int.TryParse(name[$"{GetType().Name}_".Length..], out int tileID)) tileID = new CachedTileType(name[$"{GetType().Name}_".Length..]);
		spriteBatch.Draw(
			TextureAssets.Tile.GetIfInRange(tileID, TextureAssets.MagicPixel).Value,
			destination,
			new(9 * 18, 3 * 18, 16, 16),
			color
		);
	}
	public override bool CanOverlap(string[] parameters, SerializableTileDescriptor otherSource, string[] otherParameters) {
		if (otherSource is Empty) return false;
		if (otherSource is PlaceTile) {
			if (parameters[0] == nameof(Door_Stopper)) return true;
			if (otherParameters[0] == nameof(Door_Stopper)) return true;
			if (otherSource != this) return false;
		}
		return base.CanOverlap(parameters, otherSource, otherParameters);
	}
}
public class PlaceFramedTile : PlaceTile {
	public override void Load() {
		AddSerializer(tile => {
			if (tile.HasTile && GetDescriptorType(tile) == typeof(PlaceFramedTile)) {
				if (Room_Socket_Marker.IsSocketMarker(tile)) return "Empty";
				if (TileObjectData.GetTileData(tile) is not null) return null;
				return $"PlaceFramedTile({TileID.Search.GetName(tile.TileType)},{tile.TileFrameX},{tile.TileFrameY})";
			}
			return null;
		});
	}
	protected override TileDescriptor Create(string[] parameters, string originalText) {
		CachedTileType type = new(parameters[0]);
		short frameX = short.Parse(parameters[1]);
		short frameY = short.Parse(parameters[2]);
		return new((_, _, i, j) => {
			Tile tile = Main.tile[i, j];
			tile.HasTile = true;
			tile.BlockType = BlockType.Solid;
			tile.TileType = type;
			tile.TileFrameX = frameX;
			tile.TileFrameY = frameY;
		}, Parts: Initial(parameters));
	}
	public override IEnumerable<(string name, Color color)> GetDisplayLayers(string[] parameters) {
		yield return ($"{parameters[0]};{parameters[1]};{parameters[2]}", Color.White);
	}
	public override void Draw(SpriteBatch spriteBatch, Rectangle destination, Color color, bool[,] map, int x, int y, string name) {
		string[] parts = name[$"{GetType().Name}_".Length..].Split(';');
		if (!int.TryParse(parts[0], out int tileID)) tileID = new CachedTileType(parts[0]);
		if (!int.TryParse(parts[1], out int frameX)) return;
		if (!int.TryParse(parts[2], out int frameY)) return;
		spriteBatch.Draw(
			TextureAssets.Tile.GetIfInRange(tileID, TextureAssets.MagicPixel).Value,
			destination,
			new(frameX, frameY, 16, 16),
			color
		);
	}
}
public class PlaceSpecialTile : PlaceTile {
	public override void Load() {
		AddSerializer(tile => {
			if (tile.HasTile && GetDescriptorType(tile) == typeof(PlaceSpecialTile)) {
				TileObjectData data = TileObjectData.GetTileData(tile);
				(int i, int j) = tile.GetTilePosition();
				TileUtils.GetMultiTileTopLeft(i, j, data, out int left, out int top);
				if (i != left + data.Origin.X || j != top + data.Origin.Y) return "Empty";
				int style = 0;
				int alternate = 0;
				TileObjectData.GetTileInfo(tile, ref style, ref alternate);
				string direction = "";
				switch (data.Direction) {
					case TileObjectDirection.PlaceLeft:
					direction = ",-1";
					break;
					case TileObjectDirection.PlaceRight:
					direction = ",1";
					break;
				}
				string styleText = (style == 0 && string.IsNullOrEmpty(direction)) ? "" : $",{style}";
				return $"{Name}({TileID.Search.GetName(tile.TileType)}{styleText}{direction})";
			}
			return null;
		});
	}
	protected override TileDescriptor Create(string[] parameters, string originalText) {
		CachedTileType type = new(parameters[0]);
		int style = parameters.Length > 1 ? int.Parse(parameters[1]) : 0;
		int dir = 0;
		if (parameters.Length > 2) _ = int.TryParse(parameters[2], out dir);
		return new((_, _, i, j) => PlaceTile(i, j, type, style, dir, parameters), Parts: Initial(parameters));
	}
	public virtual void PlaceTile(int i, int j, CachedTileType type, int style, int dir, string[] parameters) {
		using ScopedOverride<bool> _ = MultiTypeMultiTile.ForcePlace();
		Point pos;
		TileObject.CanPlace(i, j, type, style, dir, out TileObject objectData, forcedRandom: 0);
		TileObjectData data = TileObjectData.GetTileData(type, objectData.style, objectData.alternate);
		int left = objectData.xCoord;
		int top = objectData.yCoord;
		if (TileLoader.GetTile(type) is not IMultiTypeMultiTile || data.HookPlaceOverride.hook is null) {
			for (int y = 0; y < data.Height; y++) {
				pos.Y = top + y;
				for (int x = 0; x < data.Width; x++) {
					pos.X = left + x;
					Tile tile = Main.tile[pos];
					tile.BlockType = BlockType.Solid;
					tile.HasTile = false;
				}
			}
		}
		bool succeeded = TileObject.Place(objectData);
		TileObjectData.CallPostPlacementPlayerHook(i, j, type, style, dir, objectData.alternate, objectData);
		TileLoader.GetTile(type)?.PlaceInWorld(i, j, null);

		for (int y = 0; y < data.Height; y++) {
			pos.Y = top + y;
			for (int x = 0; x < data.Width; x++) {
				pos.X = left + x;
				Structure.ignoreEmpty.Add(pos);
			}
		}
	}
	public override IEnumerable<(string name, Color color)> GetDisplayLayers(string[] parameters) {
		yield return ($"{parameters[0]};{parameters.GetIfInRange(1)}", Color.White);
	}
	public override void Draw(SpriteBatch spriteBatch, Rectangle destination, Color color, bool[,] map, int x, int y, string name) {
		string[] parts = name[$"{GetType().Name}_".Length..].Split(';');
		if (!int.TryParse(parts[0], out int tileID)) tileID = new CachedTileType(parts[0]);
		_ = int.TryParse(parts[1], out int style);
		Texture2D texture = TextureAssets.Tile.GetIfInRange(tileID, TextureAssets.MagicPixel).Value;
		TileObjectData data = TileObjectData.GetTileData(tileID, style);
		x = destination.X - data.Origin.X * 16;
		y = destination.Y - data.Origin.Y * 16;
		if (tileID == TileID.ClosedDoor) y -= 16;
		for (int j = 0; j < data.Height; j++) {
			destination.Y = y + j * 16;
			for (int i = 0; i < data.Width; i++) {
				destination.X = x + i * 16;
				spriteBatch.Draw(
					texture,
					destination,
					new(i * 18, j * 18, 16, 16),
					color
				);
			}
		}
	}
}
public class PlaceChest : PlaceSpecialTile {
	public static string currentDefaultLootPool;
	public override void Load() {
		AddSerializer(tile => {
			if (tile.HasTile && GetDescriptorType(tile) == typeof(PlaceChest)) {
				TileObjectData data = TileObjectData.GetTileData(tile);
				(int i, int j) = tile.GetTilePosition();
				TileUtils.GetMultiTileTopLeft(i, j, data, out int left, out int top);
				if (i != left + data.Origin.X || j != top + data.Origin.Y) return "Empty";
				int style = 0;
				int alternate = 0;
				TileObjectData.GetTileInfo(tile, ref style, ref alternate);
				string lootPool = "";
				if (Main.chest.GetIfInRange(Chest.FindChest(left, top)) is Chest { name: string name }) lootPool = GetLootPoolArg(name);
				return $"{Name}({TileID.Search.GetName(tile.TileType)},{style}{lootPool})";
			}
			return null;
		});
	}
	public override void PlaceTile(int i, int j, CachedTileType type, int style, int dir, string[] parameters) {
		base.PlaceTile(i, j, type, style, dir, parameters);
		TileUtils.GetMultiTileTopLeft(i, j, TileObjectData.GetTileData(Main.tile[i, j]), out int left, out int top);
		string lootPool = parameters.GetIfInRange(2, currentDefaultLootPool);
		if (lootPool is null) return;
		if (Main.chest.GetIfInRange(Chest.FindChest(left, top)) is not Chest chest) return;
		if (!ModContent.TryFind(lootPool, out LootPool pool)) {
			chest.name = $"Missing loot pool {lootPool}";
			return;
		}
		using ScopedOverride<Point?> _ = PotLootRule.OverridePosition(new(i, j));
		pool.Resolve(chest.item, new DropAttemptInfo() {
			player = new() { luck = (float)Main.starGameMath() - 1 },
			rng = WorldGen.genRand,
			IsExpertMode = Main.expertMode,
			IsMasterMode = Main.masterMode
		});
	}
	public static string GetLootPoolArg(string name) {
		if (!string.IsNullOrWhiteSpace(name)) {
			if (CurrentlySerializingMod is not null && !name.Contains('/')) name = $"{CurrentlySerializingMod}/{name}";
			if (!ModContent.TryFind<LootPool>(name, out _)) {
				string warning = $"Could not find LootPool \"{name}\"";
				(CurrentlySerializingMod ?? Origins.instance).Logger.Warn(warning);
				if (Main.InGameUI.CurrentState is Structure_Helper_UI helperUI) helperUI.toastHandler.Push(warning);
			}
			return "," + name;
		}
		return "";
	}
}
public class PlaceSpecialChest : PlaceSpecialTile {
	public static bool TryGetSpecialChestPos(Tile tile, out int x, out int y, out ChestData chest) {
		(x, y) = tile.GetTilePosition();
		int originalX = x, originalY = y;
		if (TileObjectData.GetTileData(tile) is TileObjectData objectData) TileUtils.GetMultiTileTopLeft(x, y, objectData, out x, out y);
		int chestX = x, chestY = y;
		if (TileLoader.GetTile(tile.TileType) is ICustomTELocation customTELocation) customTELocation.ModifyTELocation(ref chestX, ref chestY, originalX, originalY);
		if (SpecialChest.TryGetChest(chestX, chestY) is ChestData _chest) {
			chest = _chest;
			return true;
		}
		chest = null;
		return false;
	}
	public override void Load() {
		AddSerializer(tile => {
			if (tile.HasTile && GetDescriptorType(tile) == typeof(PlaceSpecialChest)) {
				TileObjectData data = TileObjectData.GetTileData(tile);
				(int i, int j) = tile.GetTilePosition();
				TileUtils.GetMultiTileTopLeft(i, j, data, out int left, out int top);
				if (i != left + data.Origin.X || j != top + data.Origin.Y) return "Empty";
				if (!TryGetSpecialChestPos(tile, out _, out _, out ChestData chest)) throw new Exception();
				int style = 0;
				int alternate = 0;
				TileObjectData.GetTileInfo(tile, ref style, ref alternate);
				string direction = "";
				switch (data.Direction) {
					case TileObjectDirection.PlaceLeft:
					direction = ",-1";
					break;
					case TileObjectDirection.PlaceRight:
					direction = ",1";
					break;
				}
				string styleText = (style == 0 && string.IsNullOrEmpty(direction)) ? "" : $",{style}";
				string lootPool = PlaceChest.GetLootPoolArg(chest.GivenName);
				return $"{Name}({TileID.Search.GetName(tile.TileType)}{styleText}{direction}{lootPool})";
			}
			return null;
		});
	}
	public override void PlaceTile(int i, int j, CachedTileType type, int style, int dir, string[] parameters) {
		base.PlaceTile(i, j, type, style, dir, parameters);
		TileUtils.GetMultiTileTopLeft(i, j, TileObjectData.GetTileData(Main.tile[i, j]), out int left, out int top);
		int lootPoolIndex = 2;
		if (parameters.IndexInRange(2) && int.TryParse(parameters[2], out _)) lootPoolIndex++;
		string lootPool = parameters.GetIfInRange(lootPoolIndex, PlaceChest.currentDefaultLootPool);
		if (lootPool is null) return;
		if (TileLoader.GetTile(type.Value) is ICustomTELocation customTELocation) customTELocation.ModifyTELocation(ref left, ref top, i, j);
		if (SpecialChest.TryGetChest(left, top) is not ChestData chest) throw new Exception();
		if (!ModContent.TryFind(lootPool, out LootPool pool)) {
			if (chest is RenameButton.IRenamable renamable) renamable.RenamableName = $"Missing loot pool {lootPool}";
			return;
		}
		using ScopedOverride<Point?> __ = PotLootRule.OverridePosition(new(i, j));
		pool.Resolve(chest.Items(), new DropAttemptInfo() {
			player = new() { luck = (float)Main.starGameMath() - 1 },
			rng = WorldGen.genRand,
			IsExpertMode = Main.expertMode,
			IsMasterMode = Main.masterMode
		});
	}
}
public class PlaceWall : SerializableTileDescriptor {
	readonly ConcurrentDictionary<string, TileDescriptor> descriptors = [];
	public override void Load() {
		AddSerializer(tile => tile.WallType == WallID.None ? null : $"PlaceWall({WallID.Search.GetName(tile.WallType)})");
	}
	protected override TileDescriptor Create(string[] parameters, string originalText) {
		return descriptors.GetOrAdd(parameters[0], parameter => {
			CachedWallType type = new(parameter);
			return new((_, _, i, j) => {
				Tile tile = Main.tile[i, j];
				tile.WallType = type;
			}, Parts: Initial(parameters));
		});
	}
	public class CachedWallType(string name) {
		readonly string name = name;
		ushort? id;
		public ushort Value => id ??= (ushort)WallID.Search.GetId(name);
		public static implicit operator ushort(CachedWallType type) => type.Value;
	}
}
public class PlaceLiquid : SerializableTileDescriptor {
	TileDescriptor[] FullDescriptors {
		get {
			if (field.Length != LiquidLoader.LiquidCount) Array.Resize(ref field, LiquidLoader.LiquidCount);
			return field;
		}
	} = new TileDescriptor[LiquidID.Count];
	public override void Load() {
		AddSerializer(tile => tile.LiquidAmount switch {
			0 => null,
			255 => $"PlaceLiquid({LiquidLoader.GetLiquid(tile.LiquidType)?.FullName ?? LiquidID.Search.GetName(tile.LiquidType)})",
			_ => $"PlaceLiquid({LiquidLoader.GetLiquid(tile.LiquidType)?.FullName ?? LiquidID.Search.GetName(tile.LiquidType)},{tile.LiquidAmount})"
		});
	}
	protected override TileDescriptor Create(string[] parameters, string originalText) {
		ushort liquidType;
		if (LiquidID.Search.TryGetId(parameters[0], out int _liquidType)) liquidType = (byte)_liquidType;
		else liquidType = ModContent.Find<ModLiquid>(parameters[0]).Type;
		byte liquidAmount = 255;
		if (parameters.Length > 1) liquidAmount = byte.Parse(parameters[1]);
		return Create(liquidType, liquidAmount) with { Parts = Initial(parameters) };
	}
	TileDescriptor Create(ushort liquidType, byte liquidAmount) {
		TileDescriptor descriptor = FullDescriptors[liquidType];
		if (liquidAmount != 255 || descriptor is null) {
			descriptor = new((_, _, i, j) => {
				Tile tile = Main.tile[i, j];
				tile.LiquidType = liquidType;
				tile.LiquidAmount = liquidAmount;
			}, []);
			if (liquidAmount == 255) FullDescriptors[liquidType] = descriptor;
		}
		return descriptor;
	}
}
public class SlopeTile : SerializableTileDescriptor {
	readonly TileDescriptor[] descriptors = new TileDescriptor[(int)BlockType.SlopeUpRight + 1];
	public override void Load() {
		AddSerializer(tile => {
			if (tile.HasTile && tile.BlockType != BlockType.Solid) {
				return $"SlopeTile({tile.BlockType})";
			}
			return null;
		});
	}
	delegate void Setter<TSelf, TVar>(ref TSelf self, TVar value);
	protected override TileDescriptor Create(string[] parameters, string originalText) {
		BlockType blockType = Enum.Parse<BlockType>(parameters[0]);
		return descriptors[(int)blockType] ??= new((_, _, i, j) => {
			Tile tile = Main.tile[i, j];
			tile.BlockType = blockType;
		}, Parts: Initial(parameters));
	}
	public override bool CanOverlap(string[] parameters, SerializableTileDescriptor otherSource, string[] otherParameters) {
		if (otherSource is Empty) return false;
		return base.CanOverlap(parameters, otherSource, otherParameters);
	}
}
public class Void : SerializableTileDescriptor {
	public static readonly TileDescriptor descriptor = new(null, null, Ignore: true);
	public override void Load() {
		AddBaseSerializer(tile => Structure_Void_Marker.IsVoid(tile) ? nameof(Void) : null);
	}
	protected override TileDescriptor Create(string[] parameters, string originalText) => descriptor;
	public override bool CanOverlap(string[] parameters, SerializableTileDescriptor otherSource, string[] otherParameters) => true;
}
public class Empty : SerializableTileDescriptor {
	public static readonly TileDescriptor descriptor = new((_, _, i, j) => {
		if (Structure.ignoreEmpty.Contains(new(i, j))) return;
		Tile tile = Main.tile[i, j];
		tile.HasTile = false;
		tile.LiquidAmount = 0;
	}, Parts: [new(null, [])]);
	public override void Load() {
		descriptor.Parts[0].Source = this;
		AddBaseSerializer(tile => tile.HasTile ? null : nameof(Empty));
	}
	protected override TileDescriptor Create(string[] parameters, string originalText) => descriptor;
	public override bool CanOverlap(string[] parameters, SerializableTileDescriptor otherSource, string[] otherParameters) {
		if (otherSource is PlaceTile) return otherParameters[0] == nameof(Door_Stopper);
		return base.CanOverlap(parameters, otherSource, otherParameters);
	}
}
public class Actuate : SerializableTileDescriptor {
	static readonly TileDescriptor descriptor = new((_, _, i, j) => {
		Tile tile = Main.tile[i, j];
		tile.IsActuated = true;
	}, Parts: [new(null, [])]);
	public override void Load() {
		descriptor.Parts[0].Source = this;
		AddSerializer(tile => tile.IsActuated ? null : nameof(Actuate));
	}
	protected override TileDescriptor Create(string[] parameters, string originalText) => descriptor;
}

public class SocketConditionalOptions : SerializableTileDescriptor {
	protected override TileDescriptor Create(string[] parameters, string originalText) {
		Accumulator<HashSet<char>, bool> condition = null;
		bool isInverted = false;
		for (int i = 0; i < parameters[0].Length; i++) {
			char socket = parameters[0][i];
			switch (socket) {
				case '!':
				isInverted ^= true;
				break;
				default:
				condition += (HashSet<char> connectedSockets, ref bool canGenerate) => {
					if (!canGenerate) return;
					canGenerate = connectedSockets.Contains(socket) == isInverted;
				};
				break;
			}
		}
		TileDescriptor onMet = TileDescriptor.Deserialize(DeserializedStructure.CurrentlyLoadingMod, parameters[1].Replace('…', ','));
		TileDescriptor onNotMet = parameters.Length > 2 ? TileDescriptor.Deserialize(DeserializedStructure.CurrentlyLoadingMod, parameters[2].Replace('…', ',')) : Void.descriptor;
		return new((instance, connectedSockets, i, j) => {
			if (condition.Accumulate(connectedSockets, true)) onMet.DoAction(instance, connectedSockets, i, j);
			else onNotMet.DoAction(instance, connectedSockets, i, j);
		}, Parts: Initial(parameters));
	}
}