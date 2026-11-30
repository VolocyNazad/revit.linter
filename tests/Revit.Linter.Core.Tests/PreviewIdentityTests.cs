using Revit.Linter.Core.Abstractions.Models;

namespace Revit.Linter.Core.Tests;

public sealed class PreviewIdentityTests
{
    [Fact]
    public void The_preview_flag_adds_the_preview_tag()
    {
        IReadOnlyList<string> tags = DiagnosticTags.ForIdentity(
            [DiagnosticTags.BuiltIn, DiagnosticTags.Project],
            isPreview: true);

        Assert.Equal(new[] { DiagnosticTags.BuiltIn, DiagnosticTags.Project, DiagnosticTags.Preview }, tags);
    }

    [Fact]
    public void A_manually_written_preview_tag_does_not_set_the_flag()
    {
        IReadOnlyList<string> tags = DiagnosticTags.ForIdentity(
            [DiagnosticTags.BuiltIn, DiagnosticTags.Preview],
            isPreview: false);

        Assert.DoesNotContain(DiagnosticTags.Preview, tags);
    }

    [Fact]
    public void The_element_identity_exposes_the_preview_flag_and_derives_the_tag()
    {
        var identity = new ElementDiagnosticId(
            "SHRD003",
            "Description",
            "Message",
            DiagnosticSeverity.Warning,
            isActive: true,
            isObsolete: false,
            obsoleteDescription: string.Empty,
            systemTags: [DiagnosticTags.BuiltIn],
            isPreview: true);

        Assert.True(identity.IsPreview);
        Assert.Contains(DiagnosticTags.Preview, identity.SystemTags);
        Assert.Contains(DiagnosticTags.Preview, identity.Tags);
    }

    [Fact]
    public void The_document_identity_exposes_the_preview_flag_and_derives_the_tag()
    {
        var identity = new DocumentDiagnosticId(
            "DOC001",
            "Description",
            "Message",
            DiagnosticSeverity.Message,
            isActive: true,
            isObsolete: false,
            obsoleteDescription: string.Empty,
            systemTags: [DiagnosticTags.BuiltIn],
            isPreview: true);

        Assert.True(identity.IsPreview);
        Assert.Contains(DiagnosticTags.Preview, identity.SystemTags);
        Assert.Contains(DiagnosticTags.Preview, identity.Tags);
    }
}
