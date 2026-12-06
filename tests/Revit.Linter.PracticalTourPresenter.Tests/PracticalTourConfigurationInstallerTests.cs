using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.ConfigurationPath;
using Revit.Linter.ConfigurationPath.Services;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.DiagnosticConfiguration.Models;
using Revit.Linter.PracticalTourPresenter.Infrastructure.Services;
using Revit.Linter.Testing;

namespace Revit.Linter.PracticalTourPresenter.Tests;

public sealed class PracticalTourConfigurationInstallerTests : IDisposable
{
    private readonly string _tempDirectory = Path.Combine(
        Path.GetTempPath(),
        nameof(PracticalTourConfigurationInstallerTests),
        Guid.NewGuid().ToString("N"));

    public PracticalTourConfigurationInstallerTests() => Directory.CreateDirectory(_tempDirectory);

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDirectory)) Directory.Delete(_tempDirectory, recursive: true);
        }
        catch (IOException)
        {
            // Best effort cleanup of a test directory.
        }
    }

    [Fact]
    public void Practical_tour_is_installed_and_removed_as_a_managed_file()
    {
        string staleExample = Path.Combine(
            _tempDirectory, ConfigurationPathUtils.ExamplesFolderName, ConfigurationPathUtils.PracticalTourFileName);
        Directory.CreateDirectory(Path.GetDirectoryName(staleExample)!);
        File.WriteAllText(staleExample, "stale");

        string path = PracticalTourConfigurationInstaller.Install(
            _tempDirectory,
            fileName => File.ReadAllText(Path.Combine(
                RepositoryRoot.Find(), "wiki", "examples", "configuration", fileName)));

        Assert.Equal(
            Path.Combine(_tempDirectory, ConfigurationPathUtils.TourFolderName, ConfigurationPathUtils.PracticalTourFileName),
            path);
        Assert.False(File.Exists(staleExample));
        DiagnosticConfigurationFile file = Assert.IsType<DiagnosticConfigurationFile>(
            ConfigurationPathUtils.GetDiagnosticConfiguration(path));
        DiagnosticRule rule = Assert.Single(file.Rules);
        Assert.Equal(ReservedDiagnosticCodes.TourCheck, rule.Code);
        Assert.True(DiagnosticRuleTypes.TryParse(rule.Type, out DiagnosticRuleType ruleType));
        Assert.NotEqual(DiagnosticRuleType.BuiltIn, ruleType);
        Assert.Equal(DiagnosticRuleType.Collision, ruleType);
        Assert.False(rule.IsActive);
        Assert.Equal(3, rule.Visualizations.Length);

        Assert.True(PracticalTourConfigurationInstaller.Remove(_tempDirectory));
        Assert.False(File.Exists(path));
        Assert.False(PracticalTourConfigurationInstaller.Remove(_tempDirectory));
    }

    [Fact]
    public void Refresh_outdated_replaces_a_tour_file_in_the_old_format()
    {
        ConfigurationPaths paths = CreatePaths();
        Directory.CreateDirectory(Path.GetDirectoryName(paths.PracticalTourConfigPath)!);
        File.WriteAllText(paths.PracticalTourConfigPath, "- code: \"TOUR001\"\n  description: \"old format\"\n");
        PracticalTourConfigurationInstaller installer = CreateInstaller(paths);

        Assert.True(installer.RefreshOutdated());

        DiagnosticConfigurationFile file = Assert.IsType<DiagnosticConfigurationFile>(
            ConfigurationPathUtils.GetDiagnosticConfiguration(paths.PracticalTourConfigPath));
        Assert.Equal(ConfigurationPathUtils.SupportedConfigurationVersion, file.Version);
        Assert.Contains(file.Rules, rule => rule.Code == "TOUR001");
    }

    [Fact]
    public void Refresh_outdated_keeps_a_current_tour_file()
    {
        ConfigurationPaths paths = CreatePaths();
        PracticalTourConfigurationInstaller installer = CreateInstaller(paths);
        installer.Install();
        string installed = File.ReadAllText(paths.PracticalTourConfigPath);

        Assert.False(installer.RefreshOutdated());

        Assert.Equal(installed, File.ReadAllText(paths.PracticalTourConfigPath));
    }

    [Fact]
    public void Second_install_keeps_the_selection_written_by_the_tour()
    {
        ConfigurationPaths paths = CreatePaths();
        PracticalTourConfigurationInstaller installer = CreateInstaller(paths);
        installer.Install(startOver: true);
        string selection = File.ReadAllText(paths.PracticalTourConfigPath)
            .Replace("isActive: false", "isActive: true");
        File.WriteAllText(paths.PracticalTourConfigPath, selection);

        installer.Install();

        Assert.Equal(selection, File.ReadAllText(paths.PracticalTourConfigPath));
    }

    [Fact]
    public void Starting_over_rewrites_the_managed_file_from_the_template()
    {
        ConfigurationPaths paths = CreatePaths();
        PracticalTourConfigurationInstaller installer = CreateInstaller(paths);
        installer.Install(startOver: true);
        File.WriteAllText(
            paths.PracticalTourConfigPath,
            File.ReadAllText(paths.PracticalTourConfigPath).Replace("isActive: false", "isActive: true"));

        installer.Install(startOver: true);

        Assert.DoesNotContain("isActive: true", File.ReadAllText(paths.PracticalTourConfigPath));
    }

    [Fact]
    public void Install_writes_the_template_when_the_file_is_outdated()
    {
        ConfigurationPaths paths = CreatePaths();
        PracticalTourConfigurationInstaller installer = CreateInstaller(paths);
        Directory.CreateDirectory(Path.GetDirectoryName(paths.PracticalTourConfigPath)!);
        File.WriteAllText(paths.PracticalTourConfigPath, "- code: \"TOUR001\"\n");

        installer.Install();

        DiagnosticConfigurationFile file = Assert.IsType<DiagnosticConfigurationFile>(
            ConfigurationPathUtils.GetDiagnosticConfiguration(paths.PracticalTourConfigPath));
        Assert.Equal(ConfigurationPathUtils.SupportedConfigurationVersion, file.Version);
        Assert.Contains(file.Rules, rule => rule.Code == "TOUR001");
    }

    [Fact]
    public void Is_current_rejects_a_built_in_training_rule()
    {
        ConfigurationPaths paths = CreatePaths();
        Directory.CreateDirectory(Path.GetDirectoryName(paths.PracticalTourConfigPath)!);
        File.WriteAllText(paths.PracticalTourConfigPath, """
            version: 2
            rules:
              - type: builtIn
                code: "TOUR001"
                isActive: false
            """);

        Assert.False(PracticalTourConfigurationInstaller.IsCurrent(paths.PracticalTourConfigPath));
    }

    [Fact]
    public void Is_current_accepts_a_configured_rule_with_an_unknown_type()
    {
        ConfigurationPaths paths = CreatePaths();
        Directory.CreateDirectory(Path.GetDirectoryName(paths.PracticalTourConfigPath)!);
        File.WriteAllText(paths.PracticalTourConfigPath, """
            version: 2
            rules:
              - type: future
                code: "TOUR001"
            """);

        Assert.True(PracticalTourConfigurationInstaller.IsCurrent(paths.PracticalTourConfigPath));
    }

    private ConfigurationPaths CreatePaths() => new(2025, _tempDirectory);

    private static PracticalTourConfigurationInstaller CreateInstaller(ConfigurationPaths paths) =>
        new(NullLogger<PracticalTourConfigurationInstaller>.Instance, paths);

    [Fact]
    public void Every_language_embeds_the_managed_tour_configuration()
    {
        string[] resources = typeof(PracticalTourConfigurationInstaller).Assembly.GetManifestResourceNames();
        foreach (string language in new[] { "en", "ru" })
        {
            Assert.Contains(
                $"Revit.Linter.PracticalTourPresenter.Examples.{language}.{ConfigurationPathUtils.PracticalTourFileName}",
                resources);
        }
    }
}
