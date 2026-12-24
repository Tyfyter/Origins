using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.UI;

namespace Origins.Items.Pets {
	public class Carrier_Pigeon : ModItem {
		internal static int projectileID = 0;
		internal static int buffID = 0;
		public static LocalizedText SellText { get; private set; }
		public static LocalizedText CooldownText { get; private set; }
		public static LocalizedText NoMerchantText { get; private set; }
		public static LocalizedText NothingToSellText { get; private set; }
		// placeholder until the pigeon sprite is in
		public override string Texture => "Terraria/Images/Item_" + ItemID.Bird;
		public override void SetStaticDefaults() {
			SellText = this.GetLocalization(nameof(SellText));
			CooldownText = this.GetLocalization(nameof(CooldownText));
			NoMerchantText = this.GetLocalization(nameof(NoMerchantText));
			NothingToSellText = this.GetLocalization(nameof(NothingToSellText));
		}
		public override void SetDefaults() {
			Item.DefaultToVanitypet(projectileID, buffID);
			Item.value = Item.buyPrice(gold: 10);
			Item.rare = ItemRarityID.Orange;
		}
		public override void UseStyle(Player player, Rectangle heldItemFrame) {
			if (player.whoAmI == Main.myPlayer && player.itemTime == 0) {
				player.AddBuff(Item.buffType, 3600);
			}
		}
	}
	public class Carrier_Pigeon_Travel_Shop : GlobalNPC {
		public override void SetupTravelShop(int[] shop, ref int nextSlot) {
			if (nextSlot < shop.Length && Main.rand.NextBool(4)) shop[nextSlot++] = ModContent.ItemType<Carrier_Pigeon>();
		}
	}
	public class Carrier_Pigeon_Buff : ModBuff {
		// placeholder until there's a buff icon
		public override string Texture => "Terraria/Images/Buff_" + BuffID.KingSlimePet;
		public override void SetStaticDefaults() {
			Main.buffNoSave[Type] = true;
			Main.buffNoTimeDisplay[Type] = true;
			Main.vanityPet[Type] = true;
			Carrier_Pigeon.buffID = Type;
		}
		public override void Update(Player player, ref int buffIndex) {
			player.buffTime[buffIndex] = 18000;
			if (player.whoAmI == Main.myPlayer && player.ownedProjectileCounts[Carrier_Pigeon.projectileID] <= 0) {
				Projectile.NewProjectile(player.GetSource_Buff(buffIndex), player.Center, Vector2.Zero, Carrier_Pigeon.projectileID, 0, 0f, player.whoAmI);
			}
		}
	}
	public class Carrier_Pigeon_P : ModProjectile {
		// placeholder until the pigeon sprite is in
		public override string Texture => "Terraria/Images/NPC_" + NPCID.Bird;
		public const int shop_time = 100;
		public const int item_time = 60;
		public const int max_flight_time = 60 * 20;
		public enum States {
			Following,
			Leaving,
			AtMerchant,
			Returning
		}
		public States State { get; set; }
		public int MerchantIndex { get; set; } = -1;
		public int Timer { get; set; }
		public override void SendExtraAI(BinaryWriter writer) {
			writer.Write((byte)State);
			writer.Write((short)MerchantIndex);
			writer.Write((short)Timer);
		}
		public override void ReceiveExtraAI(BinaryReader reader) {
			State = (States)reader.ReadByte();
			MerchantIndex = reader.ReadInt16();
			Timer = reader.ReadInt16();
		}
		public override void SetStaticDefaults() {
			Carrier_Pigeon.projectileID = Type;
			Main.projFrames[Type] = 5;
			Main.projPet[Type] = true;
		}
		public override void SetDefaults() {
			Projectile.width = 24;
			Projectile.height = 20;
			Projectile.tileCollide = false;
			Projectile.friendly = false;
			Projectile.netImportant = true;
		}
		public override bool? CanCutTiles() => false;
		public NPC Merchant => MerchantIndex >= 0 && MerchantIndex < Main.maxNPCs && Main.npc[MerchantIndex].active ? Main.npc[MerchantIndex] : null;
		public void StartTrip(NPC merchant) {
			State = States.Leaving;
			MerchantIndex = merchant.whoAmI;
			Timer = 0;
			Projectile.netUpdate = true;
			SoundEngine.PlaySound(SoundID.Item32, Projectile.Center);
		}
		public override void AI() {
			Player player = Main.player[Projectile.owner];
			if (player.dead || !player.active) player.ClearBuff(Carrier_Pigeon.buffID);
			if (player.HasBuff(Carrier_Pigeon.buffID)) Projectile.timeLeft = 2;
			Carrier_Pigeon_Player pigeon = player.GetModPlayer<Carrier_Pigeon_Player>();
			Vector2 idlePosition = player.Top + new Vector2(-48 * player.direction, -8);
			switch (State) {
				case States.Following:
				FollowPlayer(idlePosition);
				if (Projectile.owner == Main.myPlayer) HandleMouseOver(player, pigeon);
				break;

				case States.Leaving: {
					NPC merchant = Merchant;
					if (merchant is null || ++Timer > max_flight_time) {
						GoHome();
						break;
					}
					if (FlyTo(MerchantSpot(merchant), 12f)) {
						State = States.AtMerchant;
						Timer = 0;
						Projectile.netUpdate = true;
					}
					break;
				}

				case States.AtMerchant: {
					NPC merchant = Merchant;
					if (merchant is null) {
						GoHome();
						break;
					}
					FlyTo(MerchantSpot(merchant), 6f);
					if (Projectile.owner == Main.myPlayer) {
						if (Timer == 0) pigeon.StartSelling();
						if (Timer < item_time) pigeon.ShowItemsLeaving(Timer, Projectile.Center, merchant.Center);
						if (Timer == item_time) pigeon.SellBag(merchant, Projectile.Center);
					}
					if (++Timer >= shop_time) GoHome();
					break;
				}

				case States.Returning:
				if (FlyTo(idlePosition, 12f) || ++Timer > max_flight_time) {
					State = States.Following;
					Timer = 0;
					if (Projectile.owner == Main.myPlayer) pigeon.sellCooldown = Carrier_Pigeon_Player.sell_cooldown;
					Projectile.netUpdate = true;
				}
				break;
			}
			if (Math.Abs(Projectile.velocity.X) > 0.2f) Projectile.spriteDirection = Projectile.velocity.X > 0 ? 1 : -1;
			Projectile.rotation = Projectile.velocity.X * 0.05f;
			if (++Projectile.frameCounter >= 5) {
				Projectile.frameCounter = 0;
				Projectile.frame = (Projectile.frame + 1) % Main.projFrames[Type];
			}
		}
		void GoHome() {
			State = States.Returning;
			Timer = 0;
			Projectile.netUpdate = true;
		}
		// returns true once it's close enough
		bool FlyTo(Vector2 target, float speed) {
			Vector2 diff = target - Projectile.Center;
			float dist = diff.Length();
			if (dist > 600) speed *= 1.5f;
			if (dist < 16) {
				Projectile.velocity *= 0.8f;
				return true;
			}
			Projectile.velocity = Vector2.Lerp(Projectile.velocity, diff / dist * speed, 0.1f);
			return false;
		}
		void FollowPlayer(Vector2 idlePosition) {
			Vector2 diff = idlePosition - Projectile.Center;
			float dist = diff.Length();
			if (Projectile.owner == Main.myPlayer && dist > 2000) {
				Projectile.Center = idlePosition;
				Projectile.velocity *= 0.1f;
				Projectile.netUpdate = true;
				return;
			}
			float speed = dist > 600 ? 16 : 6;
			float inertia = dist > 600 ? 36 : 48;
			if (dist > 12) {
				Projectile.velocity = (Projectile.velocity * (inertia - 1) + diff / dist * speed) / inertia;
			} else if (Projectile.velocity == Vector2.Zero) {
				Projectile.velocity = new(-0.15f, -0.05f);
			}
		}
		static Vector2 MerchantSpot(NPC merchant) => merchant.Top + new Vector2(-merchant.direction * 24, -12);
		void HandleMouseOver(Player player, Carrier_Pigeon_Player pigeon) {
			if (player.mouseInterface || Main.mapFullscreen || !Projectile.Hitbox.Contains(Main.MouseWorld.ToPoint())) return;
			if (!Carrier_Pigeon_Player.InReach(player, Projectile)) return;
			player.noThrow = 2;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ModContent.ItemType<Carrier_Pigeon>();
			if (Main.mouseRight && Main.mouseRightRelease) {
				Main.mouseRightRelease = false;
				pigeon.ToggleBag();
			}
		}
	}
	public class Carrier_Pigeon_Player : ModPlayer {
		public const int bag_size = 20;
		public const int sell_cooldown = 180;
		public Item[] bag;
		public bool bagOpen;
		public int sellCooldown;
		List<int> selling;
		static bool[] npcSells;
		public override void Initialize() {
			bag = new Item[bag_size];
			selling = [];
			for (int i = 0; i < bag.Length; i++) bag[i] = new Item();
		}
		public Carrier_Pigeon_P Pet {
			get {
				foreach (Projectile projectile in Main.ActiveProjectiles) {
					if (projectile.owner == Player.whoAmI && projectile.ModProjectile is Carrier_Pigeon_P pet) return pet;
				}
				return null;
			}
		}
		public bool Busy => Pet is Carrier_Pigeon_P pet && pet.State != Carrier_Pigeon_P.States.Following;
		public void ToggleBag() {
			bagOpen = !bagOpen;
			if (bagOpen) {
				if (Player.chest != -1) Player.chest = -1;
				Main.playerInventory = true;
				Recipe.FindRecipes();
				SoundEngine.PlaySound(SoundID.MenuOpen);
			} else {
				SoundEngine.PlaySound(SoundID.MenuClose);
			}
		}
		static bool Sells(NPC npc) {
			if (npcSells is null) {
				npcSells = new bool[NPCLoader.NPCCount];
				foreach (AbstractNPCShop shop in NPCShopDatabase.AllShops) npcSells[shop.NpcType] = true;
			}
			return npc.type < npcSells.Length && npcSells[npc.type];
		}
		NPC FindMerchant() {
			NPC closest = null;
			float closestDist = float.PositiveInfinity;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (!npc.townNPC || !Sells(npc)) continue;
				float dist = npc.DistanceSQ(Player.Center);
				if (dist < closestDist) {
					closestDist = dist;
					closest = npc;
				}
			}
			return closest;
		}
		public static bool InReach(Player player, Projectile pet) => player.Center.DistanceSQ(pet.Center) < 200 * 200;
		static bool CanSell(Item item) => !item.IsAir && !item.IsACoin && item.value > 0;
		public void TryStartSell() {
			Carrier_Pigeon_P pet = Pet;
			if (pet is null || Busy || sellCooldown > 0) return;
			if (!bag.Any(CanSell)) {
				Main.NewText(Carrier_Pigeon.NothingToSellText.Value, Colors.RarityAmber);
				return;
			}
			if (FindMerchant() is not NPC merchant) {
				Main.NewText(Carrier_Pigeon.NoMerchantText.Value, Colors.RarityAmber);
				return;
			}
			pet.StartTrip(merchant);
		}
		public void StartSelling() {
			selling.Clear();
			for (int i = 0; i < bag.Length; i++) {
				if (CanSell(bag[i])) selling.Add(i);
			}
		}
		public void ShowItemsLeaving(int timer, Vector2 pigeonPosition, Vector2 merchantPosition) {
			if (selling.Count == 0) return;
			int every = Math.Max(Carrier_Pigeon_P.item_time / selling.Count, 1);
			if (timer % every != 0) return;
			int index = timer / every;
			if (index >= selling.Count) return;
			Item item = bag[selling[index]];
			if (!item.IsAir) Chest.VisualizeChestTransfer(pigeonPosition, merchantPosition, item, item.stack);
		}
		// same price the merchant would pay, but the coins go in the bag
		public void SellBag(NPC merchant, Vector2 pigeonPosition) {
			long earned = 0;
			foreach (int i in selling) {
				Item item = bag[i];
				if (!CanSell(item)) continue;
				if (!PlayerLoader.CanSellItem(Player, merchant, [], item)) continue;
				Player.GetItemExpectedPrice(item, out long sellPrice, out _);
				if (sellPrice <= 0) continue;
				earned += Math.Max(sellPrice / 5, 1) * item.stack;
				Item sold = item.Clone();
				bag[i] = new Item();
				PlayerLoader.PostSellItem(Player, merchant, [], sold);
			}
			selling.Clear();
			if (earned <= 0) return;
			AddCoins(earned);
			SoundEngine.PlaySound(SoundID.Coins, merchant.Center);
			Chest.VisualizeChestTransfer_CoinsBatch(merchant.Center, pigeonPosition, earned);
		}
		void AddCoins(long amount) {
			// gather the coins already in the bag so they stack together
			for (int i = 0; i < bag.Length; i++) {
				if (bag[i].IsACoin) {
					amount += (long)bag[i].value / 5 * bag[i].stack;
					bag[i] = new Item();
				}
			}
			int[] split = Utils.CoinsSplit(amount);
			int[] coinTypes = [ItemID.CopperCoin, ItemID.SilverCoin, ItemID.GoldCoin, ItemID.PlatinumCoin];
			for (int c = 3; c >= 0; c--) {
				int count = split[c];
				while (count > 0) {
					int stack = Math.Min(count, new Item(coinTypes[c]).maxStack);
					count -= stack;
					int slot = Array.FindIndex(bag, i => i.IsAir);
					if (slot == -1) {
						Player.QuickSpawnItem(Player.GetSource_FromThis(), coinTypes[c], stack);
					} else {
						bag[slot] = new Item(coinTypes[c], stack);
					}
				}
			}
		}
		public override void PostUpdate() {
			if (Player.whoAmI != Main.myPlayer) return;
			if (sellCooldown > 0) sellCooldown--;
			if (!bagOpen) return;
			Carrier_Pigeon_P pet = Pet;
			if (!Main.playerInventory || Player.chest != -1 || Main.npcShop > 0 || pet is null || (!Busy && !InReach(Player, pet.Projectile))) {
				bagOpen = false;
			}
		}
		public override void SaveData(TagCompound tag) {
			if (bag.Any(i => !i.IsAir)) tag["CarrierPigeonBag"] = bag.Select(i => ItemIO.Save(i)).ToList();
		}
		public override void LoadData(TagCompound tag) {
			if (tag.TryGet("CarrierPigeonBag", out List<TagCompound> items)) {
				for (int i = 0; i < items.Count && i < bag.Length; i++) bag[i] = ItemIO.Load(items[i]);
			}
		}
	}
	public class Carrier_Pigeon_UI : ModSystem {
		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers) {
			int inventoryIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Inventory"));
			if (inventoryIndex == -1) return;
			layers.Insert(inventoryIndex + 1, new LegacyGameInterfaceLayer(
				"Origins: Carrier Pigeon Bag",
				DrawBag,
				InterfaceScaleType.UI
			) { Active = Main.playerInventory && Main.LocalPlayer.GetModPlayer<Carrier_Pigeon_Player>().bagOpen });
		}
		static bool DrawBag() {
			Player player = Main.LocalPlayer;
			Carrier_Pigeon_Player pigeon = player.GetModPlayer<Carrier_Pigeon_Player>();
			bool busy = pigeon.Busy;
			float oldScale = Main.inventoryScale;
			Main.inventoryScale = 0.755f;
			float slotSize = TextureAssets.InventoryBack.Width() * Main.inventoryScale;
			int top = Main.instance.invBottom;
			for (int i = 0; i < pigeon.bag.Length; i++) {
				Vector2 position = new(73 + (i % 10) * 56 * Main.inventoryScale, top + (i / 10) * 56 * Main.inventoryScale);
				if (!busy && !PlayerInput.IgnoreMouseInterface && Utils.FloatIntersect(Main.mouseX, Main.mouseY, 0, 0, position.X, position.Y, slotSize, slotSize)) {
					player.mouseInterface = true;
					ItemSlot.Handle(pigeon.bag, ItemSlot.Context.BankItem, i);
				}
				ItemSlot.Draw(Main.spriteBatch, pigeon.bag, ItemSlot.Context.BankItem, i, position, busy ? Color.Gray : default);
			}
			Main.inventoryScale = oldScale;

			string text = pigeon.sellCooldown > 0 ? Carrier_Pigeon.CooldownText.Format(MathF.Ceiling(pigeon.sellCooldown / 60f)) : Carrier_Pigeon.SellText.Value;
			Vector2 textPosition = new(77, top + 2 * 56 * 0.755f + 6);
			Vector2 size = FontAssets.MouseText.Value.MeasureString(text);
			bool hovered = !busy && Utils.FloatIntersect(Main.mouseX, Main.mouseY, 0, 0, textPosition.X, textPosition.Y, size.X, size.Y);
			if (hovered) {
				player.mouseInterface = true;
				if (Main.mouseLeft && Main.mouseLeftRelease) {
					Main.mouseLeftRelease = false;
					pigeon.TryStartSell();
				}
			}
			Color color = busy || pigeon.sellCooldown > 0 ? Color.Gray : hovered ? Main.OurFavoriteColor : Color.White;
			Utils.DrawBorderString(Main.spriteBatch, text, textPosition, color, hovered ? 1.1f : 1f);
			return true;
		}
	}
}
