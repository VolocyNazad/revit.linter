using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.Core.Abstractions.Services;

namespace Revit.Linter.ElementFixing.RevitTests;

public sealed class SetParameterFixTests : ElementFixTestBase
{
    private Wall? _wall;
    private Level? _level;

    private Wall TargetWall => _wall!;
    private Level TargetLevel => _level!;

    [Before(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CreateModel()
    {
        using Transaction transaction = new(CurrentDocument, "Seed set parameter tests");
        transaction.Start();
        _level = Level.Create(CurrentDocument, 0);
        _wall = Wall.Create(
            CurrentDocument,
            Line.CreateBound(XYZ.Zero, new XYZ(10, 0, 0)),
            _level.Id,
            false);
        _wall.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).Set("before");
        transaction.Commit();
    }

    [Test]
    public async Task Execute_sets_string_parameter()
    {
        using ServiceProvider provider = CreateProvider();
        IElementFix fix = CreateFix(provider, [
            SetParameter("ALL_MODEL_INSTANCE_COMMENTS", "'fixed'"),
        ]);

        bool result = Execute(fix, TargetWall);

        await Assert.That(result).IsTrue();
        await Assert.That(
                TargetWall.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).AsString())
            .IsEqualTo("fixed");
    }

    [Test]
    public async Task Execute_uses_parameter_value_formula()
    {
        using (Transaction transaction = new(CurrentDocument, "Seed mark"))
        {
            transaction.Start();
            TargetWall.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set("mark-value");
            transaction.Commit();
        }

        using ServiceProvider provider = CreateProvider();
        IElementFix fix = CreateFix(provider, [
            SetParameter("ALL_MODEL_INSTANCE_COMMENTS", "parameter(me, 'ALL_MODEL_MARK')"),
        ]);

        bool result = Execute(fix, TargetWall);

        await Assert.That(result).IsTrue();
        await Assert.That(
                TargetWall.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).AsString())
            .IsEqualTo("mark-value");
    }

    [Test]
    public async Task Execute_writes_element_id_from_property()
    {
        using ServiceProvider provider = CreateProvider();
        IElementFix fix = CreateFix(provider, [
            SetParameter("WALL_BASE_CONSTRAINT", "property('LevelId')"),
        ]);

        bool result = Execute(fix, TargetWall);

        await Assert.That(result).IsTrue();
        await Assert.That(
                TargetWall.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT).AsElementId())
            .IsEqualTo(TargetLevel.Id);
    }

    [Test]
    public async Task Execute_writes_yes_no_parameter_from_boolean()
    {
        using ServiceProvider provider = CreateProvider();
        IElementFix fix = CreateFix(provider, [
            SetParameter("LEVEL_IS_BUILDING_STORY", "true"),
        ]);

        bool result = Execute(fix, TargetLevel);

        await Assert.That(result).IsTrue();
        await Assert.That(
                TargetLevel.get_Parameter(BuiltInParameter.LEVEL_IS_BUILDING_STORY).AsInteger())
            .IsEqualTo(1);
    }

    [Test]
    public async Task Execute_writes_type_parameter()
    {
        ElementType wallType = (ElementType)CurrentDocument.GetElement(TargetWall.GetTypeId());
        using ServiceProvider provider = CreateProvider();
        IElementFix fix = CreateFix(provider, [
            SetParameter("ALL_MODEL_TYPE_COMMENTS", "'type fixed'"),
        ]);

        bool result = Execute(fix, wallType);

        await Assert.That(result).IsTrue();
        await Assert.That(
                wallType.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_COMMENTS).AsString())
            .IsEqualTo("type fixed");
    }

    [Test]
    public async Task Execute_returns_false_when_parameter_is_missing()
    {
        using ServiceProvider provider = CreateProvider();
        IElementFix fix = CreateFix(provider, [
            SetParameter("Missing parameter", "'fixed'"),
        ]);

        bool result = Execute(fix, TargetWall);

        await Assert.That(result).IsFalse();
        await Assert.That(
                TargetWall.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).AsString())
            .IsEqualTo("before");
    }

    [Test]
    public async Task Execute_returns_false_for_read_only_parameter()
    {
        using ServiceProvider provider = CreateProvider();
        IElementFix fix = CreateFix(provider, [
            SetParameter("HOST_AREA_COMPUTED", "0.5"),
        ]);

        bool result = Execute(fix, TargetWall);

        await Assert.That(result).IsFalse();
    }

    [Test]
    public async Task Execute_runs_set_parameter_before_delete()
    {
        using ServiceProvider provider = CreateProvider();
        IElementFix fix = CreateFix(provider, [
            SetParameter("ALL_MODEL_INSTANCE_COMMENTS", "'fixed'"),
            DeleteStep(),
        ]);
        ElementId wallId = TargetWall.Id;

        bool result = Execute(fix, TargetWall);

        await Assert.That(result).IsTrue();
        await Assert.That(CurrentDocument.GetElement(wallId)).IsNull();
    }

    [Test]
    public async Task Create_rejects_value_formula_that_cannot_be_compiled()
    {
        using ServiceProvider provider = CreateProvider();

        ArgumentException exception = Assert.Throws<ArgumentException>(() => CreateFix(provider, [
            SetParameter("ALL_MODEL_INSTANCE_COMMENTS", "'unterminated"),
        ]));

        await Assert.That(exception.Message.Contains("cannot be compiled", StringComparison.Ordinal)).IsTrue();
    }

    [Test]
    public async Task Create_rejects_delete_with_parameter_fields()
    {
        using ServiceProvider provider = CreateProvider();

        ArgumentException exception = Assert.Throws<ArgumentException>(() => CreateFix(provider, [
            new()
            {
                Type = "Delete",
                Parameter = "ALL_MODEL_INSTANCE_COMMENTS",
                Value = "'fixed'",
            },
        ]));

        await Assert.That(
                exception.Message.Contains("does not support the parameter or value fields", StringComparison.Ordinal))
            .IsTrue();
    }
}