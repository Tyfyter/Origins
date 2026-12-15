using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Origins.Projectiles {
	//separate global for organization
	[ReinitializeDuringResizeArrays, LegacyName("MeleeGlobalProjectile")]
	public class ResizingGlobalProjectile : GlobalProjectile {
		public static bool[] ApplyScaleToProjectile { get; } = ItemID.Sets.Factory.CreateBoolSet();
		public override bool InstancePerEntity => true;
		protected override bool CloneNewInstances => false;
		public float ScaleModifier { get; protected set; } = 1f;
		public override void OnSpawn(Projectile projectile, IEntitySource source) {
			if (source is EntitySource_ItemUse itemUse) {
				float scale = 1f;
				OriginPlayer originPlayer = itemUse.Player.OriginPlayer();
				if (ApplyScaleToProjectile[projectile.type]) scale = itemUse.Player.GetAdjustedItemScale(itemUse.Item);
				if (originPlayer.resizingGlove && projectile.CountsAsClass(originPlayer.resizingGloveAffectedClasses)) {
					scale *= originPlayer.resizingGloveScale;
				}
				SetScaleModifier(projectile, scale);
			}
		}
		public override void SendExtraAI(Projectile projectile, BitWriter bitWriter, BinaryWriter binaryWriter) {
			binaryWriter.Write(ScaleModifier);
		}
		public override void ReceiveExtraAI(Projectile projectile, BitReader bitReader, BinaryReader binaryReader) {
			ScaleModifier = binaryReader.ReadSingle();
		}
		public void SetScaleModifier(Projectile projectile, float modifier) {
			projectile.scale = (projectile.scale / ScaleModifier) * modifier;
			ScaleModifier = modifier;
			if (projectile.TryGetGlobalProjectile(out ExplosiveGlobalProjectile explosive)) {
				projectile.damage = (int)(projectile.damage * ScaleModifier);
				explosive.projectileBlastRadius *= ScaleModifier ;
			}
		}
	}
}
