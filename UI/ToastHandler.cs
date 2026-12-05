using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using System;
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
	public override void OnInitialize() {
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
		ToastElement newToast = new(text, this) {
			TextColor = color
		};
		Append(newToast);
		newToast.Activate();
	}
	public override bool ContainsPoint(Vector2 point) {
		for (int i = 0; i < Elements.Count; i++) if (Elements[i].ContainsPoint(point)) return true;
		return false;
	}
	class ToastElement(string text, ToastHandler handler) : UITextPanel<string>(text) {
		public int index;
		public bool remove;
		int time = 0;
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

		private string _asterisks;
		protected new void DrawText(SpriteBatch spriteBatch) {
			CalculatedStyle innerDimensions = GetInnerDimensions();
			Vector2 pos = innerDimensions.Position();
			if (_isLarge)
				pos.Y -= 10f * _textScale * _textScale;
			else
				pos.Y -= 2f * _textScale;

			pos.X += (innerDimensions.Width - _textSize.X) * TextHAlign;
			string text = Text;
			if (HideContents) {
				if (_asterisks == null || _asterisks.Length != text.Length)
					_asterisks = new string('*', text.Length);

				text = _asterisks;
			}

			if (_isLarge)
				Utils.DrawBorderStringBig(spriteBatch, text, pos, _color, _textScale);
			else
				DrawBorderString(spriteBatch, text, pos, _color, _textScale);
		}
		static Vector2 DrawBorderString(SpriteBatch sb, string text, Vector2 pos, Color color, float scale = 1f, float anchorx = 0f, float anchory = 0f) {
			TextSnippet[] snippets = ChatManager.ParseMessage(text, color).ToArray();
			ChatManager.ConvertNormalSnippets(snippets);
			DynamicSpriteFont value = FontAssets.MouseText.Value;
			Vector2 vector = value.MeasureString(text);
			ChatManager.DrawColorCodedStringWithShadow(sb, value, snippets, pos, 0, color, new Vector2(anchorx, anchory) * vector, new Vector2(scale), out int hoveredSnippet, -1f, 1.5f);
			if (hoveredSnippet != -1) {
				Main.LocalPlayer.mouseInterface = true;
				snippets[hoveredSnippet].OnHover();
				if (Main.mouseLeft && Main.mouseLeftRelease) snippets[hoveredSnippet].OnClick();
			}
			return vector * scale;
		}
	}
}
