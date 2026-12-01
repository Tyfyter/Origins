#pragma warning disable CS0649
using PegasusLib.Reflection;
using Terraria;

namespace Origins.Reflection; 
public class WorldGenMethods : ReflectionLoader {
	[ReflectionParentType(typeof(WorldGen)), ReflectionMemberName("SpawnThingsFromPot")]
	public static _SpawnThingsFromPot SpawnThingsFromPot;
	public delegate void _SpawnThingsFromPot(int i, int j, int x2, int y2, int style);
}