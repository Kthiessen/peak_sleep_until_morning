using BepInEx;
using BepInEx.Logging;
using PEAKLib.Core;
using PEAKLib.Items;
using UnityEngine;

namespace CampfireCampout;

// Here are some basic resources on code style and naming conventions to help
// you in your first CSharp plugin!
// https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions
// https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/identifier-names
// https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/names-of-namespaces

// The BepInAutoPlugin attribute comes from the Hamunii.BepInEx.AutoPlugin
// NuGet package, and it will generate the BepInPlugin attribute for you!
// For more info, see https://github.com/Hamunii/BepInEx.AutoPlugin

/// <summary>
/// The BepInEx plugin class of CampfireCampout.
/// </summary>
[BepInAutoPlugin]
[BepInDependency(CorePlugin.Id)]
[BepInDependency(ItemsPlugin.Id)]
public partial class Plugin : BaseUnityPlugin
{
    internal new static ManualLogSource Logger = null!;

    public static float WakeTime = 4f;
    public static float SleepRadius = 10f;

    private void Awake()
    {
        // BepInEx gives us a logger which we can use to log information.
        // See https://lethal.wiki/dev/fundamentals/logging
        Logger = base.Logger;

        // BepInEx also gives us a config file for easy configuration.
        // See https://lethal.wiki/dev/intermediate/custom-configs
        var configWakeTime = base.Config.Bind<float>("General", "wakeTime", 4f, "What time should the scouts sleep until (24h)?");
        WakeTime = Mathf.Clamp(configWakeTime.Value, 0, 24);

        var configSleepRadius = base.Config.Bind<float>("General", "sleepRadius", 10f, "How close to the tent do all scouts need to be in order to sleep?");
        SleepRadius = Mathf.Max(configSleepRadius.Value, 0);

        // We can apply our hooks here.
        // See https://lethal.wiki/dev/fundamentals/patching-code
        Utils.ReflectionHelper.CallAllWithSuffix(this, "Awake");

        // Log our awake here so we can see it in LogOutput.log file
        Logger.LogInfo($"Plugin {Name} is loaded!");
    }

    private void OnDestroy()
    {
        Utils.ReflectionHelper.CallAllWithSuffix(this, "OnDestroy");
    }

    private void Update()
    {
        Utils.ReflectionHelper.CallAllWithSuffix(this, "Update");

        if (Input.GetKeyDown(KeyCode.K))
        {
            GameObject.Find("TentSpawner")?.GetComponent<PropSpawner>()?.ExecuteImmediately();
        }
    }
}
