using Origins.Core;
using Origins.Items.Mounts.Star_Soldier;
using Origins.UI;
using Origins.UI.Snippets;
using ReLogic.Graphics;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.RegularExpressions;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using Terraria.UI.Chat;

namespace Origins.Journal; 
public abstract class SprockeyEntry : JournalEntry {
	public override DynamicSpriteFont FontOverride => Star_Soldier.Font;
	public override JournalSortIndex SortIndex => new("Wire_Tutorial", 100);
	public override void OnUnlock() {
		Main.LocalPlayer.OriginPlayer().sprockeyHelpRate = Sprockey_Help_Rate_Handler.Options.NotSelectedYet;
		switch (Main.LocalPlayer.OriginPlayer().sprockeyHelpRate) {
			case Sprockey_Help_Rate_Handler.Options.Never:
			return;
		}
		ModContent.GetInstance<SprockeyHUD>().PushLines(FullText.Value);
	}
	public static void AddEntryOnUse<TEntry>(ModItem item) where TEntry : SprockeyEntry => AddEntryOnUse<TEntry>(item.Item);
	public static void AddEntryOnUse<TEntry>(Item item) where TEntry : SprockeyEntry => AddEntryOnUse<TEntry>(item.type);
	public static void AddEntryOnUse<TEntry>(int type) where TEntry : SprockeyEntry => AddJournalEntry<TEntry>(ref OriginsSets.Items.JournalEntriesOnUse[type]);
	class SprockeyHUD : ModSystem {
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
					} else {
						this.lines.Enqueue(new TextSprockeyLine(match.Value));
					}
				}
			}
			state.toastHandler.keepLines = 4;
		}
		public override void UpdateUI(GameTime gameTime) {
			if (userInterface.CurrentState is null) {
				if (lines.Count > 0) userInterface.SetState(state);
			}
			if (cooldown <= 0) {
				if (lines.TryPeek(out ISprockeyLine result)) {
					if (result.CanContinue) {
						result.Process(this);
						lines.Dequeue();
						cooldown = config.Rate;
					} else cooldown = 2;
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
			public ToastHandler toastHandler;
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
			}
		}
		static string RegOpt([StringSyntax("Regex")] params string[] pattern) {
			return $"(?:{string.Join('|', pattern)})";
		}
		static readonly Regex Format = new(RegOpt(
			"((?<!\\\\)\\[jctrl(?:\\/[^:]+)?:.+?(?<!\\\\)\\])",
			"(?:(?<!\\\\)\\[sprokctrl:(.+?)(?<!\\\\)\\])",
			"(?:.+?(?:$|(?=\\[(?:jctrl|sprokctrl))))"
		), RegexOptions.Compiled);
		interface ISprockeyLine {
			public string Text => null;
			public bool CanContinue => true;
			public void Process(SprockeyHUD hud) {
				hud.state.toastHandler.Push(Text);
				SoundEngine.PlaySound(Origins.Sounds.SprockeyBlurb);
			}
		}
		readonly record struct TextSprockeyLine(string Text) : ISprockeyLine;
		readonly record struct ControlSprockeyLine(Journal_Control_Handler.Journal_Control_Snippet Snippet) : ISprockeyLine {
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
			void ISprockeyLine.Process(SprockeyHUD hud) => SprockeyConfiguration.Modify(Options, ref hud.config);
		}

		public record struct SprockeyConfiguration(int Rate) {
			public static readonly SprockeyConfiguration Default = new(60);
			static SprockeyConfiguration config;
			public static void Modify(string options, ref SprockeyConfiguration config) {
				SprockeyConfiguration.config = config;
				SnippetHelper.ParseOptions(options, SprockeyConfiguration.options);
				config = SprockeyConfiguration.config;
			}
			readonly static SnippetOption[] options = [
				SnippetOption.CreateFlagOption("reset", () => config = Default),
				SnippetOption.CreateIntOption("rate", value => config.Rate = value)
			];
			class Handler : ITagHandler, ISimpleLoader {
				static void ISimpleLoader.Load(Mod mod) => ChatManager.Register<Handler>("sprokctrl");
				TextSnippet ITagHandler.Parse(string text, Color baseColor, string options) => new();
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
