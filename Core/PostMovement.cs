using System;
using Terraria;
using Terraria.ModLoader;

namespace Origins.Core;
public class PostUpdatePlayerMovement : ISimpleLoader {
	public static event Action<Player> Hook;
	static void ISimpleLoader.Load(Mod mod) {
		On_Player.GrabItems += On_Player_GrabItems;
	}
	static void On_Player_GrabItems(On_Player.orig_GrabItems orig, Player self, int i) {
		Hook?.Invoke(self);
		orig(self, i);
	}
}
public interface ISpecialWings {
	public void Update(Player player);
	class Loader : ISimpleLoader {
		static void ISimpleLoader.Load(Mod mod) => PostUpdatePlayerMovement.Hook += PostUpdatePlayerMovement_Hook;
		static void PostUpdatePlayerMovement_Hook(Player player) {
			Item item = player.equippedWings;
			item ??= EquipLoader.GetEquipTexture(EquipType.Wings, player.wingsLogic)?.Item?.Item;
			if (item?.ModItem is ISpecialWings specialWings) specialWings.Update(player);
		}
	}
}
