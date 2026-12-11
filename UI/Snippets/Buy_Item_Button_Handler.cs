using CalamityMod.Items.BaseItems;
using Microsoft.Xna.Framework.Graphics;
using MonoMod.Cil;
using Origins.Core;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent.UI;
using Terraria.GameContent.UI.Chat;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.UI;
using Terraria.UI.Chat;

namespace Origins.UI.Snippets {
	public class Buy_Item_Button_Handler : AdvancedTextSnippetHandler<Buy_Item_Button_Handler.Options> {
		public record struct Options(ShopItem Cost, ShopItem ToBuy = default, bool Centered = false);
		public override Options DefaultOptions => new(Cost: default);
		public override IEnumerable<string> Names => ["buyitem"];
		public override IEnumerable<SnippetOption> GetOptions() => [
			CreateShopItemOption("cost", value => options.Cost = value),
			CreateShopItemOption("item", value => options.ToBuy = value),
			SnippetOption.CreateFlagOption("Center", () => options.Centered = true)
		];
		public static SnippetOption CreateShopItemOption(string name, Action<ShopItem> setter) {
			return new SnippetOption(name, "(?:[\\w\\/]+|-?\\d+)(?:,\\d+)?\\|?", delegate (string match) {
				string[] info = match.Split(',');
				if (info[0][^1] == '|') info[0] = info[0][..^1];
				long amount;
				int currencySystem = -1;
				bool isCurrency = true;
				if (info.Length > 1) {
					amount = long.Parse(info[1]);
					isCurrency = int.TryParse(info[0], NumberStyles.AllowLeadingSign, NumberFormatInfo.InvariantInfo, out currencySystem);
				} else if (!long.TryParse(info[0], out amount)) {
					amount = 1;
					isCurrency = false;
				}
				if (isCurrency) {
					setter(new(currencySystem, amount));
				} else {
					Item item;
					if (ItemID.Search.TryGetId(info[0], out int id)) item = new(id, (int)amount);
					else item = new(ItemID.None);
					setter(new(item));
				}
			});
		}
		[StructLayout(LayoutKind.Explicit)]
		public readonly struct ShopItem {
			[FieldOffset(0)]
			readonly Item item;
			[FieldOffset(0)]
			readonly CurrencyValue currency;
			[FieldOffset(8)]
			readonly bool isItem;
			public bool IsValid => isItem || currency != null;
			public ShopItem(Item item) {
				this.item = item;
				isItem = true;
			}
			public ShopItem(int currencySystem, long amount) {
				currency = new(currencySystem, amount);
				isItem = false;
			}
			public bool TryPay(Player player, long fallbackPrice) {
				if (isItem) {
					Item item = this.item;
					if (player.CountItem(item.type, item.stack) < item.stack) return false;
					Questing.Quest.ConsumeItems(player.inventory, (i => i.type == item.type, item.stack));
					return true;
				} else if (currency is not null) {
					return player.BuyItem(currency.amount, currency.system);
				} else return player.BuyItem(fallbackPrice);
			}
			public IEnumerable<Item> GetItems() => isItem ? [item] : currency.GetItems();
			public void Give(Player player) {
				foreach (Item item in GetItems()) player.QuickSpawnItem(new EntitySource_Misc("trade"), item, item.stack);
			}
			sealed class CurrencyValue {
				static A<(int type, int value)[]> values = new([
					(ItemID.PlatinumCoin, 1000000),
					(ItemID.GoldCoin, 10000),
					(ItemID.SilverCoin, 100),
					(ItemID.CopperCoin, 1)
				]);
				public readonly int system;
				public readonly long amount;
				static readonly FastFieldInfo<CustomCurrencySystem, Dictionary<int, int>> _valuePerUnit = "_valuePerUnit";
				public CurrencyValue(int system, long amount) {
					this.system = system;
					this.amount = amount;
					values.EnsureInBounds(system);
					if (values[system] is null) {
						if (CustomCurrencyManager.TryGetCurrencySystem(system, out CustomCurrencySystem currencySystem)) {
							values[system] = _valuePerUnit.GetValue(currencySystem).OrderByDescending(kvp => kvp.Value).Select(kvp => (kvp.Key, kvp.Value)).ToArray();
						} else {
							values[system] = [];
						}
					}
				}
				public IEnumerable<Item> GetItems() {
					(int type, int value)[] values = CurrencyValue.values[system];
					long amountToGive = amount;
					for (int i = 0; i < values.Length; i++) {
						long count = amountToGive / values[i].value;
						if (count > 0) yield return new(values[i].type, (int)count);
						amountToGive -= count * values[i].value;
						if (amountToGive <= 0) break;
					}
				}
				struct A<T>(params T[] values) {
					T[] values = values;
					public readonly ref T this[int index] => ref values[index + 1];
					public void EnsureInBounds(int index) {
						index++;
						if (values.Length <= index) Array.Resize(ref values, index);
					}
				}
			}
		}
		public class Buy_Item_Button_Snippet : WrappingTextSnippet {
			public Options Options;
			public bool isCentered;
			readonly long fallbackCost;
			readonly string hoverDisplay;
			public static Color DefaultColor => Color.White;
			public static AutoLoadingTexture Panel = "Terraria/Images/UI/CharCreation/PanelGrayscale";
			public static AutoLoadingTexture Border = "Terraria/Images/UI/CharCreation/CategoryPanelBorder";
			public Buy_Item_Button_Snippet(string text, Color color, Options options, float scale = 1f) : base(text, color, scale) {
				Options = options;
				isCentered = options.Centered;
				CheckForHover = true;
				Item[] toBuy = options.ToBuy.GetItems().ToArray();
				fallbackCost = toBuy.Sum(item => item.value * (long)item.stack);
				hoverDisplay = $"{string.Concat(options.Cost.GetItems().Select(ItemTagHandler.GenerateTag))} --> {string.Concat(toBuy.Select(ItemTagHandler.GenerateTag))}";
			}
			public override void Update() {
				Color = DefaultColor;
				if (Main.InGameUI.CurrentState != Main.BestiaryUI) Options.Centered = false;
				else Options.Centered = isCentered;
			}
			public override void OnHover() {
				UICommon.TooltipMouseText(hoverDisplay);
				if (!IsHovered /*&& Main.InGameUI.CurrentState == Main.BestiaryUI*/) {
					SoundEngine.PlaySound(SoundID.MenuTick, Main.LocalPlayer.Center);
					Color = Color.Yellow;
				} else Color = Color.White;
			}
			public override void OnClick() {
				Player player = Main.LocalPlayer;
				if (!NetmodeActive.MultiplayerClient && Options.Cost.TryPay(player, fallbackCost)) {
					Options.ToBuy.Give(player);
					SoundEngine.PlaySound(SoundID.Coins, player.Center);
				}
			}
			public override bool UniqueDraw(bool justCheckingString, out Vector2 size, SpriteBatch spriteBatch, Vector2 position = default, Color color = default, float scale = 1) {
				size = Vector2.Zero;
				Vector2 offset = new(4);
				position += offset;
				bool IsCentered(out Vector2 size) => Centered_Snippet_Handler.Centered_Snippet.UniqueDraw(justCheckingString, Text, Font, out size, spriteBatch, MaxWidth, position, Color, scale, Origin);

				if (!justCheckingString /*&& Main.InGameUI.CurrentState == Main.BestiaryUI*/) {
					Vector2 textScale = ChatManager.GetStringSize(Font, Text, new(scale), -1);
					Vector2 btnScale = textScale * new Vector2(0.035f, 0.02f);
					Vector2 origin = Origin;

					if (Options.Centered) origin += Vector2.UnitX * textScale.X * 0.5f * scale;
					using (position.ScopedOverride(position + (Options.Centered ? Vector2.UnitX * MaxWidth * 0.5f * scale : -offset * new Vector2(2.5f, 1)) - offset)) {
						void DrawButtonPart(Texture2D tex, Color color) => spriteBatch.Draw(tex, position, null, color, 0, origin, btnScale, SpriteEffects.None, 0);

						DrawButtonPart(Panel, FromHexRGB(0x495EAB));
						if (IsHovered) {
							DrawButtonPart(Border, Color.White);
						}
					}
				}
				return Options.Centered && IsCentered(out size);
			}
		}
		public override TextSnippet Parse(string text, Color baseColor, Options options) {
			return new Buy_Item_Button_Snippet(text.Trim(), baseColor, options);
		}
		struct Allow9999Plat : ISimpleLoader {
			static void ISimpleLoader.Load(Mod mod) {
				IL_Utils.CoinsCombineStacks += IL_Utils_CoinsCombineStacks;
			}
			static void IL_Utils_CoinsCombineStacks(ILContext il) {
				ILCursor c = new(il);
				while (c.TryGotoNext(MoveType.Before, i => i.MatchLdcI4(999999999))) {
					c.RemoveRange(2);
					c.MoveAfterLabels();
					c.EmitLdcI8(9999999999L);
				}
			}
		}
	}
}
