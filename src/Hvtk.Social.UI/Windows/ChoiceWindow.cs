using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace Hvtk.Social.UI.Windows;

internal static class ChoiceWindow
{
    // TKUIKit is compiled against the game's runtime assemblies rather than the .NET reference pack.
    private static readonly Type Window = Type.GetType("TKUIKit.Window, TKUIKit", throwOnError: true)!;
    private static readonly Type? Skin = Type.GetType("TKUIKit.Skin, TKUIKit", throwOnError: false);
    private static readonly PropertyInfo CurrentWindow = Window.GetProperty("Current")!;
    private static readonly PropertyInfo? WindowMargin = Window.GetProperty("Margin");
    private static readonly PropertyInfo? WindowContentTop = Window.GetProperty("ContentTop");
    private static readonly PropertyInfo? SkinInk = Skin?.GetProperty("Ink");
    private static readonly MethodInfo OpenWindow = Window.GetMethod("Open")!;
    private static readonly MethodInfo DescribeWindow = Window.GetMethod("Describe")!;
    private static readonly MethodInfo AddWindowButton = Window.GetMethod("AddButton")!;
    private static readonly MethodInfo CloseWindow = Window.GetMethod("Close")!;
    private static readonly MethodInfo AddWindowLabel = Window.GetMethod("AddLabel")!;
    private static readonly MethodInfo AddWindowBox = Window.GetMethod("AddBox")!;
    private static readonly MethodInfo? AddWindowSprite = Window.GetMethod("AddSprite");

    public static object? Current => CurrentWindow.GetValue(null);

    public static bool IsInkSkin => SkinInk?.GetValue(null) is true;

    public static float Margin(object window) =>
        WindowMargin?.GetValue(window) is float margin ? margin : 56f;

    public static float ContentTop(object window) =>
        WindowContentTop?.GetValue(window) is float top ? top : 84f;

    public static object Open(string title, string description, int choiceCount)
    {
        var window = Open(title, 660f, 150f + 52f * choiceCount);
        Describe(window, description);
        return window;
    }

    public static void AddButton(object window, string label, int index, Action pressed) =>
        AddButton(window, label, 24f, 110f + 52f * index, 612f, 42f, pressed);

    public static object Open(string title, float width, float height) =>
        OpenWindow.Invoke(null, new object[] { title, width, height })!;

    public static void Describe(object window, string description) => DescribeWindow.Invoke(window, new object[] { description });

    public static Button AddButton(object window, string label, float x, float y, float width, float height, Action pressed, int fontSize = 15) =>
        (Button)AddWindowButton.Invoke(window, new object?[] { label, x, y, width, height, pressed, null, fontSize })!;

    public static Button AddFlatButton(
        object window,
        string label,
        float x,
        float y,
        float width,
        float height,
        Action pressed,
        Color background,
        Color textColor,
        int fontSize = 15,
        TextAnchor align = TextAnchor.MiddleCenter)
    {
        var button = AddButton(window, label, x, y, width, height, pressed, fontSize);
        if (button.targetGraphic is Image image)
        {
            image.sprite = null;
            image.color = background;
        }
        button.transition = Selectable.Transition.ColorTint;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
        button.colors = colors;
        var text = button.GetComponentInChildren<Text>();
        if (text != null)
        {
            text.color = textColor;
            text.alignment = align;
        }
        return button;
    }

    public static Text AddLabel(
        object window,
        string label,
        float x,
        float y,
        float width,
        float height,
        int size,
        Color color,
        TextAnchor align = TextAnchor.UpperLeft) =>
        (Text)AddWindowLabel.Invoke(window, new object[] { label, x, y, width, height, size, color, align })!;

    public static Image AddBox(object window, float x, float y, float width, float height, Color color) =>
        (Image)AddWindowBox.Invoke(window, new object[] { x, y, width, height, color })!;

    public static Image? AddSprite(object window, string name, float x, float y, float width, float height, Color color, bool sliced = false) =>
        AddWindowSprite?.Invoke(window, new object[] { name, x, y, width, height, color, sliced }) as Image;

    public static void Close(object window) => CloseWindow.Invoke(window, null);
}
