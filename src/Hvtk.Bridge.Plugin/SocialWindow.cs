using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Hvtk.Bridge.Game;

internal sealed class SocialWindow
{
    private const int HeroesPerPage = 9;
    private const int EventsPerPage = 4;
    private static readonly Color Muted = new(0.78f, 0.75f, 0.68f);
    private readonly (HeroRef Hero, string SearchName)[] roster;
    private readonly Func<string?, CancellationToken, Task<SocialJournal>> read;
    private readonly Func<string, RelationMetrics?> readNativeMetrics;
    private object? window;
    private InputField? search;
    private Text content = null!;
    private Text pageLabel = null!;
    private Button previous = null!;
    private Button next = null!;
    private Button[] heroButtons = Array.Empty<Button>();
    private HeroRef[] matches = Array.Empty<HeroRef>();
    private HeroRef? selected;
    private string query = "";
    private string? error;
    private bool journalTab;
    private bool filterJournal;
    private int page;
    private CancellationTokenSource? requestCancellation;
    private Task<SocialJournal>? request;
    private SocialJournal? data;

    public SocialWindow(
        IEnumerable<HeroRef> heroes,
        Func<string?, CancellationToken, Task<SocialJournal>> read,
        Func<string, RelationMetrics?> readNativeMetrics)
    {
        roster = heroes.OrderBy(hero => hero.Name, StringComparer.Create(CultureInfo.GetCultureInfo("vi-VN"), true))
            .Select(hero => (hero, Fold(hero.Name))).ToArray();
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
                error = "Chưa đọc được dữ liệu campaign. Bấm Làm mới để thử lại.";
            }
            request = null;
            requestCancellation?.Dispose();
            requestCancellation = null;
            Render();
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

    private void Show()
    {
        if (window != null && ChoiceWindow.Current == window)
            ChoiceWindow.Close(window);
        window = ChoiceWindow.Open("Tình Nghĩa Giang Hồ", 880f, 590f);
        search = null;
        ChoiceWindow.Describe(window, journalTab ? "Nhật ký campaign" : "Tra cứu quan hệ với nhân vật chính");
        Button("Tra cứu", 24, 72, 128, () => SwitchTab(false));
        Button("Nhật ký", 164, 72, 128, () => SwitchTab(true));
        Button("Đóng", 752, 72, 104, Close);

        if (journalTab)
        {
            var filter = Button(filterJournal && selected != null ? $"Chỉ {selected.Name}" : "Tất cả tướng", 24, 120, 248, () =>
            {
                filterJournal = !filterJournal;
                page = 0;
                Show();
                Refresh();
            });
            filter.interactable = selected != null;
            Button("Làm mới", 732, 120, 124, Refresh);
            content = Label("", 24, 173, 832, 337, 16);
        }
        else
        {
            search = AddSearch();
            Button("Xóa", 219, 120, 65, () => { if (search != null) search.text = ""; });
            heroButtons = Enumerable.Range(0, HeroesPerPage).Select(index =>
                Button("", 24, 166 + index * 39, 260, () => SelectHero(index))).ToArray();
            Button("Làm mới", 732, 120, 124, Refresh);
            content = Label("", 308, 175, 548, 328, 17);
            FilterHeroes();
        }

        previous = Button("Trước", 24, 532, 85, () => { page--; Render(); });
        pageLabel = Label("", 121, 540, 116, 30, 15);
        next = Button("Sau", 238, 532, 85, () => { page++; Render(); });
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
        error = null;
        if (journalTab || selected != null)
        {
            requestCancellation = new CancellationTokenSource();
            request = read(journalTab && !filterJournal ? null : selected?.HeroId, requestCancellation.Token);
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
        matches = roster.Where(entry => words.All(word => entry.SearchName.Contains(word, StringComparison.OrdinalIgnoreCase)))
            .Select(entry => entry.Hero).ToArray();
    }

    private void Render()
    {
        var events = data?.RecentEvents ?? Array.Empty<SocialEvent>();
        var pageSize = journalTab ? EventsPerPage : HeroesPerPage;
        var count = journalTab ? events.Count : matches.Length;
        var pages = Math.Max(1, (count + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 0, pages - 1);
        pageLabel.text = $"Trang {page + 1}/{pages}";
        previous.interactable = page > 0;
        next.interactable = page + 1 < pages;

        var status = request != null ? "Đang tải…" : error;
        if (journalTab)
        {
            content.text = status ?? (count == 0 ? "Chưa có sự kiện." : string.Join("\n\n", events
                .Skip(page * EventsPerPage).Take(EventsPerPage).Select(EventLine)));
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
            content.text = matches.Length == 0 ? "Không tìm thấy tướng." : "Chọn một tướng để xem quan hệ và sự kiện.";
            return;
        }

        var relation = data?.Relationships.FirstOrDefault();
        var detail = status ?? (relation == null ? "Chưa có quan hệ được ghi nhận." : RelationLabel(relation.RelationType));
        var metrics = readNativeMetrics(selected.HeroId);
        var points = metrics == null ? "Chưa đọc được điểm trong game." : DescribeMetrics(metrics);
        var recent = events.FirstOrDefault();
        content.text = $"{selected.Name}\n\n{detail}\n{points}" + (recent == null ? "" : $"\n\nSự kiện gần nhất\n{EventLine(recent)}");
    }

    private InputField AddSearch()
    {
        var box = ChoiceWindow.AddBox(window!, 24, 120, 183, 34, new Color(0.12f, 0.14f, 0.17f));
        box.raycastTarget = true;
        var text = Label(query, 24, 120, 183, 34, 15);
        var placeholder = Label("Tìm tên tướng", 24, 120, 183, 34, 15);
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
        ChoiceWindow.AddButton(window!, title, x, y, width, 34, pressed);

    private Text Label(string title, float x, float y, float width, float height, int size)
    {
        var label = ChoiceWindow.AddLabel(window!, title, x, y, width, height, size, Muted);
        label.raycastTarget = false;
        label.supportRichText = false;
        return label;
    }

    private static string EventLine(SocialEvent entry) =>
        $"{entry.Date.Day:00}/{entry.Date.Month:00}/{entry.Date.Year}  ·  {entry.Description}";

    private static string RelationLabel(HeroRelationType type) => type switch
    {
        HeroRelationType.STRANGER => "Xa lạ",
        HeroRelationType.ACQUAINTANCE => "Quen biết",
        HeroRelationType.FRIEND => "Bạn bè",
        HeroRelationType.CLOSE_FRIEND => "Bạn thân",
        HeroRelationType.SWORN_SIBLING => "Kết nghĩa",
        HeroRelationType.LOVER => "Người yêu",
        HeroRelationType.SPOUSE => "Vợ chồng",
        HeroRelationType.PARENT or HeroRelationType.CHILD => "Cha mẹ và con",
        HeroRelationType.SIBLING => "Anh chị em",
        HeroRelationType.RIVAL => "Đối thủ",
        _ => type.ToString(),
    };

    private static string DescribeMetrics(RelationMetrics metrics)
    {
        var total = metrics.Favor + metrics.Respect + metrics.Gratitude + metrics.Approval;
        return $"Tổng điểm quan hệ {total}\nHảo cảm {metrics.Favor}   Tôn trọng {metrics.Respect}\nBiết ơn {metrics.Gratitude}   Tán đồng {metrics.Approval}";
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
