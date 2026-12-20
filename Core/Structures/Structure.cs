using Avalon.Items.Material;
using CalamityMod.Prefixes;
using Microsoft.Xna.Framework.Input;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Origins.CrossMod;
using PegasusLib.Reflection;
using System;
using System.Collections;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Core;
using Terraria.Utilities;
using Terraria.WorldBuilding;
using static Origins.Core.Structures.DeserializedStructure;
using static Origins.Core.Structures.RoomSocket;
using static Origins.Core.Structures.SocketTracker;

namespace Origins.Core.Structures; 
public abstract class Structure {
	internal static GenerationProgress currentProgress;
	internal static void SetProgressMessage(string value) {
		if (currentProgress is not null) currentProgress.Message = value;
	}
	public Mod Mod { get; private set; }
	public abstract string Name { get; }
	public virtual bool AllowMisalignedSockets => false;
	public virtual string DefaultLootPool => null;
	protected readonly List<ARoom> rooms = [];
	public IReadOnlyList<ARoom> Rooms => rooms;
	readonly List<Exception> exceptions = [];
	internal int highestSocketCount;
	public Structure(Mod mod) {
		Mod = mod;
		Load();
		ValidateSocketsResolvable();
		ValidateSocketsTerminable();
		ValidateSocketsReachable();
		if (!AllowMisalignedSockets) ValidateSocketsSymmetrical();
		for (int i = 0; i < rooms.Count; i++) Max(ref highestSocketCount, rooms[i].SocketKey.Count);
	}
	public void ValidateSocketsResolvable() {
		KeyValuePair<string, List<(ARoom room, char entrance)>[]>[] lookup = rooms.GenerateConnectionLookup().ToArray();
		List<string> irresolvableSockets = [];
		for (int i = 0; i < lookup.Length; i++) {
			(string name, List<(ARoom room, char entrance)>[] forKey) = lookup[i];
			bool right = forKey[Direction.Right.Index()].Count > 0;
			bool left = forKey[Direction.Left.Index()].Count > 0;
			if (right != left) irresolvableSockets.Add($"{name}_{(left ? Direction.Right : Direction.Left)}");

			bool up = forKey[Direction.Up.Index()].Count > 0;
			bool down = forKey[Direction.Down.Index()].Count > 0;
			if (up != down) irresolvableSockets.Add($"{name}_{(down ? Direction.Up : Direction.Down)}");
		}
		if (irresolvableSockets.Count > 0) {
			string message = $"{Name} has irresolvable sockets: [{string.Join(", ", irresolvableSockets)}]";
			if (!OriginSystem.HasSetupAllContent) Origins.LogLoadingWarning(Language.GetText("{0}").WithFormatArgs(message));
			Main.NewText(message, Color.OrangeRed);
			exceptions.Add(new FormatException(message));
		}
	}
	public void ValidateSocketsTerminable() {
		HashSet<(string key, Direction direction)> terminable = [];
		List<ARoom> remainingRooms = [..rooms];
		for (int i = remainingRooms.Count - 1; i >= 0; i--) {
			if (remainingRooms[i] is ARoom { SocketKey: { Count: 1 } sockets }) {
				RoomSocket socket = sockets.Values.First();
				terminable.Add((socket.Key, socket.Direction.Inverse()));
				remainingRooms.RemoveAt(i);
			} else if (remainingRooms[i] is ARoom { SocketKey.Count: 0 }) {
				remainingRooms.RemoveAt(i);
			}
		}
		bool anyChange;
		do {
			anyChange = false;
			for (int i = remainingRooms.Count - 1; i >= 0; i--) {
				if (remainingRooms[i].SocketKey.Values.Any(socket => terminable.Contains((socket.Key, socket.Direction)))) {
					foreach (RoomSocket socket in remainingRooms[i].SocketKey.Values) {
						terminable.Add((socket.Key, socket.Direction.Inverse()));
					}
					remainingRooms.RemoveAt(i);
					anyChange = true;
				}
			}
		} while (anyChange);
		if (remainingRooms.Count > 0) {
			HashSet<(string key, Direction direction)> interminable = [];
			for (int i = 0; i < remainingRooms.Count; i++) {
				foreach (RoomSocket socket in remainingRooms[i].SocketKey.Values) {
					(string key, Direction direction) soc = (socket.Key, socket.Direction);
					if (!terminable.Contains(soc)) interminable.Add(soc);
				}
			}
			if (interminable.Count > 0) {
				string message = $"{Name} has interminable sockets: [{string.Join(", ", interminable.Select(soc => $"{soc.key}_{soc.direction}"))}]";
				if (!OriginSystem.HasSetupAllContent) Origins.LogLoadingWarning(Language.GetText("{0}").WithFormatArgs(message));
				Main.NewText(message, Color.OrangeRed);
				exceptions.Add(new FormatException(message));
			}
		}
	}
	public void ValidateSocketsReachable() {
		HashSet<(string key, Direction direction)> reachable = [];
		List<ARoom> remainingRooms = [..rooms];
		for (int i = remainingRooms.Count - 1; i >= 0; i--) {
			if (remainingRooms[i] is ARoom { StartPos: char startPos } && remainingRooms[i].Map.Contains(startPos)) {
				foreach (RoomSocket socket in remainingRooms[i].SocketKey.Values) {
					reachable.Add((socket.Key, socket.Direction.Inverse()));
				}
				remainingRooms.RemoveAt(i);
			}
		}
		bool anyChange;
		do {
			anyChange = false;
			for (int i = remainingRooms.Count - 1; i >= 0; i--) {
				if (remainingRooms[i].SocketKey.Values.Any(socket => reachable.Contains((socket.Key, socket.Direction)))) {
					foreach (RoomSocket socket in remainingRooms[i].SocketKey.Values) {
						reachable.Add((socket.Key, socket.Direction.Inverse()));
					}
					remainingRooms.RemoveAt(i);
					anyChange = true;
				}
			}
		} while (anyChange);
		if (remainingRooms.Count > 0) {
			string message = $"{Name} has unreachable rooms: [{string.Join(", ", remainingRooms.Select(r => r.Identifier))}]";
			if (!OriginSystem.HasSetupAllContent) Origins.LogLoadingWarning(Language.GetText("{0}").WithFormatArgs(message));
			Main.NewText(message, Color.OrangeRed);
			exceptions.Add(new FormatException(message));
		}
	}
	public void ValidateSocketsSymmetrical() {
		Dictionary<(string key, Direction direction), HashSet<RoomSocket.OffsetType>> offsets = [];
		bool multiple = false;
		for (int i = 0; i < rooms.Count; i++) {
			foreach (RoomSocket socket in rooms[i].SocketKey.Values) {
				(string key, Direction direction) newSocket = (socket.Key, socket.Direction);
				switch (newSocket.direction) {
					case Direction.Left:
					newSocket.direction = Direction.Right;
					break;
					case Direction.Down:
					newSocket.direction = Direction.Up;
					break;
				}
				if (offsets.TryGetValue(newSocket, out HashSet<OffsetType> existingOffset)) {
					if (existingOffset.Add(socket.Offset)) multiple = true;
				} else offsets[newSocket] = [socket.Offset];
			}
		}
		if (multiple) {
			string message = $"{Name} has asymmetrical sockets: [{string.Join(", ", offsets
				.Where(kvp => kvp.Value.Count > 1)
				.Select(soc => $"{soc.Key.key}_{soc.Key.direction}/{soc.Key.direction.Inverse()}: {string.Join('/', soc.Value)}"))}], specify AllowMisalignedSockets: true if this is deliberate";
			if (!OriginSystem.HasSetupAllContent) Origins.LogLoadingWarning(Language.GetText("{0}").WithFormatArgs(message));
			Main.NewText(message, Color.OrangeRed);
			if (AssemblyManager.IsLoadedModAssemblyDebugBuild(Mod.Name)) exceptions.Add(new FormatException(message));
		}
	}
	public virtual bool IsValidLayout(StructureInstance instance) => true;
	public virtual bool Break(StructureInstance instance) => instance.rooms.Length > 25;
	public RoomInstance[] Generate(int i, int j) {
		if (exceptions.Count > 0) throw new AggregateException(exceptions);
		PlaceChest.currentDefaultLootPool = null;
		using ScopedOverride<string> d = new(ref PlaceChest.currentDefaultLootPool, DefaultLootPool);
		FrozenDictionary<string, List<(ARoom room, char entrance)>[]> lookup = rooms.GenerateConnectionLookup();
		WeightedRandom<ARoom> start = new(WorldGen.genRand);
		for (int k = 0; k < rooms.Count; k++) {
			if (rooms[k].StartPos != char.MinValue) start.Add(rooms[k]);
		}
		StructureInstance instance;
		while (start.TryPop(out ARoom startRoom)) {
			bool canGenerate = false;
			int tries = 10;
			do {
				StructureInstance.sprawlAttempts = 0;
				instance = new(this, new Point(i, j));
				if (!instance.TryAdd(new(startRoom, new Point(i, j) - startRoom.GetOrigin(startRoom.StartPos)), out instance, out _)) break;
				instance = instance.Sprawl(lookup);
			} while (!(canGenerate = instance.CanGenerate()) && --tries > 0);
			if (canGenerate && instance.rooms.Length > 0) {
				instance.Generate();
				StructureInstance.currentlyGenerating = null;
				if (StructureMapOverlay.rooms?.Length > 5) StructureMapOverlay.rooms = instance.rooms;
				return instance.rooms;
			}
		}
		StructureInstance.currentlyGenerating = null;
		return null;
	}
	public void AddRoom(ARoom room) {
		room.Validate();
		rooms.Add(room);
	}
	internal void RemoveRoom(ARoom room) {
		rooms.Remove(room);
	}
	internal void AddOrReplaceRoom(ARoom room) {
		room.Validate();
		for (int i = 0; i < rooms.Count; i++) {
			if (rooms[i].Identifier == room.Identifier) {
				rooms[i] = room;
				return;
			}
		}
		rooms.Add(room);
	}
	public virtual void Load() { }
	public virtual void SetUp() { }
	public static HashSet<Point> ignoreEmpty = [];
}
public abstract class ARoom : ModType {
	public string Identifier { get; protected set; }
	public string Map {
		get;
		protected set {
			field = value;
			SplitMap = null;
			Width = -1;
			Height = -1;
		}
	}
	public string[] SplitMap {
		get => field ??= Map.Split('\n', StringSplitOptions.RemoveEmptyEntries);
		private set;
	}
	public int Width {
		get {
			if (field == -1) field = SplitMap[0].Length;
			return field;
		}
		private set;
	} = -1;
	public int Height {
		get {
			if (field == -1) field = SplitMap.Length;
			return field;
		}
		private set;
	} = -1;
	public FrozenDictionary<char, TileDescriptor> Key { get; protected set; }
	public FrozenDictionary<char, RoomSocket> SocketKey { get; protected set; }
	public Range RepetitionRange { get; protected set; }
	public char StartPos { get; protected set; }
	public HashSet<string> Tags { get; protected set; }
	protected sealed override void Register() {
		ModTypeLookup<ARoom>.Register(this);
	}
	public virtual IEnumerable<Direction> GetRepetitionDirections(Direction connectionDirection) => [connectionDirection];
	public virtual float GetWeight(WeightParameters parameters) => 1;
	public virtual void PostGenerate(PostGenerateParameters parameters) { }
	public virtual string ExportWeight() => null;
	public virtual string ExportPostGenerate() => null;
	public virtual RoomDescriptor Serialize(StructorDescriptor forStructure) => new() { Special = FullName };
	public record struct PostGenerateParameters(RoomInstance Instance, Rectangle Area);
	public record struct WeightParameters(StructureInstance Structure, Point Position, ARoom FromRoom, RoomSocket FromSocket);
	public override string ToString() => Identifier;
}
public static class RoomExtensions {
	public static void Validate(this ARoom room) {
		string map = room.Map;
		string[] layers = room.SplitMap;
		for (int i = 1; i < layers.Length - 1; i++) {
			if (layers[i].Length != layers[0].Length) throw new Exception($"Invalid layout map {map}, all layers must have the same length");
		}
		char[] impossibleSockets = room.SocketKey.Keys.Where(k => !map.Contains(k)).ToArray();
		if (impossibleSockets.Length > 0) throw new Exception($"Invalid layout map {map}, missing defined socket(s) '{string.Join(", ", impossibleSockets)}'");// room.SocketKey.Remove(impossibleSockets[i]);
		HashSet<char> usedConnections = [];
		for (int i = 0; i < map.Length; i++) {
			if (room.SocketKey.ContainsKey(map[i]) && !usedConnections.Add(map[i])) throw new Exception($"Invalid layout map {map}, duplicate connection '{map[i]}'");
		}
	}
	public static Point GetOrigin(this ARoom room, char entrance) {
		string[] map = room.SplitMap;
		for (int y = 0; y < map.Length; y++) {
			for (int x = 0; x < map[y].Length; x++) {
				if (map[y][x] == entrance) return new(x, y);
			}
		}
		throw new Exception($"Could not find origin '{entrance}' in map {room.Map}");
	}
	public static bool IsInverse(this Direction direction, Direction other) {
		switch (direction) {
			case Direction.Right:
			case Direction.Left:
			case Direction.Up:
			case Direction.Down:
			return other == direction.Inverse();

			default:
			return false;
		}
	}
	public static Direction Inverse(this Direction direction) => direction switch {
		Direction.Right => Direction.Left,
		Direction.Left => Direction.Right,
		Direction.Up => Direction.Down,
		Direction.Down => Direction.Up,
		_ => (Direction)((int)direction + 5) | (Direction)0b1000
	};
	public static void Nudge(this Direction direction, ref int x, ref int y, OffsetType offset = OffsetType.NormalOffset) {
		int mult = 1 + (sbyte)offset;
		switch (direction) {
			case Direction.Right:
			x += mult;
			break;
			case Direction.Left:
			x -= mult;
			break;
			case Direction.Up:
			y -= mult;
			break;
			case Direction.Down:
			y += mult;
			break;
		}
	}
	public static bool CanGenerate(this RoomInstance[] rooms) {
		int[] tileCount = new int[Main.maxTilesX * Main.maxTilesY];
		for (int i = 0; i < rooms.Length; i++) if (!rooms[i].CheckPosition(tileCount)) return false;
		return true;
	}
	public static int Index(this Direction direction) => (int)direction - 1;
	public static FrozenDictionary<string, List<(ARoom room, char entrance)>[]> GenerateConnectionLookup(this IReadOnlyList<ARoom> rooms) {
		Dictionary<string, List<(ARoom room, char entrance)>[]> lookup = [];
		for (int i = 0; i < rooms.Count; i++) {
			ARoom room = rooms[i];
			foreach ((char key, RoomSocket socket) in room.SocketKey) {
				if (!room.Map.Contains(key)) continue;
				if (!lookup.TryGetValue(socket.Key, out List<(ARoom room, char entrance)>[] connections)) {
					lookup[socket.Key] = connections = new List<(ARoom room, char entrance)>[(int)Direction.Down];
					for (int j = 0; j < connections.Length; j++) connections[j] = [];
				}
				switch (socket.Direction) {
					case Direction.Right:
					connections[Direction.Left.Index()].Add((room, key));
					break;

					case Direction.Left:
					connections[Direction.Right.Index()].Add((room, key));
					break;

					case Direction.Up:
					connections[Direction.Down.Index()].Add((room, key));
					break;

					case Direction.Down:
					connections[Direction.Up.Index()].Add((room, key));
					break;
				}
			}
		}
		return lookup.ToFrozenDictionary();
	}
	public static TOut Accumulate<TIn, TOut>(this Accumulator<TIn, TOut> accumulator, TIn input, TOut startValue = default) {
		accumulator?.Invoke(input, ref startValue);
		return startValue;
	}
	public static TOut Accumulate<TIn, TOut>(this IAccumulator<TIn, TOut> accumulator, TIn input, TOut startValue = default) => (accumulator?.Accumulator).Accumulate(input, startValue);
	public static T IfNotEmpty<T>(this T value, T or = default) where T : ICollection => value.Count > 0 ? value : or;
	public static string SerializeObject(object value) {
		return JsonConvert.SerializeObject(value, SerializerSettings);
	}
}
[JsonConverter(typeof(StringEnumConverter))]
public enum Direction : byte {
	Right = 1,
	Left = 2,
	Up = 3,
	Down = 4
}
public record class TileDescriptor(Action<RoomInstance, HashSet<char>, int, int> Action, TileDescriptorPart[] Parts, bool Ignore = false) : ISummable<TileDescriptor> {
	public void DoAction(RoomInstance instance, HashSet<char> connectedSockets, int i, int j) {
		if (!Ignore && Action is not null) Action(instance, connectedSockets, i, j);
	}
	public static TileDescriptor Deserialize(Mod mod, string data) => SerializableTileDescriptor.Create(mod, data);
	static TileDescriptorPart[] CombineParts(TileDescriptor a, TileDescriptor b) {
		if (b.Ignore || b.Parts is null || b.Parts.Length == 0) return a.Parts;
		if (a.Ignore || a.Parts is null || a.Parts.Length == 0) return b.Parts;
		TileDescriptorPart[] parts = new TileDescriptorPart[a.Parts.Length + b.Parts.Length];
		a.Parts.CopyTo(parts, 0);
		b.Parts.CopyTo(parts, a.Parts.Length);
		return parts;
	}
	public bool CanOverlap(Mod mod, TileDescriptor other) {
		TileDescriptorPart[] parts = Parts;
		TileDescriptorPart[] otherParts = other.Parts;
		for (int i = 0; i < parts.Length; i++) {
			(SerializableTileDescriptor source, string[] parameters) = parts[i];
			for (int j = 0; j < otherParts.Length; j++) {
				(SerializableTileDescriptor otherSource, string[] otherParameters) = otherParts[j];
				if (!source.CanOverlap(parameters, otherSource, otherParameters)) return false;
				if (!otherSource.CanOverlap(otherParameters, source, parameters)) return false;
			}
		}
		return true;
	}
	public override string ToString() => Parts is null ? nameof(Void) : string.Join('+', Parts.Select(p => p.Parameters?.Length > 0 ? $"{p.Source.SerializedName}({string.Join(',', p.Parameters)})" : p.Source.SerializedName));
	public static TileDescriptor operator +(TileDescriptor a, TileDescriptor b) => (a is null || b is null) ? (a ?? b) : new(a.Action + b.Action, CombineParts(a, b), a.Ignore && b.Ignore);
}
public record struct TileDescriptorPart(SerializableTileDescriptor Source, string[] Parameters);
public record class RoomSocket(string Key, Direction Direction, bool Optional = false, OffsetType Offset = OffsetType.NormalOffset) {
	public class RoomSocketConverter : JsonConverter {
		public override bool CanConvert(Type objectType) {
			ArgumentNullException.ThrowIfNull(objectType, nameof(objectType));
			return objectType == typeof(RoomSocket);
		}
		public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer) {
			if (reader.TokenType != JsonToken.StartObject) throw new FormatException();
			string[] parts = reader.Value.ToString().Split("..", StringSplitOptions.TrimEntries); // keep empty values
			if (parts.Length != 2) throw new FormatException();
			_ = int.TryParse(parts[0], out int start);
			_ = int.TryParse(parts[1], out int end);
			string Key = null;
			Direction? Direction = null;
			bool Optional = false;
			while (reader.Read()) {
				switch (reader.TokenType) {
					case JsonToken.Comment: break;
					case JsonToken.PropertyName:
					switch (reader.Value.ToString()) {
						case nameof(Key):
						Key = reader.ReadAsString();
						break;

						case nameof(Direction):
						Direction = Enum.Parse<Direction>(reader.ReadAsString());
						break;

						case nameof(Optional):
						Optional = reader.ReadAsBoolean().Value;
						break;
						
						default:
						throw new FormatException($"{reader.Value} is not a valid property name of {nameof(RoomSocket)}");
					}
					break;
					case JsonToken.EndObject:
					if (Key is null) throw new FormatException($"{nameof(Key)} must be specified");
					if (Direction is null) throw new FormatException($"{nameof(Direction)} must be specified");
					return new RoomSocket(Key, Direction.Value, Optional);
					default:
					throw new FormatException();
				}
			}
			throw new FormatException();
		}

		public override void WriteJson(JsonWriter writer, object _value, JsonSerializer serializer) {
			if (_value is not RoomSocket value) throw new NotSupportedException($"{nameof(RoomSocketConverter)} cannot write {_value.GetType()}");
			writer.WriteStartObject();
			writer.WritePropertyName(nameof(Key));
			writer.WriteValue(value.Key);
			writer.WritePropertyName(nameof(Direction));
			writer.WriteValue(value.Direction.ToString());
			writer.WritePropertyName(nameof(Optional));
			writer.WriteValue(value.Optional);
			writer.WriteEndObject();
		}
	}
	public enum OffsetType : sbyte {
		InverseOffset = -2,
		NoOffset = -1,
		NormalOffset = 0,
		TripleOffset = 2,
		QuadOffset = 3
	}
}
public class StructureInstance {
	internal static StructureInstance currentlyGenerating;
	// A layout that can't be finished backtracks almost endlessly, so give up on it and let Structure.Generate start over
	const int max_sprawl_attempts = 2500;
	internal static int sprawlAttempts;
	public readonly RoomInstance[] rooms;
	readonly StructureOverlapTracker overlapTracker;
	internal readonly SocketTracker socketTracker;
	internal readonly Structure structure;
	internal readonly Point origin;
	public StructureInstance(Structure structure, Point origin) : this(structure, origin, []) { }
	StructureInstance(Structure structure, Point origin, RoomInstance[] rooms, StructureOverlapTracker overlapTracker = null, SocketTracker requiredConnectionTracker = null) {
		this.structure = structure;
		this.origin = origin;
		this.rooms = rooms;
		this.overlapTracker = overlapTracker ?? new();
		socketTracker = requiredConnectionTracker ?? new();
	}
	public bool CanAdd(RoomInstance room, out RoomInstance responsibleRoom) {
		SocketTracker newSockets = socketTracker.Clone();
		return room.CheckPosition(structure.Mod, rooms, overlapTracker, newSockets, out responsibleRoom, false);
	}
	public bool TryAdd(RoomInstance room, out StructureInstance result, out RoomInstance responsibleRoom) {
		if (!CheckOverlap(structure.Mod, room, out SocketTracker newSockets, out responsibleRoom)) {
			result = this;
			return false;
		}
		RoomInstance[] newRooms = new RoomInstance[rooms.Length + 1];
		rooms.CopyTo(newRooms, 0);
		newRooms[^1] = room;
		StructureInstance structureInstance = new(structure, origin, newRooms, overlapTracker, newSockets);
		result = structureInstance;
		return true;
	}
	public bool CheckOverlap(Mod mod, RoomInstance room, out SocketTracker newSockets, out RoomInstance responsibleRoom) {
		newSockets = socketTracker.Clone();
		if (room.CheckPosition(mod, rooms, overlapTracker, newSockets, out responsibleRoom)) return true;
		overlapTracker.RemoveAtOrOver(rooms.Length);
		return false;
	}
	public StructureInstance Sprawl(FrozenDictionary<string, List<(ARoom room, char entrance)>[]> lookup) {
		if (structure.Break(this) || WorldGenPreviewer.CancelRequested) return this;
		WeightedRandom<(RoomInstance room, int index)> newRoomOptions = new(WorldGen.genRand);
		newRoomOptions.Clear();
		AddRoomsToExtend(newRoomOptions, lookup);
		if (newRoomOptions.elements.Count <= 0) return this;
		reselect:
		currentlyGenerating = this;
		Structure.SetProgressMessage($"{rooms[^1].Room.Identifier}\n{rooms.Length}: {socketTracker.sockets.Count}");
		if (WorldGenPreviewer.CancelRequested) return this;
		if (++sprawlAttempts > max_sprawl_attempts) return this;
		if (PickRoom(newRoomOptions, out RoomInstance room, out int socketIndex)) {
			if (socketTracker.sockets[socketIndex].IsRoomFailed(this, room)) goto reselect;
			if (!TryAdd(room, out StructureInstance newInstance, out RoomInstance responsibleRoom)) {
				socketTracker.sockets[socketIndex].AddFailedRoom(room, responsibleRoom);
				goto reselect;
			}
			currentlyGenerating = newInstance;
			for (int i = newInstance.socketTracker.sockets.Count - 1; i >= 0; i--) {
				SocketTracker.TrackedSocket trackedSocket = newInstance.socketTracker.sockets[i];
				if (trackedSocket.Socket.Optional) continue;
				if (!CanFillSocket(trackedSocket, lookup, out responsibleRoom)) {
					if (trackedSocket.FromRoom != room && responsibleRoom != room) return this;
					socketTracker.sockets[socketIndex].AddFailedRoom(room, responsibleRoom);
					goto reselect;
				}
			}
			if (WorldGenPreviewer.CancelRequested) return this;
			StructureInstance finalInstance = newInstance.Sprawl(lookup);
			if (finalInstance == newInstance && !finalInstance.CanGenerate()) {
				goto reselect;
			}
			return finalInstance;
		}
		return this;
	}
	bool PickRoom(WeightedRandom<(RoomInstance room, int index)> newRoomOptions, out RoomInstance room, out int socketIndex) {
		if (DebugConfig.Instance.FakeAshenRoomSelection) {
			currentlyGenerating = this;
			WorldGenPreviewer.fakeSelection = null;
			WorldGenPreviewer.fakeSelectionCanceled = false;
			WorldGenPreviewer.fakeSelectionOptions = newRoomOptions.elements
				.GroupBy(e => e.Item1.index)
				.ToDictionary(
					e => e.Key,
					e => e.Select(e => (e.Item1.room, e.Item2)).ToArray()
				);
			foreach (int item in WorldGenPreviewer.fakeSelectionOptions.Keys) {
				if (!socketTracker.sockets.IndexInRange(item)) ;
			}
			while (WorldGenPreviewer.fakeSelection is null) {
				if (WorldGenPreviewer.fakeSelectionDoRandom) {
					WorldGenPreviewer.fakeSelectionDoRandom = false;
					bool success = newRoomOptions.TryPop(out (RoomInstance room, int index) newRoom);
					(room, socketIndex) = newRoom;
					return success;
				}
				if (WorldGenPreviewer.fakeSelectionCanceled) {
					room = default;
					socketIndex = default;
					return false;
				}
			}
			(room, socketIndex) = WorldGenPreviewer.fakeSelection;
			(RoomInstance room, int index) slected = (room, socketIndex);
			newRoomOptions.elements.RemoveAll(e => e.Item1 == slected);
			return true;
		} else {
			bool success = newRoomOptions.TryPop(out (RoomInstance room, int index) newRoom);
			(room, socketIndex) = newRoom;
			return success;
		}
	}
	bool CanFillSocket(SocketTracker.TrackedSocket trackedSocket, FrozenDictionary<string, List<(ARoom room, char entrance)>[]> lookup, out RoomInstance responsibleRoom) {
		responsibleRoom = default;
		ARoom fromRoom = trackedSocket.FromRoom.Room;
		Point pos = new(trackedSocket.I, trackedSocket.J);
		RoomSocket socket = trackedSocket.Socket;
		socket.Direction.Nudge(ref pos.X, ref pos.Y, socket.Offset);
		foreach ((ARoom room, char entrance) in lookup[socket.Key][socket.Direction.Index()]) {
			float weight = room.GetWeight(new(this, pos, fromRoom, socket));
			if (weight <= 0) continue;
			RoomInstance template = new(room, pos - room.GetOrigin(entrance)) { fromRoom = trackedSocket.FromRoom };
			foreach (Direction repeatDirection in room.GetRepetitionDirections(socket.Direction)) {
				RoomInstance newInstance = template with { Repetitions = new(repeatDirection, room.RepetitionRange.Start.Value) };
				if (trackedSocket.IsRoomFailed(this, newInstance, out RoomInstance currentResponsibleRoom)) {
					responsibleRoom = currentResponsibleRoom;
					continue;
				}
				if (trackedSocket.IsRoomFailed(this, newInstance)) continue;
				if (CanAdd(newInstance, out currentResponsibleRoom)) return true;
				responsibleRoom = currentResponsibleRoom;
			}
		}
		return false;
	}
	public void AddRoomsToExtend(WeightedRandom<(RoomInstance room, int index)> newRoomOptions, FrozenDictionary<string, List<(ARoom room, char entrance)>[]> lookup) {
		bool hasFailed = false;
		for (int i = 0; i < socketTracker.sockets.Count; i++) {
			(RoomSocket socket, RoomInstance fromRoom, int x, int y) = socketTracker.sockets[i];
			Direction direction = socket.Direction;
			Point pos = new(x, y);
			direction.Nudge(ref pos.X, ref pos.Y, socket.Offset);
			bool fail = !socket.Optional;
			double socketWeight = 0.25 + 0.75 / (i + 1);
			foreach ((ARoom room, char entrance) in lookup[socket.Key][direction.Index()]) {
				float weight = room.GetWeight(new(this, pos, fromRoom.Room, socket));
				if (weight <= 0) continue;
				RoomInstance template = new(room, pos - room.GetOrigin(entrance)) { fromRoom = fromRoom };
				foreach (Direction repeatDirection in room.GetRepetitionDirections(direction)) {
					for (int j = room.RepetitionRange.Start.Value; j <= room.RepetitionRange.End.Value; j++) {
						RoomInstance newInstance = template with { Repetitions = new(repeatDirection, j) };
						if (socketTracker.sockets[i].IsRoomFailed(this, newInstance)) continue;
						if (CanAdd(newInstance, out _)) {
							newRoomOptions.Add((newInstance, i), weight * socketWeight);
							fail = false;
						}
					}
				}
			}
			if (fail) {
				newRoomOptions.Clear();
				return;
				WorldGenPreviewer.failed.Add(new(x, y), lookup[socket.Key][direction.Index()]
					.Select(r => {
						Rectangle rect = new(0, 0, r.room.Width, r.room.Height);
						(rect.X, rect.Y) = pos - r.room.GetOrigin(r.entrance);
						return (rect, r.room.GetWeight(new(this, pos, fromRoom.Room, socket)) > 0 ? Color.Red : Color.Purple);
					}).ToArray()
				);
				hasFailed = true;
			}
		}
		/*while (hasFailed && Keyboard.GetState().IsKeyUp(Keys.C)) ;
		WorldGenPreviewer.failed.Clear();
		if (hasFailed) newRoomOptions.Clear();*/
	}
	public bool CanGenerate() {
		if (socketTracker.RequiredCount > 0) return false;
		if (!structure.IsValidLayout(this)) return false;
		//if (!rooms.CanGenerate()) return false;
		return true;
	}
	public void Generate() {
		for (int k = 0; k < rooms.Length; k++) rooms[k].Generate(socketTracker);
	}
}
public sealed record class RoomInstance(ARoom Room, Point Position, RepetitionData Repetitions = default) : IEquatable<RoomInstance> {
	public RoomInstance fromRoom;
	int minX, maxX, minY, maxY;
	void ResetRange() {
		minX = int.MaxValue;
		maxX = int.MinValue;

		minY = int.MaxValue;
		maxY = int.MinValue;
	}
	void AddChangeToRange(int i, int j) {
		if (i < minX) minX = i;
		if (i > maxX) maxX = i;

		if (j < minY) minY = j;
		if (j > maxY) maxY = j;
	}
	public Rectangle GetBoundingBox() => new(
		minX,
		minY,
		maxX - minX,
		maxY - minY
	);
	public void Generate(SocketTracker socketTracker) {
		string[] map = Room.SplitMap;
		Position.Deconstruct(out int i, out int j);
		RepetitionData reps = Repetitions;
		int minX = i;
		int minY = j;
		int maxX = i;
		int maxY = j;
		List<(char, RoomSocket, Point)> expectedSockets = [];
		foreach (KeyValuePair<char, RoomSocket> soc in Room.SocketKey) expectedSockets.Add((soc.Key, soc.Value, Room.GetOrigin(soc.Key)));
		HashSet<char> connectedSockets = [];
		Structure.ignoreEmpty.Clear();
		ResetRange();
		using (SkipFraming.doSkip.ScopedOverride(true)) {
			do {
				connectedSockets.Clear();
				for (int k = 0; k < expectedSockets.Count; k++) {
					(char key, RoomSocket socket, Point origin) = expectedSockets[k];
					if (!socketTracker.Contains(socket, i + origin.X, j + origin.Y)) connectedSockets.Add(key);
				}
				for (int y = 0; y < map.Length; y++) {
					for (int x = 0; x < map[y].Length; x++) {
						TileDescriptor descriptor = Room.Key[map[y][x]];
						descriptor.DoAction(this, connectedSockets, i + x, j + y);
						if (!descriptor.Ignore) AddChangeToRange(i + x, j + y);
					}
				}
				Min(ref minX, i);
				Min(ref minY, j);
				Max(ref maxX, i + Room.Width);
				Max(ref maxY, j + Room.Height);
				Structure.ignoreEmpty.Clear();
			} while (reps.Repeat(ref i, ref j, Room.Width, Room.Height));
		}
		WorldGen.RangeFrame(minX, minY, maxX, maxY);
		Room.PostGenerate(new(this, new(minX, minY, maxX - minX, maxY - minY)));
		//if (!WorldGen.generatingWorld) WorldGen.RangeFrame(minX, minY, maxX, maxY);
	}
	public bool CheckPosition(int[] tileCounts) {
		string[] map = Room.SplitMap;
		Position.Deconstruct(out int i, out int j);
		RepetitionData reps = Repetitions;
		Rectangle tileRect = new(0, 0, 1, 1);
		do {
			for (int y = 0; y < map.Length; y++) {
				for (int x = 0; x < map[y].Length; x++) {
					int posIndex = i + x + (j + y) * Main.maxTilesX;
					Tile existing = Main.tile[i + x, j + y];
					if (existing.HasTile && !TileID.Sets.CanBeClearedDuringGeneration[existing.TileType]) tileCounts[posIndex]++;
					else if (GenVars.structures is not null) {
						tileRect.X = i + x;
						tileRect.Y = j + y;
						if (!GenVars.structures.CanPlace(tileRect)) tileCounts[posIndex]++;
					}
					if (!Room.Key[map[y][x]].Ignore && ++tileCounts[posIndex] > 1) return false;
				}
			}
		} while (reps.Repeat(ref i, ref j, Room.Width, Room.Height));
		return true;
	}
	static readonly FastFieldInfo<StructureMap, List<Rectangle>> _protectedStructures = "_protectedStructures";
	static readonly List<Rectangle> protectedStructuresToCheck = [];
	public bool CheckPosition(Mod mod, RoomInstance[] rooms, StructureOverlapTracker overlapTracker, SocketTracker socketTracker, out RoomInstance responsibleRoom, bool addOverlap = true) {
		responsibleRoom = default;
		string[] map = Room.SplitMap;
		Position.Deconstruct(out int i, out int j);
		RepetitionData reps = Repetitions;
		Rectangle tileRect = new(0, 0, 1, 1);
		Rectangle structureRect = new(0, 0, Room.Width, Room.Height);
		ResetRange();
		do {
			if (i <= 10 || j <= 10) return false;
			if (i + Room.Width >= Main.maxTilesX - 10 || j + Room.Height >= Main.maxTilesY - 10) return false;
			for (int k = 0; k < rooms.Length; k++) {
				if (rooms[k].Room == Room) {
					responsibleRoom = rooms[k];
					if (rooms[k].Position == new Point(i, j)) return false;
					if (rooms[k].Position == Position - (new Point(i, j) - Position)) return false;
				}
			}
			responsibleRoom = null;
			protectedStructuresToCheck.Clear();
			if (GenVars.structures is not null) {
				structureRect.X = i;
				structureRect.Y = j;
				Span<Rectangle> _protectedStructures = CollectionsMarshal.AsSpan(RoomInstance._protectedStructures.GetValue(GenVars.structures));
				for (int k = 0; k < _protectedStructures.Length; k++) {
					if (structureRect.Intersects(_protectedStructures[k])) protectedStructuresToCheck.Add(_protectedStructures[k]);
				}
			}
			for (int y = 0; y < map.Length; y++) {
				for (int x = 0; x < map[y].Length; x++) {
					char currentTile = map[y][x];
					TileDescriptor descriptor = Room.Key[currentTile];
					if (Room.SocketKey.TryGetValue(currentTile, out RoomSocket socket)) {
						if (!socketTracker.TryAdd(socket, this, i + x, j + y, socket.Optional)) return false;
					} else if (!descriptor.Ignore && socketTracker.IsImportant(i + x, j + y)) return false;
					if (descriptor.Ignore) continue;
					AddChangeToRange(i + x, j + y);
					Tile existing = Main.tile[i + x, j + y];
					if (existing.HasTile && (!TileID.Sets.CanBeClearedDuringGeneration[existing.TileType] || !TileID.Sets.GeneralPlacementTiles[existing.TileType])) return false;
					for (int k = 0; k < protectedStructuresToCheck.Count; k++) {
						if (protectedStructuresToCheck[k].Contains(i + x, j + y)) return false;
					}
					if (!overlapTracker.TryAdd(mod, rooms, i + x, j + y, this, out responsibleRoom, addOverlap)) return false;
				}
			}
		} while (reps.Repeat(ref i, ref j, Room.Width, Room.Height));
		return true;
	}
	public NullableChar GetTile(int x, int y) {
		string[] map = Room.SplitMap;
		Position.Deconstruct(out int i, out int j);
		RepetitionData reps = Repetitions;
		do {
			if (x >= i && y >= j && x < i + Room.Width && y < j + Room.Height) {
				char currentTile = map[y - j][x - i];
				if (Room.Key[currentTile].Ignore) return '\0';
				return currentTile;
			}
		} while (reps.Repeat(ref i, ref j, Room.Width, Room.Height));
		return '\0';
	}
	public bool Equals(RoomInstance other) =>
		Room == other.Room &&
		Position == other.Position &&
		Repetitions == other.Repetitions;
	public override int GetHashCode() => HashCode.Combine(Room, Position, Repetitions);
}
public record struct RepetitionData(Direction Direction, int Count) {
	public bool Repeat(ref int i, ref int j, int width, int height) {
		if (--Count < 0) return false;
		switch (Direction) {
			case Direction.Right:
			i += width;
			break;
			case Direction.Left:
			i -= width;
			break;
			case Direction.Up:
			j -= height;
			break;
			case Direction.Down:
			j += height;
			break;

			default:
			return false;
		}
		return true;
	}
}
public class SocketTracker {
	List<(int i, int j)> requiredSockets = [];
	public List<TrackedSocket> sockets = [];
	public int RequiredCount => requiredSockets.Count;
	public bool TryAdd(RoomSocket socket, RoomInstance fromRoom, int i, int j, bool optional) {
		int x = i;
		int y = j;
		socket.Direction.Nudge(ref x, ref y, socket.Offset);
		Span<TrackedSocket> sockets = CollectionsMarshal.AsSpan(this.sockets);
		for (int k = 0; k < sockets.Length; k++) {
			(RoomSocket socket2, _, int i2, int j2) = sockets[k];
			if (i2 == x && j2 == y) {
				if (socket.Direction.IsInverse(socket2.Direction)) {
					requiredSockets.Remove((i2, j2));
					this.sockets.RemoveAt(k);
					return true;
				}
				return optional;
			}
		}
		if (!optional) requiredSockets.Add((i, j));
		this.sockets.Add(new(socket, fromRoom, i, j));
		return true;
	}
	public bool IsImportant(int i, int j) {
		Span<TrackedSocket> sockets = CollectionsMarshal.AsSpan(this.sockets);
		for (int k = 0; k < sockets.Length; k++) {
			if (sockets[k].NudgeOverlaps(i, j)) return true;
		}
		return false;
	}
	public SocketTracker Clone() => new() {
		sockets = sockets.ToList(),
		requiredSockets = requiredSockets.ToList()
	};
	public readonly record struct TrackedSocket(RoomSocket Socket, RoomInstance FromRoom, int I, int J) {
		readonly Dictionary<RoomInstance, FailureData> failedRooms = [];
		public readonly void AddFailedRoom(in RoomInstance room, in RoomInstance responsibleRoom) {
			ref FailureData value = ref CollectionsMarshal.GetValueRefOrAddDefault(failedRooms, room, out _);
			value.Rooms ??= [];
			if (responsibleRoom is null) value.Other = true;
			else value.Rooms.Add(responsibleRoom);
		}
		public readonly bool IsRoomFailed(StructureInstance structure, in RoomInstance room) {
			ref FailureData value = ref CollectionsMarshal.GetValueRefOrNullRef(failedRooms, room);
			if (Unsafe.IsNullRef(ref value)) return false;
			if (value.Other) return true;
			for (int i = 0; i < structure.rooms.Length; i++) {
				if (value.Rooms.Contains(structure.rooms[i])) return true;
			}
			return false;
		}
		public readonly bool IsRoomFailed(StructureInstance structure, in RoomInstance room, out RoomInstance responsibleRoom) {
			responsibleRoom = default;
			ref FailureData value = ref CollectionsMarshal.GetValueRefOrNullRef(failedRooms, room);
			if (Unsafe.IsNullRef(ref value)) return false;
			if (value.Other) return true;
			for (int i = 0; i < structure.rooms.Length; i++) {
				if (value.Rooms.Contains(structure.rooms[i])) {
					responsibleRoom = structure.rooms[i];
					return true;
				}
			}
			return false;
		}
		public readonly bool Matches(RoomSocket socket, int i, int j) => socket == Socket && i == I && j == J;
		public readonly bool NudgeOverlaps(int i, int j) {
			int I = this.I;
			int J = this.J;
			Socket.Direction.Nudge(ref I, ref J, Socket.Offset);
			return i == I && j == J;
		}
		record struct FailureData(HashSet<RoomInstance> Rooms, bool Other);
	}
	public bool Contains(RoomSocket socket, int i, int j) {
		for (int k = 0; k < sockets.Count; k++) {
			if (sockets[k].Matches(socket, i, j)) return true;
		}
		return false;
	}
}
public class StructureOverlapTracker {
	readonly List<int>[,] values = new List<int>[Main.maxTilesX, Main.maxTilesY];
	public void Clear() {
		Array.Clear(values);
	}
	public bool TryAdd(Mod mod, RoomInstance[] rooms, int i, int j, RoomInstance newRoom, out RoomInstance responsibleRoom, bool addOverlap = true) {
		responsibleRoom = null;
		if (!newRoom.GetTile(i, j).IsChar(out char newTile)) return true;
		int depth = rooms.Length;
		if (values[i, j] is null) {
			if (addOverlap) values[i, j] = [depth];
			return true;
		}
		List<int> depths = values[i, j];
		if (depths.Count > 0) {
			TileDescriptor newDescriptor = newRoom.Room.Key[newTile];
			//List<char> chars = [];
			for (int k = 0; k < depths.Count; k++) {
				if (depths[k] >= rooms.Length) {
					// Only prune when actually placing a room: CanAdd checks share this tracker, and can run against a shorter room list than the one being built
					if (addOverlap) depths.RemoveRange(k, depths.Count - k);
					break;
				}
				RoomInstance otherRoom = rooms[depths[k]];
				if (otherRoom.GetTile(i, j).IsChar(out char c)) {
					TileDescriptor other = otherRoom.Room.Key[c];
					if (!newDescriptor.CanOverlap(mod, other)) {
						responsibleRoom = otherRoom;
						return false;
					}
				}
			}
		}
		if (addOverlap) depths.Add(depth);
		return true;
	}
	public void RemoveAtOrOver(int depth) {
		Span<List<int>> values = this.values.AsSpan();
		for (int i = 0; i < values.Length; i++) {
			List<int> list = values[i];
			if (list is null) continue;
			for (int j = list.Count - 1; j >= 0; j--) {
				if (list[j] >= depth) {
					list.RemoveRange(j, list.Count - j);
					break;
				}
			}
		}
	}
}
public class SkipFraming : GlobalTile {
	public static bool doSkip;
	public override bool TileFrame(int i, int j, int type, ref bool resetFrame, ref bool noBreak) => !doSkip;
	class SkipWallFraming : GlobalWall {
		public override bool WallFrame(int i, int j, int type, bool randomizeFrame, ref int style, ref int frameNumber) => !doSkip;
	}
}
public readonly struct NullableChar(char value) {
	readonly char value = value;
	public bool IsChar(out char value) {
		value = this.value;
		return this.value != '\0';
	}
	public static implicit operator NullableChar(char value) => new(value);
	public static implicit operator char(NullableChar value) => value.value;
}
