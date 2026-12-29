using BepInEx;
using BepInEx.Logging;
using PEAKLib.Core;
using PEAKLib.Items;
using UnityEngine;
using UnityEngine.SceneManagement;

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

    private void Awake()
    {
        Logger = base.Logger;

        // BepInEx gives us a logger which we can use to log information.
        // See https://lethal.wiki/dev/fundamentals/logging

        // BepInEx also gives us a config file for easy configuration.
        // See https://lethal.wiki/dev/intermediate/custom-configs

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
