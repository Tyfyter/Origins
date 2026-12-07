using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using System;
using System.Text.Unicode;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using Terraria.UI.Chat;

namespace Origins.UI; 
public class ToastHandler : UIElement {
	public int toastHeight = 26;
	public int toastDuration = 60 * 6;
	public int keepLines = 0;
	public float toastHAlign = 0.5f;
	public bool drawPanels = true;
	public DynamicSpriteFont font = FontAssets.MouseText.Value;
	public override void OnInitialize() {
		font ??= FontAssets.MouseText.Value;
		OverflowHidden = true;
	}
	public override void Update(GameTime gameTime) {
		for (int i = 0; i < Elements.Count; i++) ((ToastElement)Elements[i]).index = Elements.Count - i;
		base.Update(gameTime);
		for (int i = Elements.Count - 1; i >= 0; i--) {
			if (((ToastElement)Elements[i]).remove) Elements.RemoveAt(i);
		}
	}
	public void Push(string text, Color color = default) {
		if (color == default) color = Color.White;
		Push(new(text, this) {
			TextColor = color
		});
	}
	private int PushTyping(string text, int charDelay, Color color = default) {
		if (color == default) color = Color.White;
		Push(new TypingToastElement(text, charDelay, this) {
			TextColor = color
		});
		int count = 0;
		for (int i = 0; i < text.Length; i++) {
			if (!TypingToastElement.SkipsDelay(text[i])) count++;
		}
		return (1 + charDelay) + count;
	}
	public void Push(ToastElement text) {
		Append(text);
		text.Activate();
	}
	public override bool ContainsPoint(Vector2 point) {
		for (int i = 0; i < Elements.Count; i++) if (Elements[i].ContainsPoint(point)) return true;
		return false;
	}
	public void RemoveLast() => ((ToastElement)Elements[^1]).time = toastDuration + 1;
	public class ToastElement(string text, ToastHandler handler) : UITextPanel<string>(text) {
		public int index;
		public bool remove;
		public int time = 0;
		protected float textScale = 1f;
		public override void OnInitialize() {
			Width.Set(0, 1f);
			Height.Set(handler.toastHeight, 0);
			Top.Set(handler.toastHeight, 0);
			DrawPanel = handler.drawPanels;
			TextHAlign = handler.toastHAlign;
			HAlign = handler.toastHAlign;
			VAlign = 1;
			PaddingTop = 6;
			PaddingBottom = 6;
			PaddingLeft = 6;
			PaddingRight = 6;
		}
		public override void Update(GameTime gameTime) {
			base.Update(gameTime);
			if (index <= handler.keepLines) time--;
			bool ending = ++time >= handler.toastDuration;
			float dest = -((handler.toastHeight + 4) * index);
			if (ending) dest = 0;
			dest += handler.toastHeight;
			float dist = Math.Abs(Top.Pixels - dest);
			bool recalc = Top.Pixels != dest;
			MathUtils.LinearSmoothing(ref Top.Pixels, dest, dist * 0.1f + 1f);
			if (recalc) Recalculate();
			else if (ending) remove = true;
		}
		protected override void DrawSelf(SpriteBatch spriteBatch) {
			using (new ScopedOverride<string>(ref _text, "")) base.DrawSelf(spriteBatch);
			DrawText(spriteBatch);
		}

		protected string _asterisks;
		public override void SetText(string text, float textScale, bool large) {
			base.SetText(text, textScale, large);
			this.textScale = textScale;
			Vector2 textSize = ChatManager.GetStringSize(handler.font, text.ToString(), new Vector2(textScale));
			if (Parent is not null) {
				float maxWidth = Parent.GetInnerDimensions().Width - PaddingLeft - PaddingRight;
				if (textSize.X > maxWidth) {
					float factor = maxWidth / textSize.X;
					textSize *= factor;
					textScale *= factor;
				}
			}
			textSize.Y = handler.font.LineSpacing * textScale;

			_textScale = textScale;
			_textSize = textSize;
			_isLarge = false;
			MinWidth.Set(textSize.X + PaddingLeft + PaddingRight, 0f);
			MinHeight.Set(textSize.Y + PaddingTop + PaddingBottom, 0f);
		}
		protected new void DrawText(SpriteBatch spriteBatch) {
			CalculatedStyle innerDimensions = GetInnerDimensions();
			Vector2 pos = innerDimensions.Position();
			pos.Y -= 2f * textScale;

			pos.X += (innerDimensions.Width - _textSize.X) * TextHAlign;
			string text = Text;
			if (HideContents) {
				if (_asterisks == null || _asterisks.Length != text.Length)
					_asterisks = new string('*', text.Length);

				text = _asterisks;
			}

			DrawBorderString(spriteBatch, handler.font, text, pos, _color, textScale);
		}
		protected static Vector2 DrawBorderString(SpriteBatch sb, DynamicSpriteFont font, string text, Vector2 pos, Color color, float scale = 1f, float anchorx = 0f, float anchory = 0f) {
			TextSnippet[] snippets = ChatManager.ParseMessage(text, color).ToArray();
			ChatManager.ConvertNormalSnippets(snippets);
			Vector2 vector = font.MeasureString(text);
			ChatManager.DrawColorCodedStringWithShadow(sb, font, snippets, pos, 0, color, new Vector2(anchorx, anchory) * vector, new Vector2(scale), out int hoveredSnippet, -1f, 1.5f);
			if (hoveredSnippet != -1) {
				Main.LocalPlayer.mouseInterface = true;
				snippets[hoveredSnippet].OnHover();
				if (Main.mouseLeft && Main.mouseLeftRelease) snippets[hoveredSnippet].OnClick();
			}
			return vector * scale;
		}
	}
	private class TypingToastElement(string text, int charDelay, ToastHandler handler) : ToastElement("", handler) {
		public static bool SkipsDelay(char c) => char.GetUnicodeCategory(c) is
			System.Globalization.UnicodeCategory.SpaceSeparator or
			System.Globalization.UnicodeCategory.LineSeparator or
			System.Globalization.UnicodeCategory.ParagraphSeparator or
			System.Globalization.UnicodeCategory.Control or
			System.Globalization.UnicodeCategory.Format;
		int delayCounter;
		public override void Update(GameTime gameTime) {
			base.Update(gameTime);
			if (_text.Length < text.Length) {
				if (delayCounter.CycleDownWithZero(charDelay)) {
					char c = text[_text.Length];
					if (SkipsDelay(c)) delayCounter = 0;
					SetText(_text + c);
				}
				time = 0;
			}
		}
	}
}
