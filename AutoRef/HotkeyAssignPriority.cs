using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Grasshopper;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;

namespace AutoRef;

public class HotkeyAssignPriority : GH_AssemblyPriority
{
	private const string MainMenuName = "AutoRef.Menu";

	private const string AssignGeometryMenuItemName = "AutoRef.AssignSelectedGeometry";

	private const string EnabledMenuItemName = "AutoRef.Enabled";

	private const string MenuSeparatorName = "AutoRef.Menu.Separator";

	private const string ToggleButtonName = "AutoRef.Toggle";

	private const string ToggleSeparatorName = "AutoRef.Toggle.Separator";

	private static bool _shortcutAggregationRegistered;

	private static bool _syncingEnabledState;

	private static bool _enabled;

	private static Timer _retryTimer;

	private static ToolStripMenuItem _assignGeometryMenuItem;

	private static ToolStripMenuItem _enabledMenuItem;

	private static ToolStripButton _toggleButton;

	private static Image _toolbarIcon;

	public override GH_LoadingInstruction PriorityLoad()
	{
		_enabled = AutoRefSettings.GetEnabled();
		Instances.CanvasCreated += OnCanvasCreated;
		TryInitializeUi();
		return GH_LoadingInstruction.Proceed;
	}

	private static void OnCanvasCreated(GH_Canvas canvas)
	{
		TryInitializeUi();
	}

	private static void TryInitializeUi()
	{
		GH_DocumentEditor documentEditor = Instances.DocumentEditor;
		if (documentEditor == null)
		{
			StartRetryTimer();
			return;
		}

		bool menuReady = EnsureMenu(documentEditor);
		bool toolbarReady = EnsureToolbar(documentEditor);
		if (!menuReady || !toolbarReady)
		{
			StartRetryTimer();
			return;
		}

		StopRetryTimer();

		if (!_shortcutAggregationRegistered)
		{
			GH_DocumentEditor.AggregateShortcutMenuItems += OnAggregateShortcutMenuItems;
			_shortcutAggregationRegistered = true;
		}

		ApplyEnabledState(_enabled, persist: false);
	}

	private static bool EnsureMenu(GH_DocumentEditor documentEditor)
	{
		MenuStrip mainMenuStrip = documentEditor.MainMenuStrip;
		if (mainMenuStrip == null)
		{
			return false;
		}

		ToolStripMenuItem mainMenuItem = GetOrCreateMainMenuItem(mainMenuStrip);
		_assignGeometryMenuItem = GetOrCreateAssignGeometryMenuItem(mainMenuItem);
		EnsureSeparator(mainMenuItem, 1);
		_enabledMenuItem = GetOrCreateEnabledMenuItem(mainMenuItem);
		return _assignGeometryMenuItem != null && _enabledMenuItem != null;
	}

	private static ToolStripMenuItem GetOrCreateMainMenuItem(MenuStrip mainMenuStrip)
	{
		ToolStripMenuItem existing = mainMenuStrip.Items
			.OfType<ToolStripMenuItem>()
			.FirstOrDefault((ToolStripMenuItem item) => string.Equals(item.Name, MainMenuName, StringComparison.Ordinal));

		if (existing == null)
		{
			existing = new ToolStripMenuItem("AutoRef")
			{
				Name = MainMenuName
			};

			int insertIndex = mainMenuStrip.Items.Count;
			for (int i = 0; i < mainMenuStrip.Items.Count; i++)
			{
				if (string.Equals(mainMenuStrip.Items[i].Text, "Help", StringComparison.OrdinalIgnoreCase))
				{
					insertIndex = i;
					break;
				}
			}

			mainMenuStrip.Items.Insert(insertIndex, existing);
		}

		foreach (ToolStripMenuItem item in mainMenuStrip.Items
			.OfType<ToolStripMenuItem>()
			.Where((ToolStripMenuItem item) => string.Equals(item.Name, MainMenuName, StringComparison.Ordinal))
			.Skip(1)
			.ToList())
		{
			mainMenuStrip.Items.Remove(item);
			item.Dispose();
		}

		return existing;
	}

	private static ToolStripMenuItem GetOrCreateAssignGeometryMenuItem(ToolStripMenuItem mainMenuItem)
	{
		ToolStripMenuItem item = mainMenuItem.DropDownItems
			.OfType<ToolStripMenuItem>()
			.FirstOrDefault((ToolStripMenuItem menuItem) => string.Equals(menuItem.Name, AssignGeometryMenuItemName, StringComparison.Ordinal));

		if (item == null)
		{
			item = new ToolStripMenuItem("Assign Selected Geometry")
			{
				Name = AssignGeometryMenuItemName,
				ShortcutKeys = Keys.Control | Keys.Shift | Keys.R,
				ShowShortcutKeys = true
			};

			mainMenuItem.DropDownItems.Insert(0, item);
		}
		else if (mainMenuItem.DropDownItems.IndexOf(item) != 0)
		{
			mainMenuItem.DropDownItems.Remove(item);
			mainMenuItem.DropDownItems.Insert(0, item);
		}

		item.Click -= OnAssignGeometry;
		item.Click += OnAssignGeometry;

		foreach (ToolStripMenuItem duplicate in mainMenuItem.DropDownItems
			.OfType<ToolStripMenuItem>()
			.Where((ToolStripMenuItem menuItem) => string.Equals(menuItem.Name, AssignGeometryMenuItemName, StringComparison.Ordinal))
			.Skip(1)
			.ToList())
		{
			mainMenuItem.DropDownItems.Remove(duplicate);
			duplicate.Dispose();
		}

		return item;
	}

	private static void EnsureSeparator(ToolStripMenuItem mainMenuItem, int index)
	{
		ToolStripSeparator separator = mainMenuItem.DropDownItems
			.OfType<ToolStripSeparator>()
			.FirstOrDefault((ToolStripSeparator item) => string.Equals(item.Name, MenuSeparatorName, StringComparison.Ordinal));

		if (separator == null)
		{
			separator = new ToolStripSeparator
			{
				Name = MenuSeparatorName
			};

			mainMenuItem.DropDownItems.Insert(Math.Min(index, mainMenuItem.DropDownItems.Count), separator);
		}
		else if (mainMenuItem.DropDownItems.IndexOf(separator) != index)
		{
			mainMenuItem.DropDownItems.Remove(separator);
			mainMenuItem.DropDownItems.Insert(Math.Min(index, mainMenuItem.DropDownItems.Count), separator);
		}

		foreach (ToolStripSeparator duplicate in mainMenuItem.DropDownItems
			.OfType<ToolStripSeparator>()
			.Where((ToolStripSeparator item) => string.Equals(item.Name, MenuSeparatorName, StringComparison.Ordinal))
			.Skip(1)
			.ToList())
		{
			mainMenuItem.DropDownItems.Remove(duplicate);
			duplicate.Dispose();
		}
	}

	private static ToolStripMenuItem GetOrCreateEnabledMenuItem(ToolStripMenuItem mainMenuItem)
	{
		ToolStripMenuItem item = mainMenuItem.DropDownItems
			.OfType<ToolStripMenuItem>()
			.FirstOrDefault((ToolStripMenuItem menuItem) => string.Equals(menuItem.Name, EnabledMenuItemName, StringComparison.Ordinal));

		int targetIndex = 2;
		if (item == null)
		{
			item = new ToolStripMenuItem("Enabled")
			{
				Name = EnabledMenuItemName,
				CheckOnClick = true,
				Checked = _enabled
			};

			mainMenuItem.DropDownItems.Insert(Math.Min(targetIndex, mainMenuItem.DropDownItems.Count), item);
		}
		else if (mainMenuItem.DropDownItems.IndexOf(item) != targetIndex)
		{
			mainMenuItem.DropDownItems.Remove(item);
			mainMenuItem.DropDownItems.Insert(Math.Min(targetIndex, mainMenuItem.DropDownItems.Count), item);
		}

		item.CheckOnClick = true;
		item.Click -= OnEnabledMenuItemClicked;
		item.Click += OnEnabledMenuItemClicked;

		foreach (ToolStripMenuItem duplicate in mainMenuItem.DropDownItems
			.OfType<ToolStripMenuItem>()
			.Where((ToolStripMenuItem menuItem) => string.Equals(menuItem.Name, EnabledMenuItemName, StringComparison.Ordinal))
			.Skip(1)
			.ToList())
		{
			mainMenuItem.DropDownItems.Remove(duplicate);
			duplicate.Dispose();
		}

		return item;
	}

	private static bool EnsureToolbar(GH_DocumentEditor documentEditor)
	{
		ToolStrip toolbar = FindCanvasToolbar(documentEditor);
		if (toolbar == null)
		{
			return false;
		}

		ToolStripButton existingButton = toolbar.Items
			.OfType<ToolStripButton>()
			.FirstOrDefault((ToolStripButton item) => string.Equals(item.Name, ToggleButtonName, StringComparison.Ordinal));

		foreach (ToolStripButton duplicate in toolbar.Items
			.OfType<ToolStripButton>()
			.Where((ToolStripButton item) => string.Equals(item.Name, ToggleButtonName, StringComparison.Ordinal))
			.Skip(1)
			.ToList())
		{
			toolbar.Items.Remove(duplicate);
			duplicate.Dispose();
		}

		if (existingButton == null)
		{
			EnsureToolbarSeparator(toolbar);
			existingButton = new ToolStripButton
			{
				Name = ToggleButtonName,
				CheckOnClick = true,
				DisplayStyle = ToolStripItemDisplayStyle.Image,
				ImageScaling = ToolStripItemImageScaling.None,
				AutoToolTip = true
			};

			toolbar.Items.Add(existingButton);
		}

		if (_toolbarIcon == null)
		{
			_toolbarIcon = LoadToolbarIcon("AutoRef.icon.AR.png");
		}

		if (_toolbarIcon != null)
		{
			existingButton.Image = _toolbarIcon;
		}

		existingButton.CheckedChanged -= OnToggleButtonCheckedChanged;
		existingButton.CheckedChanged += OnToggleButtonCheckedChanged;
		_toggleButton = existingButton;
		return true;
	}

	private static void EnsureToolbarSeparator(ToolStrip toolbar)
	{
		ToolStripSeparator separator = toolbar.Items
			.OfType<ToolStripSeparator>()
			.FirstOrDefault((ToolStripSeparator item) => string.Equals(item.Name, ToggleSeparatorName, StringComparison.Ordinal));

		if (separator == null)
		{
			toolbar.Items.Add(new ToolStripSeparator
			{
				Name = ToggleSeparatorName,
				Margin = new Padding(2, 0, 2, 0)
			});
		}

		foreach (ToolStripSeparator duplicate in toolbar.Items
			.OfType<ToolStripSeparator>()
			.Where((ToolStripSeparator item) => string.Equals(item.Name, ToggleSeparatorName, StringComparison.Ordinal))
			.Skip(1)
			.ToList())
		{
			toolbar.Items.Remove(duplicate);
			duplicate.Dispose();
		}
	}

	private static ToolStrip FindCanvasToolbar(GH_DocumentEditor documentEditor)
	{
		if (documentEditor.Controls.Count > 0 && documentEditor.Controls[0].Controls.Count > 1)
		{
			if (documentEditor.Controls[0].Controls[1] is ToolStrip directToolbar)
			{
				return directToolbar;
			}
		}

		return documentEditor.Controls
			.Find(string.Empty, searchAllChildren: true)
			.OfType<ToolStrip>()
			.FirstOrDefault((ToolStrip strip) => !ReferenceEquals(strip, documentEditor.MainMenuStrip));
	}

	private static void OnEnabledMenuItemClicked(object sender, EventArgs e)
	{
		if (_enabledMenuItem == null)
		{
			return;
		}

		ApplyEnabledState(_enabledMenuItem.Checked, persist: true);
	}

	private static void OnToggleButtonCheckedChanged(object sender, EventArgs e)
	{
		if (_toggleButton == null)
		{
			return;
		}

		ApplyEnabledState(_toggleButton.Checked, persist: true);
	}

	private static void ApplyEnabledState(bool enabled, bool persist)
	{
		if (_syncingEnabledState)
		{
			return;
		}

		_syncingEnabledState = true;
		try
		{
			_enabled = enabled;
			if (persist)
			{
				AutoRefSettings.SetEnabled(enabled);
			}

			if (_enabledMenuItem != null && _enabledMenuItem.Checked != enabled)
			{
				_enabledMenuItem.Checked = enabled;
			}

			if (_toggleButton != null && _toggleButton.Checked != enabled)
			{
				_toggleButton.Checked = enabled;
			}

			if (_toggleButton != null)
			{
				string stateText = enabled ? "enabled" : "disabled";
				_toggleButton.ToolTipText = $"Toggle AutoRef ({stateText})";
			}
		}
		finally
		{
			_syncingEnabledState = false;
		}
	}

	private static void OnAssignGeometry(object sender, EventArgs e)
	{
		if (_enabled)
		{
			HotkeyAssignment.AssignSelectedGeometryToGHParams();
		}
	}

	private static void OnAggregateShortcutMenuItems(object sender, GH_MenuShortcutEventArgs e)
	{
		if (_assignGeometryMenuItem != null)
		{
			e.AppendItem(_assignGeometryMenuItem);
		}
	}

	private static Image LoadToolbarIcon(string iconFileName)
	{
		Image embeddedIcon = LoadEmbeddedIcon(iconFileName);
		if (embeddedIcon != null)
		{
			return embeddedIcon;
		}

		try
		{
			string assemblyPath = Assembly.GetExecutingAssembly().Location;
			string pluginFolder = Path.GetDirectoryName(assemblyPath);
			if (!string.IsNullOrWhiteSpace(pluginFolder))
			{
				string iconPath = Path.Combine(pluginFolder, iconFileName);
				if (File.Exists(iconPath))
				{
					using Image fileIcon = Image.FromFile(iconPath);
					return new Bitmap(fileIcon);
				}
			}
		}
		catch
		{
		}

		return null;
	}

	private static Image LoadEmbeddedIcon(string resourceName)
	{
		try
		{
			Assembly assembly = Assembly.GetExecutingAssembly();
			Stream stream = assembly.GetManifestResourceStream(resourceName);
			if (stream == null)
			{
				string resolvedName = assembly
					.GetManifestResourceNames()
					.FirstOrDefault((string name) => string.Equals(name, resourceName, StringComparison.OrdinalIgnoreCase) || name.EndsWith(resourceName, StringComparison.OrdinalIgnoreCase));
				if (!string.IsNullOrWhiteSpace(resolvedName))
				{
					stream = assembly.GetManifestResourceStream(resolvedName);
				}
			}

			if (stream == null)
			{
				return null;
			}

			using (stream)
			using (Image embedded = Image.FromStream(stream))
			{
				return new Bitmap(embedded);
			}
		}
		catch
		{
			return null;
		}
	}

	private static void StartRetryTimer()
	{
		if (_retryTimer != null)
		{
			return;
		}

		_retryTimer = new Timer
		{
			Interval = 1000
		};
		_retryTimer.Tick += OnRetryTick;
		_retryTimer.Start();
	}

	private static void StopRetryTimer()
	{
		if (_retryTimer == null)
		{
			return;
		}

		_retryTimer.Stop();
		_retryTimer.Tick -= OnRetryTick;
		_retryTimer.Dispose();
		_retryTimer = null;
	}

	private static void OnRetryTick(object sender, EventArgs e)
	{
		TryInitializeUi();
	}
}
