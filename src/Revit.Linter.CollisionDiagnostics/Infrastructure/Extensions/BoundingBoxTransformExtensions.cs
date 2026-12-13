namespace Revit.Linter.CollisionDiagnostics.Infrastructure.Extensions;

internal static class BoundingBoxTransformExtensions
{
    // The axis-aligned world-space corners of a bounding box: Min and Max are defined in the
    // coordinate space of the box, so every corner goes through the box Transform before the bounds
    // are taken. Comparing raw Min and Max of two elements with different axes mixes coordinate
    // systems, which admits pairs that do not touch and drops pairs that do.
    public static void GetWorldBounds(this BoundingBoxXYZ box, out XYZ min, out XYZ max) =>
        TransformCorners(box.Min, box.Max, box.Transform, out min, out max);

    // Moves a bounding box into another coordinate space through an arbitrary transform: every
    // corner is transformed and the result is the axis-aligned box around them. Transforming only
    // the minimum and maximum corners is not enough once the transform rotates.
    public static BoundingBoxXYZ Transformed(this BoundingBoxXYZ box, Transform transform)
    {
        box.GetWorldBounds(out XYZ sourceMin, out XYZ sourceMax);
        TransformCorners(sourceMin, sourceMax, transform, out XYZ min, out XYZ max);
        return new BoundingBoxXYZ { Min = min, Max = max };
    }

    private static void TransformCorners(XYZ from, XYZ to, Transform transform, out XYZ min, out XYZ max)
    {
        double minX = double.PositiveInfinity, minY = double.PositiveInfinity, minZ = double.PositiveInfinity;
        double maxX = double.NegativeInfinity, maxY = double.NegativeInfinity, maxZ = double.NegativeInfinity;

        for (int x = 0; x < 2; x++)
        {
            for (int y = 0; y < 2; y++)
            {
                for (int z = 0; z < 2; z++)
                {
                    XYZ corner = transform.OfPoint(new XYZ(
                        x == 0 ? from.X : to.X,
                        y == 0 ? from.Y : to.Y,
                        z == 0 ? from.Z : to.Z));
                    minX = Math.Min(minX, corner.X);
                    minY = Math.Min(minY, corner.Y);
                    minZ = Math.Min(minZ, corner.Z);
                    maxX = Math.Max(maxX, corner.X);
                    maxY = Math.Max(maxY, corner.Y);
                    maxZ = Math.Max(maxZ, corner.Z);
                }
            }
        }

        min = new XYZ(minX, minY, minZ);
        max = new XYZ(maxX, maxY, maxZ);
    }
}
