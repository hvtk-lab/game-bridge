using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace Hvtk.Social.UI.Windows;

internal static class ChoiceWindow
{
    // TKUIKit is compiled against the game's runtime assemblies rather than the .NET reference pack.
    private static readonly Type Window = Type.GetType("TKUIKit.Window, TKUIKit", throwOnError: true)!;
    private static readonly PropertyInfo CurrentWindow = Window.GetProperty("Current")!;
    private static readonly MethodInfo OpenWindow = Window.GetMethod("Open")!;
    private static readonly MethodInfo DescribeWindow = Window.GetMethod("Describe")!;
    private static readonly MethodInfo AddWindowButton = Window.GetMethod("AddButton")!;
    private static readonly MethodInfo CloseWindow = Window.GetMethod("Close")!;
    private static readonly MethodInfo AddWindowLabel = Window.GetMethod("AddLabel")!;
    private static readonly MethodInfo AddWindowBox = Window.GetMethod("AddBox")!;

    public static object? Current => CurrentWindow.GetValue(null);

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

    public static Text AddLabel(object window, string label, float x, float y, float width, float height, int size, Color color) =>
        (Text)AddWindowLabel.Invoke(window, new object[] { label, x, y, width, height, size, color, TextAnchor.UpperLeft })!;

    public static Image AddBox(object window, float x, float y, float width, float height, Color color) =>
        (Image)AddWindowBox.Invoke(window, new object[] { x, y, width, height, color })!;

    public static void Close(object window) => CloseWindow.Invoke(window, null);
}
