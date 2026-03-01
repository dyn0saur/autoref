using Grasshopper;

namespace AutoRef;

public static class AutoRefSettings
{
	private const string EnabledKey = "AutoRef.Enabled";

	public static bool GetEnabled()
	{
		var settings = Instances.Settings;
		if (settings == null)
		{
			return true;
		}

		return settings.GetValue(EnabledKey, true);
	}

	public static void SetEnabled(bool enabled)
	{
		var settings = Instances.Settings;
		if (settings == null)
		{
			return;
		}

		settings.SetValue(EnabledKey, enabled);
		settings.WritePersistentSettings();
	}
}
