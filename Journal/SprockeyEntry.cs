using Microsoft.Xna.Framework.Graphics;
using Origins.Core;
using Origins.Items.Mounts.Star_Soldier;
using Origins.UI;
using Origins.UI.Snippets;
using PegasusLib;
using ReLogic.Graphics;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.RegularExpressions;
using Terraria;
using Terraria.Audio;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using Terraria.UI.Chat;

namespace Origins.Journal; 
public abstract class SprockeyEntry : JournalEntry {
	public override DynamicSpriteFont FontOverride => Star_Soldier.Font;
	public override JournalSortIndex SortIndex => new("Wire_Tutorial", 100);
	public override void OnUnlock() {
		switch (Main.LocalPlayer.OriginPlayer().sprockeyHelpRate) {
			case Sprockey_Help_Rate_Handler.Options.Never:
			return;
		}
		ModContent.GetInstance<SprockeyHUD>().PushLines(FullText.Value);
	}
	public static void AddEntryOnUse<TEntry>(ModItem item) where TEntry : SprockeyEntry => AddEntryOnUse<TEntry>(item.Item);
	public static void AddEntryOnUse<TEntry>(Item item) where TEntry : SprockeyEntry => AddEntryOnUse<TEntry>(item.type);
	public static void AddEntryOnUse<TEntry>(int type) where TEntry : SprockeyEntry => AddJournalEntry<TEntry>(ref OriginsSets.Items.JournalEntriesOnUse[type]);
	class SprockeySay : ModCommand {
		public override string Command => "sprockeysays";
		public override CommandType Type => CommandType.Chat;
		public override bool IsCaseSensitive => true;
		public override void Action(CommandCaller caller, string input, string[] args) {
			input = string.Join(' ', args.Select(a => {
				if (a[0] == '$') {
					int indexOfArgs = a.IndexOf('{');
					if (indexOfArgs != -1) return Language.GetTextValue(a[1..indexOfArgs], a[(indexOfArgs + 1)..^1].Split(','));
					return Language.GetTextValue(a[1..]);
				}
				return a;
			}));
			ModContent.GetInstance<SprockeyHUD>().PushLines(input);
		}
	}
	public class SprockeyHUD : ModSystem {
		readonly UserInterface userInterface = new();
		readonly SprockeyState state = new();
		readonly Queue<ISprockeyLine> lines = new();
		int cooldown;
		SprockeyConfiguration config = SprockeyConfiguration.Default;
		public void PushLines(string entry) {
			string[] lines = entry.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
			foreach (string line in lines) {
				foreach (Match match in Format.Matches(line)) {
					if (match.Groups[1].Success) {
						this.lines.Enqueue(new ControlSprockeyLine((Journal_Control_Handler.Journal_Control_Snippet)ChatManager.ParseMessage(match.Value, Color.White)[0]));
					} else if (match.Groups[2].Success) {
						this.lines.Enqueue(new ConfigurationSprockeyLine(match.Groups[2].Value));
					} else if (match.Groups[3].Success) {
						this.lines.Enqueue(new FlowSprockeyLine(Enum.Parse<FlowSprockeyLine.SprockeyFlow>(match.Groups[3].Value, true)));
					} else {
						if (ChatManager.GetStringSize(Star_Soldier.Font, match.Value, Vector2.One).X >= state.toastHandler.GetInnerDimensions().Width) {
							string[] cutLines = Star_Soldier.Font.CreateWrappedText(match.Value, state.toastHandler.GetInnerDimensions().Width).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
							for (int i = 0; i < cutLines.Length - 1; i++) {
								this.lines.Enqueue(new CutTextSprockeyLine(cutLines[i]));
							}
							this.lines.Enqueue(new TextSprockeyLine(cutLines[^1]));
						} else {
							this.lines.Enqueue(new TextSprockeyLine(match.Value));
						}
					}
				}
			}
			config = SprockeyConfiguration.Default;
			state.toastHandler.keepLines = config.KeepLines;
		}
		public override void UpdateUI(GameTime gameTime) {
			if (userInterface.CurrentState is null) {
				if (lines.Count > 0) userInterface.SetState(state);
			}
			if (cooldown <= 0) {
				if (lines.TryPeek(out ISprockeyLine result)) {
					if (result.CanContinue) {
						cooldown = 0;
						result.Process(this);
						if (config.RemoveLast) {
							config.RemoveLast = false;
							state.toastHandler.RemoveLast();
						} else if (config.ReplaceLast is not null) {
							((ToastHandler.ToastElement)state.toastHandler.Children.Last()).SetText(config.ReplaceLast);
							config.ReplaceLast = null;
						}
						lines.Dequeue();
						if (result.HasDelay) cooldown += config.Rate;
						cooldown += config.SingleDelay;
						config.SingleDelay = 0;
					} else cooldown = 2;
					state.toastHandler.keepLines = config.KeepLines;
				} else if (userInterface.CurrentState is not null) {
					state.toastHandler.keepLines.Cooldown();
					if (!state.toastHandler.Children.Any()) userInterface.SetState(null);
					cooldown = config.Rate;
				}
			} else cooldown--;
			userInterface.Update(gameTime);
		}
		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers) {
			int inventoryIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Radial Hotbars"));
			if (inventoryIndex != -1) {
				layers.Insert(inventoryIndex + 1, new LegacyGameInterfaceLayer(
					"Origins: Set Bonus Inventory UI",
					delegate {
						userInterface?.Draw(Main.spriteBatch, Main._drawInterfaceGameTime);
						return true;
					},
					InterfaceScaleType.UI)
				);
			}
		}
		class SprockeyState : UIState {
			SprockeyHUD hud;
			public ToastHandler toastHandler;
			AutoLoadingTexture texture = "Origins/UI/Sprockey";
			int frame;
			int frameCounter;
			public SprockeyState() {
				Append(toastHandler = new() {
					Left = new(0, 0),
					Top = new(0, 0.1f),
					Width = new(0, 0.875f),
					Height = new(0, 0.8f),
					keepLines = 3,
					toastHAlign = 1,
					drawPanels = false
				});
			}
			public override void OnInitialize() {
				toastHandler.font = Star_Soldier.Font;
				hud = ModContent.GetInstance<SprockeyHUD>();
			}
			protected override void DrawSelf(SpriteBatch spriteBatch) {
				if (frameCounter.CycleDown(hud.config.AnimationTicks)) this.frame++;
				if (this.frame < hud.config.AnimationStart) {
					this.frame = hud.config.AnimationStart + hud.config.AnimationFrames - 1;
					frameCounter = hud.config.AnimationTicks;
				} else if (this.frame >= hud.config.AnimationStart + hud.config.AnimationFrames) {
					this.frame = hud.config.AnimationStart;
					frameCounter = hud.config.AnimationTicks;
				}
				Vector2 pos = new(toastHandler.GetOuterDimensions().ToRectangle().Right, Main.screenHeight * 0.8f);
				Rectangle frame = texture.Frame(verticalFrames: 27, frameY: this.frame);
				frame.Height -= 1;
				spriteBatch.Draw(
					texture,
					pos,
					frame,
					Color.White,
					0,
					Vector2.Zero,
					(Main.screenWidth - pos.X) / frame.Width,
					SpriteEffects.None,
				0);
			}
		}
		static string RegOpt([StringSyntax("Regex")] params string[] pattern) {
			return $"(?:{string.Join('|', pattern)})";
		}
		static readonly Regex Format = new(RegOpt(
			"((?<!\\\\)\\[jctrl(?:\\/[^:]+)?:.+?(?<!\\\\)\\])",
			"(?:(?<!\\\\)\\[sprokctrl:(.+?)(?<!\\\\)\\])",
			"(?:(?<!\\\\)\\[sprokflow:(.+?)(?<!\\\\)\\])",
			"(?:.+?(?:$|(?=\\[(?:jctrl|sprokctrl|sprokflow))))"
		), RegexOptions.Compiled);
		interface ISprockeyLine {
			public string Text => null;
			public bool CanContinue => true;
			public bool HasDelay => true;
			public void Process(SprockeyHUD hud) {
				hud.state.toastHandler.Push(Text);
				SoundEngine.PlaySound(Origins.Sounds.SprockeyBlurb);
			}
		}
		readonly record struct TextSprockeyLine(string Text) : ISprockeyLine;
		readonly record struct CutTextSprockeyLine(string Text) : ISprockeyLine {
			bool ISprockeyLine.HasDelay => false;
		}
		readonly record struct ControlSprockeyLine(Journal_Control_Handler.Journal_Control_Snippet Snippet) : ISprockeyLine {
			bool ISprockeyLine.HasDelay => false;
			public bool CanContinue {
				get {
					bool shouldBreak = false;
					int i = 0;
					float telemetryLength = 0;
					Snippet.Process(new(null, null, ref i, ref telemetryLength, int.MaxValue, -1, ref shouldBreak));
					return !shouldBreak;
				}
			}
			void ISprockeyLine.Process(SprockeyHUD hud) { }
		}
		readonly record struct ConfigurationSprockeyLine(string Options) : ISprockeyLine {
			bool ISprockeyLine.HasDelay => false;
			void ISprockeyLine.Process(SprockeyHUD hud) => SprockeyConfiguration.Modify(Options, ref hud.config);
		}

		public record struct SprockeyConfiguration(
			int Rate = 60,
			bool RemoveLast = false,
			string ReplaceLast = null,
			int SingleDelay = 0,
			int AnimationStart = 0,
			int AnimationFrames = 2,
			int AnimationTicks = 20,
			int KeepLines = 4
		) {
			public static readonly SprockeyConfiguration Default = new(RemoveLast: false);
			static SprockeyConfiguration config;
			public static void Modify(string options, ref SprockeyConfiguration config) {
				SprockeyConfiguration.config = config;
				SnippetHelper.ParseOptions(options, SprockeyConfiguration.options);
				config = SprockeyConfiguration.config;
			}
			readonly static SnippetOption[] options = [
				SnippetOption.CreateFlagOption("reset", () => config = Default),
				SnippetOption.CreateFlagOption("removeLast", () => config.RemoveLast = true),
				SnippetOption.CreateStringOption("replaceLast", value => config.ReplaceLast = value),
				SnippetOption.CreateIntOption("doDelay", value => config.SingleDelay = value),
				SnippetOption.CreateIntOption("rate", value => config.Rate = value),
				SnippetOption.CreateIntOption("keepLines", value => config.KeepLines = value),
				SnippetOption.CreateIntsOption("animation", 2..3, value => {
					config.AnimationStart = value[0];
					config.AnimationFrames = value[1];
					if (value.Length > 2) config.AnimationTicks = value[2];
				}),
			];
			class Handler : ITagHandler, ISimpleLoader {
				static void ISimpleLoader.Load(Mod mod) => ChatManager.Register<Handler>("sprokctrl");
				TextSnippet ITagHandler.Parse(string text, Color baseColor, string options) => new();
			}
		}
		readonly record struct FlowSprockeyLine(FlowSprockeyLine.SprockeyFlow Flow) : ISprockeyLine {
			bool ISprockeyLine.HasDelay => false;
			void ISprockeyLine.Process(SprockeyHUD hud) { }
			bool ISprockeyLine.CanContinue => Flow switch {
				SprockeyFlow.AwaitFrequencySelection => Main.LocalPlayer.OriginPlayer().sprockeyHelpRate != Sprockey_Help_Rate_Handler.Options.NotSelectedYet,
				_ => throw new NotImplementedException(),
			};
			class Handler : ITagHandler, ISimpleLoader {
				static void ISimpleLoader.Load(Mod mod) => ChatManager.Register<Handler>("sprokflow");// I cant stop drinking oil
				TextSnippet ITagHandler.Parse(string text, Color baseColor, string options) => new();
			}
			public enum SprockeyFlow {
				AwaitFrequencySelection
			}
		}
	}
}
public class Any_Powerable_Entry : SprockeyEntry {
	public override JournalSortIndex SortIndex => base.SortIndex with { Part = 1 };
}
public class Transistor_Entry : SprockeyEntry { }
public class Delay_Component_Entry : SprockeyEntry { }
public class Logic_Components_Entry : SprockeyEntry { }
public class Radio_Component_Entry : SprockeyEntry { }
public class Edge_Detector_Entry : SprockeyEntry { }
public class Mechanical_Key_Node_Entry : SprockeyEntry { }
public class Gas_Generator_Entry : SprockeyEntry { }
public class Solar_Battery_Entry : SprockeyEntry { }
public class Wind_Turbine_Entry : SprockeyEntry { }
public class Wave_Energy_Converter_Entry : SprockeyEntry { }
public class White_Wire_Upgrade_Entry : SprockeyEntry { }
public class Logic_Component_Upgrade_Entry : SprockeyEntry { }
