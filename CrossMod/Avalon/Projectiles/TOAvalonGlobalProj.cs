using Avalon.Items.Weapons.Blah.Blahncher;
using Avalon.ModSupport.MLL.Projectiles;
using Avalon.Projectiles.Magic.Other;
using Avalon.Projectiles.Magic.Wands;
using Avalon.Projectiles.Melee.Swords;
using MonoMod.Cil;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using PE = Origins.ProjectileExtensions;
using static Terraria.ModLoader.ModContent;

namespace Origins.CrossMod.Avalon.Projectiles {
	[ExtendsFromMod("Avalon")]
	public class TOAvalonGlobalProj : GlobalProjectile {
		public static Dictionary<int, DamageClass> projectileTypes = [];
		public override void SetStaticDefaults() {
			if (ModContent.TryFind("Avalon/BoomlashSeed", out ModProjectile proj)) {
				this.SetExplosiveData(proj.Type, homingMulti: 0, priority: PE.TurretTargetPriority.none, noMultishot: true);
			} else {
				MonoModHooks.Modify(typeof(BoomlashProj).GetMethod(nameof(ModProjectile.OnKill)), iL => {
					ILCursor c = new(iL);
					c.GotoNext(MoveType.After, inst => inst.MatchCall<DamageClass>("get_Magic"));
					c.EmitDelegate(SetExplosive);
				});
			}
			try {
				Projectiles(this);
			} catch (Exception e) {
				if (Origins.LogLoadingError("MissingCrossModItem", nameof(TOAvalonGlobalProj), e)) throw;
			}
		}
		public override void SetDefaults(Projectile proj) {
			if (projectileTypes.TryGetValue(proj.type, out DamageClass value)) proj.MakeExplosive(value);
		}
		[NoJIT]
		public static void Projectiles(GlobalProjectile self) {
			self.SetExplosiveData<Blahcket>();
			self.SetExplosiveData<BoomlashProj>();
			self.SetExplosiveData<AeonStar>(homingMulti: 0, priority: PE.TurretTargetPriority.shiny);
			self.SetExplosiveData<TrueAeonStar>(homingMulti: 0, priority: PE.TurretTargetPriority.shiny);
			self.SetExplosiveData<TrueAeonStarShard>(32, 1, 5, 1, PE.TurretTargetPriority.shiny);
			self.SetExplosiveData<AeonExplosion>(homingMode: 0, priority: PE.TurretTargetPriority.none, noMultishot: true);
			self.SetExplosiveData<MagicGrenadeProj>(32);
			self.SetExplosiveData<MagicGrenadeBoom>(homingMulti: 0, priority: PE.TurretTargetPriority.none, noMultishot: true);
			int acidBomb = ProjectileType<AcidBombProj>();
			self.SetExplosiveData(acidBomb, DamageClasses.ThrownExplosive, 12, 1);
			Origins.ExplosiveBaseDamage.Add(acidBomb, 70);
			Origins.DamageModOnHit[acidBomb] = true;
			OriginsSets.Projectiles.NotExplodeOnNPCContact[acidBomb] = 32;
			int bloodBomb = ProjectileType<BloodBombProj>();
			self.SetExplosiveData(bloodBomb, DamageClasses.ThrownExplosive, 12, 1);
			Origins.ExplosiveBaseDamage.Add(bloodBomb, 70);
			Origins.DamageModOnHit[bloodBomb] = true;
			OriginsSets.Projectiles.NotExplodeOnNPCContact[bloodBomb] = 32;
			self.SetExplosiveData<AcidGrenadeProj>(32, 2);
			self.SetExplosiveData<AcidMineProj>(32, 2);
			self.SetExplosiveData<AcidRocketProj>(32, 2);
			self.SetExplosiveData<AcidSnowmanRocketProj>(32, 2);
			self.SetExplosiveData<BloodGrenadeProj>(32, 2);
			self.SetExplosiveData<BloodMineProj>(32, 2);
			self.SetExplosiveData<BloodRocketProj>(32, 2);
			self.SetExplosiveData<BloodSnowmanRocketProj>(32, 2);
		}
		public static DamageClass SetExplosive(DamageClass damageClass) => DamageClasses.ExplosiveVersion[damageClass];
	}
}
