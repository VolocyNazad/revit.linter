namespace Revit.Linter.FragileFamilyParametersDiagnostics.Diagnostics.FragileFamilyParameters;

// Only the parameters that drive a dimension can break the geometry by a value change. A reporting
// parameter reads the dimension instead of driving it, and a formula parameter is read-only:
// FamilyManager.Set throws on both, so they never become candidates. An instance parameter keeps a
// default value in every family type, so it is probed like a type parameter.
// The scan counts every excluded label by reason, so an empty candidate list is explained.
internal static class DimensionLabelScan
{
    public static LabelScan Collect(Document document)
    {
        List<FamilyParameter> parameters = [];
        HashSet<ElementId> seen = [];
        int dimensionsSeen = 0;
        int dimensionsRefused = 0;
        int instance = 0;
        int reporting = 0;
        int formula = 0;
        int readOnly = 0;
        int otherStorage = 0;
        foreach (Dimension dimension in new FilteredElementCollector(document)
                     .OfClass(typeof(Dimension))
                     .Cast<Dimension>())
        {
            dimensionsSeen++;
            FamilyParameter? label;
            try
            {
                label = dimension.FamilyLabel;
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException)
            {
                // Revit refuses to expose the label of some dimensions (an angular or radial
                // dimension, for example) with InvalidOperationException. A dimension that cannot
                // be read is not a candidate: the check stays clean instead of failing the run.
                dimensionsRefused++;
                continue;
            }

            if (label is null) continue;
            if (label.StorageType != StorageType.Double) otherStorage++;
            else if (label.IsReporting) reporting++;
            else if (label.IsDeterminedByFormula) formula++;
            else if (label.IsReadOnly) readOnly++;
            else if (seen.Add(label.Id))
            {
                parameters.Add(label);
                if (label.IsInstance) instance++;
            }
        }

        return new(parameters, dimensionsSeen, dimensionsRefused, instance, reporting, formula, readOnly, otherStorage);
    }

    internal readonly record struct LabelScan(
        List<FamilyParameter> Parameters,
        int DimensionsSeen,
        int DimensionsRefused,
        int InstanceCandidates,
        int Reporting,
        int Formula,
        int ReadOnly,
        int OtherStorage);
}
