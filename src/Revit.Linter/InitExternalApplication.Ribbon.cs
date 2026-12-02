// Ribbon tab, panels and product buttons.

using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.ThemeManaging.Abstractions.Services;
using Revit.Linter.ThemeManaging.Controls;
using System.Windows.Media;
#if !AFTER2024
using Revit.Sugar;
#endif

namespace Revit.Linter;

internal sealed partial class InitExternalApplication
{
    private readonly record struct RibbonButton(PushButtonData Data, IconKind Icon);

    private readonly record struct RibbonButtonIcon(PushButton Button, IconKind Icon, bool IsCompact);

    private static readonly List<RibbonButtonIcon> RibbonButtonIcons = [];
    private static IIconFactory? _iconFactory;
    private static PushButton? _tutorialSampleButton;

    private static IIconFactory IconFactory =>
        _iconFactory ?? throw new InvalidOperationException("The ribbon is created before its icon factory is available.");

    /// <summary>
    /// Creates the panels of the ribbon tab: the commands that show the panes, the commands that start the
    /// tour, and the product commands that open support, updates and settings.
    /// </summary>
    private static void AddRibbonButtons(UIControlledApplication application, string tabName)
    {
        _iconFactory = GetService<IIconFactory>();
        RibbonButtonIcons.Clear();

        RibbonPanel panesPanel = application.CreateRibbonPanel(tabName, Localizer["ribbonPanel_panes_name"]);
        AddButton(panesPanel, CreateButton(
            "ShowAllPanesButton", "showAllPanes", typeof(ShowAllPanesCommand),
            new("Dockable panes", "Закрепляемые панели"), IconKind.ViewDashboardOutline));

        RibbonPanel gettingStartedPanel =
            application.CreateRibbonPanel(tabName, Localizer["ribbonPanel_gettingStarted_name"]);
        AddButton(gettingStartedPanel, CreateButton(
            "ShowWelcomeButton", "showWelcome", typeof(ShowWelcomeCommand),
            new("Getting started button", "Кнопка начала работы"), IconKind.RocketLaunchOutline));
        AddButton(gettingStartedPanel, CreateButton(
            "ShowPracticalTourButton", "showPracticalTour", typeof(ShowPracticalTourCommand),
            new("Practical tour", "Практическое обучение"), IconKind.MapMarkerPath));

        _tutorialSampleButton = AddButton(gettingStartedPanel, CreateButton(
            "OpenTutorialSampleButton", "openTutorialSample", typeof(OpenTutorialSampleCommand),
            new("Getting started button", "Кнопка начала работы"), IconKind.FileDocumentOutline));
        _tutorialSampleButton.Visible = false;

        RibbonPanel helpPanel = application.CreateRibbonPanel(tabName, Localizer["ribbonPanel_help_name"]);
        AddButton(helpPanel, CreateButton(
            "ShowSettingsButton", "settings", typeof(ShowSettingsCommand),
            new("Experimental features", "Экспериментальные возможности"), IconKind.CogOutline));
        AddStackedButtons(
            helpPanel,
            CreateButton(
                "CheckForUpdatesButton", "checkForUpdates", typeof(CheckForUpdatesCommand),
                new("Check for updates button", "Кнопка проверки обновлений"), IconKind.Update, compact: true),
            CreateButton(
                "OpenSupportButton", "support", typeof(OpenSupportCommand),
                new("Support button", "Кнопка поддержки"), IconKind.Lifebuoy, compact: true),
            CreateButton(
                "OpenSponsorButton", "sponsor", typeof(OpenSponsorCommand),
                new("Sponsor button", "Кнопка спонсорства"), IconKind.HeartOutline, compact: true));
    }

    internal static void SetTutorialSampleButtonVisible(bool visible)
    {
        if (_tutorialSampleButton is not null) _tutorialSampleButton.Visible = visible;
    }

    /// <summary>
    /// Redraws every ribbon icon in the accent color of the current theme.
    /// </summary>
    /// <remarks>
    /// A ribbon button holds a frozen bitmap, so a theme change must replace it. Revit shows the small
    /// image in a stack and in the Quick Access Toolbar, and the large one on a large button.
    /// </remarks>
    internal static void UpdateRibbonIcons()
    {
        if (_iconFactory is null) return;

        foreach (RibbonButtonIcon image in RibbonButtonIcons)
        {
            image.Button.Image = _iconFactory.Create(image.Icon, 16);
            if (!image.IsCompact) image.Button.LargeImage = _iconFactory.Create(image.Icon, 32);
            image.Button.ToolTipImage = _iconFactory.Create(image.Icon, 32);
        }
    }

    private static PushButton AddButton(RibbonPanel panel, RibbonButton button)
    {
        var pushButton = (PushButton)panel.AddItem(button.Data);
        RibbonButtonIcons.Add(new RibbonButtonIcon(pushButton, button.Icon, IsCompact: false));
        return pushButton;
    }

    /// <summary>
    /// Adds two or three compact buttons to one column of a panel and remembers their icons for a theme
    /// change.
    /// </summary>
    private static void AddStackedButtons(RibbonPanel panel, params RibbonButton[] buttons)
    {
        IList<RibbonItem> items = buttons.Length switch
        {
            2 => panel.AddStackedItems(buttons[0].Data, buttons[1].Data),
            3 => panel.AddStackedItems(buttons[0].Data, buttons[1].Data, buttons[2].Data),
            _ => throw new ArgumentOutOfRangeException(
                nameof(buttons), buttons.Length, "A ribbon stack holds two or three buttons.")
        };

        for (int index = 0; index < items.Count; index++)
            RibbonButtonIcons.Add(new RibbonButtonIcon(
                (PushButton)items[index], buttons[index].Icon, IsCompact: true));
    }

    /// <summary>
    /// Creates a ribbon button whose texts are the <c>_buttonText</c>, <c>_toolTip</c> and
    /// <c>_longDescription</c> resources that start with <paramref name="resourcePrefix"/>.
    /// </summary>
    /// <remarks>
    /// A compact button is meant for a stacked column: it has a 16-pixel image and no large one.
    /// </remarks>
    private static RibbonButton CreateButton(
        string name,
        string resourcePrefix,
        Type commandType,
        DocumentationPage helpPage,
        IconKind icon,
        bool compact = false)
    {
        ImageSource smallImage = IconFactory.Create(icon, 16);
        ImageSource largeImage = IconFactory.Create(icon, 32);
        PushButtonData buttonData = new(
            name, Localizer[$"{resourcePrefix}_buttonText"], AssemblyPath, commandType.FullName)
        {
            ToolTip = Localizer[$"{resourcePrefix}_toolTip"],
            LongDescription = Localizer[$"{resourcePrefix}_longDescription"],
            Image = smallImage,
            ToolTipImage = largeImage
        };
        if (!compact) buttonData.LargeImage = largeImage;

        // F1 over the button opens its documentation page in the language of the current UI culture.
        buttonData.SetContextualHelp(new ContextualHelp(ContextualHelpType.Url, helpPage.GetUrl()));
        return new RibbonButton(buttonData, icon);
    }
}
