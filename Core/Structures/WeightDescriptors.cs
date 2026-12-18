using System.Collections.Generic;
using System.Linq;
using Terraria;
using static Origins.Core.Structures.ARoom;

namespace Origins.Core.Structures;
public class WithoutRoom : WeightDescriptor.Kind {
	public override void Load() {
		base.Load();
		WeightModifier.AddNamed("NoDuplicates", "WithoutRoom({Identifier})");
	}
	public override IEnumerable<DescriptorParameter.Instance> Parameters => [
		Param<RoomParameter>("Room")
	];
	protected override Accumulator<WeightParameters, float> Create(string[] parameters) => Create(parameters.ToHashSet());
	public static Accumulator<WeightParameters, float> Create(HashSet<string> requiredRooms) => (WeightParameters parameters, ref float output) => 
	output *= (!parameters.Structure.rooms.Any(r => requiredRooms.Contains(r.Room.Identifier))).ToInt();
}
public class WithoutTag : WeightDescriptor.Kind {
	public override IEnumerable<DescriptorParameter.Instance> Parameters => [
		Param<TagParameter>("Tag")
	];
	protected override Accumulator<WeightParameters, float> Create(string[] parameters) => Create(parameters.ToHashSet());
	public static Accumulator<WeightParameters, float> Create(HashSet<string> requiredTags) => (WeightParameters parameters, ref float output) => 
	output *= (!parameters.Structure.rooms.Any(r => requiredTags.ContainsAny(r.Room.Tags))).ToInt();
}
public class OptionalOnly : WeightDescriptor.Kind {
	public override IEnumerable<DescriptorParameter.Instance> Parameters => [];
	protected override Accumulator<WeightParameters, float> Create(string[] parameters) => instance;
	static readonly Accumulator<WeightParameters, float> instance = (WeightParameters parameters, ref float output) => 
	output *= parameters.FromSocket.Optional.ToInt();
}
public class IncreaseOverRoomCountThreshold : WeightDescriptor.Kind {
	public override IEnumerable<DescriptorParameter.Instance> Parameters => [
		Param<IntParameter>("Threshold"),
		Param<FloatParameter>("Multiplier"),
	];
	protected override Accumulator<WeightParameters, float> Create(string[] parameters) => Create(int.Parse(parameters[0]), float.Parse(parameters[1]));
	public static Accumulator<WeightParameters, float> Create(int threshold, float multiplier) => (WeightParameters parameters, ref float output) =>
	output *= 1 + int.Max(parameters.Structure.rooms.Length - threshold, 0) * multiplier;
}
public class OverRoomCount : WeightDescriptor.Kind {
	public override IEnumerable<DescriptorParameter.Instance> Parameters => [
		Param<IntParameter>("Threshold"),
		Param<FloatParameter>("Multiplier"),
	];
	protected override Accumulator<WeightParameters, float> Create(string[] parameters) => Create(int.Parse(parameters[0]), float.Parse(parameters[1]));
	public static Accumulator<WeightParameters, float> Create(int threshold, float multiplier) => (WeightParameters parameters, ref float output) =>
	output *= parameters.Structure.rooms.Length > threshold ? multiplier : 1;
}
public class UnderRoomCount : WeightDescriptor.Kind {
	public override IEnumerable<DescriptorParameter.Instance> Parameters => [
		Param<IntParameter>("Threshold"),
		Param<FloatParameter>("Multiplier"),
	];
	protected override Accumulator<WeightParameters, float> Create(string[] parameters) => Create(int.Parse(parameters[0]), float.Parse(parameters[1]));
	public static Accumulator<WeightParameters, float> Create(int threshold, float multiplier) => (WeightParameters parameters, ref float output) =>
	output *= parameters.Structure.rooms.Length < threshold ? multiplier : 1;
}
public class OverXOffset : WeightDescriptor.Kind {
	public override IEnumerable<DescriptorParameter.Instance> Parameters => [
		Param<IntParameter>("Offset"),
		Param<FloatParameter>("Multiplier"),
	];
	protected override Accumulator<WeightParameters, float> Create(string[] parameters) => Create(int.Parse(parameters[0]), float.Parse(parameters[1]));
	public static Accumulator<WeightParameters, float> Create(int offset, float multiplier) => (WeightParameters parameters, ref float output) =>
	output *= parameters.Position.X > parameters.Structure.origin.X + offset ? multiplier : 1;
}
public class UnderXOffset : WeightDescriptor.Kind {
	public override IEnumerable<DescriptorParameter.Instance> Parameters => [
		Param<IntParameter>("Offset"),
		Param<FloatParameter>("Multiplier"),
	];
	protected override Accumulator<WeightParameters, float> Create(string[] parameters) => Create(int.Parse(parameters[0]), float.Parse(parameters[1]));
	public static Accumulator<WeightParameters, float> Create(int offset, float multiplier) => (WeightParameters parameters, ref float output) =>
	output *= parameters.Position.X < parameters.Structure.origin.X + offset ? multiplier : 1;
}
public class OverYOffset : WeightDescriptor.Kind {
	public override IEnumerable<DescriptorParameter.Instance> Parameters => [
		Param<IntParameter>("Offset"),
		Param<FloatParameter>("Multiplier"),
	];
	protected override Accumulator<WeightParameters, float> Create(string[] parameters) => Create(int.Parse(parameters[0]), float.Parse(parameters[1]));
	public static Accumulator<WeightParameters, float> Create(int offset, float multiplier) => (WeightParameters parameters, ref float output) =>
	output *= parameters.Position.Y > parameters.Structure.origin.Y + offset ? multiplier : 1;
}
public class UnderYOffset : WeightDescriptor.Kind {
	public override IEnumerable<DescriptorParameter.Instance> Parameters => [
		Param<IntParameter>("Offset"),
		Param<FloatParameter>("Multiplier"),
	];
	protected override Accumulator<WeightParameters, float> Create(string[] parameters) => Create(int.Parse(parameters[0]), float.Parse(parameters[1]));
	public static Accumulator<WeightParameters, float> Create(int offset, float multiplier) => (WeightParameters parameters, ref float output) =>
	output *= parameters.Position.Y < parameters.Structure.origin.Y + offset ? multiplier : 1;
}