using Origins.Core;
using Origins.Items.Materials;
using Origins.Items.Weapons.Ammo;
using Origins.Reflection;
using Origins.World.BiomeData;
using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Linq;
using System.Text;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.Utilities;
using static Origins.Core.RectangleIterator;

namespace Origins.LootConditions;
public class PotLootRule(int chanceDenominator = 1, int chanceNumerator = 1, int minRolls = 1, int maxRolls = 1, Dictionary<int, int> replacements = null, int style = 0) : IItemDropRule {
	readonly Dictionary<int, int> replacements = replacements ?? [];
	/// <summary>
	/// not really pure, but it's important that this is always observed by a <see langword="using"/>, and this provides a warning if it's not observed at all
	/// </summary>
	[Pure]
	public static ScopedOverride<Point?> OverridePosition(Point? position) => new(ref PotLootRule.position, position);
	public List<IItemDropRuleChainAttempt> ChainedRules { get; } = [];
	static Point? position;
	public bool CanDrop(DropAttemptInfo info) => true;
	public void ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo) {
		int denominator = chanceDenominator;
		int numerator = chanceNumerator;
		Chains.ReportDroprates(ChainedRules, numerator / (float)denominator, drops, ratesInfo);
	}
	readonly FungibleSet<int> drops = [];
	public ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info) {
		int denominator = chanceDenominator;
		int numerator = chanceNumerator;
		ItemDropAttemptResult result = new() {
			State = ItemDropAttemptResultState.FailedRandomRoll
		};
		if (info.player.RollLuck(denominator) < numerator) {
			Point pos = position ?? info.npc?.Center.ToTileCoordinates() ?? info.player.Center.ToTileCoordinates();
			using ScopedOverride<bool> des = WorldGen.destroyObject.ScopedOverride(false);
			using ScopedOverride<On_NPC.orig_NewNPC> npc = new(ref NPCRedirector, spawnStar);
			using ScopedOverride<On_Projectile.orig_NewProjectile_IEntitySource_float_float_float_float_int_int_float_int_float_float_float> projectile = new(ref ProjectileRedirector, dropProjectile);
			using (new ScopedOverride<int[]>(ref Item.cachedItemSpawnsByType, HookLoader.dropCache)) {
				Array.Clear(Item.cachedItemSpawnsByType);
				bool gen = WorldGen.gen;
				try {
					for (int i = info.rng.Next(minRolls, maxRolls + 1) - 1; i >= 0; i--) {
						WorldGen.gen = false;
						WorldGenMethods.SpawnThingsFromPot(pos.X, pos.Y, pos.X, pos.Y, style);
					}
				} finally {
					WorldGen.gen = gen;
				}
			}
			drops.Clear();
			for (int i = 0; i < HookLoader.dropCache.Length; i++) {
				int count = HookLoader.dropCache[i];
				if (count > 0) {
					if (!replacements.TryGetValue(i, out int drop)) drop = i;
					drops[drop] += count;
					result.State = ItemDropAttemptResultState.Success;
				}
			}
			foreach ((int type, int count) in drops.OrderBy(kvp => new Item(kvp.Key, kvp.Value), new ItemComparer())) {
				CommonCode.DropItem(info, type, count);
			}
			return result;
		}
		return result;
	}
	static readonly On_NPC.orig_NewNPC spawnStar = static (_, X, Y, _, _, _, _, _, _, _) =>
		Item.NewItem(WorldGen.GetItemSource_FromTileBreak(X / 16, Y / 16), X, Y, 0, 0, 75);
	static On_NPC.orig_NewNPC NPCRedirector;
	static readonly On_Projectile.orig_NewProjectile_IEntitySource_float_float_float_float_int_int_float_int_float_float_float dropProjectile = static (_, X, Y, Type, _, _, _, _, _, _, _, _) => {
		switch (Type) {
			case ProjectileID.Bomb:
			Item.NewItem(WorldGen.GetItemSource_FromTileBreak((int)X / 16, (int)Y / 16), (int)X, (int)Y, 0, 0, ItemID.Bomb);
			break;
			case ProjectileID.CoinPortal:
			Item.NewItem(WorldGen.GetItemSource_FromTileBreak((int)X / 16, (int)Y / 16), (int)X, (int)Y, 0, 0, ItemID.GoldCoin, 
				Main.rand.Next(3) switch {
					0 => 5,
					1 => 10,
					_ => 15
				}
			);
			break;
		}
		return Main.maxProjectiles;
	};
	static On_Projectile.orig_NewProjectile_IEntitySource_float_float_float_float_int_int_float_int_float_float_float ProjectileRedirector;
	[ReinitializeDuringResizeArrays]
	class HookLoader : ISimpleLoader {
		public static readonly int[] dropCache = ItemID.Sets.Factory.CreateIntSet(0);
		static void ISimpleLoader.Load(Mod mod) {
			On_NPC.NewNPC += On_NPC_NewNPC;
			On_Projectile.NewProjectile_IEntitySource_float_float_float_float_int_int_float_int_float_float_float += On_Projectile_NewProjectile_IEntitySource_float_float_float_float_int_int_float_int_float_float_float;
		}
		private static int On_NPC_NewNPC(On_NPC.orig_NewNPC orig, IEntitySource source, int X, int Y, int Type, int Start, float ai0, float ai1, float ai2, float ai3, int Target) =>
			(NPCRedirector ?? orig)(source, X, Y, Type, Start, ai0, ai1, ai2, ai3, Target);
		private static int On_Projectile_NewProjectile_IEntitySource_float_float_float_float_int_int_float_int_float_float_float(On_Projectile.orig_NewProjectile_IEntitySource_float_float_float_float_int_int_float_int_float_float_float orig, IEntitySource spawnSource, float X, float Y, float SpeedX, float SpeedY, int Type, int Damage, float KnockBack, int Owner, float ai0, float ai1, float ai2) =>
			(ProjectileRedirector ?? orig)(spawnSource, X, Y, SpeedX, SpeedY, Type, Damage, KnockBack, Owner, ai0, ai1, ai2);
	}
	readonly struct ItemComparer : IComparer<Item> {
		int IComparer<Item>.Compare(Item x, Item y) {
			int result = x.rare.CompareTo(y.rare);
			if (result != 0) return result;
			return (x.value * x.stack).CompareTo(y.value * y.stack);
		}
	}
}
public class VaryingRateLeadingRule(int chanceDenominator, int chanceNumerator, params (IItemDropRuleCondition condition, int chanceDenominator, int chanceNumerator)[] alternates) : IItemDropRule {
	public List<IItemDropRuleChainAttempt> ChainedRules { get; } = [];
	public bool CanDrop(DropAttemptInfo info) => true;
	public void ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo) {
		int denominator = chanceDenominator;
		int numerator = chanceNumerator;
		for (int i = 0; i < alternates.Length; i++) {
			if (alternates[i].condition.CanShowItemDropInUI()) {
				denominator = alternates[i].chanceDenominator;
				numerator = alternates[i].chanceNumerator;
			}
		}
		Chains.ReportDroprates(ChainedRules, numerator / (float)denominator, drops, ratesInfo);
	}
	public ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info) {
		int denominator = chanceDenominator;
		int numerator = chanceNumerator;
		for (int i = 0; i < alternates.Length; i++) {
			if (alternates[i].condition.CanDrop(info)) {
				denominator = alternates[i].chanceDenominator;
				numerator = alternates[i].chanceNumerator;
			}
		}
		ItemDropAttemptResult result = default;
		if (info.player.RollLuck(denominator) < numerator) {
			result.State = ItemDropAttemptResultState.Success;
			return result;
		}
		result.State = ItemDropAttemptResultState.FailedRandomRoll;
		return result;
	}
}
public class LeadingSuccessRule : IItemDropRule {
	public List<IItemDropRuleChainAttempt> ChainedRules { get; }
	public LeadingSuccessRule() {
		ChainedRules = new List<IItemDropRuleChainAttempt>();
	}
	public bool CanDrop(DropAttemptInfo info) => true;
	public void ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo) {
		Chains.ReportDroprates(ChainedRules, 1f, drops, ratesInfo);
	}
	public ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info) {
		ItemDropAttemptResult result = default;
		result.State = ItemDropAttemptResultState.Success;
		return result;
	}
}
public class DropForPlayersWithoutItem(int itemId, int chanceDenominator = 1, int chanceNumerator = 1, params IItemDropRuleCondition[] extraConditions) : CommonDrop(itemId, chanceDenominator, chanceNumerator: chanceNumerator) {
	public override void ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo) {
		float num = chanceNumerator / (float)chanceDenominator;
		float dropRate = num * ratesInfo.parentDroprateChance;
		List<IItemDropRuleCondition> conditions = (ratesInfo.conditions ?? []).ToList();
		conditions.Add(new Condition(itemId));
		conditions.AddRange(extraConditions);
		drops.Add(new DropRateInfo(itemId, 1, 1, dropRate, conditions));
		Chains.ReportDroprates(ChainedRules, num, drops, ratesInfo);
	}
	public override bool CanDrop(DropAttemptInfo info) {
		for (int i = 0; i < extraConditions.Length; i++) if (!extraConditions[i].CanDrop(info)) return false;
		return base.CanDrop(info);
	}
	public override ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info) {
		ItemDropAttemptResult result;
		if (info.rng.Next(chanceDenominator) >= chanceNumerator) {
			result = default;
			result.State = ItemDropAttemptResultState.FailedRandomRoll;
			return result;
		}
		if (NetmodeActive.Server && info.npc is not null) {
			int item = Item.NewItem(info.npc.GetSource_Loot(), info.npc.position, info.npc.Size, itemId, 1, noBroadcast: true, -1);
			Main.timeItemSlotCannotBeReusedFor[item] = 54000;
			for (int i = 0; i < 255; i++) {
				if (Main.player[i].active && info.npc.playerInteraction[i] && !Main.player[i].HasItemInAnyInventory(itemId)) {
					NetMessage.SendData(MessageID.InstancedItem, i, -1, null, item);
				}
			}
			Main.item[item].active = false;
		} else if (!info.player.HasItemInAnyInventory(itemId)) {
			CommonCode.DropItem(info, itemId, 1);
		}
		result = default;
		result.State = ItemDropAttemptResultState.Success;
		return result;
	}
	public class Condition(int itemId) : IItemDropRuleCondition {
		public bool CanDrop(DropAttemptInfo info) => !info.player.HasItemInAnyInventory(itemId);
		public bool CanShowItemDropInUI() => true;
		public string GetConditionDescription() => Language.GetTextValue("Mods.Origins.Conditions.NoDuplicates");
	}
}
public class DropInstancedPerClient(int itemId, int chanceDenominator = 1, int amountDroppedMinimum = 1, int amountDroppedMaximum = 1, IItemDropRuleCondition condition = null) : CommonDrop(itemId, chanceDenominator, amountDroppedMinimum, amountDroppedMaximum) {
	public IItemDropRuleCondition condition = condition;
	public override bool CanDrop(DropAttemptInfo info) => condition is null || condition.CanDrop(info);
	public override ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info) {
		ItemDropAttemptResult result;
		if (info.rng.Next(chanceDenominator) < chanceNumerator) {
			NPC npc = info.npc;
			int stack = info.rng.Next(amountDroppedMinimum, amountDroppedMaximum + 1);
			if (Main.netMode == NetmodeID.Server && npc is not null) {
				int num = Item.NewItem(npc.GetSource_Loot(), (int)npc.position.X, (int)npc.position.Y, npc.width, npc.height, itemId, stack, noBroadcast: true, -1);
				Main.timeItemSlotCannotBeReusedFor[num] = 54000;
				foreach (Player player in Main.ActivePlayers) {
					if (npc.playerInteraction[player.whoAmI] && CanDropForPlayer(player)) {
						NetMessage.SendData(MessageID.InstancedItem, player.whoAmI, -1, null, num);
					}
				}
				Main.item[num].active = false;
			} else {
				if (CanDropForPlayer(Main.LocalPlayer)) CommonCode.DropItem(info, itemId, stack);
			}
			result = default;
			result.State = ItemDropAttemptResultState.Success;
			return result;
		}
		result = default;
		result.State = ItemDropAttemptResultState.FailedRandomRoll;
		return result;
	}
	public virtual bool CanDropForPlayer(Player player) => true;
}
public class ScavengerBonus(int itemType, int bonus = 1, int chanceDenominator = 1, int chanceNumerator = 1, int amountDroppedMinimum = 1, int amountDroppedMaximum = 1) : CommonDrop(itemType, chanceDenominator, amountDroppedMinimum, amountDroppedMaximum, chanceNumerator) {
	public static ScavengerBonus Scrap(int bonus = 1, int chanceDenominator = 1, int chanceNumerator = 1, int amountDroppedMinimum = 1, int amountDroppedMaximum = 1) => new(ModContent.ItemType<Scrap>(), bonus, chanceDenominator, chanceNumerator, amountDroppedMinimum, amountDroppedMaximum);
	public static ScavengerBonus RAM(int bonus = 5, int chanceDenominator = 25, int chanceNumerator = 1, int amountDroppedMinimum = 1, int amountDroppedMaximum = 1) => new(ModContent.ItemType<RAM_Chip>(), bonus, chanceDenominator, chanceNumerator, amountDroppedMinimum, amountDroppedMaximum);
	public override ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info) {
		return Run(() => base.TryDroppingItem(info), info.player.OriginPlayer().scavengerSet);
	}
	public void Run(Action function, bool giveBonus) {
		Run<object>(() => {
			function();
			return null;
		}, giveBonus);
	}
	public T Run<T>(Func<T> function, bool giveBonus) {
		if (giveBonus) {
			using ScopedOverride<int> a = this.chanceDenominator.ScopedOverride(int.Max(this.chanceDenominator - bonus, this.chanceNumerator));
			using ScopedOverride<int> b = this.amountDroppedMinimum.ScopedOverride(this.amountDroppedMinimum + this.amountDroppedMinimum / 2);
			using ScopedOverride<int> c = this.amountDroppedMaximum.ScopedOverride(this.amountDroppedMaximum + this.amountDroppedMaximum / 2);
			return function();
		}
		return function();
	}
	public override void ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo) {
		DropRateInfoChainFeed variant = ratesInfo;
		variant.conditions = ratesInfo.conditions?.ToList() ?? [];
		variant.conditions.Add(new Condition(false));
		Run(() => base.ReportDroprates(drops, variant), false);

		variant.conditions = ratesInfo.conditions?.ToList() ?? [];
		variant.conditions.Add(new Condition(true));
		Run(() => base.ReportDroprates(drops, variant), true);
	}
	class Condition(bool withBonus) : IItemDropRuleCondition, IIgnoreWhenHighlighting {
		public bool CanDrop(DropAttemptInfo info) => (info.player?.OriginPlayer().scavengerSet) == withBonus;
		public bool CanShowItemDropInUI() => (OriginPlayer.LocalOriginPlayer?.scavengerSet ?? false) == withBonus;
		public string GetConditionDescription() {
			return Language.GetOrRegister($"Mods.Origins.Conditions.{(withBonus ? "With" : "Without")}ScavengerSet").Value;
		}
	}
}
public class SucceedOncePerWorldGenRule : IItemDropRule {
	static readonly Condition condition = new();
	static readonly List<SucceedOncePerWorldGenRule> rules = [];
	static readonly ItemDropAttemptResult success = new () {
		State = ItemDropAttemptResultState.Success
	};
	public static void Reset() {
		for (int i = 0; i < rules.Count; i++) rules[i].nextResult = success;
	}
	ItemDropAttemptResult nextResult = success;
	public SucceedOncePerWorldGenRule() => rules.Add(this);
	public List<IItemDropRuleChainAttempt> ChainedRules { get; } = [];
	public bool CanDrop(DropAttemptInfo info) => true;
	public void ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo) {
		ratesInfo.AddCondition(condition);
		Chains.ReportDroprates(ChainedRules, 1f, drops, ratesInfo);
	}
	public ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info) {
		(ItemDropAttemptResult result, nextResult) = (nextResult, default);
		return result;
	}
	class Condition() : IItemDropRuleCondition, IIgnoreWhenHighlighting {
		public bool CanDrop(DropAttemptInfo info) => false;
		public bool CanShowItemDropInUI() => true;
		public string GetConditionDescription() => Language.GetOrRegister($"Mods.Origins.Conditions.OnePerWorld").Value;
	}
	struct NeedsTesting : IBroken {
		static string IBroken.BrokenReason => "Implemented before the gen required to test it";
	}
}
public class DropLootPoolRule<TPool>(bool selectRandomly = false, int chanceDenominator = 1, int chanceNumerator = 1) : DropLootPoolRule(ModContent.GetInstance<TPool>(), selectRandomly, chanceDenominator, chanceNumerator) where TPool : LootPool { }
public class DropLootPoolRule : IItemDropRule {
	public LootPool pool;
	public bool selectRandomly;
	public int chanceDenominator;
	public int chanceNumerator;
	public List<IItemDropRuleChainAttempt> ChainedRules { get; private set; }
	public DropLootPoolRule(LootPool pool, bool selectRandomly = false, int chanceDenominator = 1, int chanceNumerator = 1) {
		Debugging.Assert(pool is not null, new ArgumentNullException(nameof(pool)));
		this.pool = pool;
		this.selectRandomly = selectRandomly;
		this.chanceDenominator = chanceDenominator;
		this.chanceNumerator = chanceNumerator;
		ChainedRules = [];
	}

	public bool CanDrop(DropAttemptInfo info) => true;

	public virtual ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info) {
		ItemDropAttemptResult result;
		if (info.player.RollLuck(chanceDenominator) < chanceNumerator) {
			pool.Resolve(info, selectRandomly);
			result = default;
			result.State = ItemDropAttemptResultState.Success;
			return result;
		}

		result = default;
		result.State = ItemDropAttemptResultState.FailedRandomRoll;
		return result;
	}

	public virtual void ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo) {
		float num = (float)chanceNumerator / (float)chanceDenominator;
		float dropRate = num * ratesInfo.parentDroprateChance;
		DropRateInfoChainFeed thisRatesInfo = ratesInfo;
		thisRatesInfo.parentDroprateChance = dropRate;

		pool.ReportDroprates(drops, thisRatesInfo);
		Chains.ReportDroprates(ChainedRules, num, drops, ratesInfo);
	}
}
public class OneSuccessFromRulesRule(int chanceDenominator, int chanceNumerator, params (IItemDropRule rule, float weight)[] options) : IItemDropRule, INestedItemDropRule {
	public List<IItemDropRuleChainAttempt> ChainedRules { get; } = [];
	public OneSuccessFromRulesRule(int chanceDenominator, int chanceNumerator, params IItemDropRule[] options) : this(chanceDenominator, chanceNumerator, [..options.Select(o => (o, 1f))]) { }
	public OneSuccessFromRulesRule(int chanceDenominator, params IItemDropRule[] options) : this(chanceDenominator, 1, options) { }
	public OneSuccessFromRulesRule(params IItemDropRule[] options) : this(1, options) { }
	public bool CanDrop(DropAttemptInfo info) {
		for (int i = 0; i < options.Length; i++) {
			if (options[i].rule.CanDrop(info)) return true;
		}
		return false;
	}
	public void ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo) {
		DropRateInfoChainFeed originalRates = ratesInfo;
		float num = chanceNumerator / (float)chanceDenominator;
		ratesInfo.parentDroprateChance *= num;
		ratesInfo.conditions = [new Variable_Rates_Tooltip(), ..(ratesInfo.conditions??[])];
		float totalWeightFactor = 0;
		for (int i = 0; i < options.Length; i++) totalWeightFactor += options[i].weight;
		totalWeightFactor = 1f / totalWeightFactor;
		for (int i = 0; i < options.Length; i++) options[i].rule.ReportDroprates(drops, ratesInfo.With(options[i].weight * totalWeightFactor));

		Chains.ReportDroprates(ChainedRules, num, drops, originalRates);
	}
	public ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info, ItemDropRuleResolveAction resolveAction) {
		WeightedRandom<IItemDropRule> rand = new(info.rng);
		for (int i = 0; i < options.Length; i++) {
			if (options[i].rule.CanDrop(info)) rand.Add(options[i].rule, options[i].weight);
		}
		if (info.rng.Next(chanceDenominator) < chanceNumerator) {
			resolveAction(rand.Get(), info);
			return new() { State = ItemDropAttemptResultState.Success };
		}

		return new() { State = ItemDropAttemptResultState.FailedRandomRoll };
	}
	public ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info) => new() { State = ItemDropAttemptResultState.DidNotRunCode };
}
public class Ashen_Key_Condition : IItemDropRuleCondition {
	public bool CanDrop(DropAttemptInfo info) {
		return info.npc.value > 0f && Main.hardMode && !info.IsInSimulation && info.player.InModBiome<Ashen_Biome>();
	}
	public bool CanShowItemDropInUI() => Main.hardMode;
	public string GetConditionDescription() {
		return Language.GetOrRegister("Mods.Origins.Conditions.BiomeKey").Format(Language.GetOrRegister("Ashen"));
	}
}
public class Defiled_Key_Condition : IItemDropRuleCondition {
	public bool CanDrop(DropAttemptInfo info) {
		return info.npc.value > 0f && Main.hardMode && !info.IsInSimulation && info.player.InModBiome<Defiled_Wastelands>();
	}
	public bool CanShowItemDropInUI() => Main.hardMode;
	public string GetConditionDescription() {
		if (OriginsModIntegrations.CheckAprilFools()) return Language.GetOrRegister("Mods.Origins.Conditions.BiomeKeyNoThe").Format(Language.GetOrRegister("Defiled_Wastelands"));
		return Language.GetOrRegister("Mods.Origins.Conditions.BiomeKey").Format(Language.GetOrRegister("Defiled_Wastelands"));
	}
}
public class Hell_Key_Condition : IItemDropRuleCondition {
#if false
	public bool CanDrop(DropAttemptInfo info) {
		return info.npc.value > 0f && Main.hardMode && !info.IsInSimulation && info.player.ZoneUnderworldHeight;
	}
	public bool CanShowItemDropInUI() => Main.hardMode;
#else
	public bool CanDrop(DropAttemptInfo info) => false;
	public bool CanShowItemDropInUI() => false;
#endif
	public string GetConditionDescription() {
		return Language.GetOrRegister("Mods.Origins.Conditions.BiomeKey").Format(Language.GetOrRegister("Mods.Origins.Generic.Defiled_Wastelands"));
	}
}
public class Mushroom_Key_Condition : IItemDropRuleCondition {
#if false
	public bool CanDrop(DropAttemptInfo info) {
		return info.npc.value > 0f && Main.hardMode && !info.IsInSimulation && info.player.ZoneGlowshroom;
	}
	public bool CanShowItemDropInUI() => Main.hardMode;
#else
	public bool CanDrop(DropAttemptInfo info) => false;
	public bool CanShowItemDropInUI() => false;
#endif
	public string GetConditionDescription() {
		return Language.GetOrRegister("Mods.Origins.Conditions.BiomeKey").Format(Language.GetOrRegister("Mods.Origins.Generic.Defiled_Wastelands"));
	}
}
public class Ocean_Key_Condition : IItemDropRuleCondition {
#if false
	public bool CanDrop(DropAttemptInfo info) {
		return info.npc.value > 0f && Main.hardMode && !info.IsInSimulation && info.player.ZoneBeach;
	}
	public bool CanShowItemDropInUI() => Main.hardMode;
#else
	public bool CanDrop(DropAttemptInfo info) => false;
	public bool CanShowItemDropInUI() => false;
#endif
	public string GetConditionDescription() {
		return Language.GetOrRegister("Mods.Origins.Conditions.BiomeKey").Format(Language.GetOrRegister("Mods.Origins.Generic.Defiled_Wastelands"));
	}
}
public class Riven_Key_Condition : IItemDropRuleCondition {
	public bool CanDrop(DropAttemptInfo info) {
		return info.npc.value > 0f && Main.hardMode && !info.IsInSimulation && info.player.InModBiome<Riven_Hive>();
	}
	public bool CanShowItemDropInUI() => Main.hardMode;
	public string GetConditionDescription() {
		return Language.GetOrRegister("Mods.Origins.Conditions.BiomeKey").Format(Language.GetOrRegister("Riven_Hive"));
	}
}
public class Brine_Key_Condition : IItemDropRuleCondition {
	public bool CanDrop(DropAttemptInfo info) {
		return info.npc.value > 0f && Main.hardMode && !info.IsInSimulation && info.player.InModBiome<Brine_Pool>();
	}
	public bool CanShowItemDropInUI() => Main.hardMode;
	public string GetConditionDescription() {
		return Language.GetOrRegister("Mods.Origins.Conditions.BiomeKey").Format(Language.GetOrRegister("Brine_Pool"));
	}
}
public class Lost_Picture_Frame_Condition : IItemDropRuleCondition {
	public bool CanDrop(DropAttemptInfo info) {
		return info.npc.value > 0f && Main.hardMode && !info.IsInSimulation && Brine_Pool.SpawnRates.IsInBrinePool(info.npc.position) && info.player.InModBiome<Brine_Pool>() && info.npc.AnyInteractions();
	}
	public bool CanShowItemDropInUI() => Main.hardMode;
	public string GetConditionDescription() {
		return Language.GetOrRegister("Mods.Origins.Conditions.BiomeKey").Format(Language.GetOrRegister("Brine_Pool"));
	}
}
public class DownedPlantera : IItemDropRuleCondition {
	public bool CanDrop(DropAttemptInfo info) {
		return NPC.downedPlantBoss;
	}
	public bool CanShowItemDropInUI() => Main.hardMode;
	public string GetConditionDescription() {
		return Language.GetTextValue("Mods.Origins.ItemDropConditions.DownedPlantBoss");
	}
}
[Obsolete("Integrated into AltLibrary", true)]
public class SoulOfNight : IItemDropRuleCondition, IProvideItemConditionDescription {
	public bool CanDrop(DropAttemptInfo info) {
		if (Conditions.SoulOfWhateverConditionCanDrop(info)) {
			return info.player.ZoneCorrupt || info.player.ZoneCrimson || info.player.InModBiome<Defiled_Wastelands>() || info.player.InModBiome<Riven_Hive>() || info.player.InModBiome<Ashen_Biome>();
		}
		return false;
	}
	public bool CanShowItemDropInUI() => Main.hardMode;
	public string GetConditionDescription() {
		return Language.GetTextValue("Mods.Origins.ItemDropConditions.SoulOfNight");
	}
}
public class AnyPlayerInteraction : IItemDropRuleCondition, IProvideItemConditionDescription, IIgnoreWhenHighlighting {
	public bool CanDrop(DropAttemptInfo info) {
		return info.npc.AnyInteractions();
	}
	public bool CanShowItemDropInUI() => true;
	public string GetConditionDescription() {
		return "";
	}
}
public class DropAsSetRule(int iconicItem) : IItemDropRule {
	public List<IItemDropRuleChainAttempt> ChainedRules { get; } = [];
	public bool CanDrop(DropAttemptInfo info) {
		for (int i = 0; i < ChainedRules.Count; i++) {
			if (ChainedRules[i].RuleToChain.CanDrop(info)) return true;
		}
		return false;
	}
	public void ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo) {
		List<IItemDropRuleCondition> addConditions = [];
		for (int i = 0; i < ChainedRules.Count; i++) {
			List<DropRateInfo> _drops = [];
			ChainedRules[i].RuleToChain.ReportDroprates(_drops, ratesInfo);
			for (int j = 0; j < _drops.Count; j++) {
				addConditions = _drops[j].conditions;
				if ((addConditions?.Count ?? 0) != 0) break;
			}
		}

		ratesInfo.conditions = (ratesInfo.conditions ?? []).Concat(addConditions ?? []).ToList();
		drops.Add(new DropRateInfo(iconicItem, 1, 1, ratesInfo.parentDroprateChance, ratesInfo.conditions));
	}
	public ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info) {
		ItemDropAttemptResult result = default;
		result.State = ItemDropAttemptResultState.Success;
		return result;
	}
}
public class CopyNPCDropRule(int type) : IItemDropRule {
	struct Moved : IMovedToPegFlag;
	static readonly Core.RecursionCheckedSet<int> recursionBlocker = new();
	public List<IItemDropRuleChainAttempt> ChainedRules { get; } = [];
	public bool CanDrop(DropAttemptInfo info) => true;
	public void ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo) {
		using IDisposable recursionBlock = recursionBlocker.TryAdd(type);
		if (recursionBlock is null) return;
		foreach (IItemDropRule rule in Main.ItemDropsDB.GetRulesForNPCID(type, false)) rule.ReportDroprates(drops, ratesInfo);
	}

	public ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info) {
		using IDisposable recursionBlock = recursionBlocker.TryAdd(type);
		if (recursionBlock is null) return new ItemDropAttemptResult() {
			State = ItemDropAttemptResultState.DidNotRunCode
		};
		foreach (IItemDropRule rule in Main.ItemDropsDB.GetRulesForNPCID(type, false)) OriginExtensions.ResolveRule(rule, info);
		return new ItemDropAttemptResult() {
			State = ItemDropAttemptResultState.Success
		};
	}
}
internal interface IIgnoreWhenHighlighting : IAutoload<IIgnoreWhenHighlighting.AutoloadImpl> {
	class AutoloadImpl : IAutoloader {
		public static void Autoload(Mod mod, Type type) {
			if (ModLoader.TryGetMod("GlobalLootViewer", out Mod GlobalLootViewer)) GlobalLootViewer.Call("IGNORECONDITIONWHENHIGHLIGHTING", type);
		}
	}
}
public class OnePossibleFromRulesRule(int chanceDenominator, int chanceNumerator, params IItemDropRule[] options) : OneFromRulesRule(chanceDenominator, chanceNumerator, options), IItemDropRule, INestedItemDropRule {
	public OnePossibleFromRulesRule(int chanceDenominator, params IItemDropRule[] options) : this(chanceDenominator, 1, options) { }
	public new bool CanDrop(DropAttemptInfo info) {
		for (int i = 0; i < options.Length; i++) {
			if (options[i].CanDrop(info)) return true;
		}
		return false;
	}
	public new ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info, ItemDropRuleResolveAction resolveAction) {
		ItemDropAttemptResult result = default;
		if (info.rng.Next(chanceDenominator) < chanceNumerator) {
			RangeRandom chances = new(info.rng, 0, options.Length);
			for (int i = 0; i < options.Length; i++) {
				if (!options[i].CanDrop(info)) chances.Multiply(i, i + 1, 0);
			}
			if (chances.AnyWeight) {
				resolveAction(options[chances.Get()], info);
				result.State = ItemDropAttemptResultState.Success;
			} else {
				result.State = ItemDropAttemptResultState.DoesntFillConditions;
			}
		} else {
			result.State = ItemDropAttemptResultState.FailedRandomRoll;
		}
		return result;
	}
}
public readonly struct Variable_Rates_Tooltip : IItemDropRuleCondition, IIgnoreWhenHighlighting {
	public bool CanDrop(DropAttemptInfo info) => true;
	public bool CanShowItemDropInUI() => true;
	public string GetConditionDescription() => Language.GetOrRegister("Mods.Origins.Conditions.VariableRates").Value;
}
public class CoinsRangeRule(long minimum, long maximum) : IItemDropRule {
	readonly int maximumBonus = (int)(maximum - minimum);
	public List<IItemDropRuleChainAttempt> ChainedRules { get; } = [];
	public bool CanDrop(DropAttemptInfo info) => true;
	public ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info) {
		long value = minimum + info.rng.Next(maximumBonus + 1);
		foreach ((int itemId, int count) in ToCoins(value)) CommonCode.DropItem(info, itemId, count);
		return new() { State = ItemDropAttemptResultState.Success };
	}

	public static IEnumerable<(int itemId, int count)> ToCoins(long money) {
		int copper = (int)(money % 100);
		money /= 100;
		int silver = (int)(money % 100);
		money /= 100;
		int gold = (int)(money % 100);
		money /= 100;
		int plat = (int)money;
		if (copper > 0) yield return (itemId: 71, count: copper);
		if (silver > 0) yield return (itemId: 72, count: silver);
		if (gold > 0) yield return (itemId: 73, count: gold);
		if (plat > 0) yield return (itemId: 74, count: plat);
	}

	public void ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo) {
		IEnumerator<(int itemId, int count)> max = ToCoins(minimum + maximumBonus).GetEnumerator();
		bool did = false;
		foreach ((int itemId, int count) in ToCoins(minimum)) {
			if (did) drops[^1] = drops[^1] with { stackMin = 0, stackMax = 99 };
			did = true;
			max.MoveNext();
			int minCount = count;
			int maxCount = max.Current.count;
			MinMax(ref minCount, ref maxCount);
			drops.Add(new DropRateInfo(itemId, minCount, maxCount, ratesInfo.parentDroprateChance, ratesInfo.conditions));
		}
		Chains.ReportDroprates(ChainedRules, 1f, drops, ratesInfo);
	}
}