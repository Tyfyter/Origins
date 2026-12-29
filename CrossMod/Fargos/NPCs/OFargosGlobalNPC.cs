using AltLibrary.Common.AltBiomes;
using AltLibrary.Common.Conditions;
using Fargowiltas.Content.Items.Summons.Deviantt;
using Fargowiltas.Content.NPCs.DevianttNPC;
using Fargowiltas.Content.NPCs.LumberJackNPC;
using Origins.CrossMod.Fargos.Items;
using Origins.Items.Weapons.Ammo;
using Origins.Tiles;
using Origins.Tiles.Ashen;
using Origins.Tiles.Defiled;
using Origins.Tiles.Other;
using Origins.Tiles.Riven;
using Origins.World;
using Origins.World.BiomeData;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Origins.CrossMod.Fargos.NPCs {
	[ExtendsFromMod(nameof(Fargowiltas))]
	public class OFargosGlobalNPC : GlobalNPC {
		public override void ModifyShop(NPCShop shop) {
			List<Condition> GetConditions(IEnumerable<Condition> cons, Func<Condition, bool> exclude = null) {
				List<Condition> conditions = [];
				exclude ??= _ => false;
				foreach (Condition con in cons) {
					if (exclude(con)) continue;
					conditions.Add(con);
				}
				return conditions;
			}
			if (Fargowiltas.Common.Configs.FargoServerConfig.Instance.NPCSales) {
				switch (shop.NpcType) {
					case NPCID.Steampunker: {
						NPCShop.Entry purpEntry = shop.Entries.FirstOrDefault(entry => !entry.Disabled && entry.Item.type == ItemID.PurpleSolution && entry.Conditions.Contains(ShopConditions.GetWorldEvilCondition<CrimsonAltBiome>()));
						if (purpEntry != default) {
							List<Condition> cons = GetConditions(purpEntry.Conditions, con => con == ShopConditions.GetWorldEvilCondition<CrimsonAltBiome>());
							cons.Add(ShopConditions.GetWorldEvilCondition<CorruptionAltBiome>().Not());
							purpEntry.Disable();
							shop.Add(ItemID.PurpleSolution, cons.ToArray());
						}
						NPCShop.Entry redEntry = shop.Entries.FirstOrDefault(entry => !entry.Disabled && entry.Item.type == ItemID.RedSolution && entry.Conditions.Contains(ShopConditions.GetWorldEvilCondition<CorruptionAltBiome>()));
						if (redEntry != default) {
							List<Condition> cons = GetConditions(redEntry.Conditions, con => con == ShopConditions.GetWorldEvilCondition<CorruptionAltBiome>());
							cons.Add(ShopConditions.GetWorldEvilCondition<CrimsonAltBiome>().Not());
							redEntry.Disable();
							shop.Add(ItemID.RedSolution, cons.ToArray());
						}
						shop.Add<Gray_Solution>(ShopConditions.GetWorldEvilCondition<Defiled_Wastelands_Alt_Biome>().Not(), Condition.InGraveyard);
						shop.Add<Teal_Solution>(ShopConditions.GetWorldEvilCondition<Riven_Hive_Alt_Biome>().Not(), Condition.InGraveyard);
						shop.Add<Orange_Solution>(ShopConditions.GetWorldEvilCondition<Ashen_Alt_Biome>().Not(), Condition.InGraveyard);
						break;
					}

					case NPCID.DyeTrader: {
						if (shop.NpcType == NPCID.Dryad && shop.TryGetEntry(ItemID.StrangePlant4, out NPCShop.Entry plant)) {
							shop.InsertAfter(plant, new(TileItem.Get<Stardust_Strange_Plant>().Type) { shopCustomPrice = Item.buyPrice(gold: 20) }, Condition.Hardmode);
						}
						break;
					}
				}
			}

			if (shop.NpcType == ModContent.NPCType<LumberJack>() && shop.TryGetEntry(ItemID.Shadewood, out NPCShop.Entry shadewood)) {
				shop.InsertAfter(shadewood, new(ModContent.ItemType<Endowood_Item>()) { shopCustomPrice = Item.buyPrice(copper: 15) }, LumberJack.OwnsRegionalWood(ModContent.ItemType<Endowood_Item>()));
				shop.InsertAfter(shadewood, new(ModContent.ItemType<Marrowick_Item>()) { shopCustomPrice = Item.buyPrice(copper: 15) }, LumberJack.OwnsRegionalWood(ModContent.ItemType<Marrowick_Item>()));
				shop.InsertAfter(shadewood, new(ModContent.ItemType<Artifiber_Item>()) { shopCustomPrice = Item.buyPrice(copper: 15) }, LumberJack.OwnsRegionalWood(ModContent.ItemType<Artifiber_Item>()));
			}

			if (shop.NpcType == ModContent.NPCType<Deviantt>()) {
				if (shop.TryGetEntry(ModContent.ItemType<CorruptChest>(), out NPCShop.Entry corruptChest) && shop.TryGetEntry(ModContent.ItemType<HallowChest>(), out NPCShop.Entry hallowChest)) {
					Func<bool> predicate = corruptChest.Conditions.FirstOrDefault()?.Predicate ?? (() => true);
					bool evilMimicCon() => Main.hardMode && (predicate() || ProgressFlags.DownedDefiledMimic.IsSet || ProgressFlags.DownedRivenMimic.IsSet || ProgressFlags.DownedTrashCompactorMimic.IsSet);
					corruptChest.Disable();
					shop.GetEntry(ModContent.ItemType<CrimsonChest>()).Disable();

					shop.InsertAfter(hallowChest, new(ModContent.ItemType<CorruptChest>()) { shopCustomPrice = Item.buyPrice(gold: 30) }, new Condition("Mods.Fargowiltas.Conditions.MimicCorruptDown", evilMimicCon));
					shop.InsertAfter(hallowChest, new(ModContent.ItemType<CrimsonChest>()) { shopCustomPrice = Item.buyPrice(gold: 30) }, new Condition("Mods.Fargowiltas.Conditions.MimicCrimsonDown", evilMimicCon));

					shop.InsertAfter(hallowChest, new(ModContent.ItemType<Defiled_Chest>()) { shopCustomPrice = Item.buyPrice(gold: 30) }, new Condition("Mods.Origins.Conditions.DownedDefiledMimic", evilMimicCon));
					shop.InsertAfter(hallowChest, new(ModContent.ItemType<Riven_Chest>()) { shopCustomPrice = Item.buyPrice(gold: 30) }, new Condition("Mods.Origins.Conditions.DownedRivenMimic", evilMimicCon));
					shop.InsertAfter(hallowChest, new(ModContent.ItemType<Suspicious_Trash_Compactor>()) { shopCustomPrice = Item.buyPrice(gold: 30) }, new Condition("Mods.Origins.Conditions.DownedTrashCompactorMimic", evilMimicCon));
				}

				if (shop.TryGetEntry(ModContent.ItemType<HeartChocolate>(), out NPCShop.Entry heartChocolate) && shop.TryGetEntry(ModContent.ItemType<ClownLicense>(), out NPCShop.Entry clownLicense)) {
					Func<bool> predicate = heartChocolate.Conditions.FirstOrDefault()?.Predicate ?? (() => true);
					bool nymphCon() => predicate() || ProgressFlags.DownedFaeNymph;
					heartChocolate.Disable();
					shop.InsertAfter(clownLicense, new Item(ModContent.ItemType<HeartChocolate>()) { shopCustomPrice = Item.buyPrice(gold: 10) }, new Condition("Mods.Fargowiltas.Conditions.NymphDown", nymphCon));
				}

				shop.InsertAfter<High_Powered_Green_Laser>(ModContent.ItemType<DilutedRainbowMatter>(), ProgressFlags.DownedHA24);
				shop.InsertAfter<Mech_Figurine>(ModContent.ItemType<DilutedRainbowMatter>(), ProgressFlags.DownedD2L2);
			}
		}
	}
}
