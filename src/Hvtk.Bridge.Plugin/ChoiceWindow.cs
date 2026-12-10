using System.Reflection;

namespace Hvtk.Bridge.Game;

internal static class ChoiceWindow
{
    // TKUIKit is compiled against the game's runtime assemblies rather than the .NET reference pack.
    private static readonly Type Window = Type.GetType("TKUIKit.Window, TKUIKit", throwOnError: true)!;
    private static readonly PropertyInfo CurrentWindow = Window.GetProperty("Current")!;
    private static readonly MethodInfo OpenWindow = Window.GetMethod("Open")!;
    private static readonly MethodInfo DescribeWindow = Window.GetMethod("Describe")!;
    private static readonly MethodInfo AddWindowButton = Window.GetMethod("AddButton")!;
    private static readonly MethodInfo CloseWindow = Window.GetMethod("Close")!;

    public static object? Current => CurrentWindow.GetValue(null);

    public static object Open(string title, string description, int choiceCount)
    {
        var window = OpenWindow.Invoke(null, new object[] { title, 660f, 150f + 52f * choiceCount })!;
        DescribeWindow.Invoke(window, new object[] { description });
        return window;
    }

    public static void AddButton(object window, string label, int index, Action pressed) =>
        AddWindowButton.Invoke(window, new object?[] { label, 24f, 110f + 52f * index, 612f, 42f, pressed, null, 15 });

    public static void Close(object window) => CloseWindow.Invoke(window, null);
}
