using Origins.Dev;
using Origins.Gores;
using Origins.Items.Accessories;
using Origins.Items.Tools;
using Origins.Items.Weapons.Demolitionist;
using Origins.Items.Weapons.Magic;
using Origins.Items.Weapons.Melee;
using Origins.Items.Weapons.Ranged;
using Origins.LootConditions;
using Origins.NPCs.Defiled;
using Origins.World;
using Origins.World.BiomeData;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Origins.NPCs.Ashen {
	public class Trash_Compactor_Mimic : Glowing_Mod_NPC, IAshenEnemy, IWikiNPC, ICustomWikiStat {
		public Rectangle DrawRect => new(0, 0, 60, 50);
		public int AnimationFrames => 1;
		public int FrameDuration => 1;
		public NPCExportType ImageExportType => NPCExportType.Bestiary;
		public override void Load() => this.AddBanner(25);
		public override void SetStaticDefaults() {
			Main.npcFrameCount[NPC.type] = 14;
			NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Confused] = true;
		}
		public bool? Hardmode => true;
		public override void SetDefaults() {
			NPC.width = 28;
			NPC.height = 44;
			NPC.aiStyle = NPCAIStyleID.Biome_Mimic;
			NPC.damage = 90;
			NPC.defense = 34;
			NPC.lifeMax = 3500;
			NPC.HitSound = SoundID.NPCHit4;
			NPC.DeathSound = SoundID.NPCDeath6;
			NPC.value = 30000f;
			NPC.knockBackResist = 0.1f;
			NPC.rarity = 5;
			AnimationType = NPCID.BigMimicCorruption;
			SpawnModBiomes = [
				ModContent.GetInstance<Underground_Ashen_Biome>().Type,
			];
		}
		public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
			bestiaryEntry.AddTags(
				this.GetBestiaryFlavorText()
			);
		}
		public override void ModifyNPCLoot(NPCLoot npcLoot) {
			npcLoot.Add(ItemDropRule.OneFromOptions(1,
				ModContent.ItemType<The_Claw>(),
				ModContent.ItemType<Laser_Target_Locator>(),
				ModContent.ItemType<AMRSL_Skewer>(),
				ModContent.ItemType<Pacemaker>(),
				ModContent.ItemType<Cupids_Arrow>()
			));
			npcLoot.Add(ItemDropRule.Common(ItemID.GreaterHealingPotion, 1, 5, 10));
			npcLoot.Add(ItemDropRule.Common(ItemID.GreaterManaPotion, 1, 5, 15));
			npcLoot.Add(ScavengerBonus.RAM(5, 15, amountDroppedMaximum: 2));
		}
		public override void HitEffect(NPC.HitInfo hit) {
			if (NPC.life <= 0) {
				OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic[0]);
				OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic[1]);
				OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic[2]);
				OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic[3]);
				for (int i = 0; i < 5; i++) {
					OriginExtensions.SpawnGoreByType(NPC.GetSource_Death(), Main.rand.NextVector2FromRectangle(NPC.Hitbox), NPC.velocity, GoreCache.Ashen_Generic);
				}
			}
		}
		public override void OnKill() {
			ProgressFlags.DownedTrashCompactorMimic.Set();
		}
	}
}
