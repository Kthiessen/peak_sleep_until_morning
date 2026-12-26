using System.Reflection;

namespace CampfireCampout.Utils;

internal class ReflectionHelper
{
    public static void CallAllWithSuffix<T>(T instance, string suffix, object[]? parameters = null)
    {
        if (instance == null || suffix == "")
        {
            return;
        }
        var methods = instance.GetType().GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        foreach (var method in methods)
        {
            if (method.Name.EndsWith($"_{suffix}"))
            {
                method.Invoke(instance, parameters ?? []);
            }
        }
    }
}