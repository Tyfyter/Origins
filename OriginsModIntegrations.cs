using AltLibrary.Common.AltBiomes;
using AltLibrary.Common.Systems;
using Fargowiltas.Common.Configs;
using Fargowiltas.Content.Items.Summons.Deviantt;
using Fargowiltas.Content.Items.Tiles;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoMod.Cil;
using Origins.Buffs;
using Origins.Core;
using Origins.CrossMod;
using Origins.CrossMod.Fargos.Items;
using Origins.CrossMod.Fargos.NPCs;
using Origins.Dev;
using Origins.Items;
using Origins.Items.Accessories;
using Origins.Items.Armor.Amber;
using Origins.Items.Armor.Other;
using Origins.Items.Materials;
using Origins.Items.Mounts.Star_Soldier;
using Origins.Items.Other;
using Origins.Items.Other.Consumables;
using Origins.Items.Other.Consumables.Broths;
using Origins.Items.Other.Consumables.Food;
using Origins.Items.Other.Critters;
using Origins.Items.Other.Fish;
using Origins.Items.Pets;
using Origins.Items.Vanity.BossMasks;
using Origins.Items.Weapons.Ammo;
using Origins.Items.Weapons.Demolitionist;
using Origins.Items.Weapons.Magic;
using Origins.Items.Weapons.Melee;
using Origins.Items.Weapons.Ranged;
using Origins.Items.Weapons.Summoner;
using Origins.Items.Weapons.Summoner.Minions;
using Origins.NPCs;
using Origins.NPCs.Ashen;
using Origins.NPCs.Ashen.Boss;
using Origins.NPCs.Brine;
using Origins.NPCs.Brine.Boss;
using Origins.NPCs.Corrupt;
using Origins.NPCs.Crimson;
using Origins.NPCs.Defiled;
using Origins.NPCs.Defiled.Boss;
using Origins.NPCs.Dungeon;
using Origins.NPCs.Felnum;
using Origins.NPCs.Fiberglass;
using Origins.NPCs.MiscB;
using Origins.NPCs.MiscB.Shimmer_Construct;
using Origins.NPCs.MiscE;
using Origins.NPCs.Riven;
using Origins.NPCs.Riven.World_Cracker;
using Origins.Tiles;
using Origins.Tiles.Ashen;
using Origins.Tiles.BossDrops;
using Origins.Tiles.Brine;
using Origins.Tiles.Defiled;
using Origins.Tiles.Other;
using Origins.Tiles.Riven;
using Origins.Walls;
using Origins.World;
using Origins.World.BiomeData;
using PegasusLib.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Exceptions;
using Terraria.UI;
using ThoriumMod;
using ThoriumMod.Items;
using ThoriumMod.Items.BossThePrimordials.Omni;
using ThoriumMod.Items.Darksteel;
using ThoriumMod.Items.Donate;
using ThoriumMod.Items.Illumite;
using ThoriumMod.Items.MeleeItems;
using ThoriumMod.Items.Misc;
using ThoriumMod.Items.Painting;
using ThoriumMod.Items.RangedItems;
using ThoriumMod.Mounts;
using ThoriumMod.Projectiles;
using ThoriumMod.Projectiles.Bard;
using static Origins.OriginsSets.Items;
using static Origins.OriginSystem;
using static Terraria.ModLoader.ModContent;
using AvalonHerbology = Avalon.Data.HerbologyData;
using AvalonSets = Avalon.Data.Sets;
using SetsTiles = Origins.OriginsSets.Tiles;
using ThoriumTiles = ThoriumMod.Tiles;
using ThoriumWalls = ThoriumMod.Walls;

namespace Origins {
	public class OriginsModIntegrations : ILoadable {
		private static OriginsModIntegrations instance;
		Mod wikiThis;
		public static Mod WikiThis { get => instance.wikiThis; set => instance.wikiThis = value; }
		Mod epikV2;
		public static Mod EpikV2 { get => instance.epikV2; set => instance.epikV2 = value; }
		Asset<Texture2D> phaseIndicator;
		public static Asset<Texture2D> PhaseIndicator { get => instance.phaseIndicator; set => instance.phaseIndicator = value; }
		Mod herosMod;
		public static Mod HEROsMod { get => instance.herosMod; set => instance.herosMod = value; }
		Mod thorium;
		public static Mod Thorium { get => instance.thorium; set => instance.thorium = value; }
		Mod fancyLighting;
		public static Mod FancyLighting { get => instance.fancyLighting; set => instance.fancyLighting = value; }
		Mod fargosMutant;
		public static Mod FargosMutant { get => instance.fargosMutant; set => instance.fargosMutant = value; }
		Mod avalon;
		public static Mod Avalon { get => instance.avalon; set => instance.avalon = value; }
		Mod bossTitle;
		public static Mod BossTitle { get => instance.bossTitle; set => instance.bossTitle = value; }
		Func<bool> checkAprilFools;
		public static Func<bool> CheckAprilFools {
			get => OriginClientConfig.Instance.DebugMenuButton.ForceAprilFools ?
				() => true :
				instance.checkAprilFools ??= ModLoader.TryGetMod("HolidayLib", out Mod HolidayLib) ? HolidayLibCheckAprilFools(HolidayLib) : DefaultCheckAprilFools;
			private set => instance.checkAprilFools = value;
		}
		Func<object[], object> holidayForceChanged;
		public static void HolidayForceChanged() => instance.holidayForceChanged([]);
		public static Condition AprilFools => new("Mods.Origins.Conditions.AprilFools", () => CheckAprilFools());
		public static Condition NotAprilFools => new(Language.GetOrRegister("Mods.Origins.Conditions.Not").WithFormatArgs(AprilFools.Description), () => !CheckAprilFools());
		ModKeybind goToKeybindKeybind;
		public static bool GoToKeybindKeybindPressed => instance.goToKeybindKeybind?.JustPressed ?? false;
		Action<ModKeybind> goToKeybind;
		Action<string> searchKeybinds;
		public static void GoToKeybind(ModKeybind keybind) {
			instance.goToKeybind?.Invoke(keybind);
		}
		public static void SearchKeybind(string text) {
			instance.searchKeybinds?.Invoke(text);
		}
		public static string SwarmContext = "FromSwarm";
		public void Load(Mod mod) {
			instance = this;
			if (!Main.dedServ && ModLoader.TryGetMod("Wikithis", out wikiThis)) {
				WikiThis.Call("AddModURL", Origins.instance, "tyfyter.github.io/OriginsWiki/{}");
			}
			if (ModLoader.TryGetMod("ThoriumMod", out instance.thorium)) {
				LoadThorium();
			}
			if (ModLoader.TryGetMod("HolidayLib", out Mod HolidayLib)) {
				checkAprilFools = (Func<bool>)HolidayLib.Call("GETACTIVELOOKUP", "April fools");
				HolidayLib.Call("ADDHOLIDAY", "April fools", () => Instance?.ForceAF.ToInt() ?? 0);
				holidayForceChanged = (Func<object[], object>)HolidayLib.Call("GETFUNC", "HOLIDAYFORCECHANGED");
			} else {
				checkAprilFools = DefaultCheckAprilFools;
				holidayForceChanged = _ => -1;
			}
			ModLoader.TryGetMod("Avalon", out instance.avalon);
		}
		static Func<bool> HolidayLibCheckAprilFools(Mod HolidayLib) => (Func<bool>)HolidayLib.Call("GETACTIVELOOKUP", "April fools");
		static bool DefaultCheckAprilFools() => (DateTime.Today.Month == 4 && DateTime.Today.Day == 1) || (Instance?.ForceAF ?? false);
		static class BCSpriteConstructor {
			public static List<(int part, Vector2 pos, float rot, SpriteEffects effects)> parts = [];
			public static int partNum = 0;
			public static Vector2 partPos = default;
			public static float partRot = 0;
			public static SpriteEffects partEffects = SpriteEffects.None;
			public static MouseState oldMouse = default;
			public static KeyboardState oldKeyboard = default;
			public static void SetupArrangement(int maxParts, Vector2 center) {
				if (!DebugConfig.Instance.DebugMode) return;
				MouseState currentMouse = Mouse.GetState();
				KeyboardState currentKB = Keyboard.GetState();
				parts.RemoveAll(p => p.part < 0 || p.part > maxParts);
				if (partNum < 0) partNum = maxParts;
				if (partNum > maxParts) partNum = 0;
				if (Main.hasFocus) {
					partPos = Main.MouseScreen;
					int scrollDiff = currentMouse.ScrollWheelValue - oldMouse.ScrollWheelValue;
					if (scrollDiff != 0) {
						if (currentMouse.RightButton == ButtonState.Pressed) {
							partRot += scrollDiff * 0.001f;
						} else {
							partNum += scrollDiff / 120;
							if (partNum < 0) partNum = maxParts;
							if (partNum > maxParts) partNum = 0;
						}
					}
					if (currentMouse.XButton1 == ButtonState.Pressed && oldMouse.XButton1 == ButtonState.Released) partEffects ^= SpriteEffects.FlipHorizontally;
					if (currentMouse.XButton2 == ButtonState.Pressed && oldMouse.XButton2 == ButtonState.Released) partEffects ^= SpriteEffects.FlipVertically;
					if (currentMouse.LeftButton == ButtonState.Pressed && oldMouse.LeftButton == ButtonState.Released) parts.Add((partNum, partPos, partRot, partEffects));
					if (parts.Count > 0 && currentKB.IsKeyDown(Keys.Back) && oldKeyboard.IsKeyUp(Keys.Back)) parts.RemoveAt(parts.Count - 1);
					if (parts.Count > 0 && currentKB.IsKeyDown(Keys.End) && oldKeyboard.IsKeyUp(Keys.End)) {
						Origins.instance.Logger.Info(string.Join('\n', parts.Select(p => $"({p.part}, new Vector2({p.pos.X - center.X}, {p.pos.Y - center.Y}) + center, {p.rot}f, SpriteEffects.{p.effects})")));
					}
				}
				oldMouse = currentMouse;
				oldKeyboard = currentKB;
			}
		}
		public static void SetupContent() {
			if (Thorium is not null) AddThorium();
			if (Avalon is not null) {
				AddAvalon();
				SetAvalonStaticDefaults();
			}
			[JITWhenModsEnabled("ThoriumMod")]
			static void AddThorium() {
				Chambersite_Stone_Wall.baseWallTypes.Add((ushort)WallType<ThoriumWalls.AquamarineWall>());
				Chambersite_Stone_Wall.baseWallTypes.Add((ushort)WallType<ThoriumWalls.OpalWall>());
			}
			[JITWhenModsEnabled("Avalon")]
			static void AddAvalon() {
				Chambersite_Stone_Wall.baseWallTypes.Add(GetModContent(Avalon, "PeridotStoneWallUnsafe"));
				Chambersite_Stone_Wall.baseWallTypes.Add(GetModContent(Avalon, "TourmalineStoneWallUnsafe"));
				Chambersite_Stone_Wall.baseWallTypes.Add(GetModContent(Avalon, "ZirconStoneWallUnsafe"));
			}
			static ushort GetModContent(Mod mod, string name) {
				return mod.GetContent<ModWall>().First(content => content.Name == name).Type;
			}
		}
		public static Func<bool> IfEvil<T>() where T : AltBiome {
			AltBiome biome = GetInstance<T>();
			return () => Main.drunkWorld || WorldBiomeManager.GetWorldEvil(true) == biome || ModLoader.HasMod("BothEvils");
		}
		public static void PostSetupContent(Mod mod) {
			if (ModLoader.TryGetMod("BossChecklist", out Mod bossChecklist)) {
				for (int i = NPCID.Count; i < NPCLoader.NPCCount; i++) {
					if (NPCLoader.GetNPC(i) is IBossChecklistEntry entry && entry.HasBossEntry) {
						string CallType() {
							switch (entry.BossEntryType) {
								case BossEntryType.Boss:
								return "LogBoss";
								case BossEntryType.MiniBoss:
								return "LogMiniBoss";
								case BossEntryType.Invasion:
								return "LogEvent";
								default:
								return string.Empty;
							}
						}
						bossChecklist.Call(CallType(),
							mod,
							entry.BossName.Replace("_", ""),
							entry.BossEntryPosition,
							() => entry.DownedCondition,
							entry.EnemyTypes[0] == 0 ? i : entry.EnemyTypes,
							entry.BossEntryInfo
						);
					}
				}
			}
			if (ModLoader.TryGetMod("Fargowiltas", out instance.fargosMutant)) {
				FargosMutant.Call("AddIndestructibleTileType", TileType<Fortified_Steel_Block1>());
				FargosMutant.Call("AddIndestructibleTileType", TileType<Fortified_Steel_Block2>());
				FargosMutant.Call("AddIndestructibleTileType", TileType<Fortified_Steel_Block3>());
				FargosMutant.Call("AddIndestructibleWallType", WallType<Fortified_Steel_Wall1>());
				FargosMutant.Call("AddIndestructibleWallType", WallType<Fortified_Steel_Wall2>());
				FargosMutant.Call("AddIndestructibleWallType", WallType<Fortified_Steel_Wall3>());

				FargosMutant.Call("AddEvilAltar", Ashen_Altar.ID);
				FargosMutant.Call("AddEvilAltar", Defiled_Altar.ID);
				FargosMutant.Call("AddEvilAltar", Riven_Altar.ID);

				const string path_key = "Mods.Origins.CrossMod.Fargos.StatSheet.Explosive.";
				FargosMutant.Call("AddStatCategory", "Origins/Explosive", path_key + "Name", "Terraria/Images/Item_" + ItemID.Bomb, new object());
				FargosMutant.Call("AddStat", "Origins/Explosive", "Damage",
					(Func<object>)(() => Math.Round(Main.LocalPlayer.GetTotalDamage(DamageClasses.Explosive).Additive * Main.LocalPlayer.GetTotalDamage(DamageClasses.Explosive).Multiplicative * 100f - 100f)),
					() => Language.GetTextValue(path_key + "Damage"),
					nameof(Origins), -1);
				FargosMutant.Call("AddStat", "Origins/Explosive", "CritChance",
					(Func<object>)(() => (int)Main.LocalPlayer.GetTotalCritChance(DamageClasses.Explosive)),
					() => Language.GetTextValue(path_key + "ExplosiveCritical"),
					nameof(Origins), -1);

				FargosMutant.Call("AddPermaUpgrade", ContentSamples.ItemsByType[ItemType<Mojo_Injection>()], () => Main.LocalPlayer.OriginPlayer().mojoInjection);
				FargosMutant.Call("AddPermaUpgrade", ContentSamples.ItemsByType[ItemType<Crown_Jewel>()], () => Main.LocalPlayer.OriginPlayer().crownJewel);

				FargosMutant.Call("AddSummon", 3, ItemType<Distress_Beacon>(), () => NPC.downedBoss2, Item.buyPrice(gold: 10));
				FargosMutant.Call("AddSummon", 3, ItemType<Nerve_Impulse_Manipulator>(), () => NPC.downedBoss2, Item.buyPrice(gold: 10));
				FargosMutant.Call("AddSummon", 3, ItemType<Sus_Ice_Cream>(), () => NPC.downedBoss2, Item.buyPrice(gold: 10));
				FargosMutant.Call("AddSummon", 4.7, ItemType<Shaped_Glass>(), () => ProgressFlags.DownedFiberglassWeaver.IsSet, Item.buyPrice(gold: 15));
				FargosMutant.Call("AddSummon", 7.3, ItemType<Lost_Picture_Frame>(), () => ProgressFlags.DownedLostDiver.IsSet, Item.buyPrice(gold: 22));
				FargosMutant.Call("AddSummon", 6.8, ItemType<Aether_Orb>(), () => ProgressFlags.DownedShimmerConstruct.IsSet, Item.buyPrice(gold: 18));
			}

			void AddModdedNPCAssimilation<TDebuff>(string name, AssimilationAmount assimilationAmount, HashSet<int> set = null) where TDebuff : AssimilationDebuff {
				if (NPCID.Search.TryGetId(name, out int id)) {
					set?.Add(id);
					if (assimilationAmount != default) AssimilationLoader.AddNPCAssimilation<TDebuff>(id, assimilationAmount);
				}
			}
			void AddModdedProjectileAssimilation<TDebuff>(string name, AssimilationAmount assimilationAmount, string creditNPC) where TDebuff : AssimilationDebuff {
				if (ProjectileID.Search.TryGetId(name, out int id)) {
					AssimilationLoader.AddProjectileAssimilation<TDebuff>(id, assimilationAmount);
					if (NPCID.Search.TryGetId(creditNPC, out id)) {
						BiomeNPCGlobals.assimilationDisplayOverrides.TryAdd(id, []);
						BiomeNPCGlobals.assimilationDisplayOverrides[id][GetInstance<TDebuff>().AssimilationType] = assimilationAmount;
					}
				}
			}
			void AddModdedDebuffAssimilation<TDebuff>(string name, AssimilationAmount assimilationAmount) where TDebuff : AssimilationDebuff {
				if (BuffID.Search.TryGetId(name, out int id)) {
					AssimilationLoader.AddDebuffAssimilation<TDebuff>(id, assimilationAmount);
				}
			}
			AddModdedProjectileAssimilation<Corrupt_Assimilation>("ThoriumMod/VileSpit", 0.06f, "ThoriumMod/VileFloater");
			AddModdedProjectileAssimilation<Corrupt_Assimilation>("ThoriumMod/VileSpitCold", 0.05f, "ThoriumMod/ChilledSpitter");
			AddModdedNPCAssimilation<Corrupt_Assimilation>("SpiritMod/Masticator", 0.06f, CorruptGlobalNPC.NPCTypes);
			AddModdedProjectileAssimilation<Corrupt_Assimilation>("SpiritMod/CorruptVomitProj", 0.08f, "SpiritMod/Masticator");
			AddModdedNPCAssimilation<Corrupt_Assimilation>("SpiritMod/Vilemoth", 0.04f, CorruptGlobalNPC.NPCTypes);
			AddModdedNPCAssimilation<Corrupt_Assimilation>("SpiritMod/VileWasp", 0.04f, CorruptGlobalNPC.NPCTypes);
			AddModdedNPCAssimilation<Corrupt_Assimilation>("SpiritMod/Teratoma", 0.05f, CorruptGlobalNPC.NPCTypes);
			AddModdedProjectileAssimilation<Corrupt_Assimilation>("SpiritMod/TeratomaProj", 0.07f, "SpiritMod/Teratoma");
			AddModdedNPCAssimilation<Corrupt_Assimilation>("SpiritMod/PurpleClubberfish", 0.05f, CorruptGlobalNPC.NPCTypes);
			AddModdedNPCAssimilation<Corrupt_Assimilation>("SpiritMod/Toxikarp", 0.03f, CorruptGlobalNPC.NPCTypes);
			AddModdedDebuffAssimilation<Corrupt_Assimilation>("SpiritMod/Crystallization", 0.01f / 60f);

			AddModdedNPCAssimilation<Crimson_Assimilation>("SpiritMod/Spewer", default, CrimsonGlobalNPC.NPCTypes);
			AddModdedProjectileAssimilation<Crimson_Assimilation>("SpiritMod/VomitProj", 0.08f, "SpiritMod/Spewer");
			AddModdedNPCAssimilation<Crimson_Assimilation>("SpiritMod/CrimsonTrapper", default, CrimsonGlobalNPC.NPCTypes);
			AddModdedProjectileAssimilation<Crimson_Assimilation>("SpiritMod/ArterialBloodClump", 0.08f, "SpiritMod/CrimsonTrapper");
			AddModdedNPCAssimilation<Crimson_Assimilation>("SpiritMod/Bladetongue", default, CrimsonGlobalNPC.NPCTypes);

			if (ModLoader.TryGetMod("RecipeBrowser", out Mod recipeBrowser)) {
				Type ArmorSetFeatureHelper = recipeBrowser.Code.GetType("RecipeBrowser.UIElements.ArmorSetFeatureHelper");
				MethodInfo CalculateArmorSets = ArmorSetFeatureHelper?.GetMethod("CalculateArmorSets", BindingFlags.NonPublic | BindingFlags.Static);
				if (CalculateArmorSets is not null) {
					try {
						MonoModHooks.Modify(CalculateArmorSets, il => {
							ILCursor c = new(il);
							c.GotoNext(MoveType.After,
								i => i.MatchStsfld(ArmorSetFeatureHelper, "armorSetSlots")
							);
							c.EmitLdsfld(ArmorSetFeatureHelper.GetField("sets", BindingFlags.NonPublic | BindingFlags.Static));
							c.EmitDelegate<Action<List<Tuple<Item, Item, Item, string, int>>>>(sets => {
								int hatType = ItemType<Lucky_Hat>();
								bool firstHat = true;
								sets.RemoveAll(i => {
									if (i.Item1.type == hatType) {
										if (firstHat) {
											/*string annything = Language.GetTextValue("Mods.Origins.CrossMod.RecipeBrowserAnyArmor");
											i.Item2.SetNameOverride(annything);
											i.Item3.SetNameOverride(annything);*/
											firstHat = false;
											return false;
										}
										return true;
									}
									return false;
								});
							});
						});
					} catch (Exception ex) {
						if (Origins.LogLoadingILError("RecipeBrowser_CalculateArmorSets_Fix", ex)) throw;
					}
				}
			}
			if (ModLoader.TryGetMod("ColoredDamageTypesRedux", out Mod coloredRedux)) {
				coloredRedux.Call("AddToPreset", "ColoredDamageTypesRedux/DefaultColorData", DamageClasses.Explosive.FullName, new Color(255, 121, 27), new Color(255, 100, 0));
				coloredRedux.Call("AddToPreset", "ColoredDamageTypesRedux/PillarsPreset", DamageClasses.Explosive.FullName, new Color(234, 56, 103), new Color(235, 0, 59));
			}
			if (instance.thorium is not null) {
				const int explosive_pierce = 28;
				instance.thorium.Call("TerrariumArmorAddClassFocus",
					DamageClasses.Explosive,
					new Action<Player>((plr) => plr.GetArmorPenetration<Explosive>() += explosive_pierce),
					new Color(235, 0, 59),
					"",
					DamageClasses.Explosive.GetLocalization("ThoriumMod_TerrariumArmorAddClassFocus.Description").WithFormatArgs(explosive_pierce)
				);

				instance.thorium.Call("BirdFeederAddFruitsToBiome", "Evil", (int[])[ItemType<Bileberry>(), ItemType<Prickly_Pear>(), ItemType<Petrified_Prickly_Pear>(), ItemType<Pawpaw>(), ItemType<Periven>(), ItemType<Blastberry>(), ItemType<Tangerine>()]);
				instance.thorium.Call("BirdFeederAddPotionsToBiome", "Evil", (int[])[ItemType<Fervor_Potion>(), ItemType<Protean_Potion>(), ItemType<Ambition_Potion>()]);

				instance.thorium.Call("AddFlailProjectileID", ProjectileType<Depth_Charge_P>());
				instance.thorium.Call("AddFlailProjectileID", ProjectileType<Depth_Charge_P_Alt>());
				instance.thorium.Call("AddFlailProjectileID", ProjectileType<Depth_Charge_Explosion>());
				instance.thorium.Call("AddFlailProjectileID", ProjectileType<The_Claw_Flail_P>());

				for (int i = 0; i < Chambersite_Ore.chambersiteTiles.Count; i++) instance.thorium.Call("AddGemStoneTileID", Chambersite_Ore.chambersiteTiles[i].Type);

				instance.thorium.Call("AddZombieRepellentNPCID", NPCType<Conehead_Zombie>());
				instance.thorium.Call("AddZombieRepellentNPCID", NPCType<Graveshield_Zombie>());
				instance.thorium.Call("AddZombieRepellentNPCID", NPCType<Buckethead_Zombie>());
				instance.thorium.Call("AddZombieRepellentNPCID", NPCType<Power_Suit_Zombie>());
				foreach (Gas_Mask_Zombie zombie in Origins.instance.GetContent<Gas_Mask_Zombie>()) {
					instance.thorium.Call("AddZombieRepellentNPCID", zombie.Type);
				}
				instance.thorium.Call("AddSkeletonRepellentNPCID", NPCType<Cellarkeep>());
				instance.thorium.Call("AddSkeletonRepellentNPCID", NPCType<Catacomb_Clearer>());
				instance.thorium.Call("AddFishRepellentNPCID", NPCType<Bottomfeeder>());
				instance.thorium.Call("AddFishRepellentNPCID", NPCType<Shattered_Goldfish>());
				instance.thorium.Call("AddFishRepellentNPCID", NPCType<Shotgunfish>());
				instance.thorium.Call("AddFishRepellentNPCID", NPCType<Sea_Dragon>());
				instance.thorium.Call("AddFishRepellentNPCID", NPCType<Carpalfish>());
				instance.thorium.Call("AddFishRepellentNPCID", NPCType<Brine_Serpent_Head>());

				instance.thorium.Call("AddPlayerDoTBuffID", BuffType<Cavitation_Debuff>());
				instance.thorium.Call("AddPlayerDoTBuffID", BuffType<Mini_Static_Shock_Debuff>());
				instance.thorium.Call("AddPlayerDoTBuffID", BuffType<Static_Shock_Debuff>());
				instance.thorium.Call("AddPlayerDoTBuffID", BuffType<Static_Shock_Damage_Debuff>());
				instance.thorium.Call("AddPlayerDoTBuffID", BuffType<Shadefire_Debuff>());
				instance.thorium.Call("AddPlayerDoTBuffID", BuffType<On_Even_More_Fire>());

				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Rasterized_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Toxic_Shock_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Toxic_Shock_Strengthen_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Lousy_Liver_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Impeding_Shrapnel_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Maelstrom_Buff_Damage>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Maelstrom_Buff_Zap>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Blind_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Slow_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Electrified_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Silenced_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Soulhide_Weakened_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Mithrafin_Poison_Extend_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Scrap_Barrier_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Slag_Bucket_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Amber_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Cannihound_Lure_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Defiled_Asphyxiator_Debuff>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Defiled_Asphyxiator_Debuff_2>());
				instance.thorium.Call("AddPlayerStatusBuffID", BuffType<Defiled_Asphyxiator_Debuff_3>());
			}
			if (ModLoader.TryGetMod("InfoSlot", out Mod infoSlot)) {
				infoSlot.Call("AddInfoItem", ItemType<Eitrite_Watch>());
			}
			if (instance.avalon is not null) {
				Avalon.Call("AddTorchLauncherTexture", ItemType<Alkahest_Torch>(), typeof(Alkahest_Torch_Tile).GetDefaultTMLName());
				Avalon.Call("AddTorchLauncherTexture", ItemType<Ashen_Torch>(), typeof(Ashen_Torch_Tile).GetDefaultTMLName());
				Avalon.Call("AddTorchLauncherTexture", ItemType<Bile_Torch>(), typeof(Bile_Torch_Tile).GetDefaultTMLName());
				Avalon.Call("AddTorchLauncherTexture", ItemType<Defiled_Torch>(), typeof(Defiled_Torch_Tile).GetDefaultTMLName());
				Avalon.Call("AddTorchLauncherTexture", ItemType<Phoenum_Torch>(), typeof(Phoenum_Torch_Tile).GetDefaultTMLName());
				Avalon.Call("AddTorchLauncherTexture", ItemType<Riven_Torch>(), typeof(Riven_Torch_Tile).GetDefaultTMLName());
				Avalon.Call("AddTorchLauncherTexture", ItemType<Shadow_Torch>(), typeof(Shadow_Torch_Tile).GetDefaultTMLName());
				Avalon.Call("AddTorchLauncherFlameTexture", ItemType<Alkahest_Torch>(), typeof(Alkahest_Torch_Tile).GetDefaultTMLName() + "_Flame");
				Avalon.Call("AddTorchLauncherFlameTexture", ItemType<Bile_Torch>(), typeof(Bile_Torch_Tile).GetDefaultTMLName() + "_Flame");
				Avalon.Call("AddTorchLauncherFlameTexture", ItemType<Defiled_Torch>(), typeof(Defiled_Torch_Tile).GetDefaultTMLName() + "_Flame");
				Avalon.Call("AddTorchLauncherFlameTexture", ItemType<Phoenum_Torch>(), typeof(Phoenum_Torch_Tile).GetDefaultTMLName() + "_Flame");
				Avalon.Call("AddTorchLauncherFlameTexture", ItemType<Riven_Torch>(), typeof(Riven_Torch_Tile).GetDefaultTMLName() + "_Flame");
				Avalon.Call("AddTorchLauncherFlameTexture", ItemType<Shadow_Torch>(), typeof(Shadow_Torch_Tile).GetDefaultTMLName() + "_Flame");
				Avalon.Call("AddTorchLauncherDust", ItemType<Alkahest_Torch>(), GetInstance<Alkahest_Torch_Tile>().DustType);
				Avalon.Call("AddTorchLauncherDust", ItemType<Ashen_Torch>(), GetInstance<Ashen_Torch_Tile>().DustType);
				Avalon.Call("AddTorchLauncherDust", ItemType<Bile_Torch>(), GetInstance<Bile_Torch_Tile>().DustType);
				Avalon.Call("AddTorchLauncherDust", ItemType<Defiled_Torch>(), GetInstance<Defiled_Torch_Tile>().DustType);
				Avalon.Call("AddTorchLauncherDust", ItemType<Phoenum_Torch>(), GetInstance<Phoenum_Torch_Tile>().DustType);
				Avalon.Call("AddTorchLauncherDust", ItemType<Riven_Torch>(), GetInstance<Riven_Torch_Tile>().DustType);
				Avalon.Call("AddTorchLauncherDust", ItemType<Shadow_Torch>(), GetInstance<Shadow_Torch_Tile>().DustType);
				Avalon.Call("AddTorchLauncherLightColor", ItemType<Alkahest_Torch>(), Alkahest_Torch.Light);
				Avalon.Call("AddTorchLauncherLightColor", ItemType<Ashen_Torch>(), Ashen_Torch.Light);
				Avalon.Call("AddTorchLauncherLightColor", ItemType<Bile_Torch>(), Bile_Torch.Light);
				Avalon.Call("AddTorchLauncherLightColor", ItemType<Defiled_Torch>(), Defiled_Torch.Light);
				Avalon.Call("AddTorchLauncherLightColor", ItemType<Phoenum_Torch>(), Phoenum_Torch.Light);
				Avalon.Call("AddTorchLauncherLightColor", ItemType<Riven_Torch>(), Riven_Torch.Light);
				Avalon.Call("AddTorchLauncherLightColor", ItemType<Shadow_Torch>(), Shadow_Torch.Light);
				Avalon.Call("AddTorchLauncherDebuffType", ItemType<Alkahest_Torch>(), BuffType<Goo_Wall_Debuff>());
				Avalon.Call("AddTorchLauncherDebuffType", ItemType<Bile_Torch>(), BuffType<Rasterized_Debuff>());
				Avalon.Call("AddTorchLauncherDebuffType", ItemType<Phoenum_Torch>(), BuffType<Impeding_Shrapnel_Debuff>());
				Avalon.Call("AddTorchLauncherDebuffType", ItemType<Shadow_Torch>(), BuffType<Blind_Debuff>());

				Avalon.Call("AddBiomeChest", new List<int> { ItemType<Ashen_Key>(), ItemType<Star_Soldier_Summon_Item>() });
				Avalon.Call("AddBiomeChest", new List<int> { ItemType<Brine_Key>(), ItemType<The_Foot>() });
				Avalon.Call("AddBiomeChest", new List<int> { ItemType<Defiled_Key>(), ItemType<Missing_File>() });
				Avalon.Call("AddBiomeChest", new List<int> { ItemType<Riven_Key>(), ItemType<Plasma_Cutter>() });

				Type type = Avalon.Code.GetType("Avalon.Data.Sets.ItemSets");
				List<int> list = (List<int>)type.GetField("HallowedChest", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
				list[1] = ItemType<The_Calibrator>();
			}
			if (ModLoader.TryGetMod("BossNameDisplay", out instance.bossTitle)) {
				for (int i = NPCID.Count; i < NPCLoader.NPCCount; i++) {
					if (NPCLoader.GetNPC(i) is IBossTitleInfo entry && entry.HasTitle) {
						instance.bossTitle.Call("RegisterBossTitle", i, entry.TitleText);
						instance.bossTitle.Call("RegisterBossCategory", i, entry.TitleType.ToString());
						if (entry.TitleColor is not null)
							instance.bossTitle.Call("SetBossTitleColor", i, entry.TitleColor.Value.R, entry.TitleColor.Value.G, entry.TitleColor.Value.B);
					}
				}
			}
		}
		public static void LateLoad() {
			IModIntegration.DoLateLoad();
			if (ModLoader.TryGetMod("ControllerConfigurator", out Mod controllerConfigurator) && controllerConfigurator.Call("GETGOTOKEYBINDKEYBIND") is ModKeybind keybind) {
				instance.goToKeybindKeybind = keybind;
				instance.goToKeybind = (keybind) => controllerConfigurator.Call("OPENKEYBINDSTOSEARCH", keybind);
				instance.searchKeybinds = (text) => controllerConfigurator.Call("OPENKEYBINDSTOSEARCH", text);
			}
			if (ModLoader.TryGetMod("GlobalLootViewer", out Mod globalLootViewer)) {
				globalLootViewer.Call("IgnoreConditionWhenHighLighting", DropConditions.PlayerInteraction);
			}
			if (ModLoader.TryGetMod("EpikV2", out instance.epikV2)) {
				EpikV2.Call("AddModEvilBiome", GetInstance<Ashen_Biome>());
				EpikV2.Call("AddModEvilBiome", GetInstance<Defiled_Wastelands>());
				EpikV2.Call("AddModEvilBiome", GetInstance<Riven_Hive>());
				/*EpikV2.Call("AddBiomeKey",
					ItemType<Defiled_Biome_Keybrand>(),
					ItemType<Defiled_Key>(),
					TileType<Defiled_Dungeon_Chest>(),
					36,
					ItemID.CorruptionKey
				);*///just here so it can eventually be used
			}
			if (ModLoader.TryGetMod("HEROsMod", out instance.herosMod)) {
				HEROsMod.Call(
					"AddItemCategory",
					"Explosive",
					"Weapons",
					(Predicate<Item>)(i => i.CountsAsClass<Explosive>())
				);
			}
			ModLoader.TryGetMod("FancyLighting", out instance.fancyLighting);

			conditionalCompatRecommendations.Add((() => !Lighting.NotRetro, Language.GetText("Mods.Origins.ModCompatNotes.RetroBad")));

			if (ModLoader.TryGetMod("ModDemoUtils", out Mod modDemoUtils)) {
				ItemWikiProvider itemWikiProvider = new();
				modDemoUtils.Call("RegisterDemo", Origins.instance, "Tyfyter/Origins");
				modDemoUtils.Call("AddStatProvider", Origins.instance, (Item item) => {
					return itemWikiProvider.GetStats(item.ModItem).First().Item2;
				});
			}

			if (ModLoader.TryGetMod("CalamityOverhaul", out Mod calamityOverhaul)) {
				MethodInfo HasPwoerEffect = calamityOverhaul.Code.GetType("CalamityOverhaul.Common.Effects.EffectLoader")?.GetMethod("HasPwoerEffect", BindingFlags.NonPublic | BindingFlags.Instance);
				if (HasPwoerEffect is not null) {
					MonoModHooks.Modify(HasPwoerEffect, il => {
						ILCursor c = new(il);
						ILLabel label = c.MarkLabel();
						c.MoveBeforeLabels();
						c.EmitDelegate(() => Main.gameMenu);
						c.EmitBrfalse(label);
						c.EmitLdcI4(0);
						c.EmitRet();
					});
				}
			}
			if (ModLoader.TryGetMod("Aequus", out Mod aequus)) {
				MethodInfo GetTotalStats = aequus.Code.GetType("Aequus.Common.DamageClasses.DamageClassStatFloat")?.GetMethod("GetTotalStats", BindingFlags.Public | BindingFlags.Instance, [typeof(DamageClass)]);
				if (GetTotalStats is not null) {
					MonoModHooks.Modify(GetTotalStats, il => {
						ILCursor c = new(il);
						if (c.TryGotoNext(MoveType.Before,
							i => i.MatchLdsfld(aequus.Code.GetType("Aequus.Common.DamageClasses.AequusDamageClasses"), "DamageClasses")
						)) {
							c.Remove();
							c.Index++;
							c.Remove();
							c.EmitCall(typeof(DamageClassLoader).GetMethod(nameof(DamageClassLoader.GetDamageClass)));
						}
					});
				}

				foreach (ModItem itm in aequus.GetContent<ModItem>()) {
					if (itm.GetType().Namespace == "Aequus.Content.Tiles.Paintings")
						Paintings[itm.Type] = true;
				}
			}
			if (ModLoader.TryGetMod("SpiritMod", out Mod spiritMod)) {
				if (spiritMod.Code.GetType("SpiritMod.GlobalClasses.Items.GlyphGlobalItem")?.GetMethod("CanBeAppliedTo", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static) is MethodInfo CanBeAppliedTo) {
					MonoModHooks.Add(CanBeAppliedTo, (Func<Player, Item, bool> orig, Player player, Item item) => {
						if (PrefixLoader.GetPrefix(item.prefix) is ICanReforgePrefix canReforgePrefix && !canReforgePrefix.CanReforge(item)) return false;
						return orig(player, item);
					});
				}

				foreach (ModItem itm in spiritMod.GetContent<ModItem>()) {
					if (itm.GetType().Namespace == "SpiritMod.Items.Placeable.Furniture.Paintings")
						Paintings[itm.Type] = true;
				}
			}
			if (ModLoader.HasMod("HighFPSSupport")) compatRecommendations.Add(Language.GetText("Mods.Origins.ModCompatNotes.HighFPSSupport"));
			if (ModLoader.HasMod("AiMessage")) compatRecommendations.Add(Language.GetText("Mods.Origins.ModCompatNotes.AISlop"));
			if (ModLoader.HasMod("ferventarms")) compatRecommendations.Add(Language.GetText("Mods.Origins.ModCompatNotes.FerventArms"));
			if (ModLoader.HasMod("Remnants")) compatRecommendations.Add(Language.GetText("Mods.Origins.ModCompatNotes.Remnants"));
			if (ModLoader.TryGetMod("Munchies", out Mod munchies)) {
				munchies.Call("AddSingleConsumable",
					Origins.instance,
					"1.4.2",
					GetInstance<Mojo_Injection>(),
					"player",
					() => Main.LocalPlayer.OriginPlayer().mojoInjection
				);
				munchies.Call("AddSingleConsumable",
					Origins.instance,
					"1.4.2",
					GetInstance<Crown_Jewel>(),
					"player",
					() => Main.LocalPlayer.OriginPlayer().crownJewel
				);
			}
			if (ModLoader.TryGetMod("miningcracks_take_on_luiafk", out Mod luiafk)) {
				OriginsSets.NPCs.TargetDummies[luiafk.Find<ModNPC>("Deeps").Type] = true;
			}

			conditionalCompatRecommendations.Add((
				() => !(ModLoader.HasMod("ShopExtender") || ModLoader.HasMod("ShopExpander")),
				Language.GetText("Mods.Origins.ModCompatNotes.ToManyItems" + (ModLoader.HasMod("AlchemistNPC") ? "Alch" : string.Empty))));
		}
		public static void AddRecipes() {
			if (instance.thorium is not null) {
				try {
					AddThoriumRecipes();
				} catch (JITException) {
#if DEBUG
					throw;
#else
					PegasusLib.PegasusLib.LogLoadingWarning(Language.GetOrRegister("Mods.Origins.Warnings.JITError").WithFormatArgs("Thorium"));
#endif
				}
			}
			if (instance.fargosMutant is not null) {
				try {
					AddFargosRecipes();
				} catch (JITException) {
#if DEBUG
					throw;
#else
					PegasusLib.PegasusLib.LogLoadingWarning(Language.GetOrRegister("Mods.Origins.Warnings.JITError").WithFormatArgs("Fargo's Mutant Mod"));
#endif
				}
			}
			
			if (instance.avalon is not null) {
				int GetTile(string name) {
					return instance.avalon.GetContent<ModTile>().First(tile => tile.Name == name).Type;
				}
				SetsTiles.ShimmerTransformToTile[GetTile("Zircon")] = TileID.Diamond;
				SetsTiles.ShimmerTransformToTile[TileID.Diamond] = GetTile("Tourmaline");
				SetsTiles.ShimmerTransformToTile[GetTile("Tourmaline")] = TileID.Topaz;
				SetsTiles.ShimmerTransformToTile[TileID.Ruby] = GetTile("Peridot");
				SetsTiles.ShimmerTransformToTile[GetTile("Peridot")] = TileID.Emerald;
			}
		}
		public static void AddRecipeGroups() {
			if (ModLoader.TryGetMod("MagicStorage", out _)) AddMagicStorageGroups();
			if (instance.thorium is not null) AddThoriumRecipeGroups();
			if (instance.fargosMutant is not null) AddFargosGroups();
		}
		public static void PostAddRecipes() {
		}
		public void Unload() {
			instance = null;
			conditionalCompatRecommendations = null;
			compatRecommendations = null;
			compatErrors = null;
		}
		public static List<(Func<bool> condition, LocalizedText text)> conditionalCompatRecommendations = [];
		public static List<LocalizedText> compatRecommendations = [];
		public static List<LocalizedText> compatErrors = [];
		[JITWhenModsEnabled("FancyLighting")]
		void LoadFancyLighting() {
			try {
				Assembly flAssembly = fancyLighting.GetType().Assembly;
				Type smoothLightingType = flAssembly.GetType("FancyLighting.SmoothLighting") ?? flAssembly.GetType("FancyLighting.Core.SmoothLighting");
				//MethodInfo[] methods = smoothLightingType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
				static void TileShine_Impl(ref Vector3 color, Tile tile) {
					if (tile.HasTile) {
						if (TileLoader.GetTile(tile.TileType) is IGlowingModTile glowingTile) glowingTile.FancyLightingGlowColor(tile, ref color);
						switch (tile.TileType) {
							case TileID.DyePlants:
							if (tile.TileFrameX == 204 || tile.TileFrameX == 202) goto case TileID.Cactus;
							break;
							case TileID.Cactus: {
								Point pos = tile.GetTilePosition();
								WorldGen.GetCactusType(pos.X, pos.Y, tile.TileFrameX, tile.TileFrameY, out int sandType);
								if (PlantLoader.Get<ModCactus>(80, sandType) is IGlowingModPlant glowingPlant) {
									glowingPlant.FancyLightingGlowColor(tile, ref color);
								}
								break;
							}
							case TileID.VanityTreeSakura:
							case TileID.VanityTreeYellowWillow:
							break;
							default: {
								if (OriginExtensions.GetTreeType(tile) is IGlowingModTile glowingTree) {
									glowingTree.FancyLightingGlowColor(tile, ref color);
								}
								break;
							}
						}
					}
				}
				if (ModLoader.TryGetMod("FancyLighting", out Mod mod) && mod.Version >= new Version(1, 1)) {
					MonoModHooks.Add(smoothLightingType.GetMethod("TileShine", BindingFlags.NonPublic | BindingFlags.Static), (hook_TileShine_1_1_0)((orig_TileShine_1_1_0 orig, ref Vector3 color, Tile tile, float shimmerAlpha) => {
						orig(ref color, tile, shimmerAlpha);
						TileShine_Impl(ref color, tile);
					}));
				} else {
					MonoModHooks.Add(smoothLightingType.GetMethod("TileShine", BindingFlags.NonPublic | BindingFlags.Static), (hook_TileShine_1_0_2)((orig_TileShine_1_0_2 orig, ref Vector3 color, Tile tile) => {
						orig(ref color, tile);
						TileShine_Impl(ref color, tile);
					}));
				}
				/*
				int wallShineCount = 0;
				foreach (var item in smoothLightingType.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)) {
					MethodInfo wallShineMethod = null;
					if (item.GetMethod("<CalculateSmoothLightingReach>b__0", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static) is MethodInfo meth0) {
						wallShineMethod = meth0;
					} else if (item.GetMethod("<CalculateSmoothLightingHiDef>b__0", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static) is MethodInfo meth1) {
						wallShineMethod = meth1;
					}
					if (wallShineMethod is not null && false) {
						MonoModHooks.Modify(wallShineMethod, (il) => {
							ILCursor c = new(il);
							c.GotoNext(MoveType.Before,
								i => i.MatchCall("FancyLighting.Util.VectorToColor", "Assign")
							);
							c.EmitLdloc(4);
							c.EmitDelegate<Func<Vector3, Tile, Vector3>>((color, tile) => {
								if (WallLoader.GetWall(tile.WallType) is IGlowingModWall glowingWall) glowingWall.FancyLightingGlowColor(tile, ref color);
								return color;
							});
						});
						wallShineCount++;
					}
				}
				if (wallShineCount == 0) {
					Origins.LogLoadingWarning(Language.GetText("Mods.Origins.Warnings.FancyLightingWallShineDelegateMissing"));
				}
				//*/
				/*Type LightingConfig = fancyLighting.GetConfig("LightingConfig").GetType();
				FancyLightingEngineEnabled = LightingConfig.GetMethod("FancyLightingEngineEnabled", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
					.CreateDelegate<Func<bool>>(LightingConfig.GetField("Instance").GetValue(null));*/

				Type ambientOcclusionType = flAssembly.GetType("FancyLighting.AmbientOcclusion") ?? flAssembly.GetType("FancyLighting.Core.AmbientOcclusion");
				if (ambientOcclusionType?.GetMethod("ApplyAmbientOcclusion", BindingFlags.NonPublic | BindingFlags.Instance) is MethodInfo ApplyAmbientOcclusion) {
					MonoModHooks.Add(
						ApplyAmbientOcclusion,
						(Func<Func<object, RenderTarget2D, bool, bool, RenderTarget2D>, object, RenderTarget2D, bool, bool, RenderTarget2D>)((orig, self, wallTarget, doDraw, updateWallTarget) => {
							try {
								drawingAOMap = true;
								return orig(self, wallTarget, doDraw, updateWallTarget);
							} finally {
								drawingAOMap = false;
							}
						})
					);
				} else if (ambientOcclusionType?.GetMethod("ApplyAmbientOcclusion", BindingFlags.NonPublic | BindingFlags.Instance) is MethodInfo DrawAmbientOcclusion) {
					MonoModHooks.Add(
						DrawAmbientOcclusion,
						((Func<object, RenderTarget2D, RenderTarget2D, RenderTarget2D, bool, bool, RenderTarget2D> orig,
						object self,
						RenderTarget2D wallTarget,
						RenderTarget2D tileTarget,
						RenderTarget2D tile2Target,
						bool tileEntityShadows,
						bool cameraMode) => {
							try {
								drawingAOMap = true;
								return orig(self, wallTarget, tileTarget, tile2Target, tileEntityShadows, cameraMode);
							} finally {
								drawingAOMap = false;
							}
						})
					);
				}

			} catch (Exception e) {
				Origins.LogError("Exception thrown while loading Fancy Lighting Integration:", e);
				FancyLighting = null;
#if DEBUG
				throw;
#endif
			}
			/*for (int i = 0; i < OriginTile.IDs.Count; i++) {
				if (OriginTile.IDs[i] is IGlowingModTile glowingTile) {
					glowingTiles[OriginTile.IDs[i].Type] = true;
					glowingTileColors[OriginTile.IDs[i].Type] = glowingTile.GlowColor;
				}
			}*/
		}
		delegate void orig_TileShine_1_0_2(ref Vector3 color, Tile tile);
		delegate void hook_TileShine_1_0_2(orig_TileShine_1_0_2 orig, ref Vector3 color, Tile tile);
		delegate void orig_TileShine_1_1_0(ref Vector3 color, Tile tile, float shimmerAlpha);
		delegate void hook_TileShine_1_1_0(orig_TileShine_1_1_0 orig, ref Vector3 color, Tile tile, float shimmerAlpha);
		[JITWhenModsEnabled("ThoriumMod")]
		static void LoadThorium() {
			MonoModHooks.Add(
				typeof(BardItem).GetMethod("SetDefaults", BindingFlags.Public | BindingFlags.Instance),
				(Action<Action<BardItem>, BardItem>)([JITWhenModsEnabled("ThoriumMod")] (orig, self) => {
					orig(self);
					if (self is IBardDamageClassOverride classOverride) {
						self.Item.DamageType = classOverride.DamageType;
					}
				})
			);
			MonoModHooks.Add(
				typeof(BardProjectile).GetMethod("SetDefaults", BindingFlags.Public | BindingFlags.Instance),
				(Action<Action<BardProjectile>, BardProjectile>)([JITWhenModsEnabled("ThoriumMod")] (orig, self) => {
					orig(self);
					if (self is IBardDamageClassOverride classOverride) {
						self.Projectile.DamageType = classOverride.DamageType;
					}
				})
			);
			(string name, float? assimilation)[] thoriumNPCs = [
				("TheInnocent", 0.02f),
				("FrostWormHead", null),
				("FrostWormBody", null),
				("FrostWormTail", null),
				("SnowEater", 0.03f),
				("TheStarved", 0.10f),
				("HorrificCharger", 0.02f),
				("VileFloater", null),
				("ChilledSpitter", null),
				("Freezer", 0.09f),
				("SoulCorrupter", null),
			];
			for (int i = 0; i < thoriumNPCs.Length; i++) {
				(string name, float? assimilation) = thoriumNPCs[i];
				if (Thorium.TryFind(name, out ModNPC npc)) {
					CorruptGlobalNPC.NPCTypes.Add(npc.Type);
					if (assimilation.HasValue) AssimilationLoader.AddNPCAssimilation<Corrupt_Assimilation>(npc.Type, assimilation.Value);
				} else {
					Origins.LogError($"Could not find npc \"{name}\" in Thorium");
				}
			}

			thoriumNPCs = [
				("LivingHemorrhage", null),
				("Clot", null),
				("Coolmera", null),
				("FrozenFace", null),
				("BlisterPod", null),
				("Blister", 0.04f),
				("Coldling", null),
				("FrozenGross", null),
				("EpiDermon", null)
			];
			for (int i = 0; i < thoriumNPCs.Length; i++) {
				(string name, float? assimilation) = thoriumNPCs[i];
				if (Thorium.TryFind(name, out ModNPC npc)) {
					CrimsonGlobalNPC.NPCTypes.Add(npc.Type);
					if (assimilation.HasValue) AssimilationLoader.AddNPCAssimilation<Crimson_Assimilation>(npc.Type, assimilation.Value);
				} else {
					Origins.LogError($"Could not find npc \"{name}\" in Thorium");
				}
			}
			///it's fine to use content IDs from mods that are guaranteed to be loaded before the one the code's in from <see cref="ILoadable.Load(Mod)"/> as long as
			///you can guarantee that whatever you're affecting won't later be reset
			///and you're not using it as an index in something that has to be resized
			Shimmer_Dynamite_Action.StartingGemItems.Add(ItemType<Opal>());
		}
		[JITWhenModsEnabled("ThoriumMod")]
		static void SetThoriumStaticDefaults() {
			ModLargeGem.AddCrossModLargeGem(GetInstance<LargeOpal>(), "ThoriumMod/Items/Misc/LargeOpal_Glow");
			ModLargeGem.AddCrossModLargeGem(GetInstance<LargeAquamarine>(), "ThoriumMod/Items/Misc/LargeAquamarine_Glow");
			ModLargeGem.AddCrossModLargeGem(GetInstance<LargePrismite>(), "ThoriumMod/Items/Misc/LargePrismite_Glow");

			foreach (ModItem itm in instance.thorium.GetContent<ModItem>()) {
				if (itm is not BlankPainting && itm.GetType().Namespace == "ThoriumMod.Items.Painting")
					Paintings[itm.Type] = true;
			}
			Paintings[ItemType<GrayDPaintingItem>()] = true;

			foreach (ModItem item in Origins.instance.GetContent<ModItem>()) {
				if (item.Item.ammo == AmmoID.Rocket) {
					AmmoID.Sets.SpecificLauncherAmmoProjectileMatches.GetOrAdd(ItemType<TheJavelin>()).TryAdd(item.Type, ProjectileType<JavelinPro>());
					AmmoID.Sets.SpecificLauncherAmmoProjectileMatches.GetOrAdd(ItemType<BuffaloLauncher>()).TryAdd(item.Type, ProjectileType<BuffaloLauncherPro>());
					AmmoID.Sets.SpecificLauncherAmmoProjectileMatches.GetOrAdd(ItemType<IllumiteBarrage>()).TryAdd(item.Type, ProjectileType<IllumiteRocketPro>());
					AmmoID.Sets.SpecificLauncherAmmoProjectileMatches.GetOrAdd(ItemType<MicroLauncher>()).TryAdd(item.Type, ProjectileType<MicroRocketPro>());
				}
			}

			SetsTiles.ShimmerTransformToTile[TileType<ThoriumTiles.Aquamarine>()] = TileType<ThoriumTiles.Opal>();
			SetsTiles.ShimmerTransformToTile[TileType<ThoriumTiles.Opal>()] = TileType<ThoriumTiles.Aquamarine>();
			SetsTiles.ShimmerTransformToTile[TileType<ThoriumTiles.DepthsAquamarine>()] = TileType<ThoriumTiles.DepthsOpal>();
			SetsTiles.ShimmerTransformToTile[TileType<ThoriumTiles.DepthsOpal>()] = TileType<ThoriumTiles.DepthsAquamarine>();
			SetsTiles.ShimmerTransformToTile[TileType<ThoriumTiles.DepthsTopaz>()] = TileType<ThoriumTiles.DepthsAmethyst>();
			SetsTiles.ShimmerTransformToTile[TileType<ThoriumTiles.DepthsSapphire>()] = TileType<ThoriumTiles.DepthsTopaz>();
			SetsTiles.ShimmerTransformToTile[TileType<ThoriumTiles.DepthsEmerald>()] = TileType<ThoriumTiles.DepthsSapphire>();
			SetsTiles.ShimmerTransformToTile[TileType<ThoriumTiles.DepthsRuby>()] = TileType<ThoriumTiles.DepthsEmerald>();
			SetsTiles.ShimmerTransformToTile[TileType<ThoriumTiles.DepthsDiamond>()] = TileType<ThoriumTiles.DepthsRuby>();

			OriginsSets.Mounts.EyePosition[MountType<CyberneticSphereMount>()] = player => player.Center;
			OriginsSets.Mounts.EyePosition[MountType<VampireCatalystMount>()] = OriginsSets.Mounts.Create.SimpleEyePosition(1, 12);
			OriginsSets.Mounts.EyePosition[MountType<MagmaCharmMount>()] = OriginsSets.Mounts.Create.SimpleEyePosition(13, 4);
			OriginsSets.Mounts.EyePosition[MountType<AmphibianEggMount>()] = OriginsSets.Mounts.Create.SimpleEyePosition(0, 11);

			OriginsSets.Mounts.EyePosition[MountType<GoldenScaleMount>()] = player => {
				Vector2 offsets = new(3, 2);
				switch (player.mount._frame) {
					case 6:
					case 7:
					case 8:
					case 9:
					offsets += new Vector2(0, 4);
					break;
				}
				return player.MountedCenter + player.Directions(2 + offsets.X, 12 - player.height * 0.5f + offsets.Y);
			};
			OriginsSets.Mounts.EyePosition[MountType<FakeCoinMount>()] = player => {
				Vector2 offsets = new(-2, 10);
				switch (player.mount._frame) {
					case 3:
					offsets += new Vector2(-2, -1);
					break;
					case 4:
					offsets += new Vector2(-2, -3);
					break;
					case 5:
					offsets += new Vector2(-3, -8);
					break;
				}
				return player.MountedCenter + player.Directions(2 + offsets.X, 12 - player.height * 0.5f + offsets.Y);
			};
			OriginsSets.Mounts.EyePosition[MountType<ColeopteraKeepsakeMount>()] = player => {
				Vector2 offsets = new(10, 13);
				switch (player.mount._frame) {
					case 3:
					case 4:
					case 5:
					offsets.Y -= 6;
					break;
				}
				return player.MountedCenter + player.Directions(2 + offsets.X, 12 - player.height * 0.5f + offsets.Y);
			};
			OriginsSets.Mounts.EyePosition[MountType<SinisterAcornMount>()] = player => {
				Vector2 offsets = new(12, 10);
				switch (player.mount._frame) {
					case 0:
					offsets += new Vector2(-10, -11);
					break;
					case 2:
					offsets += new Vector2(2, -5);
					break;
					case 3:
					offsets += new Vector2(2, -5);
					break;
					case 4:
					case 5:
					offsets += new Vector2(2, -1);
					break;
				}
				return player.MountedCenter + player.Directions(2 + offsets.X, 12 - player.height * 0.5f + offsets.Y);
			};
		}
		[JITWhenModsEnabled("ThoriumMod")]
		static void AddThoriumRecipes() {
			Recipe.Create(ItemType<Asylum_Whistle>())
			.AddIngredient<aDarksteelAlloy>(15)
			.AddTile(TileID.Anvils)
			.Register();

			Recipe.Create(ItemType<Bomb_Handling_Device>())
			.AddIngredient<aDarksteelAlloy>(15)
			.AddTile(TileID.Anvils)
			.Register();

			Recipe.Create(TileItem.ItemType<Ashen_Dungeon_Chest>(), 10)
			.AddIngredient<Ashen_Key>()
			.AddIngredient(ItemID.Chest, 10)
			.AddTile(TileID.Anvils)
			.Register();

			Recipe.Create(TileItem.ItemType<Brine_Dungeon_Chest>(), 10)
			.AddIngredient<Brine_Key>()
			.AddIngredient(ItemID.Chest, 10)
			.AddTile(TileID.Anvils)
			.Register();

			Recipe.Create(TileItem.ItemType<Defiled_Dungeon_Chest>(), 10)
			.AddIngredient<Defiled_Key>()
			.AddIngredient(ItemID.Chest, 10)
			.AddTile(TileID.Anvils)
			.Register();

			Recipe.Create(TileItem.ItemType<Riven_Dungeon_Chest>(), 10)
			.AddIngredient<Riven_Key>()
			.AddIngredient(ItemID.Chest, 10)
			.AddTile(TileID.Anvils)
			.Register();

			SetThoriumStaticDefaults();
		}
		[JITWhenModsEnabled("ThoriumMod")]
		static void AddThoriumRecipeGroups() {
			RecipeGroup.recipeGroups[GemPhasebladeRecipeGroupID].ValidItems.Add(ItemType<CyanPhaseblade>());
			RecipeGroup.recipeGroups[GemPhasebladeRecipeGroupID].ValidItems.Add(ItemType<PinkPhaseblade>());
		}
		[JITWhenModsEnabled(nameof(Fargowiltas))]
		static void SetFargosStaticDefaults() {
			OriginsSets.NPCs.TargetDummies[NPCType<Fargowiltas.Content.NPCs.SuperDummyNPC>()] = true;

			Paintings[ItemType<EchPainting>()] = true;
			Paintings[ItemType<WiresPainting>()] = true;

			GetInstance<AmalgamatedSpiritBuff>().NPCTypes += () => [NPCType<Etherealizer>()];
		}
		[JITWhenModsEnabled(nameof(Fargowiltas))]
		static void AddFargosRecipes() {
			#region Banners
			if (FargoServerConfig.Instance.BannerRecipes) {
				Recipe.Create(ItemType<Ashen_Key>())
					.AddRecipeGroup("Origins:AnyAshenBanner", 10)
					.AddCondition(Condition.Hardmode)
					.AddTile(TileID.Solidifier)
					.DisableDecraft()
					.Register();
				Recipe.Create(ItemType<Brine_Key>())
				   .AddRecipeGroup("Origins:AnyBrineBanner", 10)
				   .AddCondition(Condition.Hardmode)
				   .AddTile(TileID.Solidifier)
				   .DisableDecraft()
				   .Register();
				Recipe.Create(ItemType<Defiled_Key>())
					.AddRecipeGroup("Origins:AnyDefiledBanner", 10)
					.AddCondition(Condition.Hardmode)
					.AddTile(TileID.Solidifier)
					.DisableDecraft()
					.Register();
				Recipe.Create(ItemType<Riven_Key>())
					.AddRecipeGroup("Origins:AnyRivenBanner", 10)
					.AddCondition(Condition.Hardmode)
					.AddTile(TileID.Solidifier)
					.DisableDecraft()
					.Register();

				Recipe.Create(ItemID.MeatGrinder)
					.AddRecipeGroup("Origins:AnyAshenBanner", 5)
					.AddCondition(Condition.Hardmode)
					.AddTile(TileID.Solidifier)
					.DisableDecraft()
					.Register();
				Recipe.Create(ItemID.MeatGrinder)
					.AddRecipeGroup("Origins:AnyDefiledBanner", 5)
					.AddCondition(Condition.Hardmode)
					.AddTile(TileID.Solidifier)
					.DisableDecraft()
					.Register();
				Recipe.Create(ItemID.MeatGrinder)
					.AddRecipeGroup("Origins:AnyRivenBanner", 5)
					.AddCondition(Condition.Hardmode)
					.AddTile(TileID.Solidifier)
					.DisableDecraft()
					.Register();
			}
			#endregion
			#region Container/Grab Bag Recipes
			if (FargoServerConfig.Instance.ContainerRecipes) {
				#region Keys
				Recipe.Create(ItemType<Star_Soldier_Summon_Item>())
					.AddIngredient(ItemID.Ectoplasm, 20)
					.AddIngredient(ItemType<Ashen_Key>())
					.AddCondition(Condition.DownedPlantera)
					.AddTile(TileID.MythrilAnvil)
					.DisableDecraft()
					.Register();
				Recipe.Create(ItemType<The_Foot>())
					.AddIngredient(ItemID.Ectoplasm, 20)
					.AddIngredient(ItemType<Brine_Key>())
					.AddCondition(Condition.DownedPlantera)
					.AddTile(TileID.MythrilAnvil)
					.DisableDecraft()
					.Register();
				Recipe.Create(ItemType<Missing_File>())
					.AddIngredient(ItemID.Ectoplasm, 20)
					.AddIngredient(ItemType<Defiled_Key>())
					.AddCondition(Condition.DownedPlantera)
					.AddTile(TileID.MythrilAnvil)
					.DisableDecraft()
					.Register();
				Recipe.Create(ItemType<Plasma_Cutter>())
					.AddIngredient(ItemID.Ectoplasm, 20)
					.AddIngredient(ItemType<Riven_Key>())
					.AddCondition(Condition.DownedPlantera)
					.AddTile(TileID.MythrilAnvil)
					.DisableDecraft()
					.Register();
				Recipe.Create(ItemType<The_Calibrator>())
					.AddIngredient(ItemID.HallowedKey)
					.AddIngredient(ItemID.Ectoplasm, 20)
					.AddCondition(Condition.DownedPlantera)
					.AddTile(TileID.MythrilAnvil)
					.DisableDecraft()
					.Register();
				#endregion
				#region Crates
				CrateRecipe(ItemType<Cyah_Nara>(), crate: ItemID.WoodenCrate, crateHard: ItemID.WoodenCrateHard, crateAmount: 3);
				CrateRecipe(ItemType<Bang_Snap>(), 50, ItemID.WoodenCrate, ItemID.WoodenCrateHard);
				CrateRecipe(ItemType<Woodsprite_Staff>(), crate: ItemID.WoodenCrate, crateHard: ItemID.WoodenCrateHard, crateAmount: 3);

				CrateRecipe(ItemType<Boiler>(), crate: ItemID.LavaCrate, crateHard: ItemID.LavaCrateHard, extraItem: ItemID.ShadowKey);
				CrateRecipe(ItemType<Firespit>(), crate: ItemID.LavaCrate, crateHard: ItemID.LavaCrateHard, extraItem: ItemID.ShadowKey);
				CrateRecipe(ItemType<Dragons_Breath>(), crate: ItemID.LavaCrate, crateHard: ItemID.LavaCrateHard, crateAmount: 3, extraItem: ItemID.ShadowKey);
				CrateRecipe(ItemType<Hand_Grenade_Launcher>(), crate: ItemID.LavaCrate, crateHard: ItemID.LavaCrateHard, extraItem: ItemID.ShadowKey);

				CrateRecipe(ItemType<Cryostrike>(), crate: ItemID.FrozenCrate, crateHard: ItemID.FrozenCrateHard);

				CrateRecipe(ItemType<Bomb_Charm>(), crate: ItemID.GoldenCrate, crateHard: ItemID.GoldenCrateHard);
				CrateRecipe(ItemType<Beginners_Tome>(), crate: ItemID.GoldenCrate, crateHard: ItemID.GoldenCrateHard, crateAmount: 3);
				CrateRecipe(ItemType<Nitro_Crate>(), crate: ItemID.GoldenCrate, crateHard: ItemID.GoldenCrateHard, crateAmount: 3);
				CrateRecipe(ItemType<Broken_Terratotem>(), crate: ItemID.GoldenCrate, crateHard: ItemID.GoldenCrateHard);
				CrateRecipe(ItemType<Magic_Tripwire>(), crate: ItemID.GoldenCrate, crateHard: ItemID.GoldenCrateHard, crateAmount: 3);
				CrateRecipe(ItemType<Trap_Charm>(), crate: ItemID.GoldenCrate, crateHard: ItemID.GoldenCrateHard, crateAmount: 3);

				CrateRecipe(ItemType<Tones_Of_Agony>(), crate: ItemID.DungeonFishingCrate, crateHard: ItemID.DungeonFishingCrateHard, extraItem: ItemID.GoldenKey);
				CrateRecipe(ItemType<Asylum_Whistle>(), crate: ItemID.DungeonFishingCrate, crateHard: ItemID.DungeonFishingCrateHard, crateAmount: 3, extraItem: ItemID.GoldenKey);
				CrateRecipe(ItemType<Bomb_Launcher>(), crate: ItemID.DungeonFishingCrate, crateHard: ItemID.DungeonFishingCrateHard, extraItem: ItemID.GoldenKey);
				CrateRecipe(ItemType<Bomb_Handling_Device>(), crate: ItemID.DungeonFishingCrate, crateHard: ItemID.DungeonFishingCrateHard, extraItem: ItemID.GoldenKey);

				CrateRecipe(ItemType<Desert_Crown>(), crate: ItemID.OasisCrate, crateHard: ItemID.OasisCrateHard);

				CrateRecipe(ItemType<Messy_Leech>(), crate: ItemID.JungleFishingCrate, crateHard: ItemID.JungleFishingCrateHard);

				CrateRecipe(ItemType<Stone_Mask>(), crate: ItemID.OceanCrate, crateHard: ItemID.OceanCrateHard);

				CrateRecipe(GetInstance<Brine_Crates>(), ItemType<Huff_Puffer_Bait>(), crateAmount: 3);

				CrateRecipe(ItemType<Knee_Slapper>(), crateHard: GetInstance<Defiled_Crates>().GetItem(HardmodeVariant.Hardmode).Type, crateAmount: 3);
				CrateRecipe(GetInstance<Defiled_Crates>(), ItemType<Manasynk>(), crateAmount: 3);
				CrateRecipe(GetInstance<Defiled_Crates>(), ItemType<Kruncher>(), crateAmount: 3);
				CrateRecipe(GetInstance<Defiled_Crates>(), ItemType<Dim_Starlight>(), crateAmount: 3);
				CrateRecipe(GetInstance<Defiled_Crates>(), ItemType<Monolith_Rod>(), crateAmount: 3);
				CrateRecipe(GetInstance<Defiled_Crates>(), ItemType<Krakram>(), crateAmount: 3);
				CrateRecipe(GetInstance<Defiled_Crates>(), ItemType<Suspicious_Looking_Pebble>(), crateAmount: 3);

				CrateRecipe(ItemType<Scabcoral_Lyre>(), crateHard: GetInstance<Riven_Crates>().GetItem(HardmodeVariant.Hardmode).Type, crateAmount: 3);
				CrateRecipe(GetInstance<Riven_Crates>(), ItemType<Ocotoral_Bud>(), crateAmount: 3);
				CrateRecipe(GetInstance<Riven_Crates>(), ItemType<Riven_Splitter>(), crateAmount: 3);
				CrateRecipe(GetInstance<Riven_Crates>(), ItemType<Amebolize_Incantation>(), crateAmount: 3);
				CrateRecipe(GetInstance<Riven_Crates>(), ItemType<Splitsplash>(), crateAmount: 3);
				CrateRecipe(GetInstance<Riven_Crates>(), ItemType<Riverang>(), crateAmount: 3);
				CrateRecipe(GetInstance<Riven_Crates>(), ItemType<Amoeba_Toy>(), crateAmount: 3);
				CrateRecipe(GetInstance<Riven_Crates>(), ItemType<Primordial_Soup>(), crateAmount: 3);
				#endregion
				Recipe.Create(ItemType<Surveysprout_Item>(), 3)
				.AddIngredient(ItemID.HerbBag)
				.AddTile(TileID.WorkBenches)
				.Register();
				Recipe.Create(ItemType<Wilting_Rose_Item>(), 3)
				.AddIngredient(ItemID.HerbBag)
				.AddTile(TileID.WorkBenches)
				.Register();
				Recipe.Create(ItemType<Wrycoral_Item>(), 3)
				.AddIngredient(ItemID.HerbBag)
				.AddTile(TileID.WorkBenches)
				.Register();
			}
			#endregion
			#region Misc
			if (FargoServerConfig.Instance.MiscRecipes) {
				Recipe.Create(ItemType<Chambersite_Item>(), 5)
				.AddIngredient<Chambersite_Bunny_Item>()
				.AddTile(TileID.Solidifier)
				.Register();
				Recipe.Create(ItemType<Chambersite_Item>(), 5)
				.AddIngredient<Chambersite_Squirrel_Item>()
				.AddTile(TileID.Solidifier)
				.Register();
			}
			#endregion

			SetFargosStaticDefaults();
		}
		static void CrateRecipe(int result, int resultAmount = 1, int crate = 0, int crateHard = 0, int crateAmount = 1, int extraItem = 0, params Condition[] conditions) {
			if (crate > 0) {
				Recipe r = Recipe.Create(result, resultAmount)
				.AddIngredient(crate, crateAmount);
				if (extraItem > 0) r.AddIngredient(extraItem);
				r.AddTile(TileID.WorkBenches);
				foreach (Condition con in conditions) r.AddCondition(con);
				r.DisableDecraft()
				.Register();
			}
			if (crateHard > 0) {
				Recipe r = Recipe.Create(result, resultAmount)
				.AddIngredient(crateHard, crateAmount);
				if (extraItem > 0) r.AddIngredient(extraItem);
				r.AddTile(TileID.WorkBenches);
				foreach (Condition con in conditions) r.AddCondition(con);
				r.DisableDecraft()
				.Register();
			}
		}
		static void CrateRecipe(IFishingCrateSet crateSet, int result, int resultAmount = 1, int crateAmount = 1, int extraItem = 0, params Condition[] conditions) {
			foreach (ModItem item in crateSet.GetItems()) {
				Recipe r = Recipe.Create(result, resultAmount)
				.AddIngredient(item, crateAmount);
				if (extraItem > 0) r.AddIngredient(extraItem);
				r.AddTile(TileID.WorkBenches);
				foreach (Condition con in conditions) r.AddCondition(con);
				r.DisableDecraft()
				.Register();
			}
		}
		public static void AddItemsToGroup(RecipeGroup group, params bool[] items) {
			for (int i = 0; i < items.Length; i++) {
				if (items[i]) group.ValidItems.Add(i);
			}
		}
		public static RecipeGroup GetGroup(string key) => RecipeGroup.recipeGroups[RecipeGroup.recipeGroupIDs[key]];
		[JITWhenModsEnabled("MagicStorage")]
		static void AddMagicStorageGroups() {
			AddItemsToGroup(GetGroup("MagicStorage:AnySnowBiomeBlock"), ModCompatSets.AnySnowBiomeTiles);
			AddItemsToGroup(GetGroup("MagicStorage:AnyDemonAltar"), ModCompatSets.AnyFakeDemonAltars);
			AddItemsToGroup(GetGroup("MagicStorage:AnyChest"), ModCompatSets.AnyChests);
			AddItemsToGroup(GetGroup("MagicStorage:AnyWorkBench"), ModCompatSets.AnyWorkBenches);
			AddItemsToGroup(GetGroup("MagicStorage:AnySink"), ModCompatSets.AnySinks);
			AddItemsToGroup(GetGroup("MagicStorage:AnyTable"), ModCompatSets.AnyTables);
			AddItemsToGroup(GetGroup("MagicStorage:AnyBookcase"), ModCompatSets.AnyBookcases);
			AddItemsToGroup(GetGroup("MagicStorage:AnyCampfire"), ModCompatSets.AnyCampfires);
		}
		[JITWhenModsEnabled(nameof(Fargowiltas))]
		static void AddFargosGroups() {
			static int GetBanner(int npc, bool item = false) {
				int banner = Item.NPCtoBanner(npc);
				if (item) return Item.BannerToItem(banner);
				else return banner;
			}
			int[] bannedBanners = [
				GetBanner(NPCID.PigronHallow),
				GetBanner(NPCID.DesertGhoul),
				GetBanner(NPCID.Zombie)
			];

			RecipeGroup brineGroup = new(() => Language.GetTextValue("Mods.Origins.RecipeGroups.AnyBanner", Language.GetTextValue("Mods.Origins.Biomes.Brine_Pool.DisplayName")), [ItemID.IronPickaxe]);
			RecipeGroup ashenGroup = new(() => Language.GetTextValue("Mods.Origins.RecipeGroups.AnyBanner", Language.GetTextValue("Mods.Origins.Biomes.Ashen_Biome.DisplayName")), [ItemID.IronPickaxe]);
			RecipeGroup defiledGroup = new(() => Language.GetTextValue("Mods.Origins.RecipeGroups.AnyBanner", Language.GetTextValue("Mods.Origins.Biomes.Defiled_Wastelands.DisplayName")), [ItemID.IronPickaxe]);
			RecipeGroup rivenGroup = new(() => Language.GetTextValue("Mods.Origins.RecipeGroups.AnyBanner", Language.GetTextValue("Mods.Origins.Biomes.Riven_Hive.DisplayName")), [ItemID.IronPickaxe]);
			brineGroup.ValidItems.Remove(ItemID.IronPickaxe);
			ashenGroup.ValidItems.Remove(ItemID.IronPickaxe);
			defiledGroup.ValidItems.Remove(ItemID.IronPickaxe);
			rivenGroup.ValidItems.Remove(ItemID.IronPickaxe);
			bool AllowedBanner(int type, RecipeGroup group) {
				int banner = GetBanner(type);
				bool ban = banner > 0;
				if (!(GetBanner(type) > 0)) return false;
				if (bannedBanners.Contains(GetBanner(type))) return false;
				return !group.ValidItems.Contains(GetBanner(type, true));
			}
			for (int i = 0; i < NPCID.Sets.AllNPCs.Length; i++) {
				NPC npc = ContentSamples.NpcsByNetId[i];

				switch (npc?.ModNPC) {
					case IBrinePoolNPC: {
						if (AllowedBanner(i, brineGroup))
							brineGroup.ValidItems.Add(GetBanner(i, true));
						break;
					}
					case IAshenEnemy: {
						if (AllowedBanner(i, ashenGroup))
							ashenGroup.ValidItems.Add(GetBanner(i, true));
						break;
					}
					case IDefiledEnemy: {
						if (AllowedBanner(i, defiledGroup))
							defiledGroup.ValidItems.Add(GetBanner(i, true));
						break;
					}
					case IRivenEnemy: {
						if (AllowedBanner(i, rivenGroup))
							rivenGroup.ValidItems.Add(GetBanner(i, true));
						break;
					}
				}
			}
			brineGroup.IconicItemId = brineGroup.ValidItems.First();
			ashenGroup.IconicItemId = ashenGroup.ValidItems.First();
			defiledGroup.IconicItemId = defiledGroup.ValidItems.First();
			rivenGroup.IconicItemId = rivenGroup.ValidItems.First();
			RecipeGroup.RegisterGroup("Origins:AnyBrineBanner", brineGroup);
			RecipeGroup.RegisterGroup("Origins:AnyAshenBanner", ashenGroup);
			RecipeGroup.RegisterGroup("Origins:AnyDefiledBanner", defiledGroup);
			RecipeGroup.RegisterGroup("Origins:AnyRivenBanner", rivenGroup);

			bool BannerCheck(int type, RecipeGroup group) {
				if (!(GetBanner(type) > 0)) return false;
				if (bannedBanners.Contains(GetBanner(type))) return false;

				NPC npc = ContentSamples.NpcsByNetId[type];
				if (npc?.ModNPC is null) return false;
				return npc.ModNPC.Mod is Origins && !group.ValidItems.Contains(GetBanner(type, true));
			}
			RecipeGroup corrupt = GetGroup("Fargowiltas:AnyCorrupts");
			RecipeGroup crimson = GetGroup("Fargowiltas:AnyCrimsons");
			foreach (int npc in CorruptGlobalNPC.NPCTypes) {
				if (BannerCheck(npc, corrupt)) {
					int item = GetBanner(npc, true);
					corrupt.ValidItems.Add(item);
				}
			}
			foreach (int npc in CrimsonGlobalNPC.NPCTypes) {
				if (BannerCheck(npc, crimson)) {
					int item = GetBanner(npc, true);
					crimson.ValidItems.Add(item);
				}
			}
		}
		[JITWhenModsEnabled(nameof(Avalon))]
		static void SetAvalonStaticDefaults() {
			#region NPCs
			AvalonSets.NPCSets.NoAcidDamage[NPCType<Cellarkeep>()] = true;
			AvalonSets.NPCSets.NoAcidDamage[NPCType<Catacomb_Clearer>()] = true;
			AvalonSets.NPCSets.NoAcidDamage[NPCType<Etherealizer>()] = true;

			foreach (Enchanted_Fiberglass_Slime slime in Origins.instance.GetContent<Enchanted_Fiberglass_Slime>())
				AvalonSets.NPCSets.Slimes[slime.Type] = true;
			AvalonSets.NPCSets.Slimes[NPCType<Slime_Worm_Head>()] = true;
			AvalonSets.NPCSets.Slimes[NPCType<Amebic_Slime>()] = true;

			AvalonSets.NPCSets.Earthen[NPCType<Abandoned_Bomb>()] = true;
			AvalonSets.NPCSets.Earthen[NPCType<Creme_Filled_Bat>()] = true;

			AvalonSets.NPCSets.Flyer[NPCType<Felnum_Einheri>()] = true;
			AvalonSets.NPCSets.Flyer[NPCType<Felnum_Guardian>()] = true;
			AvalonSets.NPCSets.Flyer[NPCType<Cloud_Elemental>()] = true;

			AvalonSets.NPCSets.Frozen[NPCType<Defiled_Pigron>()] = true;
			AvalonSets.NPCSets.Frozen[NPCType<Riven_Pigron>()] = true;

			AvalonSets.NPCSets.Toxic[NPCType<Brine_Latcher>()] = true;
			AvalonSets.NPCSets.Toxic[NPCType<Shotgunfish>()] = true;
			AvalonSets.NPCSets.Toxic[NPCType<Nasty_Crawdad>()] = true;
			AvalonSets.NPCSets.Toxic[NPCType<Sea_Dragon>()] = true;
			AvalonSets.NPCSets.Toxic[NPCType<Carpalfish>()] = true;
			AvalonSets.NPCSets.Toxic[NPCType<Brine_Serpent_Head>()] = true;
			AvalonSets.NPCSets.Toxic[NPCType<King_Crab>()] = true;
			AvalonSets.NPCSets.Toxic[NPCType<Mildew_Creeper>()] = true;

			AvalonSets.NPCSets.Undead[NPCType<Conehead_Zombie>()] = true;
			AvalonSets.NPCSets.Undead[NPCType<Graveshield_Zombie>()] = true;
			AvalonSets.NPCSets.Undead[NPCType<Buckethead_Zombie>()] = true;
			AvalonSets.NPCSets.Undead[NPCType<Catacomb_Clearer>()] = true;
			AvalonSets.NPCSets.Undead[NPCType<Etherealizer>()] = true;
			AvalonSets.NPCSets.Undead[NPCType<Power_Suit_Zombie>()] = true;
			AvalonSets.NPCSets.Undead[NPCType<Shattered_Mummy>()] = true;
			AvalonSets.NPCSets.Undead[NPCType<Riven_Mummy>()] = true;
			foreach (Gas_Mask_Zombie zombie in Origins.instance.GetContent<Gas_Mask_Zombie>())
				AvalonSets.NPCSets.Undead[zombie.Type] = true;

			AvalonSets.NPCSets.Wicked[NPCType<BlotopusNPC>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Optiphage>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Cranivore>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Cannihound>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Pinwheel>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Robot_Penguin>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Barnacle_Bunny>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Riven_Penguin>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Scraptooth>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Bottomfeeder>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Crimbrain>()] = true;
			foreach (Cartwheeler cartwheeler in Origins.instance.GetContent<Cartwheeler>())
				AvalonSets.NPCSets.Wicked[cartwheeler.Type] = true;

			AvalonSets.NPCSets.Wicked[NPCType<Wind_Pail>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Reject_1>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Reject_2>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Reject_3>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Repairboy>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Packhunter>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Springjumper>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Defensive_Turret>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Fearmaker>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Hammerhand>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Scrapyard_Stryder>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Oil_Ghoul>()] = true;
			for (int i = NPCID.Count; i < NPCLoader.NPCCount; i++) {
				ModNPC npc = NPCLoader.GetNPC(i);
				if (npc.Banner == NPCType<Defiled_Banner_NPC>() && !(npc.NPC.boss || NPCID.Sets.ShouldBeCountedAsBoss[i]) && npc is not Defiled_Swarmer) {
					AvalonSets.NPCSets.Wicked[i] = true;
				}
			}
			AvalonSets.NPCSets.Wicked[NPCType<Defiled_Pigron>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Aqueoua>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Shelly_Aqueoua>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Goo_Wall>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Amebic_Slime>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Riven_Pigron>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Trijaw_Shark>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Riven_Mummy>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Torn_Ghoul>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Trash_Compactor_Mimic>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Enchanted_Trident>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Defiled_Mimic>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Cleaver_Head>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Pustule_Jelly>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Barnacle_Mound>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Savage_Whip>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Ancient_Riven_Fighter>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Riven_Fighter>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Spider_Amoeba>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Spider_Amoeba_Wall>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Rivenator_Head>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Flagellant>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Barnacleback>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Amoebeye>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Single_Cellular_Nautilus>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Riven_Mimic>()] = true;
			AvalonSets.NPCSets.Wicked[NPCType<Malfunctioning_Missile>()] = true;
			#endregion
			#region Projectiles
			AvalonSets.ProjectileSets.MinionProjectiles[Shimmer_Guardian_Shard.ID] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[ProjectileType<Broken_Terratotem_Mask_Small>()] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[ProjectileType<Broken_Terratotem_Mask_Medium>()] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[ProjectileType<Broken_Terratotem_Mask_Big>()] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[ProjectileType<Terratotem_Mask_Small>()] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[ProjectileType<Terratotem_Mask_Medium>()] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[ProjectileType<Terratotem_Mask_Big>()] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[Sand_Elemental_Sand.ID] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[Fresh_Meat_Dog.ID] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[ProjectileType<Friendly_Guardian_P>()] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[ProjectileType<Rotting_Worm_Body>()] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[ProjectileType<Rotting_Worm_Tail>()] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[ProjectileType<Smart_Turret_Canister_P>()] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[ProjectileType<Sunflower_Sunny_P>()] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[ProjectileType<Vampire_Sunflower_P>()] = true;
			AvalonSets.ProjectileSets.MinionProjectiles[ProjectileType<Woodsprite_Lifesteal>()] = true;

			AvalonSets.ProjectileSets.TrapProjectiles[ProjectileType<Potato_Mine_Melee_Explosion>()] = true;
			#endregion
			#region Items
			AvalonHerbology.PotionIds.AddRange([
				ItemType<Absorption_Potion>(), ItemType<Ambition_Potion>(), ItemType<Antisolve_Potion>(), ItemType<Fervor_Potion>(), ItemType<Focus_Potion>(),
				ItemType<Greater_Summoning_Potion>(), ItemType<Protean_Potion>(), ItemType<Purification_Potion>()
			]);

			AvalonHerbology.HerbIdByLargeHerbId.Add(ItemType<Wilting_Rose_Item>(), ItemType<Wilting_Rose_Item>());
			AvalonHerbology.HerbIdByLargeHerbId.Add(ItemType<Wrycoral_Item>(), ItemType<Wrycoral_Item>());
			AvalonHerbology.HerbIdByLargeHerbId.Add(ItemType<Surveysprout_Item>(), ItemType<Surveysprout_Item>());
			AvalonHerbology.LargeHerbIdByLargeHerbSeedId.Add(ItemType<Wilting_Rose_Seeds>(), ItemType<Wilting_Rose_Item>());
			AvalonHerbology.LargeHerbIdByLargeHerbSeedId.Add(ItemType<Surveysprout_Seeds>(), ItemType<Surveysprout_Item>());
			AvalonHerbology.LargeHerbSeedIdByHerbId.Add(ItemType<Wilting_Rose_Item>(), ItemType<Wilting_Rose_Seeds>());
			AvalonHerbology.LargeHerbSeedIdByHerbId.Add(ItemType<Surveysprout_Item>(), ItemType<Surveysprout_Seeds>());
			AvalonHerbology.LargeHerbSeedIdByHerbSeedId.Add(ItemType<Wilting_Rose_Seeds>(), ItemType<Wilting_Rose_Seeds>());
			AvalonHerbology.LargeHerbSeedIdByHerbSeedId.Add(ItemType<Surveysprout_Seeds>(), ItemType<Surveysprout_Seeds>());
			#endregion
		}
	}
	public interface ICustomWikiDestination {
		string WikiPageName { get; }
	}
	[ExtendsFromMod("ThoriumMod")]
	public class OriginsThoriumPlayer : ModPlayer {
		public bool altEmpowerment = false;
		public override void ResetEffects() {
			altEmpowerment = false;
		}
	}
	public interface IBardDamageClassOverride {
		DamageClass DamageType { get; }
	}
	public enum BossEntryType {
		Boss,
		MiniBoss,
		Invasion
	}
	public interface IBossChecklistEntry {
		string BossName { get; }
		bool HasBossEntry { get => true; }
		float BossEntryPosition { get; }
		BossEntryType BossEntryType { get => BossEntryType.Boss; }
		bool DownedCondition { get; }
		int EnemyType { get => 0; }
		List<int> EnemyTypes { get => new() { EnemyType }; }
		Dictionary<string, object> BossEntryInfo { get; }
	}
	public enum BossTitleType {
		Vanilla,
		Modded,
		SuperBoss
	}
	public interface IBossTitleInfo {
		bool HasTitle { get => true; }
		string TitleText { get; }
		/// <summary>
		/// The alpha isn't used
		/// </summary>
		Color? TitleColor { get => null; }
		BossTitleType TitleType { get => BossTitleType.Modded; }
	}
	[ReinitializeDuringResizeArrays]
	public class ModCompatSets {
		public static bool[] AnySnowBiomeTiles { get; } = ItemID.Sets.Factory.CreateBoolSet();
		public static bool[] AnyFakeDemonAltars { get; } = ItemID.Sets.Factory.CreateBoolSet();
		public static bool[] AnyChests { get; } = ItemID.Sets.Factory.CreateBoolSet();
		public static bool[] AnyWorkBenches { get; } = ItemID.Sets.Factory.CreateBoolSet();
		public static bool[] AnySinks { get; } = ItemID.Sets.Factory.CreateBoolSet();
		public static bool[] AnyTables { get; } = ItemID.Sets.Factory.CreateBoolSet();
		public static bool[] AnyBookcases { get; } = ItemID.Sets.Factory.CreateBoolSet();
		public static bool[] AnyCampfires { get; } = ItemID.Sets.Factory.CreateBoolSet();
		public static float[] EnergizedHealthMultiplier { get; } = NPCID.Sets.Factory.CreateFloatSet(1f);
		public static (int Bag, int Trophy, int Energizer)[] EnergizedBossItems { get; } = NPCID.Sets.Factory.CreateCustomSet((0, 0, 0));
	}
}
