using OpenCNCPilot.Communication;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace OpenCNCPilot
{
	/// <summary>
	/// A single user macro. Using a class with named properties (instead of a
	/// Tuple) gives the saved JSON file clear, self-describing labels.
	/// </summary>
	public class Macro
	{
		public string Name { get; set; } = "";
		public string Commands { get; set; } = "";
		public bool UseExpressions { get; set; } = false;

		public Macro() { }

		public Macro(string name, string commands, bool useExpressions)
		{
			Name = name;
			Commands = commands;
			UseExpressions = useExpressions;
		}
	}

	partial class MainWindow
	{
		List<Macro> Macros = new List<Macro>();

		// Stored next to the executable so the file is easy to copy/transport
		// between clients, computers and users.
		private static readonly string MacroFilePath =
			Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "macros.json");

		private static readonly JsonSerializerOptions MacroJsonOptions =
			new JsonSerializerOptions { WriteIndented = true };

		private void RunMacro(string commands, bool useExpressions)
		{
			if (machine.Mode != Machine.OperatingMode.Manual)
				return;

			if (useExpressions)
			{
				machine.SendMacroLines(commands.Split('\n'));
			}
			else
			{
				foreach (string c in commands.Split('\n'))
					machine.SendLine(c);
			}
		}

		private void RefreshMacroButtons()
		{
			StackPanelMacros.Children.Clear();
			for (int i = 0; i < Macros.Count; i++)
			{
				int index = i;

				Button b = new Button();
				b.Content = (Macros[i].UseExpressions ? "[E] " : "") + Macros[i].Name;
				b.Margin = new Thickness(2, 0, 2, 2);
				b.Click += (sender, e) => { RunMacro(Macros[index].Commands, Macros[index].UseExpressions); };
				b.ToolTip = Macros[i].Commands;

				MenuItem editItem = new MenuItem();
				editItem.Header = "Edit";
				editItem.Click += (s, e) =>
				{
					var emiw = new EditMacroItemWindow(Macros[index].Name, Macros[index].Commands, Macros[index].UseExpressions);
					emiw.ShowDialog();
					if (emiw.Ok)
					{
						Macros[index] = new Macro(emiw.MacroName, emiw.Commands, emiw.UseMacros);
						SaveMacros();
						RefreshMacroButtons();
					}
				};

				MenuItem removeItem = new MenuItem();
				removeItem.Header = "Remove";
				removeItem.Click += (s, e) =>
				{
					Macros.RemoveAt(index);
					SaveMacros();
					RefreshMacroButtons();
				};

				ContextMenu menu = new ContextMenu();
				menu.Items.Add(editItem);
				menu.Items.Add(removeItem);

				if (i > 0)
				{
					MenuItem moveUpItem = new MenuItem();
					moveUpItem.Header = "Move Up";

					moveUpItem.Click += (s, e) =>
					{
						var macro = Macros[index];
						Macros.RemoveAt(index);
						Macros.Insert(index - 1, macro);

						SaveMacros();
						RefreshMacroButtons();
					};

					menu.Items.Add(moveUpItem);
				}

				b.ContextMenu = menu;

				StackPanelMacros.Children.Add(b);
			}
		}

		private void SaveMacros()
		{
			try
			{
				string json = JsonSerializer.Serialize(Macros, MacroJsonOptions);
				File.WriteAllText(MacroFilePath, json);
			}
			catch (Exception ex)
			{
				MessageBox.Show($"Could not save macros to '{MacroFilePath}':\n{ex.Message}",
					"Save Macros", MessageBoxButton.OK, MessageBoxImage.Warning);
			}
		}

		private void LoadMacros()
		{
			Macros.Clear();

			if (File.Exists(MacroFilePath))
			{
				try
				{
					string json = File.ReadAllText(MacroFilePath);
					var items = JsonSerializer.Deserialize<List<Macro>>(json);
					if (items != null)
						Macros.AddRange(items);
				}
				catch (Exception ex)
				{
					MessageBox.Show($"Could not read macros from '{MacroFilePath}':\n{ex.Message}",
						"Load Macros", MessageBoxButton.OK, MessageBoxImage.Warning);
				}
			}
			else
			{
				// Migrate from the legacy "name:commands:E;" string stored in settings
				// and write it out to the new file so the upgrade is seamless.
				var regexMacro = new Regex("([^:;]+):([^:;]+)(:E)?;");

				foreach (Match m in regexMacro.Matches(Properties.Settings.Default.Macros))
					Macros.Add(new Macro(m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Success));

				if (Macros.Count > 0)
					SaveMacros();
			}

			RefreshMacroButtons();
		}

		private void ButtonAddMacro_Click(object sender, RoutedEventArgs e)
		{
			Macros.Add(new Macro("New Macro", "", false));
			SaveMacros();
			RefreshMacroButtons();
		}
	}
}
