namespace Revit.Linter.FragileFamilyParametersDiagnostics.Diagnostics.FragileFamilyParameters;

// Collects the parameters that drive geometry: the label of a dimension, which is a length or an
// angle, and the label of an array, which is an integer setting the number of members. A parameter
// that is reporting, computed by a formula or read-only cannot be set, so it is not a candidate. An
// instance parameter keeps a default value in every family type, so it is probed like a type
// parameter. The scan counts every refusal by reason, so an empty candidate list is explained.
internal static class LabeledParameterScan
{
    public static Result Collect(Document document)
    {
        List<FamilyParameter> parameters = [];
        HashSet<ElementId> seen = [];
        int dimensions = 0;
        int refusedDimensions = 0;
        int arrays = 0;
        int refusedArrays = 0;
        int reporting = 0;
        int formula = 0;
        int readOnly = 0;
        int instance = 0;
        int wholeNumbers = 0;

        void Add(FamilyParameter? label)
        {
            if (label is null) return;
            if (label.IsReporting)
            {
                reporting++;
                return;
            }

            if (label.IsDeterminedByFormula)
            {
                formula++;
                return;
            }

            if (label.IsReadOnly)
            {
                readOnly++;
                return;
            }

            if (!seen.Add(label.Id)) return;
            parameters.Add(label);
            if (label.IsInstance) instance++;
            if (label.StorageType == StorageType.Integer) wholeNumbers++;
        }

        foreach (Dimension dimension in new FilteredElementCollector(document)
                     .OfClass(typeof(Dimension))
                     .Cast<Dimension>())
        {
            dimensions++;
            try
            {
                Add(dimension.FamilyLabel);
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException)
            {
                // Revit refuses to expose the label of some dimensions (an angular or radial
                // dimension, for example) with InvalidOperationException. A dimension that cannot
                // be read is not a candidate: the check stays clean instead of failing the run.
                refusedDimensions++;
            }
        }

        foreach (BaseArray array in new FilteredElementCollector(document)
                     .OfClass(typeof(BaseArray))
                     .Cast<BaseArray>())
        {
            arrays++;
            try
            {
                Add(array.Label);
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException)
            {
                // An array whose label Revit will not read is not a candidate either.
                refusedArrays++;
            }
        }

        return new(
            parameters, dimensions, refusedDimensions, arrays, refusedArrays,
            reporting, formula, readOnly, instance, wholeNumbers);
    }

    internal readonly record struct Result(
        List<FamilyParameter> Parameters,
        int Dimensions,
        int RefusedDimensions,
        int Arrays,
        int RefusedArrays,
        int Reporting,
        int Formula,
        int ReadOnly,
        int InstanceCandidates,
        int WholeNumbers);
}
