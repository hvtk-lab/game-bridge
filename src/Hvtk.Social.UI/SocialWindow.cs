using Hvtk.Bridge.Wire;
using BridgeConnectionState = Hvtk.Bridge.Sync.BridgeConnectionState;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Hvtk.Social.UI;

internal sealed class SocialWindow
{
    private const int HeroesPerPage = 12;
    private const int JournalHeight = 536;
    private const int JournalInset = 56;
    private static readonly Color Muted = new(0.78f, 0.75f, 0.68f);
    private readonly (HeroRef Hero, bool InPlayerCircle, string SearchName)[] roster;
    private readonly Func<string?, string[]?, CancellationToken, Task<SocialJournal>> read;
    private readonly string[] playerCircleIds;
    private readonly Func<string, RelationMetrics?> readNativeMetrics;
    private readonly Func<BridgeConnectionState> readConnectionState;
    private readonly IReadOnlyDictionary<string, string> names;
    private readonly Func<string> languageLabel;
    private readonly Action changeLanguage;
    private SocialLanguage language;
    private object? window;
    private InputField? search;
    private Text? factionButtonLabel;
    private Text content = null!;
    private Text statusLabel = null!;
    private Text pageLabel = null!;
    private BridgeConnectionState lastConnectionState;
    private Button previous = null!;
    private Button next = null!;
    private Button[] heroButtons = Array.Empty<Button>();
    private HeroRef[] matches = Array.Empty<HeroRef>();
    private HeroRef? selected;
    private string query = "";
    private string? error;
    private bool journalTab;
    private JournalScope journalScope = JournalScope.PlayerCircle;
    private bool filterPlayerCircle = true;
    private readonly List<string> journalPages = new();
    private int page;
    private CancellationTokenSource? requestCancellation;
    private Task<SocialJournal>? request;
    private SocialJournal? data;

    public SocialWindow(
        IEnumerable<(HeroRef Hero, bool InPlayerCircle)> heroes,
        string playerId,
        Func<string?, string[]?, CancellationToken, Task<SocialJournal>> read,
        Func<string, RelationMetrics?> readNativeMetrics,
        Func<BridgeConnectionState> readConnectionState,
        SocialLanguage language,
        Func<string> languageLabel,
        Action changeLanguage)
    {
        this.language = language;
        this.languageLabel = languageLabel;
        this.changeLanguage = changeLanguage;
        this.readConnectionState = readConnectionState;
        roster = heroes.Select(entry => (entry.Hero, entry.InPlayerCircle, Fold(entry.Hero.Name))).ToArray();
        SortRoster();
        names = roster.ToDictionary(entry => entry.Hero.HeroId, entry => entry.Hero.Name, StringComparer.Ordinal);
        playerCircleIds = roster.Where(entry => entry.InPlayerCircle).Select(entry => entry.Hero.HeroId).Append(playerId).ToArray();
        this.read = read;
        this.readNativeMetrics = readNativeMetrics;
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
            page = 0;
            FilterHeroes();
            Render();
        }
        if (request is { IsCompleted: true } completed)
        {
            if (completed.IsCompletedSuccessfully)
                data = completed.Result;
            else
            {
                _ = completed.Exception;
                error = readConnectionState() == BridgeConnectionState.Incompatible
                    ? language.Text("status.incompatible")
                    : language.Text("failed");
            }
            request = null;
            requestCancellation?.Dispose();
            requestCancellation = null;
            if (journalTab)
                LayoutJournal();
            Render();
        }
        var currentState = readConnectionState();
        if (currentState != lastConnectionState)
        {
            lastConnectionState = currentState;
            statusLabel.text = ConnectionStatusText(currentState);
        }
        return true;
    }

    public void Close()
    {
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
        page = 0;
        Show();
    }

    private void Show()
    {
        if (window != null && ChoiceWindow.Current == window)
            ChoiceWindow.Close(window);
        window = ChoiceWindow.Open(language.Text("title"), 1230f, 810f);
        search = null;
        ChoiceWindow.Describe(window, journalTab ? language.Text("journalHeading") : language.Text("lookupHeading"));
        Button(language.Text("lookup"), 24, 72, 128, () => SwitchTab(false));
        Button(language.Text("journal"), 164, 72, 128, () => SwitchTab(true));
        Button(language.Text("close"), 1102, 72, 104, Close);
        Button(languageLabel(), 304, 72, 220, changeLanguage);
        statusLabel = Label("", 540, 77, 544, 28, 16);
        statusLabel.alignment = TextAnchor.MiddleRight;

        if (journalTab)
        {
            Button(JournalFilterLabel(language.Text("circle"), JournalScope.PlayerCircle), JournalInset, 120, 204,
                () => SetJournalScope(JournalScope.PlayerCircle));
            Button(JournalFilterLabel(language.Text("all"), JournalScope.All), 272, 120, 184,
                () => SetJournalScope(JournalScope.All));
            if (selected != null)
                Button(JournalFilterLabel(language.Text("only", selected.Name), JournalScope.Officer), 468, 120, 310,
                    () => SetJournalScope(JournalScope.Officer));
            Button(language.Text("refresh"), 1082, 120, 124, Refresh);
            content = Label("", JournalInset, 180, 1118, JournalHeight, 19);
            content.horizontalOverflow = HorizontalWrapMode.Wrap;
            content.verticalOverflow = VerticalWrapMode.Truncate;
            LayoutJournal();
        }
        else
        {
            search = AddSearch();
            Button(language.Text("clear"), 277, 120, 67, () => { if (search != null) search.text = ""; });
            var faction = Button(PlayerCircleLabel(), 368, 120, 230, TogglePlayerCircle);
            factionButtonLabel = faction.GetComponentInChildren<Text>();
            heroButtons = Enumerable.Range(0, HeroesPerPage).Select(index =>
                Button("", 24, 177 + index * 45, 320, () => SelectHero(index))).ToArray();
            Button(language.Text("refresh"), 1082, 120, 124, Refresh);
            content = Label("", 368, 180, 838, JournalHeight, 20);
            FilterHeroes();
        }

        var footerX = journalTab ? JournalInset : 24;
        previous = Button(language.Text("previous"), footerX, 744, 95, () => { page--; Render(); });
        pageLabel = Label("", footerX + 107, 752, 116, 30, 17);
        next = Button(language.Text("next"), footerX + 227, 744, 95, () => { page++; Render(); });
        Render();
    }

    private void SwitchTab(bool showJournal)
    {
        if (journalTab == showJournal)
            return;
        journalTab = showJournal;
        page = 0;
        Show();
        Refresh();
    }

    private void SelectHero(int index)
    {
        selected = matches[page * HeroesPerPage + index];
        Refresh();
    }

    private void Refresh()
    {
        CancelRequest();
        data = null;
        journalPages.Clear();
        error = null;
        if (journalTab || selected != null)
        {
            requestCancellation = new CancellationTokenSource();
            var heroId = !journalTab || journalScope == JournalScope.Officer ? selected?.HeroId : null;
            var participantIds = journalTab && journalScope == JournalScope.PlayerCircle ? playerCircleIds : null;
            request = read(heroId, participantIds, requestCancellation.Token);
        }
        Render();
    }

    private void CancelRequest()
    {
        requestCancellation?.Cancel();
        requestCancellation?.Dispose();
        requestCancellation = null;
        if (request != null)
            _ = request.ContinueWith(task => { _ = task.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
        request = null;
    }

    private void FilterHeroes()
    {
        var words = Fold(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        matches = roster.Where(entry => (!filterPlayerCircle || entry.InPlayerCircle) &&
                words.All(word => entry.SearchName.Contains(word, StringComparison.OrdinalIgnoreCase)))
            .Select(entry => entry.Hero).ToArray();
    }

    private string PlayerCircleLabel() => filterPlayerCircle ? language.Text("circle") : language.Text("all");

    private void TogglePlayerCircle()
    {
        filterPlayerCircle = !filterPlayerCircle;
        factionButtonLabel!.text = PlayerCircleLabel();
        page = 0;
        FilterHeroes();
        if (selected != null && !matches.Contains(selected))
        {
            selected = null;
            if (journalScope == JournalScope.Officer)
                journalScope = JournalScope.PlayerCircle;
            Refresh();
            return;
        }
        Render();
    }

    private string JournalFilterLabel(string label, JournalScope scope) =>
        journalScope == scope ? $"› {label}" : label;

    private void SetJournalScope(JournalScope scope)
    {
        if (journalScope == scope)
            return;
        journalScope = scope;
        page = 0;
        Show();
        Refresh();
    }

    private enum JournalScope { PlayerCircle, All, Officer }

    private void LayoutJournal()
    {
        journalPages.Clear();
        if (data == null)
            return;

        var lines = "";
        foreach (var entry in data.RecentEvents)
        {
            var line = EventLine(entry);
            var candidate = lines.Length == 0 ? line : lines + "\n\n" + line;
            content.text = candidate;
            if (lines.Length > 0 && content.preferredHeight > JournalHeight)
            {
                journalPages.Add(lines);
                lines = line;
            }
            else
                lines = candidate;
        }
        if (lines.Length > 0)
            journalPages.Add(lines);
    }

    private void Render()
    {
        var events = data?.RecentEvents ?? Array.Empty<SocialEvent>();
        var pages = Math.Max(1, journalTab ? journalPages.Count : (matches.Length + HeroesPerPage - 1) / HeroesPerPage);
        page = Math.Clamp(page, 0, pages - 1);
        pageLabel.text = language.Text("page", page + 1, pages);
        previous.interactable = page > 0;
        next.interactable = page + 1 < pages;

        var status = request != null ? language.Text("loading") : error;
        lastConnectionState = readConnectionState();
        statusLabel.text = ConnectionStatusText(lastConnectionState);
        if (journalTab)
        {
            content.text = status ?? (journalPages.Count == 0 ? language.Text("noEvents") : journalPages[page]);
            return;
        }

        for (var i = 0; i < heroButtons.Length; i++)
        {
            var hero = matches.ElementAtOrDefault(page * HeroesPerPage + i);
            var button = heroButtons[i];
            button.gameObject.SetActive(hero != null);
            if (hero != null)
                button.GetComponentInChildren<Text>().text = hero == selected ? $"› {hero.Name}" : hero.Name;
        }
        if (selected == null)
        {
            content.text = matches.Length == 0 ? language.Text("noOfficers") : language.Text("selectOfficer");
            return;
        }

        var relation = data?.Relationships.FirstOrDefault();
        var detail = status ?? (relation == null ? language.Text("noRelation") : language.Relation(relation.RelationType));
        var metrics = readNativeMetrics(selected.HeroId);
        var points = metrics == null ? language.Text("noMetrics") : DescribeMetrics(metrics);
        var recent = events.FirstOrDefault();
        content.text = $"{selected.Name}\n\n{detail}\n{points}" + (recent == null ? "" : $"\n\n{language.Text("recent")}\n{EventLine(recent)}");
    }

    private InputField AddSearch()
    {
        var box = ChoiceWindow.AddBox(window!, 24, 120, 241, 38, new Color(0.12f, 0.14f, 0.17f));
        box.raycastTarget = true;
        var text = Label(query, 24, 120, 241, 38, 18);
        var placeholder = Label(language.Text("search"), 24, 120, 241, 38, 18);
        foreach (var label in new[] { text, placeholder })
        {
            label.rectTransform.SetParent(box.transform, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(8f, 2f);
            label.rectTransform.offsetMax = new Vector2(-8f, -2f);
            label.alignment = TextAnchor.MiddleLeft;
        }
        var input = box.gameObject.AddComponent<InputField>();
        input.targetGraphic = box;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.text = query;
        return input;
    }

    private Button Button(string title, float x, float y, float width, Action pressed) =>
        ChoiceWindow.AddButton(window!, title, x, y, width, 38, pressed, 18);

    private Text Label(string title, float x, float y, float width, float height, int size)
    {
        var label = ChoiceWindow.AddLabel(window!, title, x, y, width, height, size, Muted);
        label.raycastTarget = false;
        label.supportRichText = false;
        return label;
    }

    private string EventLine(SocialEvent entry) =>
        $"{language.Date(entry.Date)}  ·  {language.Render(entry.LocalizedDescription, FindName, entry.Description)}";

    private string? FindName(string id) => names.TryGetValue(id, out var name) ? name : null;

    private void SortRoster()
    {
        var comparer = StringComparer.Create(language.Culture, true);
        Array.Sort(roster, (left, right) => comparer.Compare(left.Hero.Name, right.Hero.Name));
    }

    private string ConnectionStatusText(BridgeConnectionState connectionState) => connectionState switch
    {
        BridgeConnectionState.Connected => language.Text("status.connected"),
        BridgeConnectionState.Incompatible => language.Text("status.incompatible"),
        BridgeConnectionState.Unavailable => language.Text("status.unavailable"),
        _ => language.Text("status.connecting"),
    };

    private string DescribeMetrics(RelationMetrics metrics)
    {
        var total = metrics.Favor + metrics.Respect + metrics.Gratitude + metrics.Approval;
        return language.Text("metrics", total, metrics.Favor, metrics.Respect, metrics.Gratitude, metrics.Approval);
    }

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
