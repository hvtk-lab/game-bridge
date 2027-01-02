using Hvtk.Bridge.Wire;
using Hvtk.Social.UI.Formatting;
using Hvtk.Social.UI.Localization;
using BridgeConnectionState = Hvtk.Bridge.Sync.BridgeConnectionState;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Hvtk.Social.UI.Windows;

internal sealed class SocialWindow
{
    private const float WindowWidth = 1274f;
    private const float WindowHeight = 850f;
    private const int HeroesPerPage = 12;
    private const int ConnectionsPerPage = 10;
    private const int MaxEventCards = 6;
    private const int EventFetchLimit = 200;
    private const float EventCardGap = 6f;

    private static readonly Color InkText = new(0.92f, 0.90f, 0.85f, 1f);
    private static readonly Color Muted = new(0.68f, 0.67f, 0.63f, 1f);
    private static readonly Color Gold = new(0.96f, 0.82f, 0.45f, 1f);
    private static readonly Color Rose = new(0.95f, 0.58f, 0.68f, 1f);
    private static readonly Color Crimson = new(0.94f, 0.40f, 0.36f, 1f);
    private static readonly Color Jade = new(0.45f, 0.84f, 0.68f, 1f);
    private static readonly Color Sky = new(0.55f, 0.78f, 0.95f, 1f);
    private static readonly Color Amber = new(0.95f, 0.70f, 0.32f, 1f);
    private static readonly Color RowA = new(0.55f, 0.75f, 0.85f, 0.08f);
    private static readonly Color RowB = new(0f, 0f, 0f, 0.14f);
    private static readonly Color SelectedRowBg = new(0.96f, 0.82f, 0.45f, 0.14f);
    private static readonly Color CardBg = new(0.08f, 0.11f, 0.15f, 0.55f);
    private static readonly Color SegmentOffBg = new(1f, 1f, 1f, 0.07f);
    private static readonly Color HeaderBg = new(0.14f, 0.18f, 0.23f, 0.92f);
    private static readonly Color DividerColor = new(0.62f, 0.50f, 0.28f, 0.32f);

    private readonly (HeroRef Hero, bool InPlayerCircle, string SearchName)[] roster;
    private readonly Dictionary<string, HeroRef> rosterById;
    private readonly IReadOnlySet<string> deceasedHeroIds;
    private readonly Func<IReadOnlyDictionary<string, HeroGender>> readHeroGenders;
    private IReadOnlyDictionary<string, HeroGender> lastHeroGenders;
    private readonly string playerId;
    private readonly Func<string?, string[]?, CancellationToken, int?, string?, Task<SocialJournal>> read;
    private readonly Func<CancellationToken, Task<PlayerCrushes>> readCrushes;
    private readonly Func<string, bool, CancellationToken, Task<PlayerCrushStatus>> setCrush;
    private readonly string[] playerCircleIds;
    private readonly Func<string, string?> findCityName;
    private readonly Func<BridgeConnectionState> readConnectionState;
    private readonly IReadOnlyDictionary<string, string> names;

    private SocialLanguage language;
    private object? window;
    private InputField? search;
    private Text statusLabel = null!;
    private BridgeConnectionState lastConnectionState;

    // Left roster controls (Lookup)
    private Button[] heroButtons = Array.Empty<Button>();
    private Image[] heroAccents = Array.Empty<Image>();
    private Image[] heroStatusIcons = Array.Empty<Image>();
    private Button leftPrev = null!;
    private Button leftNext = null!;
    private Text leftPageLabel = null!;

    // Right detail controls (Lookup)
    private Button? backButton;
    private Text? heroNameLabel;
    private Text? heroSummaryLabel;
    private Button? crushButton;
    private Text? crushButtonLabel;
    private Text? specialRoleBadgeLabel;
    private GameObject[] playerHeaderBadgeObjects = Array.Empty<GameObject>();
    private Text? connectionsTabLabel;
    private Text? eventsTabLabel;
    private Text? detailStatusLabel;
    private Text? detailHintLabel;
    private Button? rightPrev;
    private Button? rightNext;
    private Text? rightPageLabel;
    private GameObject[] connectionHeaderObjects = Array.Empty<GameObject>();
    private GameObject[] connectionLegendObjects = Array.Empty<GameObject>();
    private ConnectionRowView[] connectionRows = Array.Empty<ConnectionRowView>();
    private GameObject[] detailsPanelObjects = Array.Empty<GameObject>();
    private Text? detailsTitleLabel;
    private Text? detailsBodyLabel;
    private ScrollRect? detailsScrollRect;
    private float detailsViewportHeight;
    private float detailsBodyWidth;
    private string? lastRenderedDetailsPartnerId;
    private EventCardView[] eventCards = Array.Empty<EventCardView>();
    private float eventViewportHeight;
    private float eventBodyWidth;
    private float eventListTopAnchorY;

    // Journal controls
    private Button? journalPrev;
    private Button? journalNext;
    private Text? journalPageLabel;
    private Text? journalCountLabel;
    private Text? journalStatusLabel;

    // State
    private HeroRef[] matches = Array.Empty<HeroRef>();
    private HeroRef? selected;
    private readonly Stack<HeroRef> selectionHistory = new();
    private string query = "";
    private string? error;
    private bool journalTab;
    private LookupSubTab lookupSubTab = LookupSubTab.Connections;
    private LookupFilter connectionFilter = LookupFilter.ALL;
    private string? detailsPartnerId;
    private EventCategoryFilter lookupEventFilter = EventCategoryFilter.All;
    private EventCategoryFilter journalCategoryFilter = EventCategoryFilter.All;
    private JournalScope journalScope = JournalScope.PlayerCircle;
    private bool filterPlayerCircle = true;
    private int rosterPage;
    private int detailPage;
    private int journalPage;
    private float nextWheelAt;
    private readonly HashSet<string> crushHeroIds = new(StringComparer.Ordinal);

    private CancellationTokenSource? requestCancellation;
    private Task<SocialJournal>? request;
    private CancellationTokenSource? crushesCancellation;
    private Task<PlayerCrushes>? crushesRequest;
    private CancellationTokenSource? crushUpdateCancellation;
    private Task<PlayerCrushStatus>? crushUpdateRequest;
    private SocialJournal? data;

    private enum JournalScope { PlayerCircle, All, Officer }
    private enum LookupSubTab { Connections, Events }
    private enum EventCategoryFilter { All, Social, Romance, Milestone, Conflict, Battle }

    private sealed class ConnectionRowView
    {
        public Button RowButton = null!;
        public Button DetailsButton = null!;
        public Image Background = null!;
        public Image Accent = null!;
        public Text Officer = null!;
        public Image StatusIcon = null!;
        public float OfficerLeftX;
        public float OfficerMaxWidth;
        public Text Relation = null!;
        public Text Score = null!;
        public HeroRef? JumpTarget;
        public string? PartnerId;
    }

    private sealed class EventCardView
    {
        public Image Background = null!;
        public Image Accent = null!;
        public Text Header = null!;
        public Text Body = null!;
    }

    public SocialWindow(
        IEnumerable<(HeroRef Hero, bool InPlayerCircle)> heroes,
        string playerId,
        Func<string?, string[]?, CancellationToken, int?, string?, Task<SocialJournal>> read,
        Func<CancellationToken, Task<PlayerCrushes>> readCrushes,
        Func<string, bool, CancellationToken, Task<PlayerCrushStatus>> setCrush,
        Func<string, string?> findCityName,
        Func<BridgeConnectionState> readConnectionState,
        SocialLanguage language,
        IReadOnlyDictionary<string, string>? referencedHeroNames = null,
        IReadOnlySet<string>? deceasedHeroIds = null,
        IReadOnlyDictionary<string, HeroGender>? heroGenders = null,
        Func<IReadOnlyDictionary<string, HeroGender>>? readHeroGenders = null)
    {
        this.playerId = playerId;
        this.deceasedHeroIds = deceasedHeroIds ?? new HashSet<string>(StringComparer.Ordinal);
        var fallbackGenders = heroGenders ?? new Dictionary<string, HeroGender>(StringComparer.Ordinal);
        this.readHeroGenders = readHeroGenders ?? (() => fallbackGenders);
        lastHeroGenders = this.readHeroGenders();
        this.language = language;
        this.readConnectionState = readConnectionState;
        roster = heroes.Select(entry => (entry.Hero, entry.InPlayerCircle, Fold(entry.Hero.Name))).ToArray();
        SortRoster();
        rosterById = new Dictionary<string, HeroRef>(roster.Length, StringComparer.Ordinal);
        var nameMap = new Dictionary<string, string>(StringComparer.Ordinal);
        if (referencedHeroNames != null)
            foreach (var entry in referencedHeroNames)
                nameMap[entry.Key] = entry.Value;
        foreach (var entry in roster)
        {
            rosterById[entry.Hero.HeroId] = entry.Hero;
            nameMap[entry.Hero.HeroId] = entry.Hero.Name;
        }
        names = nameMap;
        playerCircleIds = roster.Where(entry => entry.InPlayerCircle).Select(entry => entry.Hero.HeroId).Append(playerId).Distinct(StringComparer.Ordinal).ToArray();
        this.read = read;
        this.readCrushes = readCrushes;
        this.setCrush = setCrush;
        this.findCityName = findCityName;
        LoadCrushes();
        Show();
    }

    public bool Update()
    {
        if (window == null || ChoiceWindow.Current != window)
        {
            Close();
            return false;
        }

        if (search != null && search.text != query)
        {
            query = search.text;
            rosterPage = 0;
            FilterHeroes();
            Render();
        }

        HandleMouseWheel();

        if (request is { IsCompleted: true } completed)
        {
            if (completed.IsCompletedSuccessfully)
            {
                data = completed.Result;
                SyncCrushes(data.CrushHeroIds);
                if (selected != null)
                {
                    if (data.IsCrush) crushHeroIds.Add(selected.HeroId);
                    else if (data.CrushHeroIds.Count > 0) crushHeroIds.Remove(selected.HeroId);
                }
            }
            else
            {
                _ = completed.Exception;
                error = FailureText();
            }
            request = null;
            requestCancellation?.Dispose();
            requestCancellation = null;
            Render();
        }
        if (crushesRequest is { IsCompleted: true } completedCrushes)
        {
            if (completedCrushes.IsCompletedSuccessfully)
                SyncCrushes(completedCrushes.Result.CrushHeroIds);
            else
                _ = completedCrushes.Exception;
            crushesRequest = null;
            crushesCancellation?.Dispose();
            crushesCancellation = null;
            Render();
        }
        if (crushUpdateRequest is { IsCompleted: true } completedCrushUpdate)
        {
            if (completedCrushUpdate.IsCompletedSuccessfully)
            {
                var result = completedCrushUpdate.Result;
                SyncCrushes(result.CrushHeroIds);
                if (result.IsCrush) crushHeroIds.Add(result.HeroId);
                else crushHeroIds.Remove(result.HeroId);
                if (data != null && selected?.HeroId == result.HeroId)
                    data = data with { IsCrush = result.IsCrush, CrushHeroIds = result.CrushHeroIds };
                error = null;
            }
            else
            {
                _ = completedCrushUpdate.Exception;
                error = FailureText();
                if (selected != null)
                {
                    crushUpdateRequest = null;
                    crushUpdateCancellation?.Dispose();
                    crushUpdateCancellation = null;
                    Refresh();
                    return true;
                }
            }
            crushUpdateRequest = null;
            crushUpdateCancellation?.Dispose();
            crushUpdateCancellation = null;
            Render();
        }
        var currentState = readConnectionState();
        if (currentState != lastConnectionState)
        {
            lastConnectionState = currentState;
            statusLabel.text = ConnectionStatusText(currentState);
        }
        var currentGenders = readHeroGenders();
        if (!ReferenceEquals(currentGenders, lastHeroGenders))
        {
            lastHeroGenders = currentGenders;
            Render();
        }
        return true;
    }

    public void Close()
    {
        detailsPartnerId = null;
        CancelRequest();
        if (window != null && ChoiceWindow.Current == window)
            ChoiceWindow.Close(window);
        window = null;
    }

    public void ChangeLanguage(SocialLanguage nextLanguage)
    {
        language = nextLanguage;
        SortRoster();
        if (error != null)
            error = language.Text("failed");
        detailsPartnerId = null;
        rosterPage = 0;
        detailPage = 0;
        journalPage = 0;
        Show();
    }

    private void HandleMouseWheel()
    {
        var wheel = Input.mouseScrollDelta.y;
        if (wheel == 0f || Time.unscaledTime < nextWheelAt)
            return;
        nextWheelAt = Time.unscaledTime + 0.12f;
        var delta = wheel < 0f ? 1 : -1;

        if (journalTab)
        {
            var next = journalPage + delta;
            if (next != journalPage)
            {
                journalPage = next;
                Render();
            }
            return;
        }

        var normalizedX = Screen.width > 0 ? Input.mousePosition.x / Screen.width : 0.5f;
        if (normalizedX < 0.36f)
        {
            rosterPage += delta;
            Render();
        }
        else if (selected != null && detailsPartnerId == null)
        {
            detailPage += delta;
            Render();
        }
    }

    private void Show()
    {
        if (window != null && ChoiceWindow.Current == window)
            ChoiceWindow.Close(window);
        window = ChoiceWindow.Open(language.Text("title"), WindowWidth, WindowHeight);
        var margin = ChoiceWindow.Margin(window);
        var top = ChoiceWindow.ContentTop(window);
        var contentW = WindowWidth - margin * 2f;

        search = null;
        backButton = null;
        heroNameLabel = null;
        heroSummaryLabel = null;
        crushButton = null;
        crushButtonLabel = null;
        specialRoleBadgeLabel = null;
        connectionsTabLabel = null;
        eventsTabLabel = null;
        detailStatusLabel = null;
        detailHintLabel = null;
        rightPrev = null;
        rightNext = null;
        rightPageLabel = null;
        journalPrev = null;
        journalNext = null;
        journalPageLabel = null;
        journalCountLabel = null;
        journalStatusLabel = null;
        heroButtons = Array.Empty<Button>();
        heroAccents = Array.Empty<Image>();
        heroStatusIcons = Array.Empty<Image>();
        playerHeaderBadgeObjects = Array.Empty<GameObject>();
        connectionHeaderObjects = Array.Empty<GameObject>();
        connectionLegendObjects = Array.Empty<GameObject>();
        connectionRows = Array.Empty<ConnectionRowView>();
        detailsPanelObjects = Array.Empty<GameObject>();
        detailsTitleLabel = null;
        detailsBodyLabel = null;
        detailsScrollRect = null;
        detailsViewportHeight = 0f;
        detailsBodyWidth = 0f;
        lastRenderedDetailsPartnerId = null;
        eventCards = Array.Empty<EventCardView>();

        ChoiceWindow.Describe(window, journalTab ? language.Text("journalHeading") : language.Text("lookupHeading"));

        // Top bar: Lookup | Journal | Status | Refresh
        SegmentButton(language.Text("lookup"), margin, top, 136f, 38f, !journalTab, () => SwitchTab(false), 18);
        SegmentButton(language.Text("journal"), margin + 144f, top, 136f, 38f, journalTab, () => SwitchTab(true), 18);
        var refreshX = WindowWidth - margin - 120f;
        ChoiceWindow.AddButton(window, language.Text("refresh"), refreshX, top, 120f, 38f, Refresh, 17);
        statusLabel = Label("", margin + 296f, top + 5f, refreshX - (margin + 308f), 28f, 16, Muted, TextAnchor.MiddleRight);

        if (journalTab)
            BuildJournalTab(margin, top + 48f, contentW);
        else
            BuildLookupTab(margin, top + 48f, contentW);

        Render();
    }

    private void BuildLookupTab(float margin, float bodyTop, float contentW)
    {
        const float leftW = 310f;
        const float gap = 26f;
        var rightX = margin + leftW + gap;
        var rightW = contentW - leftW - gap;
        const float footerY = 768f;

        // Left pane: Search + Clear
        search = AddSearch(margin, bodyTop, 236f, 36f);
        ChoiceWindow.AddButton(window!, language.Text("clear"), margin + 242f, bodyTop, 68f, 36f, () =>
        {
            if (search != null) search.text = "";
        }, 16);

        // Left pane: Scope toggle (Circle | All)
        var scopeY = bodyTop + 44f;
        SegmentButton(language.Text("circle"), margin, scopeY, 152f, 34f, filterPlayerCircle, () => SetPlayerCircle(true), 15);
        SegmentButton(language.Text("all"), margin + 158f, scopeY, 152f, 34f, !filterPlayerCircle, () => SetPlayerCircle(false), 15);

        // Left pane: Officer list (12 rows)
        var listTop = scopeY + 44f;
        heroButtons = new Button[HeroesPerPage];
        heroAccents = new Image[HeroesPerPage];
        heroStatusIcons = new Image[HeroesPerPage];
        for (var i = 0; i < HeroesPerPage; i++)
        {
            var index = i;
            var y = listTop + i * 44f;
            var bg = i % 2 == 0 ? RowA : RowB;
            var btn = ChoiceWindow.AddFlatButton(window!, "", margin, y, leftW, 40f, () => SelectHero(index), bg, InkText, 18, TextAnchor.MiddleLeft);
            var text = btn.GetComponentInChildren<Text>();
            if (text != null)
            {
                text.rectTransform.offsetMin = new Vector2(14f, 0f);
                text.rectTransform.offsetMax = new Vector2(-32f, 0f);
            }
            var accent = ChoiceWindow.AddBox(window!, margin, y, 4f, 40f, Gold);
            accent.gameObject.SetActive(false);
            var statusIcon = AddIcon(margin + leftW - 26f, y + 12.5f, 15f, StatusIcons.Player, Gold);
            statusIcon.gameObject.SetActive(false);
            heroButtons[i] = btn;
            heroAccents[i] = accent;
            heroStatusIcons[i] = statusIcon;
        }

        // Left footer
        leftPrev = ChoiceWindow.AddButton(window!, language.Text("previous"), margin, footerY, 88f, 36f, () => { rosterPage--; Render(); }, 16);
        leftPageLabel = Label("", margin + 94f, footerY + 3f, 122f, 30f, 16, Muted, TextAnchor.MiddleCenter);
        leftNext = ChoiceWindow.AddButton(window!, language.Text("next"), margin + 222f, footerY, 88f, 36f, () => { rosterPage++; Render(); }, 16);

        // Vertical divider
        ChoiceWindow.AddBox(window!, margin + leftW + 12f, bodyTop, 2f, footerY + 36f - bodyTop, DividerColor);

        // Right pane: Hero header card
        ChoiceWindow.AddBox(window!, rightX, bodyTop, rightW, 78f, CardBg);
        backButton = ChoiceWindow.AddButton(window!, language.Text("lookup.back"), rightX + 10f, bodyTop + 8f, 94f, 32f, NavigateBack, 15);
        heroNameLabel = Label("", rightX + 16f, bodyTop + 6f, rightW - 246f, 36f, 24, Gold, TextAnchor.MiddleLeft);
        heroSummaryLabel = Label("", rightX + 16f, bodyTop + 44f, rightW - 246f, 26f, 16, Muted, TextAnchor.MiddleLeft);
        crushButton = ChoiceWindow.AddButton(window!, "", rightX + rightW - 220f, bodyTop + 20f, 208f, 38f, ToggleSelectedCrush, 16);
        crushButtonLabel = crushButton.GetComponentInChildren<Text>();
        specialRoleBadgeLabel = Label("", rightX + rightW - 220f, bodyTop + 24f, 204f, 30f, 16, Gold, TextAnchor.MiddleRight);
        specialRoleBadgeLabel.gameObject.SetActive(false);
        playerHeaderBadgeObjects = BuildPlayerHeaderBadge(rightX + rightW - 18f, bodyTop + 24f);

        // Right pane: Sub-tabs + Filter bar
        var subBarY = bodyTop + 88f;
        var visibleConnections = data?.Lookup?.Rows ?? Array.Empty<SocialLookupRow>();
        var eventCount = data?.RecentEvents.Count ?? 0;

        var connTabBtn = SegmentButton(
            language.Text("lookup.tab.connections", visibleConnections.Count),
            rightX, subBarY, 184f, 34f,
            lookupSubTab == LookupSubTab.Connections,
            () => SetLookupSubTab(LookupSubTab.Connections), 16);
        connectionsTabLabel = connTabBtn.GetComponentInChildren<Text>();
        var evtTabBtn = SegmentButton(
            language.Text("lookup.tab.events", eventCount),
            rightX + 190f, subBarY, 154f, 34f,
            lookupSubTab == LookupSubTab.Events,
            () => SetLookupSubTab(LookupSubTab.Events), 16);
        eventsTabLabel = evtTabBtn.GetComponentInChildren<Text>();

        if (lookupSubTab == LookupSubTab.Connections)
        {
            // Full-width 6-filter bar across all locales and both skins (~133.5 units per chip at 826 width).
            var filterBarY = subBarY + 40f;
            var filters = new (LookupFilter Filter, string Key)[]
            {
                (LookupFilter.ALL, "filter.all"),
                (LookupFilter.BONDS, "filter.bonds"),
                (LookupFilter.FAMILY, "filter.family"),
                (LookupFilter.CLAN, "filter.clan"),
                (LookupFilter.HOUSEHOLD, "filter.household"),
                (LookupFilter.HOSTILE, "filter.hostile"),
            };
            const float chipGap = 5f;
            var chipW = (rightW - chipGap * (filters.Length - 1)) / filters.Length;
            for (var i = 0; i < filters.Length; i++)
            {
                var f = filters[i].Filter;
                SegmentButton(language.Text(filters[i].Key), rightX + i * (chipW + chipGap), filterBarY, chipW, 34f,
                    connectionFilter == f, () => SetConnectionFilter(f), 15);
            }
            var tableY = filterBarY + 40f;
            BuildConnectionsTable(rightX, tableY, rightW);
            BuildDetailsPanel(rightX, tableY, rightW, footerY - tableY - 12f);
        }
        else
        {
            var filterX = rightX + 358f;
            var filterW = rightW - 358f;
            BuildEventCategoryBar(filterX, subBarY, filterW, lookupEventFilter, SetLookupEventFilter);
            BuildEventCards(rightX, subBarY + 44f, rightW, MaxEventCards, footerY - (subBarY + 44f) - 10f);
        }

        var statusTop = lookupSubTab == LookupSubTab.Connections ? subBarY + 126f : subBarY + 56f;
        detailStatusLabel = Label("", rightX + 12f, statusTop, rightW - 24f, 150f, 19, Muted, TextAnchor.UpperLeft);
        detailStatusLabel.horizontalOverflow = HorizontalWrapMode.Wrap;

        // Right footer
        rightPrev = ChoiceWindow.AddButton(window!, language.Text("previous"), rightX, footerY, 92f, 36f, () => { detailPage--; Render(); }, 16);
        rightPageLabel = Label("", rightX + 98f, footerY + 3f, 132f, 30f, 16, Muted, TextAnchor.MiddleCenter);
        rightNext = ChoiceWindow.AddButton(window!, language.Text("next"), rightX + 236f, footerY, 92f, 36f, () => { detailPage++; Render(); }, 16);
        detailHintLabel = Label("", rightX + 340f, footerY + 3f, rightW - 340f, 30f, 15, Muted, TextAnchor.MiddleRight);
        if (lookupSubTab == LookupSubTab.Connections)
            connectionLegendObjects = BuildConnectionsLegend(rightX + rightW, footerY + 3f);

        FilterHeroes();
    }

    private void BuildConnectionsTable(float x, float y, float width)
    {
        const float headerH = 34f;
        const float colOfficerW = 240f;
        const float colScoreW = 90f;
        const float colDetailsW = 96f;
        var colRelationW = width - colOfficerW - colScoreW - colDetailsW;
        var officerX = x + 14f;
        var officerMaxW = colOfficerW - 40f;
        var detailsX = x + width - colDetailsW;

        Image? headerBg = ChoiceWindow.IsInkSkin
            ? ChoiceWindow.AddSprite(window!, "popup_bg_二级tab底三宫", x, y, width, headerH, Color.white, sliced: true)
            : ChoiceWindow.AddBox(window!, x, y, width, headerH, HeaderBg);

        var headerColor = ChoiceWindow.IsInkSkin ? Color.white : Gold;
        var colOfficer = Label(language.Text("lookup.col.officer"), officerX, y, colOfficerW - 20f, headerH, 16, headerColor, TextAnchor.MiddleLeft);
        var colRelation = Label(language.Text("lookup.col.relation"), x + colOfficerW + 8f, y, colRelationW - 14f, headerH, 16, headerColor, TextAnchor.MiddleLeft);
        var colScore = Label(language.Text("lookup.col.score"), x + colOfficerW + colRelationW, y, colScoreW - 10f, headerH, 16, headerColor, TextAnchor.MiddleRight);
        var colDetails = Label(language.Text("lookup.details"), detailsX, y, colDetailsW - 6f, headerH, 16, headerColor, TextAnchor.MiddleCenter);
        connectionHeaderObjects = new[] { headerBg?.gameObject, colOfficer.gameObject, colRelation.gameObject, colScore.gameObject, colDetails.gameObject }
            .Where(go => go != null).Cast<GameObject>().ToArray();

        var rowsTop = y + headerH + 4f;
        var rowHitW = width - colDetailsW - 6f;
        connectionRows = new ConnectionRowView[ConnectionsPerPage];
        for (var i = 0; i < ConnectionsPerPage; i++)
        {
            var index = i;
            var rowY = rowsTop + i * 38f;
            var bgColor = i % 2 == 0 ? RowA : RowB;
            var btn = ChoiceWindow.AddFlatButton(window!, "", x, rowY, rowHitW, 36f, () => JumpToConnectionRow(index), bgColor, InkText, 16);
            var bg = (Image)btn.targetGraphic;
            var accent = ChoiceWindow.AddBox(window!, x, rowY, 4f, 36f, Sky);
            var officer = Label("", officerX, rowY, officerMaxW, 36f, 17, InkText, TextAnchor.MiddleLeft);
            officer.horizontalOverflow = HorizontalWrapMode.Wrap;
            officer.verticalOverflow = VerticalWrapMode.Truncate;
            var statusIcon = AddIcon(officerX, rowY + 10.5f, 15f, StatusIcons.Player, Gold);
            statusIcon.gameObject.SetActive(false);
            var relation = Label("", x + colOfficerW + 8f, rowY, colRelationW - 14f, 36f, 16, InkText, TextAnchor.MiddleLeft);
            relation.verticalOverflow = VerticalWrapMode.Truncate;
            var score = Label("", x + colOfficerW + colRelationW, rowY, colScoreW - 10f, 36f, 17, InkText, TextAnchor.MiddleRight);
            var detailsBtn = ChoiceWindow.AddFlatButton(
                window!,
                language.Text("lookup.details"),
                detailsX,
                rowY + 2f,
                colDetailsW - 4f,
                32f,
                () => OpenDetailsRow(index),
                SegmentOffBg,
                Gold,
                14);
            connectionRows[i] = new ConnectionRowView
            {
                RowButton = btn,
                DetailsButton = detailsBtn,
                Background = bg,
                Accent = accent,
                Officer = officer,
                StatusIcon = statusIcon,
                OfficerLeftX = officerX,
                OfficerMaxWidth = officerMaxW,
                Relation = relation,
                Score = score,
            };
        }
    }

    private void BuildDetailsPanel(float x, float y, float width, float height)
    {
        var panelBg = ChoiceWindow.AddBox(window!, x, y, width, height, CardBg);
        var accent = ChoiceWindow.AddBox(window!, x, y, 4f, height, Gold);
        detailsTitleLabel = Label("", x + 18f, y + 10f, width - 134f, 34f, 20, Gold, TextAnchor.MiddleLeft);
        var closeBtn = ChoiceWindow.AddButton(window!, language.Text("close"), x + width - 106f, y + 10f, 94f, 32f, CloseDetails, 15);
        var divider = ChoiceWindow.AddBox(window!, x + 14f, y + 50f, width - 28f, 1f, DividerColor);

        var bodyX = x + 18f;
        var bodyY = y + 60f;
        var bodyW = width - 36f;
        var bodyH = Math.Max(40f, height - 72f);
        detailsBodyWidth = bodyW;
        detailsViewportHeight = bodyH;

        var viewportBg = ChoiceWindow.AddBox(window!, bodyX, bodyY, bodyW, bodyH, new Color(0f, 0f, 0f, 0.001f));
        viewportBg.raycastTarget = true;
        viewportBg.gameObject.AddComponent<RectMask2D>();
        var scrollRect = viewportBg.gameObject.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.inertia = false;
        scrollRect.scrollSensitivity = 32f;
        scrollRect.viewport = viewportBg.rectTransform;

        detailsBodyLabel = Label("", 0f, 0f, bodyW, bodyH, 16, InkText, TextAnchor.UpperLeft);
        detailsBodyLabel.rectTransform.SetParent(viewportBg.rectTransform, worldPositionStays: false);
        detailsBodyLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
        detailsBodyLabel.rectTransform.anchorMax = new Vector2(0f, 1f);
        detailsBodyLabel.rectTransform.pivot = new Vector2(0f, 1f);
        detailsBodyLabel.rectTransform.anchoredPosition = Vector2.zero;
        detailsBodyLabel.rectTransform.sizeDelta = new Vector2(bodyW, bodyH);
        detailsBodyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
        detailsBodyLabel.verticalOverflow = VerticalWrapMode.Overflow;
        detailsBodyLabel.raycastTarget = false;
        scrollRect.content = detailsBodyLabel.rectTransform;
        detailsScrollRect = scrollRect;

        detailsPanelObjects = new[]
        {
            panelBg.gameObject,
            accent.gameObject,
            detailsTitleLabel.gameObject,
            closeBtn.gameObject,
            divider.gameObject,
            viewportBg.gameObject,
        };
        SetObjectsVisible(detailsPanelObjects, false);
    }

    private GameObject[] BuildPlayerHeaderBadge(float rightEdgeX, float y)
    {
        const float iconSize = 16f;
        const float gap = 6f;
        var labelText = language.Text("lookup.status.player");
        var probe = Label(labelText, rightEdgeX - 120f, y, 120f, 30f, 16, Gold, TextAnchor.MiddleRight);
        var labelW = Math.Clamp(probe.preferredWidth + 4f, 24f, 140f);
        var labelX = rightEdgeX - labelW;
        probe.rectTransform.anchoredPosition = new Vector2(labelX, probe.rectTransform.anchoredPosition.y);
        probe.rectTransform.sizeDelta = new Vector2(labelW, 30f);
        var icon = AddIcon(labelX - gap - iconSize, y + 7f, iconSize, StatusIcons.Player, Gold);
        var items = new[] { icon.gameObject, probe.gameObject };
        foreach (var item in items)
            item.SetActive(false);
        return items;
    }

    private GameObject[] BuildConnectionsLegend(float rightEdgeX, float y)
    {
        const float iconSize = 13f;
        const float iconGap = 5f;
        const float itemGap = 18f;
        var entries = new (Sprite Sprite, Color Color, string Label)[]
        {
            (StatusIcons.Deceased, Muted, language.Text("lookup.status.deceased")),
            (StatusIcons.Player, Gold, language.Text("lookup.status.player")),
        };

        var created = new List<GameObject>(entries.Length * 2);
        var cursorX = rightEdgeX;
        for (var i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            var label = Label(entry.Label, cursorX - 140f, y, 140f, 30f, 14, Muted, TextAnchor.MiddleLeft);
            var labelW = Math.Clamp(label.preferredWidth + 2f, 18f, 150f);
            cursorX -= labelW;
            label.rectTransform.anchoredPosition = new Vector2(cursorX, label.rectTransform.anchoredPosition.y);
            label.rectTransform.sizeDelta = new Vector2(labelW, 30f);

            cursorX -= iconGap + iconSize;
            var icon = AddIcon(cursorX, y + 8.5f, iconSize, entry.Sprite, entry.Color);

            created.Add(icon.gameObject);
            created.Add(label.gameObject);
            cursorX -= itemGap;
        }
        return created.ToArray();
    }

    private void BuildJournalTab(float margin, float bodyTop, float contentW)
    {
        const float footerY = 768f;

        // Scope row
        SegmentButton(language.Text("circle"), margin, bodyTop, 210f, 36f,
            journalScope == JournalScope.PlayerCircle, () => SetJournalScope(JournalScope.PlayerCircle), 17);
        SegmentButton(language.Text("all"), margin + 218f, bodyTop, 180f, 36f,
            journalScope == JournalScope.All, () => SetJournalScope(JournalScope.All), 17);
        if (selected != null)
            SegmentButton(language.Text("only", selected.Name), margin + 406f, bodyTop, 300f, 36f,
                journalScope == JournalScope.Officer, () => SetJournalScope(JournalScope.Officer), 17);

        // Category row
        BuildEventCategoryBar(margin, bodyTop + 44f, 780f, journalCategoryFilter, SetJournalCategoryFilter);

        // Event cards
        BuildEventCards(margin, bodyTop + 88f, contentW, MaxEventCards, footerY - (bodyTop + 88f) - 10f);

        journalStatusLabel = Label("", margin + 12f, bodyTop + 100f, contentW - 24f, 120f, 19, Muted, TextAnchor.UpperLeft);
        journalStatusLabel.horizontalOverflow = HorizontalWrapMode.Wrap;

        // Footer
        journalPrev = ChoiceWindow.AddButton(window!, language.Text("previous"), margin, footerY, 96f, 36f, () => { journalPage--; Render(); }, 16);
        journalPageLabel = Label("", margin + 104f, footerY + 3f, 136f, 30f, 17, Muted, TextAnchor.MiddleCenter);
        journalNext = ChoiceWindow.AddButton(window!, language.Text("next"), margin + 248f, footerY, 96f, 36f, () => { journalPage++; Render(); }, 16);
        journalCountLabel = Label("", margin + 360f, footerY + 3f, contentW - 360f, 30f, 16, Muted, TextAnchor.MiddleRight);
    }

    private void BuildEventCategoryBar(float x, float y, float width, EventCategoryFilter active, Action<EventCategoryFilter> onSelect)
    {
        var filters = new (EventCategoryFilter Filter, string Key)[]
        {
            (EventCategoryFilter.All, "filter.all"),
            (EventCategoryFilter.Social, "category.SOCIAL"),
            (EventCategoryFilter.Romance, "category.ROMANCE"),
            (EventCategoryFilter.Milestone, "category.MILESTONE"),
            (EventCategoryFilter.Conflict, "category.CONFLICT"),
            (EventCategoryFilter.Battle, "category.BATTLE"),
        };
        var gap = 5f;
        var chipW = (width - gap * (filters.Length - 1)) / filters.Length;
        for (var i = 0; i < filters.Length; i++)
        {
            var f = filters[i].Filter;
            SegmentButton(language.Text(filters[i].Key), x + i * (chipW + gap), y, chipW, 34f,
                active == f, () => onSelect(f), 14);
        }
    }

    private void BuildEventCards(float x, float y, float width, int count, float viewportH)
    {
        eventViewportHeight = Math.Max(140f, viewportH);
        eventBodyWidth = Math.Max(200f, width - 24f);
        eventCards = new EventCardView[count];
        const float defaultH = 76f;
        for (var i = 0; i < count; i++)
        {
            var cardY = y + i * (defaultH + EventCardGap);
            var bg = ChoiceWindow.AddBox(window!, x, cardY, width, defaultH, i % 2 == 0 ? RowA : RowB);
            if (i == 0)
            {
                var rt = bg.rectTransform;
                eventListTopAnchorY = rt.anchoredPosition.y + rt.sizeDelta.y * (1f - rt.pivot.y);
            }
            var accent = ChoiceWindow.AddBox(window!, x, cardY, 4f, defaultH, Sky);
            var header = Label("", x + 14f, cardY + 5f, width - 24f, 22f, 15, Gold, TextAnchor.MiddleLeft);
            var body = Label("", x + 14f, cardY + 28f, width - 24f, defaultH - 32f, 15, InkText, TextAnchor.UpperLeft);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Truncate;
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = 12;
            body.resizeTextMaxSize = 15;
            eventCards[i] = new EventCardView
            {
                Background = bg,
                Accent = accent,
                Header = header,
                Body = body,
            };
        }
    }

    private void SwitchTab(bool showJournal)
    {
        if (journalTab == showJournal)
            return;
        journalTab = showJournal;
        detailsPartnerId = null;
        journalPage = 0;
        Show();
        Refresh();
    }

    private void SetLookupSubTab(LookupSubTab next)
    {
        if (lookupSubTab == next)
            return;
        lookupSubTab = next;
        detailsPartnerId = null;
        detailPage = 0;
        Show();
        if (next == LookupSubTab.Events && lookupEventFilter != EventCategoryFilter.All)
            Refresh();
    }

    private void SetConnectionFilter(LookupFilter next)
    {
        if (connectionFilter == next)
            return;
        connectionFilter = next;
        detailsPartnerId = null;
        detailPage = 0;
        Show();
    }

    private void SetLookupEventFilter(EventCategoryFilter next)
    {
        if (lookupEventFilter == next)
            return;
        lookupEventFilter = next;
        detailPage = 0;
        Show();
        Refresh();
    }

    private void SetJournalCategoryFilter(EventCategoryFilter next)
    {
        if (journalCategoryFilter == next)
            return;
        journalCategoryFilter = next;
        journalPage = 0;
        Show();
        Refresh();
    }

    private void SetPlayerCircle(bool circleOnly)
    {
        if (filterPlayerCircle == circleOnly)
            return;
        filterPlayerCircle = circleOnly;
        rosterPage = 0;
        FilterHeroes();
        if (selected != null && !matches.Contains(selected))
        {
            selected = null;
            data = null;
            detailsPartnerId = null;
            selectionHistory.Clear();
            if (journalScope == JournalScope.Officer)
                journalScope = JournalScope.PlayerCircle;
            Show();
            Refresh();
            return;
        }
        Show();
    }

    private void SetJournalScope(JournalScope scope)
    {
        if (journalScope == scope)
            return;
        journalScope = scope;
        journalPage = 0;
        Show();
        Refresh();
    }

    private void SelectHero(int index)
    {
        var hero = matches.ElementAtOrDefault(rosterPage * HeroesPerPage + index);
        if (hero == null)
            return;
        if (selected != null && selected.HeroId != hero.HeroId)
            selectionHistory.Clear();
        selected = hero;
        detailsPartnerId = null;
        detailPage = 0;
        Refresh();
    }

    private void OpenDetailsRow(int rowIndex)
    {
        if (rowIndex < 0 || rowIndex >= connectionRows.Length)
            return;
        var partnerId = connectionRows[rowIndex].PartnerId;
        if (string.IsNullOrEmpty(partnerId))
            return;
        detailsPartnerId = partnerId;
        Render();
    }

    private void CloseDetails()
    {
        if (detailsPartnerId == null)
            return;
        detailsPartnerId = null;
        lastRenderedDetailsPartnerId = null;
        Render();
    }

    private void JumpToConnectionRow(int rowIndex)
    {
        if (rowIndex < 0 || rowIndex >= connectionRows.Length)
            return;
        var target = connectionRows[rowIndex].JumpTarget;
        if (target == null || target.HeroId == selected?.HeroId)
            return;

        if (selected != null)
            selectionHistory.Push(selected);
        selected = target;
        detailsPartnerId = null;
        detailPage = 0;
        connectionFilter = LookupFilter.ALL;

        // If target is outside PlayerCircle filter, switch to All Officers so they stay visible.
        if (filterPlayerCircle && !matches.Any(h => h.HeroId == target.HeroId))
        {
            filterPlayerCircle = false;
            query = "";
            FilterHeroes();
        }
        FocusHeroInRosterPage(target.HeroId);
        Show();
        Refresh();
    }

    private void NavigateBack()
    {
        if (selectionHistory.Count == 0)
            return;
        selected = selectionHistory.Pop();
        detailsPartnerId = null;
        detailPage = 0;
        FocusHeroInRosterPage(selected.HeroId);
        Show();
        Refresh();
    }

    private void FocusHeroInRosterPage(string heroId)
    {
        var idx = Array.FindIndex(matches, h => h.HeroId == heroId);
        if (idx >= 0)
            rosterPage = idx / HeroesPerPage;
    }

    private void Refresh()
    {
        CancelRequest();
        detailsPartnerId = null;
        data = null;
        error = null;
        if (journalTab || selected != null)
        {
            requestCancellation = new CancellationTokenSource();
            var heroId = !journalTab || journalScope == JournalScope.Officer ? selected?.HeroId : null;
            var participantIds = journalTab && journalScope == JournalScope.PlayerCircle ? playerCircleIds : null;
            var category = journalTab
                ? CategoryParam(journalCategoryFilter)
                : (lookupSubTab == LookupSubTab.Events ? CategoryParam(lookupEventFilter) : null);
            request = read(heroId, participantIds, requestCancellation.Token, EventFetchLimit, category);
        }
        Render();
    }

    private static string? CategoryParam(EventCategoryFilter filter) => filter switch
    {
        EventCategoryFilter.Social => "SOCIAL",
        EventCategoryFilter.Romance => "ROMANCE",
        EventCategoryFilter.Milestone => "MILESTONE",
        EventCategoryFilter.Conflict => "CONFLICT",
        EventCategoryFilter.Battle => "BATTLE",
        _ => null,
    };

    private void CancelRequest()
    {
        CancelTask(ref requestCancellation, ref request);
        CancelTask(ref crushesCancellation, ref crushesRequest);
        CancelTask(ref crushUpdateCancellation, ref crushUpdateRequest);
    }

    private static void CancelTask<T>(ref CancellationTokenSource? cts, ref Task<T>? task)
    {
        cts?.Cancel();
        cts?.Dispose();
        cts = null;
        if (task != null)
            _ = task.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
        task = null;
    }

    private void LoadCrushes()
    {
        CancelTask(ref crushesCancellation, ref crushesRequest);
        crushesCancellation = new CancellationTokenSource();
        crushesRequest = readCrushes(crushesCancellation.Token);
    }

    private void ToggleSelectedCrush()
    {
        if (selected == null || selected.HeroId == playerId || crushUpdateRequest != null)
            return;
        var currentlyCrush = IsSelectedCrush();
        if (!currentlyCrush && data?.CanMarkCrush != true)
            return;
        CancelTask(ref crushUpdateCancellation, ref crushUpdateRequest);
        error = null;
        crushUpdateCancellation = new CancellationTokenSource();
        crushUpdateRequest = setCrush(selected.HeroId, !currentlyCrush, crushUpdateCancellation.Token);
        Render();
    }

    private void SyncCrushes(IReadOnlyList<string> ids)
    {
        if (ids.Count == 0 && crushHeroIds.Count == 0)
            return;
        crushHeroIds.Clear();
        foreach (var id in ids)
            crushHeroIds.Add(id);
    }

    private bool IsSelectedCrush() =>
        selected != null && (crushHeroIds.Contains(selected.HeroId) || data?.IsCrush == true);

    private string FailureText() => readConnectionState() == BridgeConnectionState.Incompatible
        ? language.Text("status.incompatible")
        : language.Text("failed");

    private void FilterHeroes()
    {
        var words = Fold(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        matches = roster.Where(entry => (!filterPlayerCircle || entry.InPlayerCircle) &&
                words.All(word => entry.SearchName.Contains(word, StringComparison.OrdinalIgnoreCase)))
            .Select(entry => entry.Hero).ToArray();
    }

    private void Render()
    {
        var status = request != null ? language.Text("loading") : error;
        lastConnectionState = readConnectionState();
        statusLabel.text = ConnectionStatusText(lastConnectionState);

        if (journalTab)
        {
            RenderJournal(status);
            return;
        }
        RenderLookup(status);
    }

    private void RenderLookup(string? status)
    {
        // Left roster list
        var rosterPages = Math.Max(1, (matches.Length + HeroesPerPage - 1) / HeroesPerPage);
        rosterPage = Math.Clamp(rosterPage, 0, rosterPages - 1);
        leftPageLabel.text = language.Text("page", rosterPage + 1, rosterPages);
        leftPrev.interactable = rosterPage > 0;
        leftNext.interactable = rosterPage + 1 < rosterPages;

        for (var i = 0; i < heroButtons.Length; i++)
        {
            var hero = matches.ElementAtOrDefault(rosterPage * HeroesPerPage + i);
            var button = heroButtons[i];
            var accent = heroAccents[i];
            var statusIcon = heroStatusIcons[i];
            button.gameObject.SetActive(hero != null);
            if (hero == null)
            {
                accent.gameObject.SetActive(false);
                statusIcon.gameObject.SetActive(false);
                continue;
            }
            var isSelected = selected != null && hero.HeroId == selected.HeroId;
            var isPlayer = !string.IsNullOrEmpty(playerId) && hero.HeroId == playerId;
            var text = button.GetComponentInChildren<Text>();
            if (text != null)
            {
                text.text = crushHeroIds.Contains(hero.HeroId) ? $"{hero.Name} ♥" : hero.Name;
                text.color = isSelected ? Gold : InkText;
            }
            if (button.targetGraphic is Image img)
                img.color = isSelected ? SelectedRowBg : (i % 2 == 0 ? RowA : RowB);
            accent.gameObject.SetActive(isSelected);
            statusIcon.gameObject.SetActive(isPlayer);
        }

        // Right header
        var hasHistory = selectionHistory.Count > 0;
        if (backButton != null)
            backButton.gameObject.SetActive(hasHistory);

        if (heroNameLabel != null)
        {
            var margin = ChoiceWindow.Margin(window!);
            var rightX = margin + 310f + 26f;
            var nameX = hasHistory ? rightX + 112f : rightX + 16f;
            var rt = heroNameLabel.rectTransform;
            rt.anchoredPosition = new Vector2(nameX, rt.anchoredPosition.y);
            heroNameLabel.text = selected?.Name ?? language.Text("lookupHeading");
        }

        var isSelectedPlayer = !string.IsNullOrEmpty(playerId) && selected != null && selected.HeroId == playerId;
        var isDetailLoaded = selected != null && request == null && data != null;
        var allRows = LookupDetailFormatter.VisibleConnections(data?.Lookup?.Rows);
        var playerRow = isDetailLoaded && !isSelectedPlayer
            ? FindPlayerRow(allRows, playerId)
            : null;
        var playerBadgeFact = playerRow != null ? FindHeaderBadgeFact(playerRow) : null;
        var isCrush = IsSelectedCrush();
        var showCrush = isDetailLoaded && !isSelectedPlayer && (isCrush || data?.CanMarkCrush == true);
        var showSpecialBadge = isDetailLoaded && !isSelectedPlayer && playerBadgeFact != null && !showCrush;
        if (crushButton != null)
        {
            crushButton.gameObject.SetActive(showCrush);
            if (showCrush)
            {
                crushButtonLabel!.text = language.Text(isCrush ? "crush.unmark" : "crush.mark");
                crushButton.interactable = crushUpdateRequest == null;
            }
        }
        if (specialRoleBadgeLabel != null)
        {
            specialRoleBadgeLabel.gameObject.SetActive(showSpecialBadge);
            if (showSpecialBadge && playerBadgeFact != null && playerRow != null)
            {
                specialRoleBadgeLabel.text = LookupDetailFormatter.FormatFactLabel(
                    playerBadgeFact, FindGender(playerRow.Partner.HeroId), language.Text, includeQualifiers: true);
                specialRoleBadgeLabel.color = ToneColor(LookupDetailFormatter.ClassifyRow(playerRow));
            }
        }
        SetObjectsVisible(playerHeaderBadgeObjects, isSelectedPlayer);

        if (selected == null)
        {
            if (heroSummaryLabel != null)
                heroSummaryLabel.text = "";
            if (connectionsTabLabel != null)
                connectionsTabLabel.text = language.Text("lookup.tab.connections", 0);
            if (eventsTabLabel != null)
                eventsTabLabel.text = language.Text("lookup.tab.events", 0);
            HideDetailContent(matches.Length == 0 ? language.Text("noOfficers") : language.Text("selectOfficer"), hideHeader: true);
            return;
        }

        if (status != null)
        {
            if (heroSummaryLabel != null)
                heroSummaryLabel.text = status;
            HideDetailContent(status, hideHeader: false);
            return;
        }

        var counts = LookupDetailFormatter.CountConnections(allRows);
        var events = data?.RecentEvents ?? Array.Empty<SocialEvent>();
        var coverageNotices = data?.Lookup?.CoverageNotices ?? Array.Empty<LookupCoverageNotice>();

        if (heroSummaryLabel != null)
        {
            var summary = language.Text("lookup.summary", counts.Total, counts.Hostile, events.Count);
            heroSummaryLabel.text = IsSelectedCrush()
                ? $"{language.Text("crush.badge")}  ·  {summary}"
                : summary;
        }
        if (connectionsTabLabel != null)
            connectionsTabLabel.text = language.Text("lookup.tab.connections", counts.Total);
        if (eventsTabLabel != null)
            eventsTabLabel.text = language.Text("lookup.tab.events", events.Count);

        if (lookupSubTab == LookupSubTab.Connections)
            RenderConnections(allRows, coverageNotices);
        else
            RenderEventList(events, ref detailPage, rightPrev!, rightNext!, rightPageLabel!, detailHintLabel!, detailStatusLabel!);
    }

    private void RenderConnections(
        IReadOnlyList<SocialLookupRow> allRows,
        IReadOnlyList<LookupCoverageNotice> coverageNotices)
    {
        if (detailsPartnerId != null)
        {
            SocialLookupRow? detailsRow = null;
            for (var i = 0; i < allRows.Count; i++)
            {
                if (allRows[i].Partner.HeroId == detailsPartnerId)
                {
                    detailsRow = allRows[i];
                    break;
                }
            }
            if (detailsRow != null)
            {
                RenderDetails(detailsRow, coverageNotices);
                return;
            }
            detailsPartnerId = null;
        }

        SetObjectsVisible(detailsPanelObjects, false);
        SetConnectionHeaderVisible(true);
        SetObjectsVisible(connectionLegendObjects, true);
        var filtered = LookupDetailFormatter.FilterConnections(allRows, connectionFilter);
        if (filtered.Count == 0)
        {
            var emptyText = LookupDetailFormatter.FormatEmptyConnectionsMessage(
                hasAnyConnections: allRows.Count > 0,
                coverageNotices,
                language.Text);
            HideDetailContent(emptyText, hideHeader: false);
            return;
        }

        detailStatusLabel!.gameObject.SetActive(false);
        var pages = Math.Max(1, (filtered.Count + ConnectionsPerPage - 1) / ConnectionsPerPage);
        detailPage = Math.Clamp(detailPage, 0, pages - 1);
        rightPageLabel!.text = language.Text("page", detailPage + 1, pages);
        rightPrev!.interactable = detailPage > 0;
        rightNext!.interactable = detailPage + 1 < pages;
        detailHintLabel!.text = "";

        for (var i = 0; i < connectionRows.Length; i++)
        {
            var row = connectionRows[i];
            var idx = detailPage * ConnectionsPerPage + i;
            if (idx >= filtered.Count)
            {
                SetConnectionRowVisible(row, false);
                continue;
            }
            var item = filtered[idx];
            SetConnectionRowVisible(row, true);

            var partnerId = item.Partner.HeroId;
            var partnerName = LookupDetailFormatter.ResolvePartnerName(item, FindName);
            var isPlayer = !string.IsNullOrEmpty(playerId) && partnerId == playerId;
            var canJump = rosterById.TryGetValue(partnerId, out var jumpHero);
            var isDeceased = item.PartnerStatus == LookupPartnerStatus.DECEASED;
            row.JumpTarget = canJump ? jumpHero : null;
            row.PartnerId = partnerId;
            row.RowButton.interactable = canJump;
            row.DetailsButton.interactable = true;

            var tone = LookupDetailFormatter.ClassifyRow(item, connectionFilter);
            var toneColor = ToneColor(tone);
            row.Accent.color = toneColor;
            row.Officer.text = partnerName;
            row.Officer.color = canJump ? InkText : Muted;
            Sprite? iconSprite = isPlayer
                ? StatusIcons.Player
                : isDeceased
                    ? StatusIcons.Deceased
                    : null;
            if (iconSprite != null)
            {
                row.StatusIcon.sprite = iconSprite;
                row.StatusIcon.color = isPlayer ? Gold : Muted;
                var nameWidth = Math.Clamp(row.Officer.preferredWidth, 0f, row.OfficerMaxWidth);
                var iconRt = row.StatusIcon.rectTransform;
                iconRt.anchoredPosition = new Vector2(row.OfficerLeftX + nameWidth + 8f, iconRt.anchoredPosition.y);
                row.StatusIcon.gameObject.SetActive(true);
            }
            else
            {
                row.StatusIcon.gameObject.SetActive(false);
            }
            row.Relation.text = LookupDetailFormatter.FormatRelationColumn(item, connectionFilter, FindGender(partnerId), language.Text);
            row.Relation.color = toneColor;
            row.Score.text = LookupDetailFormatter.FormatScoreColumn(item.Score);
            row.Score.color = item.Score == null
                ? Muted
                : LookupDetailFormatter.TotalScore(item.Score.Metrics) < 0 ? Crimson : toneColor;
        }
    }

    private void RenderDetails(
        SocialLookupRow item,
        IReadOnlyList<LookupCoverageNotice> coverageNotices)
    {
        SetConnectionHeaderVisible(false);
        SetObjectsVisible(connectionLegendObjects, false);
        for (var i = 0; i < connectionRows.Length; i++)
            SetConnectionRowVisible(connectionRows[i], false);
        detailStatusLabel!.gameObject.SetActive(false);
        SetObjectsVisible(detailsPanelObjects, true);

        var partnerId = item.Partner.HeroId;
        var partnerName = LookupDetailFormatter.ResolvePartnerName(item, FindName);
        var isPlayer = !string.IsNullOrEmpty(playerId) && partnerId == playerId;
        var statusTag = isPlayer
            ? language.Text("lookup.status.player")
            : item.PartnerStatus == LookupPartnerStatus.DECEASED
                ? language.Text("lookup.status.deceased")
                : null;
        if (detailsTitleLabel != null)
            detailsTitleLabel.text = statusTag != null ? $"{partnerName}  ·  {statusTag}" : partnerName;

        var sections = LookupDetailFormatter.BuildDetailsSections(item, FindGender(partnerId), coverageNotices, language.Text);
        var sb = new StringBuilder();
        for (var i = 0; i < sections.Count; i++)
        {
            if (i > 0) sb.Append("\n\n");
            sb.Append(sections[i].Heading);
            for (var j = 0; j < sections[i].Lines.Count; j++)
                sb.Append("\n  • ").Append(sections[i].Lines[j]);
        }
        if (detailsBodyLabel != null)
        {
            detailsBodyLabel.text = sb.ToString();
            var measuredHeight = detailsBodyLabel.preferredHeight;
            var contentHeight = Math.Max(detailsViewportHeight, measuredHeight + 12f);
            detailsBodyLabel.rectTransform.sizeDelta = new Vector2(detailsBodyWidth, contentHeight);
            if (detailsScrollRect != null)
            {
                detailsScrollRect.vertical = contentHeight > detailsViewportHeight + 1f;
                if (lastRenderedDetailsPartnerId != partnerId)
                {
                    detailsScrollRect.verticalNormalizedPosition = 1f;
                    lastRenderedDetailsPartnerId = partnerId;
                }
            }
        }

        rightPrev!.interactable = false;
        rightNext!.interactable = false;
        detailHintLabel!.text = "";
    }

    private void RenderJournal(string? status)
    {
        if (status != null)
        {
            HideEventCards();
            journalStatusLabel!.gameObject.SetActive(true);
            journalStatusLabel.text = status;
            journalPageLabel!.text = language.Text("page", 1, 1);
            journalPrev!.interactable = false;
            journalNext!.interactable = false;
            journalCountLabel!.text = "";
            return;
        }
        var events = data?.RecentEvents ?? Array.Empty<SocialEvent>();
        RenderEventList(events, ref journalPage, journalPrev!, journalNext!, journalPageLabel!, journalCountLabel!, journalStatusLabel!);
    }

    private void RenderEventList(
        IReadOnlyList<SocialEvent> events,
        ref int currentPage,
        Button prevBtn,
        Button nextBtn,
        Text pageText,
        Text countText,
        Text emptyLabel)
    {
        if (events.Count == 0)
        {
            HideEventCards();
            emptyLabel.gameObject.SetActive(true);
            emptyLabel.text = language.Text("noEvents");
            pageText.text = language.Text("page", 1, 1);
            prevBtn.interactable = false;
            nextBtn.interactable = false;
            countText.text = "";
            return;
        }

        emptyLabel.gameObject.SetActive(false);

        // Pre-format body texts and compute dynamic height per event so compact 2-line cards stay tight
        // while multi-line battle cards expand cleanly without clipping.
        var bodies = new string[events.Count];
        var heights = new float[events.Count];
        for (var i = 0; i < events.Count; i++)
        {
            var entry = events[i];
            var renderedDesc = language.Render(entry.LocalizedDescription, FindName, entry.Description, findCityName);
            var details = FormatDetailsSuffix(entry);
            var bodyText = string.IsNullOrEmpty(details) ? renderedDesc : $"{renderedDesc}\n{details}";
            bodies[i] = bodyText;
            heights[i] = EstimateEventCardHeight(bodyText, eventBodyWidth);
        }

        var pageStarts = new List<int> { 0 };
        var used = 0f;
        var countOnPage = 0;
        for (var i = 0; i < events.Count; i++)
        {
            var needed = heights[i] + (countOnPage > 0 ? EventCardGap : 0f);
            if (countOnPage > 0 && (countOnPage >= eventCards.Length || used + needed > eventViewportHeight))
            {
                pageStarts.Add(i);
                used = heights[i];
                countOnPage = 1;
            }
            else
            {
                used += needed;
                countOnPage++;
            }
        }

        var pages = Math.Max(1, pageStarts.Count);
        currentPage = Math.Clamp(currentPage, 0, pages - 1);
        pageText.text = language.Text("page", currentPage + 1, pages);
        prevBtn.interactable = currentPage > 0;
        nextBtn.interactable = currentPage + 1 < pages;
        countText.text = language.Text("events.count", events.Count);

        var startIdx = pageStarts[currentPage];
        var endIdx = currentPage + 1 < pageStarts.Count ? pageStarts[currentPage + 1] : events.Count;
        var yOffset = 0f;

        for (var i = 0; i < eventCards.Length; i++)
        {
            var card = eventCards[i];
            var idx = startIdx + i;
            if (idx >= endIdx)
            {
                SetEventCardVisible(card, false);
                continue;
            }

            var entry = events[idx];
            var cardH = heights[idx];
            SetEventCardVisible(card, true);
            PositionEventCard(card, yOffset, cardH);
            yOffset += cardH + EventCardGap;

            var accent = CategoryColor(entry.Category);
            card.Accent.color = accent;

            var dateText = language.Date(entry.Date);
            var reason = JournalEventFormatter.FormatReasonLabel(entry.PrimaryReason?.Code, language.TryText);
            var catLabel = language.TryText($"category.{entry.Category}") ?? entry.Category;
            card.Header.text = reason != null
                ? $"{dateText}  ·  {reason}"
                : $"{dateText}  ·  {catLabel}";
            card.Header.color = accent;
            card.Body.text = bodies[idx];
        }
    }

    private static float EstimateEventCardHeight(string bodyText, float bodyWidth)
    {
        var charsPerLine = Math.Max(32, (int)(bodyWidth / 7.6f));
        var lines = 0;
        var rawLines = bodyText.Split('\n');
        for (var i = 0; i < rawLines.Length; i++)
        {
            var len = rawLines[i].Length;
            lines += Math.Max(1, (len + charsPerLine - 1) / charsPerLine);
        }
        return lines <= 2 ? 76f : Math.Clamp(36f + lines * 21f, 76f, 160f);
    }

    private void PositionEventCard(EventCardView card, float topOffset, float cardH)
    {
        SetRectTopAndHeight(card.Background.rectTransform, topOffset, cardH, eventListTopAnchorY);
        SetRectTopAndHeight(card.Accent.rectTransform, topOffset, cardH, eventListTopAnchorY);
        SetRectTopAndHeight(card.Header.rectTransform, topOffset + 5f, 22f, eventListTopAnchorY);
        SetRectTopAndHeight(card.Body.rectTransform, topOffset + 28f, cardH - 33f, eventListTopAnchorY);
    }

    private static void SetRectTopAndHeight(RectTransform rt, float topFromOrigin, float height, float originTopAnchorY)
    {
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
        var y = originTopAnchorY - topFromOrigin - height * (1f - rt.pivot.y);
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
    }

    private string FormatDetailsSuffix(SocialEvent entry)
    {
        if (entry.ReasonDetails.Count == 0)
            return "";
        var formatted = new List<string>(entry.ReasonDetails.Count);
        var multiLine = false;
        for (var i = 0; i < entry.ReasonDetails.Count; i++)
        {
            var detail = entry.ReasonDetails[i];
            if (string.IsNullOrWhiteSpace(detail?.Code))
                continue;
            if (detail.Code is "VICTORS" or "DEFEATED")
                multiLine = true;
            formatted.Add(JournalEventFormatter.FormatReasonDetail(detail, language.TryText, language.Text, findCityName, FindName));
        }
        return formatted.Count == 0 ? "" : string.Join(multiLine ? "\n" : "  ·  ", formatted);
    }

    private void HideDetailContent(string message, bool hideHeader = false)
    {
        SetObjectsVisible(detailsPanelObjects, false);
        SetConnectionHeaderVisible(!hideHeader);
        SetObjectsVisible(connectionLegendObjects, !hideHeader && lookupSubTab == LookupSubTab.Connections);
        for (var i = 0; i < connectionRows.Length; i++)
            SetConnectionRowVisible(connectionRows[i], false);
        HideEventCards();
        if (detailStatusLabel != null)
        {
            detailStatusLabel.gameObject.SetActive(true);
            detailStatusLabel.text = message;
        }
        if (rightPageLabel != null)
            rightPageLabel.text = language.Text("page", 1, 1);
        if (rightPrev != null)
            rightPrev.interactable = false;
        if (rightNext != null)
            rightNext.interactable = false;
        if (detailHintLabel != null)
            detailHintLabel.text = "";
    }

    private void SetConnectionHeaderVisible(bool visible) => SetObjectsVisible(connectionHeaderObjects, visible);

    private static void SetObjectsVisible(GameObject[] objects, bool visible)
    {
        for (var i = 0; i < objects.Length; i++)
            objects[i].SetActive(visible);
    }

    private void HideEventCards()
    {
        for (var i = 0; i < eventCards.Length; i++)
            SetEventCardVisible(eventCards[i], false);
    }

    private static void SetConnectionRowVisible(ConnectionRowView row, bool visible)
    {
        row.RowButton.gameObject.SetActive(visible);
        row.DetailsButton.gameObject.SetActive(visible);
        row.Accent.gameObject.SetActive(visible);
        row.Officer.gameObject.SetActive(visible);
        if (!visible)
        {
            row.StatusIcon.gameObject.SetActive(false);
            row.PartnerId = null;
            row.JumpTarget = null;
        }
        row.Relation.gameObject.SetActive(visible);
        row.Score.gameObject.SetActive(visible);
    }

    private static void SetEventCardVisible(EventCardView card, bool visible)
    {
        card.Background.gameObject.SetActive(visible);
        card.Accent.gameObject.SetActive(visible);
        card.Header.gameObject.SetActive(visible);
        card.Body.gameObject.SetActive(visible);
    }

    private static Color ToneColor(ConnectionTone tone) => tone switch
    {
        ConnectionTone.Bond => Gold,
        ConnectionTone.Romance => Rose,
        ConnectionTone.Hostile => Crimson,
        ConnectionTone.Household => Amber,
        ConnectionTone.Clan => Sky,
        ConnectionTone.Family => Muted,
        _ => Jade,
    };

    private static Color CategoryColor(string category) => category switch
    {
        "MILESTONE" => Gold,
        "ROMANCE" => Rose,
        "CONFLICT" => Crimson,
        "BATTLE" => Amber,
        _ => Sky,
    };

    private Button SegmentButton(string label, float x, float y, float width, float height, bool active, Action onClick, int fontSize)
    {
        if (active)
        {
            var btn = ChoiceWindow.AddButton(window!, label, x, y, width, height, onClick, fontSize);
            var text = btn.GetComponentInChildren<Text>();
            if (text != null)
                text.color = Gold;
            return btn;
        }
        return ChoiceWindow.AddFlatButton(window!, label, x, y, width, height, onClick, SegmentOffBg, Muted, fontSize);
    }

    private InputField AddSearch(float x, float y, float width, float height)
    {
        var box = ChoiceWindow.AddBox(window!, x, y, width, height, new Color(0.10f, 0.13f, 0.17f, 0.92f));
        box.raycastTarget = true;
        ChoiceWindow.AddBox(window!, x, y + height - 2f, width, 2f, new Color(Gold.r, Gold.g, Gold.b, 0.45f));
        var text = Label(query, x, y, width, height, 17, InkText, TextAnchor.MiddleLeft);
        var placeholder = Label(language.Text("search"), x, y, width, height, 17, Muted, TextAnchor.MiddleLeft);
        foreach (var label in new[] { text, placeholder })
        {
            label.rectTransform.SetParent(box.transform, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(10f, 2f);
            label.rectTransform.offsetMax = new Vector2(-10f, -2f);
        }
        var input = box.gameObject.AddComponent<InputField>();
        input.targetGraphic = box;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.text = query;
        return input;
    }

    private Image AddIcon(float x, float y, float size, Sprite sprite, Color color)
    {
        var image = ChoiceWindow.AddBox(window!, x, y, size, size, color);
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private Text Label(string title, float x, float y, float width, float height, int size, Color color, TextAnchor align = TextAnchor.UpperLeft)
    {
        var label = ChoiceWindow.AddLabel(window!, title, x, y, width, height, size, color, align);
        label.raycastTarget = false;
        label.supportRichText = false;
        return label;
    }

    private static SocialLookupRow? FindPlayerRow(
        IReadOnlyList<SocialLookupRow> rows,
        string? playerId)
    {
        if (string.IsNullOrEmpty(playerId))
            return null;
        for (var i = 0; i < rows.Count; i++)
            if (rows[i].Partner.HeroId == playerId)
                return rows[i];
        return null;
    }

    private static LookupFact? FindHeaderBadgeFact(SocialLookupRow playerRow)
    {
        for (var i = 0; i < playerRow.Facts.Count; i++)
        {
            var fact = playerRow.Facts[i];
            if (fact.Category is LookupFactCategory.BOND or LookupFactCategory.FAMILY &&
                !LookupDetailFormatter.IsDetailsOnlyFact(fact))
                return fact;
        }
        return null;
    }

    private HeroGender FindGender(string id) =>
        readHeroGenders().TryGetValue(id, out var gender) ? gender : HeroGender.UNKNOWN;

    private string? FindName(string id) => names.TryGetValue(id, out var name) ? name : null;

    private void SortRoster()
    {
        var comparer = StringComparer.Create(language.Culture, true);
        Array.Sort(roster, (left, right) =>
        {
            var leftIsPlayer = !string.IsNullOrEmpty(playerId) && left.Hero.HeroId == playerId;
            var rightIsPlayer = !string.IsNullOrEmpty(playerId) && right.Hero.HeroId == playerId;
            if (leftIsPlayer != rightIsPlayer)
                return leftIsPlayer ? -1 : 1;
            return comparer.Compare(left.Hero.Name, right.Hero.Name);
        });
    }

    private string ConnectionStatusText(BridgeConnectionState connectionState) => connectionState switch
    {
        BridgeConnectionState.Connected => language.Text("status.connected"),
        BridgeConnectionState.Incompatible => language.Text("status.incompatible"),
        BridgeConnectionState.Unavailable => language.Text("status.unavailable"),
        _ => language.Text("status.connecting"),
    };

    private static string Fold(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var folded = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                folded.Append(ch is 'đ' or 'Đ' ? 'd' : ch);
        return folded.ToString();
    }
}
