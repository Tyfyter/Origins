using Microsoft.Xna.Framework.Graphics;
using MonoMod.Utils;
using Origins.Items.Tools.Liquids;
using Origins.Tiles;
using Origins.Tiles.Other;
using System;
using Terraria.Audio;
using Terraria.ModLoader;

namespace Origins {
	public partial class Origins : Mod {
		public enum CallType {
			GetExplosiveClassesDict,
			AddBasicColorDyeShaderPass,
			AddMultiBucketMode,
			AddChambersiteOre,
			GetChambersiteOre
		}
		public enum CallTypeExtension {
			Tile,
			Wall
		}
		public override object Call(params object[] args) {
			if (!Enum.TryParse(args[0].ToString().Replace("_", ""), true, out CallType callType)) return null;
			void CallExtension(out CallTypeExtension callTypeExtension) {
				if (!Enum.TryParse(args[1].ToString().Replace("_", ""), true, out callTypeExtension)) throw new Exception($"Incorrect call extension type \"{callTypeExtension}\"");
			}
			switch (callType) {
				case CallType.GetExplosiveClassesDict:
				return DamageClasses.ExplosiveVersion;

				case CallType.AddBasicColorDyeShaderPass:
				try {
					return OriginsSets.Misc.BasicColorDyeShaderPasses.Add(((Effect)args[1], (string)args[2]));
				} catch (NullReferenceException) {
					throw new Exception("Cannot add Basic Color Dye Shader Pass after AddRecipes");
				}
				case CallType.AddMultiBucketMode: {
					ModBucketMode modBucketMode = new(
						(ModItem)args[2],
						((Delegate)args[3]).CastDelegate<Func<int, int, int>>(),
						(bool)args.GetIfInRange(4, false)
					);
					((Mod)args[1]).AddContent(modBucketMode);
					return modBucketMode;
				}
				case CallType.AddChambersiteOre: {
					CallExtension(out CallTypeExtension callTypeExtension);
					try {
						switch (callTypeExtension) {
							case CallTypeExtension.Tile: {
								return Chambersite_Ore.Create(
									(ModTile)args[2],
									(ModItem)args[3],
									((Delegate)args[4]).CastDelegate<Func<int>>(),
									args.GetIfInRange(5) as string,
									args.GetIfInRange(6) as string,
									((Delegate)args.GetIfInRange(7))?.CastDelegate<Func<SoundStyle>>(),
									args.GetIfInRange(8) as (ComplexFrameTile.MergeKey, string)[]
								);
							}
							case CallTypeExtension.Wall: {
								return null; // change when modular chambersite walls exists
							}
							default: throw new Exception($"Incorrect call extension \"{callTypeExtension}\". \"{callType}\" only accepts the extensions \"{nameof(CallTypeExtension.Tile)}\" and \"{nameof(CallTypeExtension.Wall)}\"");
						}
					} catch (NullReferenceException) {
						throw new Exception("Cannot add Chambersite Ore Pass after Load"); // idk what stage it required to allow this call to add the tile/wall
					}
				}
				case CallType.GetChambersiteOre: {
					CallExtension(out CallTypeExtension callTypeExtension);
					switch (callTypeExtension) {
						case CallTypeExtension.Tile: {
							if ((string)args.GetIfInRange(3) == "Item") return Chambersite_Ore.GetOre((int)args[2]).Item.Type;
							return Chambersite_Ore.GetOreID((int)args[2]);
						}
						case CallTypeExtension.Wall: return null; // change when modular chambersite walls exists
						default: throw new Exception($"Incorrect call extension \"{callTypeExtension}\". \"{callType}\" only accepts the extensions \"{nameof(CallTypeExtension.Tile)}\" and \"{nameof(CallTypeExtension.Wall)}\"");
					}
				}
			}
			return null;
		}
	}
}
