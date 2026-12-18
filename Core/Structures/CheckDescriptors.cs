using System.Collections.Generic;
using System.Linq;

namespace Origins.Core.Structures;
public class RequireRoom : CheckDescriptor.Kind {
	protected override Accumulator<StructureInstance, bool> Create(string[] parameters) => Create(parameters.ToHashSet());
	public static Accumulator<StructureInstance, bool> Create(HashSet<string> requiredRooms) => (StructureInstance instance, ref bool output) => 
	output &= instance.rooms.Any(r => requiredRooms.Contains(r.Room.Identifier));
}
public class RequireTag : CheckDescriptor.Kind {
	protected override Accumulator<StructureInstance, bool> Create(string[] parameters) => Create(parameters.ToHashSet());
	public static Accumulator<StructureInstance, bool> Create(HashSet<string> requiredTags) => (StructureInstance instance, ref bool output) =>
	output &= instance.rooms.Any(r => requiredTags.ContainsAny(r.Room.Tags));
}
public class MinRoomCount : CheckDescriptor.Kind {
	protected override Accumulator<StructureInstance, bool> Create(string[] parameters) => Create(int.Parse(parameters[0]));
	public static Accumulator<StructureInstance, bool> Create(int minRooms) => (StructureInstance instance, ref bool output) =>
	output &= instance.rooms.Length >= minRooms;
}