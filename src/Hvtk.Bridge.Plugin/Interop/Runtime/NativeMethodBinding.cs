using System.Reflection;
using HarmonyLib;

namespace Hvtk.Bridge.Game.Interop.Runtime;

internal sealed record NativeMethodBinding(Type DeclaringType, string MethodName, params Type[] ParameterTypes)
{
    public MethodInfo? Resolve() => AccessTools.Method(DeclaringType, MethodName, ParameterTypes);

    public void Patch(Harmony harmony, Type callbackType, string? prefix = null, string? postfix = null)
    {
        var original = Resolve() ?? throw new MissingMethodException(DeclaringType.Name, MethodName);
        harmony.Patch(original,
            prefix: prefix == null ? null : new HarmonyMethod(callbackType, prefix),
            postfix: postfix == null ? null : new HarmonyMethod(callbackType, postfix));
    }
}
