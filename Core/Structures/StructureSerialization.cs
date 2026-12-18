using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json;
using Origins.Core.Exceptions;
using System;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Core;
using Terraria.UI;
using static Origins.Core.Structures.ARoom;
using static Origins.Core.Structures.DeserializedStructure;

namespace Origins.Core.Structures; 
public abstract class SerializableTileDescriptor : SerializableDescriptor<SerializableTileDescriptor, TileDescriptor> {
	static Accumulator<Tile, string> TileSerializer = null;
	static Accumulator<Tile, string> Serializer = null;
	protected internal static Mod CurrentlySerializingMod { get; internal set; }
	protected static void AddBaseSerializer(Func<Tile, string> serializer) {
		TileSerializer += (Tile tile, ref string data) => {
			string newDesc = serializer(tile);
			if (string.IsNullOrWhiteSpace(newDesc)) return;
			if (data is null) {
				data = newDesc;
			} else {
				data += "+" + newDesc;
			}
		};
	}
	protected static void AddSerializer(Func<Tile, string> serializer) {
		Serializer += (Tile tile, ref string data) => {
			string newDesc = serializer(tile);
			if (string.IsNullOrWhiteSpace(newDesc)) return;
			if (data is null) {
				data = newDesc;
			} else {
				data += "+" + newDesc;
			}
		};
	}
	public virtual void Draw(SpriteBatch spriteBatch, Rectangle destination, Color color, bool[,] map, int x, int y, string name) {
		spriteBatch.Draw(
			TextureAssets.MagicPixel.Value,
			destination,
			color
		);
	}
	public virtual bool CanOverlap(string[] parameters, SerializableTileDescriptor otherSource, string[] otherParameters) => otherSource != this || otherParameters.SequenceEqual(parameters);
	public static new TileDescriptor Create(Mod mod, string data) {
		string[] descriptors = data.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		TileDescriptor descriptor = null;
		for (int i = 0; i < descriptors.Length; i++) descriptor += CreateSingle(mod, descriptors[i]);
		return descriptor;
	}
	public static string Serialize(Tile tile) => Serializer.Accumulate(tile, TileSerializer.Accumulate(tile)) ?? "Void";
	protected TileDescriptorPart[] Initial(string[] parameters) => [new(this, parameters)];
}
public record class PostGenerateDescriptor(Action<PostGenerateParameters> Function, string[] Parts) : ISummable<PostGenerateDescriptor> {
	public void Invoke(PostGenerateParameters parameters) => Function(parameters);
	static string[] CombineParts(PostGenerateDescriptor a, PostGenerateDescriptor b) {
		if (b.Parts is null || b.Parts.Length == 0) return a.Parts;
		if (a.Parts is null || a.Parts.Length == 0) return b.Parts;
		string[] parts = new string[a.Parts.Length + b.Parts.Length];
		a.Parts.CopyTo(parts, 0);
		b.Parts.CopyTo(parts, a.Parts.Length);
		return parts;
	}
	public override string ToString() => string.Join('+', Parts ?? []);
	public static PostGenerateDescriptor operator +(PostGenerateDescriptor a, PostGenerateDescriptor b) => (a is null || b is null) ? (a ?? b) : new(a.Function + b.Function, CombineParts(a, b));
	public static PostGenerateDescriptor Create(Mod mod, string data) => Kind.Create(mod, data);
	public abstract class Kind : SerializableDescriptor<Kind, PostGenerateDescriptor> {
		protected sealed override PostGenerateDescriptor Create(string[] parameters, string originalText) => new(PostGenerate, [originalText]);
		public abstract void PostGenerate(PostGenerateParameters parameters);
	}
}
public record class BreakDescriptor(Accumulator<StructureInstance, bool> Accumulator, string[] Parts) : ISummable<BreakDescriptor>, IAccumulator<StructureInstance, bool> {
	static string[] CombineParts(BreakDescriptor a, BreakDescriptor b) {
		if (b.Parts is null || b.Parts.Length == 0) return a.Parts;
		if (a.Parts is null || a.Parts.Length == 0) return b.Parts;
		string[] parts = new string[a.Parts.Length + b.Parts.Length];
		a.Parts.CopyTo(parts, 0);
		b.Parts.CopyTo(parts, a.Parts.Length);
		return parts;
	}
	public override string ToString() => string.Join('+', Parts ?? []);
	public static BreakDescriptor operator +(BreakDescriptor a, BreakDescriptor b) => (a is null || b is null) ? (a ?? b) : new(a.Accumulator + b.Accumulator, CombineParts(a, b));
	public static BreakDescriptor Create(Mod mod, string data) => Kind.Create(mod, data);
	public abstract class Kind : SerializableDescriptor<Kind, BreakDescriptor> {
		protected sealed override BreakDescriptor Create(string[] parameters, string originalText) => new(Create(parameters), [originalText]);
		protected abstract Accumulator<StructureInstance, bool> Create(string[] parameters);
		protected virtual IEnumerable<DescriptorParameter.Instance> Parameters => [];
		protected static DescriptorParameter.Instance Param<T>(string name) where T : DescriptorParameter => new(name, ModContent.GetInstance<T>());
	}
}
public record class CheckDescriptor(Accumulator<StructureInstance, bool> Accumulator, string[] Parts) : ISummable<CheckDescriptor>, IAccumulator<StructureInstance, bool> {
	static string[] CombineParts(CheckDescriptor a, CheckDescriptor b) {
		if (b.Parts is null || b.Parts.Length == 0) return a.Parts;
		if (a.Parts is null || a.Parts.Length == 0) return b.Parts;
		string[] parts = new string[a.Parts.Length + b.Parts.Length];
		a.Parts.CopyTo(parts, 0);
		b.Parts.CopyTo(parts, a.Parts.Length);
		return parts;
	}
	public override string ToString() => string.Join('+', Parts ?? []);
	public static CheckDescriptor operator +(CheckDescriptor a, CheckDescriptor b) => (a is null || b is null) ? (a ?? b) : new(a.Accumulator + b.Accumulator, CombineParts(a, b));
	public static CheckDescriptor Create(Mod mod, string data) => Kind.Create(mod, data);
	public abstract class Kind : SerializableDescriptor<Kind, CheckDescriptor> {
		protected sealed override CheckDescriptor Create(string[] parameters, string originalText) => new(Create(parameters), [originalText]);
		protected abstract Accumulator<StructureInstance, bool> Create(string[] parameters);
		protected virtual IEnumerable<DescriptorParameter.Instance> Parameters => [];
		protected static DescriptorParameter.Instance Param<T>(string name) where T : DescriptorParameter => new(name, ModContent.GetInstance<T>());
	}
}
public record class WeightDescriptor(Accumulator<WeightParameters, float> Accumulator, string[] Parts) : ISummable<WeightDescriptor>, IAccumulator<WeightParameters, float> {
	static string[] CombineParts(WeightDescriptor a, WeightDescriptor b) {
		if (b.Parts is null || b.Parts.Length == 0) return a.Parts;
		if (a.Parts is null || a.Parts.Length == 0) return b.Parts;
		string[] parts = new string[a.Parts.Length + b.Parts.Length];
		a.Parts.CopyTo(parts, 0);
		b.Parts.CopyTo(parts, a.Parts.Length);
		return parts;
	}
	public override string ToString() => string.Join('*', Parts ?? []);
	public static WeightDescriptor operator +(WeightDescriptor a, WeightDescriptor b) => (a is null || b is null) ? (a ?? b) : new(a.Accumulator + b.Accumulator, CombineParts(a, b));
	public static WeightDescriptor Create(Mod mod, string data, Structure structure = null, ARoom room = null) => Kind.Create(mod, data, structure as DeserializedStructure, room);
	public abstract class Kind : SerializableDescriptor<Kind, WeightDescriptor> {
		protected sealed override WeightDescriptor Create(string[] parameters, string originalText) => new(Create(parameters), [originalText]);
		protected abstract Accumulator<WeightParameters, float> Create(string[] parameters);
		public virtual IEnumerable<DescriptorParameter.Instance> Parameters => [];
		//public static new WeightDescriptor Create(Mod mod, string data) => Create(mod, data, null, null);
		public static WeightDescriptor Create(Mod mod, string data, DeserializedStructure structure = null, ARoom room = null) {
			if (string.IsNullOrWhiteSpace(data)) return null;
			string[] descriptors = data.Split('*', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
			WeightDescriptor descriptor = null;
			for (int i = 0; i < descriptors.Length; i++) {
				if (descriptors[i].StartsWith('$')) {
					descriptor += WeightModifier.GetNamedModifier(structure, descriptors[i][1..]).GetWeight(structure, room);
					continue;
				}
				if (float.TryParse(descriptors[i], out float constant)) {
					descriptor += new WeightDescriptor((WeightParameters _, ref float output) => output *= constant, [descriptors[i]]);
				} else {
					descriptor += CreateSingle(mod, descriptors[i]);
				}
			}
			return descriptor;
		}
		protected static DescriptorParameter.Instance Param<T>(string name) where T : DescriptorParameter => new(name, ModContent.GetInstance<T>());
	}
}
public abstract class RoomFilterDescriptor() : ISummable<RoomFilterDescriptor> {
	public abstract bool Matches(ARoom room, Structure structure);
	public abstract string Serialize(RoomFilterDescriptor parentDescriptor = null);
	[Obsolete("Not implemented or used", true)]
	public static RoomFilterDescriptor operator +(RoomFilterDescriptor a, RoomFilterDescriptor b) => throw new NotImplementedException();
	public static RoomFilterDescriptor Create(Mod mod, string data) => Kind.Create(mod, data);
	public abstract class Kind : SerializableDescriptor<Kind, RoomFilterDescriptor> {
		public virtual IEnumerable<DescriptorParameter.Instance> Parameters => [];
		public static new RoomFilterDescriptor Create(Mod mod, string data) {
			if (string.IsNullOrWhiteSpace(data)) return null;
			int i = 0;
			return Create(mod, data, ref i);
		}
		static RoomFilterDescriptor Create(Mod mod, ReadOnlySpan<char> data, ref int index, bool actuallyCreate = true) {
			if (index > data.Length) return null;
			int startIndex = index;
			switch (data[index]) {
				case '{':
				index++;
				Create(mod, data, ref index, false);
				startIndex++;
				break;
			}
			int i = 0;
			while (index < data.Length) {
				switch (data[index]) {
					case '&':
					if (!actuallyCreate) {
						index++;
						return Create(mod, data, ref index, false);
					}
					return new And(Create(mod, data[startIndex..(index++)], ref i), Create(mod, data, ref index));
					case '|':
					if (!actuallyCreate) {
						index++;
						return Create(mod, data, ref index, false);
					}
					return new Or(Create(mod, data[startIndex..(index++)], ref i), Create(mod, data, ref index));
					case '}':
					if (!actuallyCreate) {
						index++;
						return null;
					}
					return Create(mod, data[(startIndex)..(index++)], ref i);
				}
				index++;
			}
			if (!actuallyCreate) {
				index++;
				return null;
			}
			if (data[index - 1] == '}') index--;
			return CreateSingle(mod, data[startIndex..(index++)]);
		}
		protected static new RoomFilterDescriptor CreateSingle(Mod mod, string data) => CreateSingle(mod, (ReadOnlySpan<char>)data);
		protected static RoomFilterDescriptor CreateSingle(Mod mod, ReadOnlySpan<char> data) {
			if (data.Length > 0) {
				switch (data[0]) {
					case '!':
					return new Not(CreateSingle(mod, data[1..]));
					case '#':
					return new TagFilter(new(data[1..]));
				}
			}
			string stringData = new(data);
			if (!TryGet(mod, stringData, out Kind source, out string[] parameters)) throw new ArgumentException($"{stringData} is not a properly formatted room filter descriptor", nameof(data));
			return source.Create(parameters, stringData);
		}
		protected static DescriptorParameter.Instance Param<T>(string name) where T : DescriptorParameter => new(name, ModContent.GetInstance<T>());
	}
	public class And(RoomFilterDescriptor a, RoomFilterDescriptor b) : RoomFilterDescriptor {
		public override bool Matches(ARoom room, Structure structure) => a.Matches(room, structure) && b.Matches(room, structure);
		public override string Serialize(RoomFilterDescriptor parentDescriptor = null) {
			if (parentDescriptor is And or null) return $"{a.Serialize(this)}&{b.Serialize(this)}";
			return $"({a.Serialize(this)}&{b.Serialize(this)})";
		}
	}
	public class Or(RoomFilterDescriptor a, RoomFilterDescriptor b) : RoomFilterDescriptor {
		public override bool Matches(ARoom room, Structure structure) => a.Matches(room, structure) || b.Matches(room, structure);
		public override string Serialize(RoomFilterDescriptor parentDescriptor = null) {
			if (parentDescriptor is And or null) return $"{a.Serialize(this)}|{b.Serialize(this)}";
			return $"({a.Serialize(this)}|{b.Serialize(this)})";
		}
	}
	public class Not(RoomFilterDescriptor inner) : RoomFilterDescriptor {
		public override bool Matches(ARoom room, Structure structure) => !inner.Matches(room, structure);
		public override string Serialize(RoomFilterDescriptor parentDescriptor = null) => '!' + inner.Serialize(this);
	}
	public class TagFilter(string tag) : RoomFilterDescriptor {
		public override bool Matches(ARoom room, Structure structure) => room.Tags.Contains(tag);
		public override string Serialize(RoomFilterDescriptor parentDescriptor = null) => '#' + tag;
	}
	protected static string Export<TKind>(params object[] parameters) where TKind : Kind => $"{typeof(TKind).Name}({string.Join(',', parameters)})";
}
public abstract class DescriptorParameter : ILoadable {
	public abstract ParameterElement CreateElement(Structure structure, string value);
	void ILoadable.Load(Mod mod) {}
	public virtual bool IsLoadingEnabled(Mod mod) => true;
	void ILoadable.Unload() {}
	public abstract class ParameterElement {
		public abstract string GetParameterValue();
		public abstract void Draw(SpriteBatch spriteBatch, Rectangle dimensions);
	}
	public readonly struct Instance(string name, DescriptorParameter parameter) {
		public string Name { get; } = name;
		public DescriptorParameter Parameter { get; } = parameter;
	}
}
public abstract class SerializableDescriptor<TSelf, T> : ModType where TSelf : SerializableDescriptor<TSelf, T> where T : IAdditionOperators<T, T, T> {
	public string SerializedName => Mod is Origins ? Name : FullName;
	protected sealed override void Register() {
		ModTypeLookup<TSelf>.Register((TSelf)this);
	}
	protected abstract T Create(string[] parameters, string originalText);
	public static bool TryParse(Mod mod, string data, out string modName, out string name, out string[] parameters) {
		modName = mod?.Name ?? "Origins";
		int nameStart = 0;
		int nameEnd = data.Length;
		for (int i = 0; i < data.Length; i++) {
			switch (data[i]) {
				case '/':
				modName = data[..i];
				nameStart = i + 1;
				break;
				case '(':
				parameters = data[(i + 1)..^1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
				nameEnd = i;
				goto foundAll;
			}
		}
		parameters = [];
		foundAll:
		name = data[nameStart..nameEnd];
		return true;
	}
	public static TSelf Get(string modName, string name) {
		if (!ModContent.TryFind($"{modName}/{name}", out TSelf source)) source = ModContent.Find<TSelf>($"Origins/{name}");
		return source;
	}
	public static bool TryGet(Mod mod, string data, out TSelf source, out string[] parameters) {
		if (!TryParse(mod, data, out string modName, out string name, out parameters)) {
			source = default;
			return false;
		}
		source = Get(modName, name);
		return true;
	}
	public virtual IEnumerable<(string name, Color color)> GetDisplayLayers(string[] parameters) => [];
	public static T Create(Mod mod, string data) {
		if (string.IsNullOrWhiteSpace(data)) return default;
		string[] descriptors = data.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		T descriptor = default;
		for (int i = 0; i < descriptors.Length; i++) descriptor += CreateSingle(mod, descriptors[i]);
		return descriptor;
	}
	protected static T CreateSingle(Mod mod, string data) {
		if (!TryGet(mod, data, out TSelf source, out string[] parameters)) throw new ArgumentException($"{data} is not a properly formatted {typeof(T).Name}, format is roughly \"[mod name]descriptor name[(parameters)]\", where square brackets denote an optional segment", nameof(data));
		return source.Create(parameters, data);
	}
}
[Autoload(false)]
public class DeserializedRoom : ARoom {
	public readonly PostGenerateDescriptor postGenerate;
	public readonly WeightDescriptor weight;
	readonly Accumulator<WeightParameters, float> structureWeightModifiers;
	public DeserializedRoom(Mod mod, RoomDescriptor descriptor, DeserializedStructure structure) {
		Identifier = descriptor.Identifier;
		Map = string.Join('\n', descriptor.Map);
		Key = descriptor.Key.Select<KeyValuePair<char, string>, KeyValuePair<char, TileDescriptor>>(v => new(v.Key, TileDescriptor.Deserialize(mod, v.Value))).ToFrozenDictionary(new CharEqualityComparer());
		SocketKey = descriptor.SocketKey?.ToFrozenDictionary(new CharEqualityComparer()) ?? FrozenDictionary<char, RoomSocket>.Empty;
		foreach ((char k, RoomSocket s) in SocketKey) {
			if (!Map.Contains(k)) mod.Logger.Warn($"Missing socket {k} ({s})");
		}
		LoaderUtils.ForEachAndAggregateExceptions(Map, k => {
			switch (char.GetUnicodeCategory(k)) {
				case System.Globalization.UnicodeCategory.LineSeparator:
				case System.Globalization.UnicodeCategory.ParagraphSeparator:
				case System.Globalization.UnicodeCategory.Control:
				return;
			}
			if (!Key.ContainsKey(k)) throw new KeyNotFoundException($"Key does not contain a definition for {k}");
		});
		RepetitionRange = descriptor.RepetitionRange;
		StartPos = descriptor.StartPos;
		postGenerate = PostGenerateDescriptor.Create(mod, descriptor.PostGenerate);
		Tags = (descriptor.Tags ?? []).ToHashSet();
		weight = WeightDescriptor.Create(mod, descriptor.Weight, structure, this);
		structureWeightModifiers = structure?.ModifyWeight(this);
	}
	public override RoomDescriptor Serialize(StructorDescriptor forStructure) => new() {
		Map = SplitMap,
		Key = new Dictionary<char, string>(Key.Where(kvp => Map.Contains(kvp.Key)).TrySelect((KeyValuePair<char, TileDescriptor> element, out KeyValuePair<char, string> pattern) => {
			pattern = new(element.Key, element.Value.ToString());
			if (forStructure?.TileDescriptors is null) return true;
			return !forStructure.TileDescriptors.TryGetValue(element.Key, out string global) || global != pattern.Value;
		})).IfNotEmpty(),
		SocketKey = SocketKey.ToDictionary(),
		RepetitionRange = RepetitionRange,
		StartPos = StartPos,
		PostGenerate = ExportPostGenerate(),
		Weight = ExportWeight(),
		Tags = (Tags ?? []).ToArray(),
	};
	public override void PostGenerate(PostGenerateParameters parameters) => postGenerate?.Invoke(parameters);
	public override float GetWeight(WeightParameters parameters) => structureWeightModifiers.Accumulate(parameters, weight.Accumulate(parameters, 1));
	public override string ExportPostGenerate() => postGenerate?.ToString();
	public override string ExportWeight() => weight?.ToString();
	public override string ToString() => Identifier;
	internal class CharEqualityComparer : EqualityComparer<char> {
		public override bool Equals(char x, char y) => x == y;
		public override int GetHashCode([DisallowNull] char obj) => obj.GetHashCode();
		public override bool Equals(object obj) => obj is CharEqualityComparer;
		public override int GetHashCode() => GetType().Name.GetHashCode();
	}
}
[Autoload(false)]
public class DeserializedStructure(Mod mod, string fileName, string data) : Structure(mod) {
	[ThreadStatic]
	static Mod currentlyLoadingMod;
	public static Mod CurrentlyLoadingMod => currentlyLoadingMod;
	public override string Name => fileName;
	public IReadOnlyDictionary<char, string> globalTileDescriptors;
	public override string DefaultLootPool => defaultLootPool;
	string defaultLootPool;
	public static JsonSerializerSettings SerializerSettings { get; } = new() {
		Formatting = Formatting.Indented,
		DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate,
		ObjectCreationHandling = ObjectCreationHandling.Replace,
		NullValueHandling = NullValueHandling.Ignore
	};
	BreakDescriptor breakCondition;
	CheckDescriptor isValidLayout;
	WeightModifier[] weightModifiers;
	bool allowMisalignedSockets;
	protected internal readonly Dictionary<string, WeightModifier> namedWeightModifiers = [];
	public override bool AllowMisalignedSockets => allowMisalignedSockets;
	public override void Load() {
		using ScopedOverride<Mod> cLM = new(ref currentlyLoadingMod, Mod);
		StructorDescriptor descriptor = new();
		if (!string.IsNullOrWhiteSpace(data)) JsonConvert.PopulateObject(data, descriptor, DeserializedStructure.SerializerSettings);
		if (descriptor.BreakCondition is not null) breakCondition = BreakDescriptor.Create(Mod, descriptor.BreakCondition);
		if (descriptor.ValidLayoutCheck is not null) isValidLayout = CheckDescriptor.Create(Mod, descriptor.ValidLayoutCheck);
		if (!string.IsNullOrWhiteSpace(descriptor.DefaultLootPool)) defaultLootPool = descriptor.DefaultLootPool;
		if (descriptor.WeightModifiers is not null) {
			weightModifiers = descriptor.WeightModifiers.Select(d => WeightModifier.Import(Mod, d)).ToArray();
			for (int j = 0; j < weightModifiers.Length; j++) {
				if (weightModifiers[j].Identifier is not null) namedWeightModifiers.Add(weightModifiers[j].Identifier, weightModifiers[j]);
			}
		}
		allowMisalignedSockets = descriptor.AllowMisalignedSockets;

		descriptor.TileDescriptors ??= [];
		globalTileDescriptors = descriptor.TileDescriptors;
		descriptor.Rooms ??= [];
		RoomDescriptor[] rooms = new RoomDescriptor[descriptor.Rooms.Count];
		int i = 0;
		foreach ((string identifier, RoomDescriptor room) in descriptor.Rooms) {
			room.Identifier = identifier;
			if (room.Key is null) {
				room.Key = new(descriptor.TileDescriptors);
			} else {
				foreach ((char signifier, string tile) in descriptor.TileDescriptors) room.Key.TryAdd(signifier, tile);
			}
			rooms[i++] = room;
		}
		for (i = 0; i < rooms.Length; i++) {
			AddRoom(new DeserializedRoom(Mod, rooms[i], this));
		}
		breakCondition ??= BreakDescriptor.Create(Mod, $"{nameof(MaxRoomCount)}({1000})");
	}
	public string Export() {
		StructorDescriptor descriptor = new() {
			Rooms = [],
			BreakCondition = breakCondition?.ToString(),
			ValidLayoutCheck = isValidLayout?.ToString(),
			DefaultLootPool = DefaultLootPool,
			WeightModifiers = weightModifiers?.Select(m => m.Export()).ToArray()
		};
		{
			CompressorMap<char, string> sharedKeys = new();
			HashSet<char> uncompressable = new(Rooms.SelectMany(r => r.SocketKey).Select(s => s.Key));
			for (int i = 0; i < Rooms.Count; i++) {
				foreach (KeyValuePair<char, TileDescriptor> item in Rooms[i].Key) {
					if (uncompressable.Contains(item.Key)) continue;
					if (!Rooms[i].Map.Contains(item.Key)) continue;
					sharedKeys.Add(item.Key, item.Value.ToString());
				}
			}
			descriptor.TileDescriptors = sharedKeys.Export();
		}
		{
			for (int i = 0; i < Rooms.Count; i++) {
				ARoom room = Rooms[i];
				descriptor.Rooms.Add(room.Identifier, room.Serialize(descriptor));
			}
		}
		return RoomExtensions.SerializeObject(descriptor);
	}
	public Accumulator<WeightParameters, float> ModifyWeight(ARoom room) {
		if (weightModifiers is null) return null;
		Accumulator<WeightParameters, float> weight = null;
		for (int i = 0; i < weightModifiers.Length; i++) weightModifiers[i].Apply(this, room, ref weight);
		return weight;
	}
	public static Task<DeserializedStructure> AsyncLoad(string fileName) => Task.Run(() => Load(fileName));
	public static DeserializedStructure Load(string fileName) {
		if (!fileName.EndsWith(".json")) fileName += ".json";
		string sourcePath = Path.Combine([Program.SavePathShared, "ModSources", fileName.Replace('/', Path.DirectorySeparatorChar)]);
		return new DeserializedStructure(
			ModLoader.GetMod(fileName.Split('/')[0]),
			Path.GetFileNameWithoutExtension(fileName),
			File.Exists(sourcePath) ? File.ReadAllText(sourcePath) : Encoding.UTF8.GetString(ModContent.GetFileBytes(fileName))
		);
	}
	public override bool Break(StructureInstance instance) => breakCondition.Accumulate(instance);
	public override bool IsValidLayout(StructureInstance instance) => isValidLayout.Accumulate(instance, true);
	public class StructorDescriptor {
		public Dictionary<string, RoomDescriptor> Rooms;
		public Dictionary<char, string> TileDescriptors;
		public string BreakCondition;
		public string ValidLayoutCheck;
		public string DefaultLootPool;
		public bool AllowMisalignedSockets;
		public WeightModifierDescriptor[] WeightModifiers;
	}
	public class RoomDescriptor {
		public string Identifier;
		public string Special;
		public string[] Map;
		public Dictionary<char, string> Key;
		public Dictionary<char, RoomSocket> SocketKey;
		[JsonConverter(typeof(RangeConverter))]
		public Range RepetitionRange = default;
		[DefaultValue(char.MinValue)]
		public char StartPos = char.MinValue;
		public string PostGenerate;
		public string Weight;
		public string[] Tags;
		public class RangeConverter : JsonConverter {
			public override bool CanConvert(Type objectType) {
				ArgumentNullException.ThrowIfNull(objectType, nameof(objectType));
				return objectType == typeof(Range);
			}
			public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer) {
				if (reader.TokenType != JsonToken.String) throw new FormatException();
				string[] parts = reader.Value.ToString().Split("..", StringSplitOptions.TrimEntries); // keep empty values
				if (parts.Length != 2) throw new FormatException();
				_ = int.TryParse(parts[0], out int start);
				_ = int.TryParse(parts[1], out int end);
				return new Range(start, end);
			}

			public override void WriteJson(JsonWriter writer, object _value, JsonSerializer serializer) {
				if (_value is not Range value) throw new NotSupportedException($"{nameof(RangeConverter)} cannot write {_value.GetType()}");
				writer.WriteValue($"{value.Start.Value}..{value.End.Value}");
			}
		}
	}
	public class WeightModifierDescriptor {
		public string Identifier;
		[JsonConverter(typeof(StringsConverter))]
		public string[] Conditions;
		public string Weight;
		public class StringsConverter : JsonConverter {
			public override bool CanConvert(Type objectType) {
				ArgumentNullException.ThrowIfNull(objectType, nameof(objectType));
				return objectType == typeof(string[]);
			}
			public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer) {
				switch (reader.TokenType) {
					case JsonToken.StartArray:
					List<string> items = [];
					reader.Read();
					while (reader.TokenType == JsonToken.String) {
						items.Add(reader.Value.ToString());
						reader.Read();
					}
					return items.ToArray();

					case JsonToken.String:
					return new string[] { reader.Value.ToString() };

					default:
					throw new FormatException();
				}
			}

			public override void WriteJson(JsonWriter writer, object _value, JsonSerializer serializer) {
				if (_value is not string[] value) throw new NotSupportedException($"{nameof(StringsConverter)} cannot write {_value.GetType()}");
				if (value.Length == 1) {
					writer.WriteValue(value[0]);
				} else {
					writer.WriteStartArray();
					foreach (string item in value) writer.WriteValue(item);
					writer.WriteEndArray();
				}
			}
		}
	}
}
public class WeightModifier {
	static readonly Dictionary<string, WeightModifier> named = [];
	internal static void AddNamed(string identifier, string weight) {
		named.Add(identifier, Import(null, new() {
			Identifier = identifier,
			Weight = weight
		}));
	}
	[ThreadStatic]
	static RecursionCheckedSet<WeightModifier> recursionBlocker;
	public string Identifier { get; init; }
	RoomFilterDescriptor[] conditions;
	WeightDescriptor weight;
	NamedCompositeFormat<ARoom> formattableWeight;
	private WeightModifier() { }
	public WeightDescriptor GetWeight(Structure structure, ARoom room) {
		recursionBlocker ??= new();
		using IDisposable recursionBlock = recursionBlocker.TryAdd(this) ?? throw new OroborosException($"{(Identifier is null ? "Unnamed " : "")}Weight Modifier{(Identifier is null ? "" : $" {Identifier}")} loops infinitely for room {room}");
		WeightDescriptor weight = this.weight;
		if (formattableWeight is not null) {
			weight += WeightDescriptor.Create(structure.Mod, formattableWeight.Format(room), structure, room);
		}
		return weight with { Parts = [$"${Identifier}"] };
	}
	public void Apply(Structure structure, ARoom room, ref Accumulator<WeightParameters, float> weight) {
		if (conditions is null) return;
		for (int i = 0; i < conditions.Length; i++) {
			if (conditions[i].Matches(room, structure)) {
				weight += GetWeight(structure, room).Accumulator;
				return;
			}
		}
	}
	public static WeightModifier Import(Mod mod, WeightModifierDescriptor descriptor) {
		WeightModifier modifier = new() {
			Identifier = descriptor.Identifier,
			conditions = descriptor.Conditions?.Select(d => RoomFilterDescriptor.Create(mod, d)).ToArray()
		};
		if (descriptor.Weight.Contains('$') || descriptor.Weight.Contains('{')) {
			modifier.formattableWeight = new(descriptor.Weight);
			string test = modifier.formattableWeight.Unformatted();
		} else {
			modifier.weight = WeightDescriptor.Create(mod, descriptor.Weight);
		}
		return modifier;
	}
	public WeightModifierDescriptor Export() => new() {
		Identifier = Identifier,
		Conditions = conditions?.Select(c => c.Serialize()).ToArray(),
		Weight = formattableWeight?.Unformatted() ?? (weight?.ToString())
	};
	public static WeightModifier GetNamedModifier(DeserializedStructure structure, string name) {
		if (structure?.namedWeightModifiers.TryGetValue(name, out WeightModifier modifier) ?? false) return modifier;
		return named[name];
	}
}
public delegate void Accumulator<TIn, TOut>(TIn input, ref TOut output);
public interface IAccumulator<TIn, TOut> {
	Accumulator<TIn, TOut> Accumulator { get; }
}