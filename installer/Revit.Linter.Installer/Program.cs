using Revit.Linter.Installer;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using WixSharp;

string productIcon = Path.Combine(AppContext.BaseDirectory, "Resources", "Icon.ico");
string[] legacyUpgradeCodes =
[
    "3e2b063d-e79e-4dd0-bdfc-1023eedecda3",
    "121fe212-97d5-4d4c-acfa-74b46abda0e4",
    "487c9122-7d4c-46d5-846f-45f5d45b6cb3",
    "31c75b42-b188-48ae-8efc-44f52db48e52",
    "df23ae86-4887-4bed-8cd3-fe1a4208480b",
    "fb1e02f6-398a-4192-a384-c73bba90edc9",
    "a44e9577-2101-4f23-9f97-fffe493c7b13"
];

if (args.Length < 4)
{
    Console.Error.WriteLine(
        "Usage: Revit.Linter.Installer <version> <updater-directory> <output-directory> <revit-version=source-directory> [...]");
    return 1;
}

string versionText = args[0];
int suffixIndex = versionText.IndexOfAny(['-', '+']);
string numericVersionText = suffixIndex < 0 ? versionText : versionText[..suffixIndex];
if (!Version.TryParse(numericVersionText, out Version? version) ||
    version.Build < 0 ||
    version.Revision >= 0)
{
    Console.Error.WriteLine(
        $"Invalid product version: '{versionText}'. Expected format: major.minor.patch or major.minor.patch-preview.<number>.");
    return 1;
}
if (suffixIndex >= 0)
{
    string suffix = versionText[suffixIndex..];
    const string previewPrefix = "-preview.";
    if (!suffix.StartsWith(previewPrefix, StringComparison.Ordinal) ||
        suffix.Length == previewPrefix.Length ||
        suffix[previewPrefix.Length] == '0' ||
        !suffix[previewPrefix.Length..].All(char.IsAsciiDigit))
    {
        Console.Error.WriteLine(
            $"Invalid product version: '{versionText}'. Expected format: major.minor.patch or major.minor.patch-preview.<number>.");
        return 1;
    }
}

string updaterDirectory = Path.GetFullPath(args[1]);
string outputDirectory = Path.GetFullPath(args[2]);
if (!Directory.Exists(updaterDirectory) ||
    !System.IO.File.Exists(Path.Combine(updaterDirectory, InstallerProduct.UpdaterExecutableName)))
{
    Console.Error.WriteLine($"Published updater directory is invalid: '{updaterDirectory}'.");
    return 1;
}

var targets = new List<RevitTarget>();
foreach (string value in args.Skip(3))
{
    int separator = value.IndexOf('=');
    if (separator <= 0 ||
        !int.TryParse(value[..separator], out int revitVersion) ||
        !Directory.Exists(value[(separator + 1)..]))
    {
        Console.Error.WriteLine($"Invalid Revit target: '{value}'. Expected revit-version=source-directory.");
        return 1;
    }

    targets.Add(new RevitTarget(revitVersion, Path.GetFullPath(value[(separator + 1)..])));
}

if (targets.Select(target => target.Version).Distinct().Count() != targets.Count)
{
    Console.Error.WriteLine("Each Revit version must be specified exactly once.");
    return 1;
}

Directory.CreateDirectory(outputDirectory);
string revitVersions = string.Join(';', targets.OrderBy(target => target.Version).Select(target => target.Version));
var coreFeature = new Feature(
    "Core",
    "Shared updater and application infrastructure.",
    isEnabled: true,
    allowChange: false)
{
    Id = new Id("Core")
};
Dictionary<int, Feature> revitFeatures = targets.ToDictionary(
    target => target.Version,
    target => new Feature(
        $"Revit {target.Version}",
        $"Revit Linter add-in for Autodesk Revit {target.Version}.",
        isEnabled: false,
        allowChange: true)
    {
        Id = new Id($"Revit{target.Version}"),
        Condition = new FeatureCondition($"REVIT_{target.Version}_DETECTED", 1)
    });

var installEntities = new List<WixEntity>
{
    new Files(coreFeature, Path.Combine(updaterDirectory, "*.*")),
    new Dir(
        coreFeature,
        InstallerProduct.AddinsFolderName,
        targets
            .OrderBy(target => target.Version)
            .Select(target => new Dir(
                revitFeatures[target.Version],
                target.Version.ToString(),
                new Dir(
                    revitFeatures[target.Version],
                    InstallerProduct.SourcesFolderName,
                    new Files(revitFeatures[target.Version], Path.Combine(target.SourceDirectory, "*.*")))))
            .Cast<WixEntity>()
            .ToArray())
};

Project project = new()
{
    MajorUpgrade = MajorUpgrade.Default,
    UpgradeCode = new Guid(InstallerProduct.UpgradeCode),
    GUID = GenerateProductGuid(InstallerProduct.AddInName, version),
    Version = version,
    Name = InstallerProduct.AddInName,
    OutDir = outputDirectory,
    OutFileName = InstallerProduct.GetMsiOutFileName(versionText),
    ControlPanelInfo =
    {
        Name = InstallerProduct.AddInName,
        Manufacturer = InstallerProduct.Vendor,
        Comments = "Revit Linter per-user installer.",
        HelpLink = InstallerProduct.HelpLink,
        ProductIcon = productIcon,
    },
    Platform = WixSharp.Platform.x64,
    UI = WUI.WixUI_FeatureTree,
    LicenceFile = Path.Combine(AppContext.BaseDirectory, "Resources", "License.rtf"),
    Scope = InstallScope.perUser,
    Dirs =
    [
        new InstallDir(
            InstallerProduct.InstallDirectory,
            installEntities.ToArray())
    ],
    Properties =
    [
        new Property(InstallerProduct.RevitVersionsProperty, revitVersions),
        .. targets.Select(target => new Property(
            $"REVIT_{target.Version}_DETECTED",
            new RegistrySearch(
                new Id($"Revit{target.Version}Registry"),
                RegistryHive.LocalMachine,
                $@"SOFTWARE\Autodesk\Revit\Autodesk Revit {target.Version}\Components",
                "ProductName",
                RegistrySearchType.raw)))
    ],
    RegValues =
    [
        new RegValue(
            coreFeature,
            RegistryHive.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\Run",
            InstallerProduct.AddInName,
            $"\"[INSTALLDIR]{InstallerProduct.UpdaterExecutableName}\"")
    ],
    Actions =
    [
        new ManagedAction(
            CustomActions.PrepareForFileChanges,
            Return.check,
            When.Before,
            Step.InstallInitialize,
            Condition.Always),
        new ManagedAction(
            CustomActions.RemoveManifests,
            Return.check,
            When.Before,
            Step.RemoveFiles,
            Condition.BeingUninstalledAndNotBeingUpgraded),
        new ManagedAction(
            CustomActions.SynchronizeManifests,
            Return.check,
            When.After,
            Step.InstallFinalize,
            Condition.NOT_BeingRemoved),
    ],
};

project.WixSourceGenerated += document => AddLegacyUpgradeRows(document, legacyUpgradeCodes, version);
// WixSharp picks the highest SDK installed on the build machine for the AOT project of the custom
// actions. A newer SDK series than global.json allows makes that project target a framework the
// selected SDK cannot build, so the target framework is pinned to the one the repository builds for.
WixSharp.Compiler.AotTargetFramework = "net10.0-windows";

project.BuildMsi();
return 0;

static Guid GenerateProductGuid(string productName, Version version)
{
    string input = $"{productName}-{version.Major}.{version.Minor}.{version.Build}";
    byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes(input));
    return new Guid(hash);
}

static void AddLegacyUpgradeRows(XDocument document, string[] upgradeCodes, Version currentVersion)
{
    XElement package = document.Descendants().Single(element => element.Name.LocalName == "Package");
    XNamespace wix = package.Name.Namespace;
    string maximumVersion = $"{currentVersion.Major}.{currentVersion.Minor}.{currentVersion.Build}";

    for (int index = 0; index < upgradeCodes.Length; index++)
    {
        package.Add(new XElement(
            wix + "Upgrade",
            new XAttribute("Id", upgradeCodes[index]),
            new XElement(
                wix + "UpgradeVersion",
                new XAttribute("Minimum", "0.0.0"),
                new XAttribute("IncludeMinimum", "yes"),
                new XAttribute("Maximum", maximumVersion),
                new XAttribute("IncludeMaximum", "yes"),
                new XAttribute("Property", $"LEGACY_REVIT_LINTER_{index}"))));
    }
}

internal sealed record RevitTarget(int Version, string SourceDirectory);
