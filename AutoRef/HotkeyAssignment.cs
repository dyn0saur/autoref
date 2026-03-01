using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Grasshopper;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Parameters;
using Grasshopper.Kernel.Types;
using Rhino;
using Rhino.DocObjects;
using Rhino.Geometry;

namespace AutoRef;

public static class HotkeyAssignment
{
	public static void AssignSelectedGeometryToGHParams()
	{
		RhinoDoc activeDoc = RhinoDoc.ActiveDoc;
		if (activeDoc == null)
		{
			MessageBox.Show("No active Rhino document.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
			return;
		}

		RhinoObject[] selectedRhinoObjects = activeDoc.Objects.GetSelectedObjects(false, false).ToArray();
		if (selectedRhinoObjects.Length == 0)
		{
			MessageBox.Show("No Rhino geometry selected.", "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			return;
		}

		GH_Canvas activeCanvas = Instances.ActiveCanvas;
		if (activeCanvas?.Document == null)
		{
			MessageBox.Show("Grasshopper is not open or no active document.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
			return;
		}

		GH_Document document = activeCanvas.Document;
		List<IGH_Param> selectedParams = document.SelectedObjects().OfType<IGH_Param>().ToList();
		if (selectedParams.Count == 0)
		{
			MessageBox.Show("No Grasshopper parameters selected.", "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			return;
		}

		List<string> warnings = new List<string>();
		bool anyUpdated = false;
		foreach (IGH_Param param in selectedParams)
		{
			anyUpdated |= AssignGeometryToParam(param, selectedRhinoObjects, warnings);
		}

		if (anyUpdated)
		{
			activeCanvas.Refresh();
		}

		if (warnings.Count > 0)
		{
			MessageBox.Show(string.Join(System.Environment.NewLine, warnings), "Assignment Warning", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
		}
	}

	private static bool AssignGeometryToParam(IGH_Param param, IReadOnlyList<RhinoObject> selectedRhinoObjects, List<string> warnings)
	{
		switch (param)
		{
		case Param_Point pointParam:
			return AssignPointReferences(pointParam, selectedRhinoObjects, warnings);
		case Param_Curve curveParam:
			return AssignCurveReferences(curveParam, selectedRhinoObjects, warnings);
		case Param_Surface surfaceParam:
			return AssignSurfaceReferences(surfaceParam, selectedRhinoObjects, warnings);
		case Param_Brep brepParam:
			return AssignBrepReferences(brepParam, selectedRhinoObjects, warnings);
		case Param_Mesh meshParam:
			return AssignMeshReferences(meshParam, selectedRhinoObjects, warnings);
		case Param_Geometry geometryParam:
			return AssignGeometryReferences(geometryParam, selectedRhinoObjects, warnings);
		default:
			warnings.Add($"Parameter '{GetParamName(param)}' does not support persistent geometry data.");
			return false;
		}
	}

	private static bool AssignPointReferences(Param_Point param, IReadOnlyList<RhinoObject> selectedRhinoObjects, List<string> warnings)
	{
		string paramName = GetParamName(param);
		List<RhinoObject> compatibleObjects = selectedRhinoObjects.Where((RhinoObject obj) => obj.Geometry is Point).ToList();
		if (compatibleObjects.Count == 0)
		{
			warnings.Add($"No matching Rhino geometry for '{paramName}' (expected Point).");
		}

		List<GH_Point> references = new List<GH_Point>();
		foreach (RhinoObject obj in compatibleObjects)
		{
			if (TryCreatePointReference(obj, out GH_Point pointReference))
			{
				references.Add(pointReference);
			}
			else
			{
				warnings.Add($"Skipped Rhino object {obj.Id} for '{paramName}': unable to create a live point reference.");
			}
		}

		return ReplacePointReferences(param, references, warnings);
	}

	private static bool AssignCurveReferences(Param_Curve param, IReadOnlyList<RhinoObject> selectedRhinoObjects, List<string> warnings)
	{
		string paramName = GetParamName(param);
		List<RhinoObject> compatibleObjects = selectedRhinoObjects.Where((RhinoObject obj) => obj.Geometry is Curve).ToList();
		if (compatibleObjects.Count == 0)
		{
			warnings.Add($"No matching Rhino geometry for '{paramName}' (expected Curve).");
		}

		List<GH_Curve> references = new List<GH_Curve>();
		foreach (RhinoObject obj in compatibleObjects)
		{
			if (TryCreateCurveReference(obj, out GH_Curve curveReference))
			{
				references.Add(curveReference);
			}
			else
			{
				warnings.Add($"Skipped Rhino object {obj.Id} for '{paramName}': unable to create a live curve reference.");
			}
		}

		return ReplaceCurveReferences(param, references, warnings);
	}

	private static bool AssignSurfaceReferences(Param_Surface param, IReadOnlyList<RhinoObject> selectedRhinoObjects, List<string> warnings)
	{
		string paramName = GetParamName(param);
		List<RhinoObject> compatibleObjects = selectedRhinoObjects.Where(IsSurfaceCompatible).ToList();
		if (compatibleObjects.Count == 0)
		{
			warnings.Add($"No matching Rhino geometry for '{paramName}' (expected Surface).");
		}

		List<GH_Surface> references = new List<GH_Surface>();
		foreach (RhinoObject obj in compatibleObjects)
		{
			if (TryCreateSurfaceReference(obj, out GH_Surface surfaceReference))
			{
				references.Add(surfaceReference);
			}
			else
			{
				warnings.Add($"Skipped Rhino object {obj.Id} for '{paramName}': unable to create a live surface reference.");
			}
		}

		return ReplaceSurfaceReferences(param, references, warnings);
	}

	private static bool AssignBrepReferences(Param_Brep param, IReadOnlyList<RhinoObject> selectedRhinoObjects, List<string> warnings)
	{
		string paramName = GetParamName(param);
		List<RhinoObject> compatibleObjects = selectedRhinoObjects.Where(IsBrepCompatible).ToList();
		if (compatibleObjects.Count == 0)
		{
			warnings.Add($"No matching Rhino geometry for '{paramName}' (expected Brep).");
		}

		List<GH_Brep> references = new List<GH_Brep>();
		foreach (RhinoObject obj in compatibleObjects)
		{
			if (TryCreateBrepReference(obj, out GH_Brep brepReference))
			{
				references.Add(brepReference);
			}
			else
			{
				warnings.Add($"Skipped Rhino object {obj.Id} for '{paramName}': unable to create a live brep reference.");
			}
		}

		return ReplaceBrepReferences(param, references, warnings);
	}

	private static bool AssignMeshReferences(Param_Mesh param, IReadOnlyList<RhinoObject> selectedRhinoObjects, List<string> warnings)
	{
		string paramName = GetParamName(param);
		List<RhinoObject> compatibleObjects = selectedRhinoObjects.Where((RhinoObject obj) => obj.Geometry is Mesh).ToList();
		if (compatibleObjects.Count == 0)
		{
			warnings.Add($"No matching Rhino geometry for '{paramName}' (expected Mesh).");
		}

		List<GH_Mesh> references = new List<GH_Mesh>();
		foreach (RhinoObject obj in compatibleObjects)
		{
			if (TryCreateMeshReference(obj, out GH_Mesh meshReference))
			{
				references.Add(meshReference);
			}
			else
			{
				warnings.Add($"Skipped Rhino object {obj.Id} for '{paramName}': unable to create a live mesh reference.");
			}
		}

		return ReplaceMeshReferences(param, references, warnings);
	}

	private static bool AssignGeometryReferences(Param_Geometry param, IReadOnlyList<RhinoObject> selectedRhinoObjects, List<string> warnings)
	{
		string paramName = GetParamName(param);
		List<IGH_GeometricGoo> references = new List<IGH_GeometricGoo>();

		foreach (RhinoObject obj in selectedRhinoObjects)
		{
			if (TryCreateGeometryReference(obj, out IGH_GeometricGoo reference, out string reason))
			{
				references.Add(reference);
			}
			else
			{
				warnings.Add($"Skipped Rhino object {obj.Id} for '{paramName}': {reason}");
			}
		}

		return ReplaceGeometryReferences(param, references, warnings);
	}

	private static bool ReplacePointReferences(Param_Point param, IReadOnlyList<GH_Point> references, List<string> warnings)
	{
		try
		{
			param.RecordUndoEvent("AutoRef Replace References");
			param.PersistentData.Clear();
			if (references.Count > 0)
			{
				param.SetPersistentData(references);
			}

			RefreshAssignedParam(param);
			return true;
		}
		catch (Exception ex)
		{
			warnings.Add($"Failed to assign references to '{GetParamName(param)}': {ex.Message}");
			return false;
		}
	}

	private static bool ReplaceCurveReferences(Param_Curve param, IReadOnlyList<GH_Curve> references, List<string> warnings)
	{
		try
		{
			param.RecordUndoEvent("AutoRef Replace References");
			param.PersistentData.Clear();
			if (references.Count > 0)
			{
				param.SetPersistentData(references);
			}

			RefreshAssignedParam(param);
			return true;
		}
		catch (Exception ex)
		{
			warnings.Add($"Failed to assign references to '{GetParamName(param)}': {ex.Message}");
			return false;
		}
	}

	private static bool ReplaceSurfaceReferences(Param_Surface param, IReadOnlyList<GH_Surface> references, List<string> warnings)
	{
		try
		{
			param.RecordUndoEvent("AutoRef Replace References");
			param.PersistentData.Clear();
			if (references.Count > 0)
			{
				param.SetPersistentData(references);
			}

			RefreshAssignedParam(param);
			return true;
		}
		catch (Exception ex)
		{
			warnings.Add($"Failed to assign references to '{GetParamName(param)}': {ex.Message}");
			return false;
		}
	}

	private static bool ReplaceBrepReferences(Param_Brep param, IReadOnlyList<GH_Brep> references, List<string> warnings)
	{
		try
		{
			param.RecordUndoEvent("AutoRef Replace References");
			param.PersistentData.Clear();
			if (references.Count > 0)
			{
				param.SetPersistentData(references);
			}

			RefreshAssignedParam(param);
			return true;
		}
		catch (Exception ex)
		{
			warnings.Add($"Failed to assign references to '{GetParamName(param)}': {ex.Message}");
			return false;
		}
	}

	private static bool ReplaceMeshReferences(Param_Mesh param, IReadOnlyList<GH_Mesh> references, List<string> warnings)
	{
		try
		{
			param.RecordUndoEvent("AutoRef Replace References");
			param.PersistentData.Clear();
			if (references.Count > 0)
			{
				param.SetPersistentData(references);
			}

			RefreshAssignedParam(param);
			return true;
		}
		catch (Exception ex)
		{
			warnings.Add($"Failed to assign references to '{GetParamName(param)}': {ex.Message}");
			return false;
		}
	}

	private static bool ReplaceGeometryReferences(Param_Geometry param, IReadOnlyList<IGH_GeometricGoo> references, List<string> warnings)
	{
		try
		{
			param.RecordUndoEvent("AutoRef Replace References");
			param.PersistentData.Clear();
			if (references.Count > 0)
			{
				param.SetPersistentData(references);
			}

			RefreshAssignedParam(param);
			return true;
		}
		catch (Exception ex)
		{
			warnings.Add($"Failed to assign references to '{GetParamName(param)}': {ex.Message}");
			return false;
		}
	}

	private static void RefreshAssignedParam(IGH_Param param)
	{
		if (param is GH_ActiveObject activeObject)
		{
			// Rebuild volatile data immediately so the assigned references are visible right away.
			activeObject.ClearData();
			activeObject.CollectData();
			activeObject.ComputeData();
		}

		param.OnObjectChanged(GH_ObjectEventType.PersistentData);
		param.OnDisplayExpired(true);
		param.OnPreviewExpired(true);
	}

	private static bool TryCreateGeometryReference(RhinoObject obj, out IGH_GeometricGoo reference, out string reason)
	{
		reference = null;
		reason = "geometry type is not supported.";
		if (obj == null || obj.Id == Guid.Empty || obj.Geometry == null)
		{
			reason = "object has no valid Rhino document reference.";
			return false;
		}

		if (obj.Geometry is Extrusion)
		{
			if (TryCreateBrepReference(obj, out GH_Brep extrusionBrepReference))
			{
				reference = extrusionBrepReference;
				reason = null;
				return true;
			}

			reason = "unable to create a live brep reference from extrusion.";
			return false;
		}

		switch (obj.Geometry)
		{
		case Point _:
			if (TryCreatePointReference(obj, out GH_Point pointReference))
			{
				reference = pointReference;
				reason = null;
				return true;
			}

			reason = "unable to create a live point reference.";
			return false;
		case Curve _:
			if (TryCreateCurveReference(obj, out GH_Curve curveReference))
			{
				reference = curveReference;
				reason = null;
				return true;
			}

			reason = "unable to create a live curve reference.";
			return false;
		case Surface _:
			if (TryCreateSurfaceReference(obj, out GH_Surface surfaceReference))
			{
				reference = surfaceReference;
				reason = null;
				return true;
			}

			reason = "unable to create a live surface reference.";
			return false;
		case Brep brep:
			if (brep.Faces.Count == 1 && TryCreateSurfaceReference(obj, out GH_Surface singleFaceSurfaceReference))
			{
				reference = singleFaceSurfaceReference;
				reason = null;
				return true;
			}

			if (TryCreateBrepReference(obj, out GH_Brep brepReference))
			{
				reference = brepReference;
				reason = null;
				return true;
			}

			reason = "unable to create a live brep reference.";
			return false;
		case Mesh _:
			if (TryCreateMeshReference(obj, out GH_Mesh meshReference))
			{
				reference = meshReference;
				reason = null;
				return true;
			}

			reason = "unable to create a live mesh reference.";
			return false;
		default:
			reason = $"geometry type '{obj.Geometry.ObjectType}' is not supported.";
			return false;
		}
	}

	private static bool TryCreatePointReference(RhinoObject obj, out GH_Point pointReference)
	{
		pointReference = null;
		if (obj == null || obj.Id == Guid.Empty || obj.Geometry is not Point)
		{
			return false;
		}

		GH_Point candidate = new GH_Point(obj.Id);
		if (!candidate.LoadGeometry() || !candidate.IsReferencedGeometry || candidate.ReferenceID == Guid.Empty)
		{
			return false;
		}

		pointReference = candidate;
		return true;
	}

	private static bool TryCreateCurveReference(RhinoObject obj, out GH_Curve curveReference)
	{
		curveReference = null;
		if (obj == null || obj.Id == Guid.Empty || obj.Geometry is not Curve)
		{
			return false;
		}

		GH_Curve candidate = new GH_Curve(obj.Id);
		if (!IsValidReferencedGeometry(candidate))
		{
			return false;
		}

		curveReference = candidate;
		return true;
	}

	private static bool TryCreateSurfaceReference(RhinoObject obj, out GH_Surface surfaceReference)
	{
		surfaceReference = null;
		if (obj == null || obj.Id == Guid.Empty || !IsSurfaceCompatible(obj))
		{
			return false;
		}

		GH_Surface candidate = new GH_Surface(obj.Id);
		if (!IsValidReferencedGeometry(candidate))
		{
			return false;
		}

		surfaceReference = candidate;
		return true;
	}

	private static bool TryCreateBrepReference(RhinoObject obj, out GH_Brep brepReference)
	{
		brepReference = null;
		if (obj == null || obj.Id == Guid.Empty || !IsBrepCompatible(obj))
		{
			return false;
		}

		GH_Brep candidate = new GH_Brep(obj.Id);
		if (!IsValidReferencedGeometry(candidate))
		{
			return false;
		}

		brepReference = candidate;
		return true;
	}

	private static bool TryCreateMeshReference(RhinoObject obj, out GH_Mesh meshReference)
	{
		meshReference = null;
		if (obj == null || obj.Id == Guid.Empty || obj.Geometry is not Mesh)
		{
			return false;
		}

		GH_Mesh candidate = new GH_Mesh(obj.Id);
		if (!IsValidReferencedGeometry(candidate))
		{
			return false;
		}

		meshReference = candidate;
		return true;
	}

	private static bool IsSurfaceCompatible(RhinoObject obj)
	{
		if (obj.Geometry is Surface && obj.Geometry is not Extrusion)
		{
			return true;
		}

		if (obj.Geometry is Brep brep && brep.Faces.Count == 1)
		{
			return true;
		}

		return false;
	}

	private static bool IsBrepCompatible(RhinoObject obj)
	{
		if (obj.Geometry is Brep || obj.Geometry is Surface || obj.Geometry is Extrusion)
		{
			return true;
		}

		return false;
	}

	private static bool IsValidReferencedGeometry<TGeometry>(GH_GeometricGoo<TGeometry> goo) where TGeometry : GeometryBase
	{
		if (goo == null || goo.ReferenceID == Guid.Empty)
		{
			return false;
		}

		return goo.LoadGeometry();
	}

	private static string GetParamName(IGH_Param param)
	{
		IGH_InstanceDescription description = param;
		if (!string.IsNullOrWhiteSpace(description.NickName))
		{
			return description.NickName;
		}

		if (!string.IsNullOrWhiteSpace(description.Name))
		{
			return description.Name;
		}

		return "Unnamed Parameter";
	}
}
