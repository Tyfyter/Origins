using System.Collections.Generic;
using System.Linq;
using Terraria;
using static Origins.Core.Structures.ARoom;

namespace Origins.Core.Structures;
public class WithoutRoom : WeightDescriptor.Kind {
	public override IEnumerable<DescriptorParameter.Instance> Parameters => [
		Param<RoomParameter>("Room")
	];
	protected override Accumulator<WeightParameters, float> Create(string[] parameters) => Create(parameters.ToHashSet());
	public static Accumulator<WeightParameters, float> Create(HashSet<string> requiredRooms) => (WeightParameters instance, ref float output) => 
	output *= (!instance.Structure.rooms.Any(r => requiredRooms.Contains(r.Room.Identifier))).ToInt();
}
public class WithoutTag : WeightDescriptor.Kind {
	public override IEnumerable<DescriptorParameter.Instance> Parameters => [
		Param<TagParameter>("Tag")
	];
	protected override Accumulator<WeightParameters, float> Create(string[] parameters) => Create(parameters.ToHashSet());
	public static Accumulator<WeightParameters, float> Create(HashSet<string> requiredTags) => (WeightParameters instance, ref float output) => 
	output *= (!instance.Structure.rooms.Any(r => r.Room.Tags.Any(requiredTags.Contains))).ToInt();
}
public class IncreaseOverRoomCountThreshold : WeightDescriptor.Kind {
	public override IEnumerable<DescriptorParameter.Instance> Parameters => [
		Param<IntParameter>("Threshold"),
		Param<FloatParameter>("Multiplier"),
	];
	protected override Accumulator<WeightParameters, float> Create(string[] parameters) => Create(int.Parse(parameters[0]), float.Parse(parameters[1]));
	public static Accumulator<WeightParameters, float> Create(int threshold, float multiplier) => (WeightParameters instance, ref float output) =>
	output *= 1 + int.Max(instance.Structure.rooms.Length - threshold, 0) * multiplier;
}
public class OverRoomCount : WeightDescriptor.Kind {
	public override IEnumerable<DescriptorParameter.Instance> Parameters => [
		Param<IntParameter>("Threshold"),
		Param<FloatParameter>("Multiplier"),
	];
	protected override Accumulator<WeightParameters, float> Create(string[] parameters) => Create(int.Parse(parameters[0]), float.Parse(parameters[1]));
	public static Accumulator<WeightParameters, float> Create(int threshold, float multiplier) => (WeightParameters instance, ref float output) =>
	output *= instance.Structure.rooms.Length > threshold ? multiplier : 1;
}