using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.InteropServices;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.UI.Chat;

namespace Origins.UI.Snippets {
	public class Buy_Item_Button_Handler : AdvancedTextSnippetHandler<Buy_Item_Button_Handler.Options> {
		public record struct Options(Item ToBuy, int CurrencyType, long CurrencyAmt, bool Centered);
		public override Options DefaultOptions => new(null, CustomCurrencyID.None, -1, false);
		public override IEnumerable<string> Names => ["buyitem"];
		public override IEnumerable<SnippetOption> GetOptions() => [
			CreateValueOption("Currency", value => {
				options.CurrencyAmt = value[0];
				options.CurrencyType = (int)value.GetIfInRange(1, -1);
			}),
			CreateItemOption("ToBuy", value => {
				value.shopSpecialCurrency = options.CurrencyType;
				if (options.CurrencyAmt >= 0) value.shopCustomPrice = -1;
				options.ToBuy = value;
			}),
			SnippetOption.CreateFlagOption("Center", () => options.Centered = true)
		];
		public static SnippetOption CreateValueOption(string name, Action<long[]> setter) {
			static string P([StringSyntax(StringSyntaxAttribute.Regex)] params string[] parts) => string.Concat(parts);
			return new SnippetOption(name, "(?:(?:-?\\d+,?\\d+)|v\\d+(?:,?\\d+){0,3})", delegate (string match) {
				long[] info = (match.StartsWith('v') ? match[1..] : match).Split(',').Select(long.Parse).ToArray();
				if (match.StartsWith('v')) {
					setter([info[0] + info.GetIfInRange(1) * 100 + info.GetIfInRange(2) * 100 * 100 + info.GetIfInRange(3) * 100 * 100 * 100]);
				} else setter(info);
			});
		}
		public static SnippetOption CreateItemOption(string name, Action<Item> setter) {
			return new SnippetOption(name, "[\\w\\/]+(?:,\\d+)?", delegate (string match) {
				string[] info = match.Split(',');
				Item item;
				int amt = Math.Max(int.Parse(info.GetIfInRange(1, "1")), 1);
				if (ItemID.Search.TryGetId(info[0], out int id)) item = new Item(id, amt);
				else item = new Item(ItemID.None, amt);

				setter(item);
			});
		}
		public class Buy_Item_Button_Snippet : WrappingTextSnippet {
			public Options Options;
			public bool isCentered;
			public Color DefaultColor => Color.White;
			public static AutoLoadingTexture Panel = "Terraria/Images/UI/CharCreation/PanelGrayscale";
			public static AutoLoadingTexture Border = "Terraria/Images/UI/CharCreation/CategoryPanelBorder";
			public Buy_Item_Button_Snippet(string text, Color color, Options options, float scale = 1f) : base(text, color, scale) {
				Options = options;
				isCentered = options.Centered;
				CheckForHover = true;
				if (string.IsNullOrEmpty(Text)) Text = Options.ToBuy.HoverName;
				if (Options.ToBuy is null || Options.ToBuy.IsAir) Text = "Invalid Item or Formatting";
			}
			public override void Update() {
				Color = DefaultColor;
				if (Main.InGameUI.CurrentState != Main.BestiaryUI) Options.Centered = false;
				else Options.Centered = isCentered;
			}
			public override void OnHover() {
				if (NetmodeActive.SinglePlayer) {
					if (!IsHovered /*&& Main.InGameUI.CurrentState == Main.BestiaryUI*/) {
						SoundEngine.PlaySound(SoundID.MenuTick, Main.LocalPlayer.Center);
						Color = Color.Yellow;
					} else Color = Color.White;
				}
			}
			public override void OnClick() {
				Item itm = Options.ToBuy;
				Player player = Main.LocalPlayer;
				if (!NetmodeActive.MultiplayerClient && itm is not null && player.BuyItem(itm.shopCustomPrice.HasValue ? Options.CurrencyAmt : itm.value, itm.shopSpecialCurrency)) {
					player.QuickSpawnItem(itm.GetSource_GiftOrReward(), itm, itm.stack);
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
	}
}
