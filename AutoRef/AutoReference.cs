using System;
using System.Drawing;
using Grasshopper.Kernel;

namespace AutoRef;

public class AutoReference : GH_Component
{
	protected override Bitmap Icon => null;

	public override Guid ComponentGuid => new Guid("34334cf8-c605-4caa-990e-cfa9f55b2141");

	public AutoReference()
		: base("AutoReference", "AutoRef", "Description", "Category", "Subcategory")
	{
	}

	protected override void RegisterInputParams(GH_InputParamManager pManager)
	{
	}

	protected override void RegisterOutputParams(GH_OutputParamManager pManager)
	{
	}

	protected override void SolveInstance(IGH_DataAccess DA)
	{
	}
}
