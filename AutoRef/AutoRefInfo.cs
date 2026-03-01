using System;
using System.Drawing;
using Grasshopper.Kernel;

namespace AutoRef;

public class AutoRefInfo : GH_AssemblyInfo
{
	public override string Name => "AutoRef";

	public override Bitmap Icon => null;

	public override string Description => "";

	public override Guid Id => new Guid("26f17a55-335b-4bef-ad46-39b3cf4a4655");

	public override string AuthorName => "";

	public override string AuthorContact => "";

	public override string AssemblyVersion => ((object)this).GetType().Assembly.GetName().Version.ToString();
}
