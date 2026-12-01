using System;
using System.Reflection;
using Terraria.ModLoader;

namespace Origins.Core; 
public interface ISimpleLoader : IAutoload<ISimpleLoader.Loader> {
	public abstract static void Load(Mod mod);
	class Loader : IAutoloader {
		static readonly MethodInfo doLoad = ((Delegate)DoLoad<Stub>).Method.GetGenericMethodDefinition();
		static void IAutoloader.Autoload(Mod mod, Type type) => doLoad.MakeGenericMethod(type).Invoke(null, [mod]);
		static void DoLoad<T>(Mod mod) where T : ISimpleLoader => T.Load(mod);
		[Autoload(false)]
		class Stub : ISimpleLoader {
			static void ISimpleLoader.Load(Mod mod) { }
		}
	}
}
