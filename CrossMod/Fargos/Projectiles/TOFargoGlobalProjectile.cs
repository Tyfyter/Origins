using Fargowiltas.Content.Projectiles.Explosives;
using MonoMod.Cil;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace Origins.CrossMod.Fargos.Projectiles {
	[ExtendsFromMod(nameof(Fargowiltas))]
	public class TOFargoGlobalProjectile : GlobalProjectile {
		public static Dictionary<int, DamageClass> projectileTypes = [];
		public override void SetStaticDefaults() {
			try {
				FargosProjectile(this);
			} catch (Exception e) {
				if (Origins.LogLoadingError("MissingCrossModItem", nameof(TOFargoGlobalProjectile), e)) throw;
			}
		}
		public override void SetDefaults(Projectile proj) {
			if (projectileTypes.TryGetValue(proj.type, out DamageClass value)) proj.MakeExplosive(value);
		}

		[NoJIT]
		public static void FargosProjectile(GlobalProjectile self) {
			self.SetExplosiveData<ShurikenProj>(DamageClasses.ThrownExplosive, 12, 1, 0, priority: ProjectileExtensions.TurretTargetPriority.none);
			Origins.ExplosiveBaseDamage.Add(ModContent.ProjectileType<ShurikenProj>(), 10);

			MonoModHooks.Modify(typeof(ShurikenProj).GetMethod(nameof(ModProjectile.OnKill)), iL => {
				ILCursor c = new(iL);
				c.GotoNext(MoveType.After, inst => inst.MatchCall<WorldGen>("CanKillTile"));
				c.EmitLdarg0();
				c.EmitDelegate(CanSplodeTiles);
			});
		}
		public static bool CanSplodeTiles(bool CanKillTile, Projectile proj) => CanKillTile && !Main.player[proj.owner].OriginPlayer().pincushion;
	}
}
