using Origins.Items.Accessories;
using Origins.Items.Armor.Laborer;
using Origins.Items.Materials;
using Origins.Items.Other.Consumables;
using Origins.Items.Other.Consumables.Food;
using Origins.Items.Other.Consumables.Medicine;
using Origins.Items.Tools;
using Origins.Items.Tools.Liquids;
using Origins.Items.Tools.Wiring;
using Origins.Items.Vanity.Dev.cher;
using Origins.Items.Vanity.Other.Sets.Jumpsuit;
using Origins.Items.Vanity.Other.Sets.PEE;
using Origins.Items.Weapons.Ammo;
using Origins.Items.Weapons.Ammo.Canisters;
using Origins.Items.Weapons.Demolitionist;
using Origins.Items.Weapons.Melee;
using Origins.Items.Weapons.Ranged;
using Origins.Items.Weapons.Summoner;
using Origins.LootConditions;
using Origins.Tiles;
using Origins.Tiles.Ashen;
using Origins.Tiles.Defiled;
using Origins.Tiles.Other;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Origins.Core;
public abstract class LootPool : ModType, IItemObtainabilityProvider {
	static Point? position;
	public static Point? CurrentPosition => position;
	protected string GetNestHierarchy() {
		Type type = GetType();
		string nests = "";
		while (type.IsNested) {
			type = type.DeclaringType;
			nests = $"{type.Name}.{nests}";
		}
		return nests;
	}
	public override string Name => GetNestHierarchy() + base.Name;
	readonly List<IItemDropRule> rules = [];
	bool? sequential = null;
	public bool Sequential {
		get => sequential ?? false;
		protected set {
			if (sequential.HasValue) throw new InvalidOperationException($"{nameof(Sequential)} can only be set in {nameof(SetStaticDefaults)}");
			sequential = value;
		}
	}
	public int sequenceIndex = 0;
	public void Resolve(Item[] chest, DropAttemptInfo info, bool selectRandomly = false, Point? position = null) {
		using ScopedOverride<Point?> pos = PotLootRule.OverridePosition(position);
		using ScopedOverride<Point?> _pos = new(ref LootPool.position, position);
		using Origins.ItemDropHandler _ = new((info, item, stack, _) => {
			for (int i = 0; i < chest.Length; i++) {
				switch (chest[i]?.IsAir) {
					case false:
					continue;
					case null:
					chest[i] = new();
					break;
				}
				chest[i].SetDefaults(item);
				chest[i].stack = stack;
				chest[i].Prefix(-1);
				break;
			}
		});
		Resolve(info, selectRandomly);
	}
	public void Resolve(DropAttemptInfo info, bool selectRandomly = false) {
		if (Sequential) {
			IItemDropRule rule;
			if (selectRandomly || info.npc is not null || info.item != ItemID.None) rule = Main.rand.Next(rules);
			else rule = rules[sequenceIndex++ % rules.Count];
			OriginExtensions.ResolveRule(rule, info);
			return;
		}
		foreach (IItemDropRule item in rules) {
			OriginExtensions.ResolveRule(item, info);
		}
	}
	public void ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo) {
		if (Sequential) ratesInfo.parentDroprateChance /= rules.Count;
		foreach (IItemDropRule item in rules) {
			item.ReportDroprates(drops, ratesInfo);
		}
	}
	protected sealed override void Register() {
		ModTypeLookup<LootPool>.Register(this);
	}
	public sealed override void SetupContent() {
		SetStaticDefaults();
		if (!sequential.HasValue) Sequential = sequential ?? false;
	}
	public abstract override void SetStaticDefaults();
	public void AddRule(IItemDropRule rule) {
		if (OriginSystem.HasSetupAllContent) throw new InvalidOperationException($"{nameof(AddRule)} can only be called during content setup");
		rules.Add(rule);
	}
	public IEnumerable<int> ProvideItemObtainability() {
		List<DropRateInfo> list = [];
		DebugConfig.SearchLootForObtainability(list, rules);
		return list.Select(rate => rate.itemId);
	}
	static Point GetPosition(DropAttemptInfo info) => position ?? info.npc?.Center.ToTileCoordinates() ?? info.player.Center.ToTileCoordinates();
	protected static readonly SurfaceCondition Surface;
	protected static readonly UndergroundCondition Underground;
	protected static readonly CavernsCondition Caverns;
	protected static readonly UnderworldCondition Underworld;
	protected readonly struct Not(IItemDropRuleCondition condition) : IItemDropRuleCondition {
		bool IItemDropRuleCondition.CanDrop(DropAttemptInfo info) => !condition.CanDrop(info);
		bool IItemDropRuleCondition.CanShowItemDropInUI() => true;
		string IProvideItemConditionDescription.GetConditionDescription() => Language.GetTextValue("Mods.Origins.Conditions.Not", condition.GetConditionDescription().LowerFirstChar());
	}
	protected readonly struct SurfaceCondition() : IItemDropRuleCondition {
		bool IItemDropRuleCondition.CanDrop(DropAttemptInfo info) => GetPosition(info).Y < Main.worldSurface;
		bool IItemDropRuleCondition.CanShowItemDropInUI() => true;
		string IProvideItemConditionDescription.GetConditionDescription() => Language.GetTextValue("Mods.Origins.Conditions.Surface");
	}
	protected readonly struct UndergroundCondition() : IItemDropRuleCondition {
		bool IItemDropRuleCondition.CanDrop(DropAttemptInfo info) {
			Point pos = GetPosition(info);
			return pos.Y >= Main.worldSurface && pos.Y < Main.rockLayer;
		}
		bool IItemDropRuleCondition.CanShowItemDropInUI() => true;
		string IProvideItemConditionDescription.GetConditionDescription() => Language.GetTextValue("Mods.Origins.Conditions.Underground");
	}
	protected readonly struct CavernsCondition() : IItemDropRuleCondition {
		bool IItemDropRuleCondition.CanDrop(DropAttemptInfo info) {
			Point pos = GetPosition(info);
			return pos.Y >= Main.rockLayer && pos.Y < Main.UnderworldLayer;
		}
		bool IItemDropRuleCondition.CanShowItemDropInUI() => true;
		string IProvideItemConditionDescription.GetConditionDescription() => Language.GetTextValue("Mods.Origins.Conditions.Caverns");
	}
	protected readonly struct UnderworldCondition() : IItemDropRuleCondition {
		bool IItemDropRuleCondition.CanDrop(DropAttemptInfo info) => GetPosition(info).Y >= Main.UnderworldLayer;
		bool IItemDropRuleCondition.CanShowItemDropInUI() => true;
		string IProvideItemConditionDescription.GetConditionDescription() => Language.GetTextValue("Mods.Origins.Conditions.Underworld");
	}
}
public class Example_Chest : LootPool {
	public class Rare : LootPool {
		public override void SetStaticDefaults() {
			Sequential = true;
			AddRule(ItemDropRule.Common(ItemID.ThornWhip));
			AddRule(ItemDropRule.Common(ItemID.TikiTorch));
			AddRule(ItemDropRule.Common(ItemID.EyeOfCthulhuPetItem));
		}
	}
	public override void SetStaticDefaults() {
		AddRule(new DropLootPoolRule<Rare>());
		AddRule(ItemDropRule.Common(ItemID.Pigronata, 1, 69, 420));
		AddRule(ItemDropRule.Common(ItemID.ThrowingKnife, 2, 13, 17));
	}
}
public class Dirt_Chest : LootPool {
	public override void SetStaticDefaults() {
		AddRule(ItemDropRule.Common(ItemID.DirtBlock, 100, 69, 420)
			.WithOnFailedRoll(ItemDropRule.Common(ItemID.DirtiestBlock, 2000)));
	}
}
public class Ashen_Generic : LootPool {
	public class Rarer : LootPool {
		public override void SetStaticDefaults() {
			Sequential = true;
			AddRule(ItemDropRule.Common(ModContent.ItemType<Flak_Jacket>(), 5));
			AddRule(ItemDropRule.Common(ItemID.ExtendoGrip, 5));
			AddRule(ItemDropRule.Common(ItemID.BallOfFuseWire, 5));
		}
	}
	public override void SetStaticDefaults() {
		AddRule(new DropLootPoolRule<Rarer>());
		AddRule(ItemDropRule.Common(ModContent.ItemType<Stress_Ball>(), 10));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Ashen_Torch>(), 3, 7, 25));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Gas_Mask>(), 2));
		AddRule(ItemDropRule.Common(ItemID.FlareGun, 5));
		AddRule(ItemDropRule.Common(ItemID.BlueFlare, 5, 35, 78));
		AddRule(ItemDropRule.Common(ItemID.Compass, 40));
		AddRule(ItemDropRule.Common(ItemID.Ruler, 10));
		AddRule(ItemDropRule.Common(ItemID.Toolbelt, 10));
		AddRule(ItemDropRule.Common(ItemID.Grenade, 1, 5, 12));
		AddRule(ItemDropRule.Common(ItemID.Goggles, 2, 1, 2));
		AddRule(ItemDropRule.Common(ItemID.SilverCoin, 2, 2, 5));
		AddRule(ItemDropRule.Common(ItemID.CopperCoin, 1, 37, 99));
	}
}
public class Ashen_GenericLore : LootPool {
	public class Rarer : LootPool {
		public override void SetStaticDefaults() {
			Sequential = true;
			AddRule(ItemDropRule.Common(ModContent.ItemType<Worn_Paper_The_Packing_Slip>()).OncePerWorld());
			AddRule(ItemDropRule.Common(ModContent.ItemType<Worn_Paper_Mean_Baby>()).OncePerWorld());
		}
	}
	public override void SetStaticDefaults() {
		AddRule(new DropLootPoolRule<Rarer>());
		AddRule(ItemDropRule.Common(ModContent.ItemType<Flak_Jacket>(), 5));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Gas_Mask>(), 2));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Stress_Ball>()));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Ashen_Torch>(), 1, 32, 32));
		AddRule(ItemDropRule.Common(ItemID.FlareGun));
		AddRule(ItemDropRule.Common(ItemID.BlueFlare, 1, 78, 78));
		AddRule(ItemDropRule.Common(ItemID.Compass, 5));
		AddRule(ItemDropRule.Common(ItemID.Ruler, 5));
		AddRule(ItemDropRule.Common(ItemID.Toolbelt, 5));
		AddRule(ItemDropRule.Common(ItemID.Grenade, 1, 20, 48));
		AddRule(ItemDropRule.Common(ItemID.Goggles));
		AddRule(ItemDropRule.Common(ItemID.GoldCoin));
	}
}
public class Ashen_Mineral : LootPool {
	/*public class Rarer : LootPool {
		public override void SetStaticDefaults() {
			Sequential = true;
		}
	}*/
	public override void SetStaticDefaults() {
		//AddRule(new DropLootPoolRule<Rarer>());
		AddRule(ItemDropRule.Common(ModContent.ItemType<Blast_Miner_Glove>(), 10, 1, 4));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Oil_Bucket>(), 2, 15, 56));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Silicon_Ore_Item>(), 1, 40, 121));
		AddRule(ItemDropRule.Common(ItemID.Bomb, 1, 5, 11));
		AddRule(ItemDropRule.Common(ItemID.TinOre, 1, 21, 180));
		AddRule(ItemDropRule.Common(ItemID.LeadOre, 2, 38, 165));
		AddRule(ItemDropRule.Common(ItemID.SilverOre, 2, 45, 144));
		AddRule(ItemDropRule.Common(ItemID.TungstenOre, 2, 60, 100));
		AddRule(ItemDropRule.Common(ItemID.Amber, 4, 10, 25));
	}
}
public class Ashen_Supplies : LootPool {
	public class Rarer : LootPool {
		public override void SetStaticDefaults() {
			Sequential = true;
			AddRule(ItemDropRule.Common(ItemID.Wrench, 1, 1, 10));
			AddRule(ItemDropRule.Common(ItemID.WireCutter, 1, 1, 10));
			AddRule(ItemDropRule.Common(ItemID.GrapplingHook, 1, 1, 5));
			AddRule(ItemDropRule.Common(ModContent.ItemType<Blast_Miner_Glove>(), 2, 1, 2));
			AddRule(ItemDropRule.Common(ModContent.ItemType<Gills>(), 2));
		}
	}
	public override void SetStaticDefaults() {
		AddRule(new DropLootPoolRule<Rarer>());
		AddRule(ItemDropRule.Common(ModContent.ItemType<Adjusto_Hook>(), 20));
		AddRule(ItemDropRule.Common(ModContent.ItemType<C6_Jackhammer>(), 10, 1, 5));
		AddRule(ItemDropRule.Common(TileItem.ItemType<Delay_Component>(), 8, 2, 5));
		AddRule(ItemDropRule.Common(TileItem.ItemType<Edge_Detector>(), 12, 3, 6));
		AddRule(ItemDropRule.Common(Logic_Gate.Get(0b100).Type, 8, 2, 16));
		AddRule(ItemDropRule.Common(Logic_Gate.Get(0b111).Type, 8, 1, 17));
		AddRule(ItemDropRule.Common(Logic_Gate.Get(0b011).Type, 8, 1, 13));
		AddRule(ItemDropRule.Common(Logic_Gate.Get(0b001).Type, 8, 1, 15));
		AddRule(ItemDropRule.Common(Logic_Gate.Get(0b101).Type, 8, 1, 12));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Miter_Saw>(), 10, 1, 5));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Piledriver>(), 10, 1, 5));
		AddRule(ItemDropRule.Common(TileItem.ItemType<Radio_Component>(), 8, 1, 7));
		AddRule(ItemDropRule.Common(TileItem.Get<Modular_Light_Fixture>().Type, 7, 20, 40));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Transistor_Item>(), 7, 10, 25));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Morphine>(), 5, 1, 3));
		AddRule(ItemDropRule.Common(ItemID.Rope, 1, 24, 80));
		AddRule(ItemDropRule.Common(ItemID.Binoculars, 12));
		AddRule(ItemDropRule.Common(ItemID.Bomb, 1, 10, 25));
		AddRule(ItemDropRule.Common(ItemID.Dynamite, 1, 5, 10));
		AddRule(ItemDropRule.Common(ItemID.Explosives, 2, 15, 30));
		AddRule(ItemDropRule.Common(ItemID.FlareGun, 3));
		AddRule(ItemDropRule.Common(ItemID.BlueFlare, 3, 35, 78));
		AddRule(ItemDropRule.Common(ItemID.IronPickaxe, 7, 5, 8));
		AddRule(ItemDropRule.Common(ItemID.IronHammer, 7, 5, 8));
		AddRule(ItemDropRule.Common(ItemID.Minecart, 7, 1, 3));
		AddRule(ItemDropRule.Common(ItemID.Wire, 7, 35, 125));
		AddRule(ItemDropRule.Common(ItemID.OrangePaint, 7, 115, 250));
		AddRule(ItemDropRule.Common(ItemID.Chain, 7, 80, 120));
		AddRule(ItemDropRule.Common(ItemID.Cog, 7, 50, 75));
		AddRule(ItemDropRule.Common(ItemID.Gel, 7, 210, 330));
	}
}
public class Ashen_Medical : LootPool {
	/*public class Rarer : LootPool {
		public override void SetStaticDefaults() {
			Sequential = true;
		}
	}*/
	public override void SetStaticDefaults() {
		//AddRule(new DropLootPoolRule<Rarer>());
		AddRule(ItemDropRule.Common(ModContent.ItemType<Medical_Mask>(), 5, 1, 3));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Jumpsuit>(), 2));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Morphine>(), 1, 2, 16));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Blood_Pack>(), 2, 1, 11));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Fire_Band>(), 1, 11, 20));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Adrenaline>(), 3, 3, 8));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Sanguis_Pack>(), 1, 1, 3));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Rasterwrap>(), 2, 1, 2));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Brightsee>(), 2, 5, 11));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Unmarked_Antidote>(), 1, 1, 4));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Medicinal_Acid>(), 2, 1, 3));
		AddRule(ItemDropRule.Common(ItemID.EyePatch, 25));
	}
}
public class Ashen_MedicalLore : LootPool {
	public override void SetStaticDefaults() {
		AddRule(ItemDropRule.Common(ModContent.ItemType<Worn_Paper_Workplace_Safety_Concern>()).OncePerWorld());
		AddRule(ItemDropRule.Common(ModContent.ItemType<Medical_Mask>()));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Jumpsuit>()));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Morphine>(), 1, 35, 35));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Blood_Pack>(), 1, 13, 13));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Fire_Band>(), 1, 11, 20));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Adrenaline>(), 3, 3, 8));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Sanguis_Pack>(), 1, 1, 3));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Rasterwrap>(), 2, 1, 2));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Brightsee>(), 2, 5, 11));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Unmarked_Antidote>(), 1, 1, 4));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Medicinal_Acid>(), 2, 1, 3));
	}
}
public class Ashen_Personal : LootPool {
	public class Rarer : LootPool {
		public override void SetStaticDefaults() {
			Sequential = true;
			AddRule(ItemDropRule.Common(ModContent.ItemType<Laborer_Helmet>(), 2));
			AddRule(ItemDropRule.Common(ModContent.ItemType<Laborer_Breastplate>(), 2));
			AddRule(ItemDropRule.Common(ModContent.ItemType<Laborer_Greaves>(), 2));
		}
	}
	public override void SetStaticDefaults() {
		AddRule(new DropLootPoolRule<Rarer>());
		AddRule(ItemDropRule.Common(ModContent.ItemType<First_Dream>(), 250));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Pincushion>(), 40));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Nineball>(), 25));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Stress_Ball>(), 2, 1, 2));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Jumpsuit>()));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Bang_Snap>(), 10, 35, 70));
		AddRule(ItemDropRule.Common(ItemID.FamiliarShirt, 1, 1, 3));
		AddRule(ItemDropRule.Common(ItemID.FamiliarPants, 1, 1, 4));
		AddRule(ItemDropRule.Common(ItemID.Fedora, 5, 1, 2));
		AddRule(ItemDropRule.Common(ItemID.BallaHat, 10));
		AddRule(ItemDropRule.Common(ItemID.EngineeringHelmet, 10));
		AddRule(ItemDropRule.Common(ItemID.Beanie, 10, 1, 2));
		AddRule(ItemDropRule.Common(ItemID.CatEars, 15));
		AddRule(ItemDropRule.Common(ItemID.GangstaHat, 15));
		AddRule(ItemDropRule.Common(ItemID.FuneralCoat, 20));
		AddRule(ItemDropRule.Common(ItemID.FuneralPants, 20));
		AddRule(ItemDropRule.Common(ItemID.FuneralHat, 20));
		AddRule(ItemDropRule.Common(ItemID.VictorianGothDress, 20));
		AddRule(ItemDropRule.Common(ItemID.VictorianGothHat, 20));
		AddRule(ItemDropRule.Common(ItemID.SilverCoin, 1, 3, 11));
		AddRule(ItemDropRule.Common(ItemID.FlowerPacketViolet, 4, 1, 7));
		AddRule(ItemDropRule.Common(ItemID.FlowerPacketPink, 4, 1, 3));
		AddRule(ItemDropRule.Common(ItemID.FlowerPacketBlue, 4, 1, 5));
		AddRule(ItemDropRule.Common(ItemID.FlowerPacketYellow, 4, 1, 8));
		AddRule(ItemDropRule.Common(ItemID.GenderChangePotion, 7));
		AddRule(ItemDropRule.Common(ItemID.DrumSet, 10));
		AddRule(ItemDropRule.Common(ItemID.Fertilizer, 10));
		AddRule(ItemDropRule.Common(ItemID.GoldWatch, 10));
		AddRule(ItemDropRule.Common(ItemID.ShadowCandle, 10));
	}
}
public class Ashen_Rations : LootPool {
	public class Rarer : LootPool {
		public override void SetStaticDefaults() {
			Sequential = true;
			AddRule(ItemDropRule.Common(ItemID.SliceOfCake, 2));
			AddRule(ItemDropRule.Common(ModContent.ItemType<Crockin_Sprocks>(), 1, 4, 40));
		}
	}
	public override void SetStaticDefaults() {
		AddRule(new DropLootPoolRule<Rarer>());
		AddRule(ItemDropRule.Common(ItemID.Bacon, 7, 8, 29));
		AddRule(ItemDropRule.Common(ItemID.BBQRibs, 7, 5, 22));
		AddRule(ItemDropRule.Common(ItemID.Burger, 7, 4, 36));
		AddRule(ItemDropRule.Common(ItemID.Hotdog, 7, 3, 32));
		AddRule(ItemDropRule.Common(ItemID.Steak, 7, 2, 25));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Bread>(), 3, 8, 28));
		AddRule(ItemDropRule.Common(ItemID.FriedEgg, 7, 3, 22));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Irish_Cheddar>(), 7, 1, 2));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Potato>(), 1, 2, 20));
		AddRule(ItemDropRule.Common(ItemID.Apple, 7, 3, 32));
		AddRule(ItemDropRule.Common(ItemID.Banana, 7, 4, 38));
		AddRule(ItemDropRule.Common(ItemID.Lemon, 7, 1, 30));
		AddRule(ItemDropRule.Common(ItemID.Peach, 7, 1, 26));
		AddRule(ItemDropRule.Common(ItemID.Grapes, 7, 3, 28));
		AddRule(ItemDropRule.Common(ItemID.MilkCarton, 7, 4, 24));
		AddRule(ItemDropRule.Common(ItemID.CoffeeCup, 7, 7, 40));
		AddRule(ItemDropRule.Common(ItemID.FruitJuice, 7, 5, 36));
	}
}
public class Ashen_Armory : LootPool {
	public class Rarer : LootPool {
		public override void SetStaticDefaults() {
			Sequential = true;
			AddRule(ItemDropRule.Common(ModContent.ItemType<Switchblade_Broadsword>(), 1, 1, 3));
			AddRule(ItemDropRule.Common(ModContent.ItemType<Soldering_Iron>()));
			AddRule(ItemDropRule.Common(ModContent.ItemType<Defective_Mortar_Shell>()));
			AddRule(ItemDropRule.Common(ModContent.ItemType<Clunkaclusta>()));
		}
	}
	public override void SetStaticDefaults() {
		AddRule(new DropLootPoolRule<Rarer>());
		AddRule(ItemDropRule.Common(ModContent.ItemType<Tactical_SMG>(), 2, 1, 3));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Grease_Gun>(), 3, 1, 2));
		AddRule(ItemDropRule.Common(ModContent.ItemType<DMR>(), 5, 1, 2));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Flak_Jacket>(), 3));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Flashbang>(), 2, 35, 185));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Link_Grenade>(), 1, 8, 150));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Armor_Piercing_Bullet>(), 3, 55, 277));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Metal_Slug>(), 1, 15, 99));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Resizable_Mine_Iron>(), 1, 80, 380));
		AddRule(ItemDropRule.Common(ItemID.SilverBullet, 3, 100, 400));
	}
}
public class Ashen_HeavyArmory : LootPool {
	public class Rarer : LootPool {
		public override void SetStaticDefaults() {
			Sequential = true;
			AddRule(ItemDropRule.Common(ModContent.ItemType<Smog_Pod_4>()));
			AddRule(ItemDropRule.Common(ModContent.ItemType<The_Plant>()));
		}
	}
	public override void SetStaticDefaults() {
		AddRule(new DropLootPoolRule<Rarer>());
		AddRule(ItemDropRule.Common(ModContent.ItemType<Worn_Paper_Self_Preservation>()).OncePerWorld());
		AddRule(ItemDropRule.Common(ItemID.RocketIII, 1, 125, 520));
	}
}
public class Ashen_Closet : LootPool {
	public class Rarer : LootPool {
		public override void SetStaticDefaults() {
			Sequential = true;
			AddRule(ItemDropRule.Common(ModContent.ItemType<SMART_Wrench>(), 1, 1, 2));
		}
	}
	public override void SetStaticDefaults() {
		AddRule(new DropLootPoolRule<Rarer>());
		AddRule(ItemDropRule.Common(ModContent.ItemType<Screwdriver_Upgrade_White>(), 1, 3, 5));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Worn_Paper_Loose_Wheel>()).OncePerWorld());
		AddRule(ItemDropRule.Common(Logic_Gate.Get(0b100).Type, 8, 2, 16));
		AddRule(ItemDropRule.Common(Logic_Gate.Get(0b111).Type, 8, 1, 17));
		AddRule(ItemDropRule.Common(Logic_Gate.Get(0b011).Type, 8, 1, 13));
		AddRule(ItemDropRule.Common(Logic_Gate.Get(0b001).Type, 8, 1, 15));
		AddRule(ItemDropRule.Common(Logic_Gate.Get(0b101).Type, 8, 1, 12));
		AddRule(ItemDropRule.Common(ItemID.Bomb, 1, 65, 135));
		AddRule(ItemDropRule.Common(ItemID.Dynamite, 1, 35, 80));
		AddRule(ItemDropRule.Common(ItemID.TitaniumDrill));
		AddRule(ItemDropRule.Common(ItemID.SteampunkMinecart));
		AddRule(ItemDropRule.Common(ItemID.Wire, 2, 35, 125));
		AddRule(ItemDropRule.Common(ItemID.OrangePaint, 2, 115, 250));
		AddRule(ItemDropRule.Common(ItemID.Chain, 2, 80, 120));
		AddRule(ItemDropRule.Common(ItemID.Cog, 2, 50, 75));
	}
}
public class Ashen_Command : LootPool {
	/*public class Rarer : LootPool {
		public override void SetStaticDefaults() {
			Sequential = true;
			AddRule(ItemDropRule.Common(ModContent.ItemType<Flak_Jacket>(), 5));
		}
	}*/
	public override void SetStaticDefaults() {
		//AddRule(new DropLootPoolRule<Rarer>());
		AddRule(ItemDropRule.Common(ModContent.ItemType<Distress_Beacon>(), 1, 3, 7));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Gas_Mask>()));
		AddRule(ItemDropRule.Common(ItemID.Grenade, 1, 29, 88));
		AddRule(ItemDropRule.Common(ItemID.GoldCoin));
		AddRule(ItemDropRule.Common(ItemID.CoffeeCup));
	}
}
public class Ashen_Lab : LootPool {
	/*public class Rarer : LootPool {
		public override void SetStaticDefaults() {
			Sequential = true;
			AddRule(ItemDropRule.Common(ModContent.ItemType<SMART_Wrench>(), 1, 1, 2));
		}
	}*/
	public override void SetStaticDefaults() {
		//AddRule(new DropLootPoolRule<Rarer>());
		AddRule(ItemDropRule.Common(ModContent.ItemType<Worn_Paper_Famine>()).OncePerWorld());
		AddRule(ItemDropRule.Common(ModContent.ItemType<Classified_Blueprint>(), 3));
		AddRule(ItemDropRule.Common(TileItem.ItemType<Solar_Battery>(), 5));
		AddRule(ItemDropRule.Common(TileItem.ItemType<Gas_Generator>(), 5));
		//AddRule(ItemDropRule.Common(TileItem.ItemType<Wave_Energy_Converter>(), 5));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Adjusto_Hook>(), 5));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Screwdriver>(), 2, 1, 3));
		AddRule(ItemDropRule.Common(ModContent.ItemType<Fire_Band>(), 3, 15, 30));
		AddRule(ItemDropRule.Common(ItemID.Wire, 3, 15, 60));
		AddRule(ItemDropRule.Common(ItemID.Cog, 3, 10, 40));
	}
	public class Ashen_Oil : LootPool {
		public override void SetStaticDefaults() {
			AddRule(ItemDropRule.Common(ModContent.ItemType<Distress_Beacon>(), 5));
			AddRule(ItemDropRule.Common(ModContent.ItemType<Sticky_Link_Grenade>(), 4, 25, 85));
			AddRule(ItemDropRule.Common(ModContent.ItemType<Gas_Mask>(), 1, 1, 2));
			AddRule(ItemDropRule.Common(ItemID.SilverCoin, 1, 1, 5));
			AddRule(ItemDropRule.Common(ItemID.EmptyBucket, 1, 3, 18));
			AddRule(ItemDropRule.Common(ItemID.FlareGun, 8));
			AddRule(ItemDropRule.Common(ItemID.BlueFlare, 8, 35, 78));
		}
	}
	public class Ashen_Admin : LootPool {
		/*public class Rarer : LootPool {
			public override void SetStaticDefaults() {
				Sequential = true;
				AddRule(ItemDropRule.Common(ModContent.ItemType<Flak_Jacket>(), 5));
			}
		}*/
		public override void SetStaticDefaults() {
			//AddRule(new DropLootPoolRule<Rarer>());
			AddRule(ItemDropRule.Common(ItemID.GoldCoin));
			AddRule(ItemDropRule.Common(ItemID.CoffeeCup));
		}
	}
	public class Ashen_Replenish : LootPool {
		public override void SetStaticDefaults() {
			AddRule(ItemDropRule.Common(ModContent.ItemType<Gas_Mask>(), 2, 1, 2));
			AddRule(ItemDropRule.Common(ModContent.ItemType<PEE_Helmet>(), 2));
			AddRule(ItemDropRule.Common(ModContent.ItemType<PEE_Breastplate>(), 2));
			AddRule(ItemDropRule.Common(ModContent.ItemType<PEE_Greaves>(), 2));
			AddRule(ItemDropRule.Common(ModContent.ItemType<Jumpsuit>(), 3, 1, 2));
			AddRule(ItemDropRule.Common(ItemID.FlareGun, 8));
			AddRule(ItemDropRule.Common(ItemID.BlueFlare, 8, 16, 48));
			AddRule(ItemDropRule.Common(ItemID.Compass, 40));
			AddRule(ItemDropRule.Common(ItemID.Grenade, 2, 8, 22));
			AddRule(ItemDropRule.Common(ItemID.MusketBall, 3, 5, 50));
			AddRule(ItemDropRule.Common(ItemID.Goggles, 2, 1, 2));
			AddRule(ItemDropRule.Common(ItemID.SilverCoin, 2, 1, 8));
			AddRule(ItemDropRule.Common(ItemID.CopperCoin, 1, 25, 99));
		}
	}
	public class Ashen_ReplenishLore : LootPool {
		public override void SetStaticDefaults() {
			AddRule(ItemDropRule.Common(ModContent.ItemType<Worn_Paper_They_Found_Us>()).OncePerWorld());
			AddRule(ItemDropRule.Common(ModContent.ItemType<Gas_Mask>(), 1, 1, 2));
			AddRule(ItemDropRule.Common(ModContent.ItemType<PEE_Helmet>()));
			AddRule(ItemDropRule.Common(ModContent.ItemType<PEE_Breastplate>()));
			AddRule(ItemDropRule.Common(ModContent.ItemType<PEE_Greaves>()));
			AddRule(ItemDropRule.Common(ItemID.FlareGun));
			AddRule(ItemDropRule.Common(ItemID.BlueFlare, 1, 48, 48));
			AddRule(ItemDropRule.Common(ItemID.Compass, 40));
			AddRule(ItemDropRule.Common(ItemID.Grenade, 1, 25, 25));
			AddRule(ItemDropRule.Common(ItemID.MusketBall, 3, 81, 81));
			AddRule(ItemDropRule.Common(ItemID.Goggles, 2, 1, 2));
			AddRule(ItemDropRule.Common(ItemID.GoldCoin));
		}
	}
	public class Ashen_RAM : LootPool {
		public override void SetStaticDefaults() {
			AddRule(ItemDropRule.Common(ModContent.ItemType<RAM_Chip>(), 15, 5, 25));
		}
	}
}
public class Ashen_Pot : LootPool {
	public override void SetStaticDefaults() {
		AddRule(new OneSuccessFromRulesRule(1, 1,
			(ItemDropRule.ByCondition(Surface.Or(Underground), ItemID.Shuriken, 1, 10, 20), 0.5f),
			(ItemDropRule.ByCondition(new Not(Surface.Or(Underground)), ItemID.MusketBall, 1, 10, 20), 0.5f),
			(ItemDropRule.Common(ItemID.MusketBall, 1, 10, 20), 0.5f),
			(new DropBasedOnExpertMode(ItemDropRule.Common(ItemID.Bomb, 1, 2, 4), ItemDropRule.Common(ItemID.Bomb, 1, 3, 7)), 1),
			(ItemDropRule.Common(ItemID.Rope, 1, 20, 40), 1),
			(new CoinsRangeRule(128, 576), 1)
		));
	}
}
file static class LootPoolExensions {
	public static IItemDropRule OncePerWorld(this IItemDropRule rule) => new SucceedOncePerWorldGenRule().WithOnSuccess(rule);
}