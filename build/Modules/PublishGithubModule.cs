using Microsoft.Extensions.Options;
using ModularPipelines.Attributes;
using ModularPipelines.Context;
using ModularPipelines.Modules;
using ModularPipelines.Options;
using Revit.Linter.Build.Options;
using Shouldly;

namespace Revit.Linter.Build.Modules;

[DependsOn<CreateInstallersModule>]
[DependsOn<ResolveVersioningModule>]
public sealed class PublishGithubModule(
    IOptions<BuildOptions> buildOptions,
    IOptions<PublishOptions> publishOptions) : Module
{
    protected override async Task ExecuteModuleAsync(
        IModuleContext context,
        CancellationToken cancellationToken)
    {
        var versioning = (await context.GetModule<ResolveVersioningModule>()).ValueOrDefault!;

        string outputDirectory = Path.GetFullPath(buildOptions.Value.OutputDirectory, BuildPaths.Root);
        string installer = Path.Combine(outputDirectory, $"RevitLinter-{versioning.Version}.msi");
        File.Exists(installer).ShouldBeTrue($"MSI installer was not found: {installer}");

        string notes = versioning.IsPreview
            ? ReleaseNotes.CreatePreview(
                BuildPaths.Root,
                versioning.ProductVersion,
                GetRepositoryUrl())
            : ReleaseNotes.Create(BuildPaths.Changelog, versioning.Version, GetRepositoryUrl());
        string notesPath = Path.Combine(outputDirectory, $"release-notes-{versioning.Version}.md");
        await File.WriteAllTextAsync(notesPath, notes, cancellationToken);

        var arguments = new List<string>
        {
            "release", "create", $"v{versioning.Version}",
            "--verify-tag",
            "--notes-file", notesPath,
            "--title", $"Revit.Linter {versioning.Version}"
        };

        if (versioning.IsPreview)
            arguments.Add("--prerelease");
        if (publishOptions.Value.Draft)
            arguments.Add("--draft");

        arguments.Add(installer);
        await context.Shell.Command.ExecuteCommandLineTool(
            new GenericCommandLineToolOptions("gh") { Arguments = arguments },
            new CommandExecutionOptions { WorkingDirectory = BuildPaths.Root },
            cancellationToken: cancellationToken);
    }

    // GitHub Actions supplies both variables; a local publish omits the changelog link instead of guessing the URL.
    private static string? GetRepositoryUrl()
    {
        string? server = Environment.GetEnvironmentVariable("GITHUB_SERVER_URL");
        string? repository = Environment.GetEnvironmentVariable("GITHUB_REPOSITORY");
        return string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(repository)
            ? null
            : $"{server.TrimEnd('/')}/{repository}";
    }
}
