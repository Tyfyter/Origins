using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Origins.CrossMod;
public interface IModIntegration : IAutoload<IModIntegration.Loader> {
	public static abstract IEnumerable<string> RequiredMods { get; }
	public static virtual void OnLoad() { }
	public static virtual void LateLoad() { }
	public static virtual void Cleanup() { }
	public static virtual void Recommend() { }
	class Loader : IAutoloader {
		#region Events
		public static Event LateLoad;
		#endregion
		#region handling
		static readonly MethodInfo load = typeof(Loader).GetMethod("Load");
		static void IAutoloader.Autoload(Mod mod, Type type) => load.MakeGenericMethod(type).Invoke(null, []);
		public static void Load<T>() where T : IModIntegration {
			foreach (string mod in T.RequiredMods) {
				if (!ModLoader.TryGetMod(mod, out Mod modInstance)) {
					T.Recommend();
					return;
				}
				if (typeof(T).GetField(mod == typeof(T).Name ? "Instance" : mod, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.IgnoreCase) is FieldInfo modField && modField.FieldType.IsAssignableFrom(typeof(Mod))) {
					modField.SetValue(null, modInstance);
				}
			}
			try {
				T.OnLoad();
			} catch (Exception ex) {
				T.Cleanup();
#if DEBUG
				_ = ex;
				throw;
#else
				Origins.LogLoadingWarning(Language.GetOrRegister("Mods.Origins.Warnings.ModIntegrationError").WithFormatArgs(typeof(T).Name, ex.Message));
				return;
#endif
			}
			LateLoad.Add<T>(T.LateLoad);
			ModContent.GetInstance<Origins>().Logger.Info($"Loaded {typeof(T).Name} integrations");
		}
		static bool IsImplemented(Delegate method) => method.Method.DeclaringType != typeof(IModIntegration);
		static Loader() {
			foreach (FieldInfo item in typeof(Loader).GetFields()) {
				if (item.FieldType == typeof(Event)) item.SetValue(null, new Event());
			}
		}
		public class Event {
			Action action;
			Dictionary<Type, Action> associations = [];
			public void Do() {
				associations = null;
				action?.Invoke();
				action = null;
			}
			[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0039:Use local function", Justification = "<Pending>")]
			public void Add<T>(Action action) where T : IModIntegration {
				if (!IsImplemented(action)) return;
				Action toAdd = () => {
					try {
						action();
					} catch (Exception ex) {
						T.Cleanup();
						LateLoad.Error<T>();
#if DEBUG
						_ = ex;
						throw;
#else
						Origins.LogLoadingWarning(Language.GetOrRegister("Mods.Origins.Warnings.ModIntegrationError").WithFormatArgs(typeof(T).Name, ex.Message));
#endif
					}
				};
				associations.Add(typeof(T), toAdd);
				this.action += toAdd;
			}
			public void Error<T>() where T : IModIntegration {
				if (associations?.TryGetValue(typeof(T), out Action action) ?? false) this.action -= action;
			}
		}
		#endregion
	}
	internal static void DoLateLoad() => Loader.LateLoad.Do();
}
public abstract class Emissary<T> {
	public abstract T Value { get; }
	public static implicit operator T(Emissary<T> value) => value.Value;
	public static Emissary<T> Const(T value) => new ConstEmissary(value);
	public static Emissary<T> Static<TParent>(string name) => Static(typeof(TParent), name);
	public static Emissary<T> Static(Type parentType, string name) {
		switch (parentType.GetMember(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).Single(m => m is not MethodInfo meth || meth.GetParameters().Length == 0)) {
			case FieldInfo field:
			FastStaticFieldInfo<T> access = new(field, true);
			return new CallEmissary(access.GetValue);

			case PropertyInfo property:
			return new CallEmissary(property.GetMethod.CreateDelegate<Func<T>>());

			case MethodInfo method:
			return new CallEmissary(method.CreateDelegate<Func<T>>());

			case MemberInfo other:
			throw new NotSupportedException($"{other.Name} is unsupported member type {other.MemberType}");
		}
		throw new KeyNotFoundException($"{parentType} does not contain a static definition for {name}");
	}
	class ConstEmissary(T value) : Emissary<T> {
		public override T Value => value;
	}
	class CallEmissary(Func<T> accessor) : Emissary<T> {
		public override T Value => accessor();
	}
}
