namespace Origins.Core.Structures;
public class MinSockets : RoomFilterDescriptor.Kind {
	protected override RoomFilterDescriptor Create(string[] parameters, string originalText) => new Impl(int.Parse(parameters[0]));
	class Impl(int count) : RoomFilterDescriptor {
		public override bool Matches(ARoom room, Structure structure) => room.SocketKey.Count >= count;
		public override string Serialize(RoomFilterDescriptor parentDescriptor = null) => Export<MinSockets>(count);
	}
}
public class MaxSockets : RoomFilterDescriptor.Kind {
	protected override RoomFilterDescriptor Create(string[] parameters, string originalText) => new Impl(int.Parse(parameters[0]));
	class Impl(int count) : RoomFilterDescriptor {
		public override bool Matches(ARoom room, Structure structure) => room.SocketKey.Count <= count;
		public override string Serialize(RoomFilterDescriptor parentDescriptor = null) => Export<MaxSockets>(count);
	}
}
