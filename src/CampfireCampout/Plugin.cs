using BepInEx;
using BepInEx.Logging;
using Photon.Pun;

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
public partial class Plugin : BaseUnityPlugin
{
    internal static ManualLogSource Log { get; private set; } = null!;

    private void Awake()
    {
        // BepInEx gives us a logger which we can use to log information.
        // See https://lethal.wiki/dev/fundamentals/logging
        Log = Logger;

        // BepInEx also gives us a config file for easy configuration.
        // See https://lethal.wiki/dev/intermediate/custom-configs

        // We can apply our hooks here.
        // See https://lethal.wiki/dev/fundamentals/patching-code
        On.Campfire.GetInteractionText += PatchCampfireGetIteractionText;
        On.Campfire.IsInteractible += PatchCampfireIsInteractible;
        On.Campfire.IsConstantlyInteractable += PatchCampfireIsConstantlyInteractable;
        On.Campfire.GetInteractTime += PatchCampfireInteractTime;
        On.Campfire.Interact_CastFinished += PatchCampfireInteract_CastFinished;

        // Log our awake here so we can see it in LogOutput.log file
        Log.LogInfo($"Plugin {Name} is loaded!");
    }

    private static string PatchCampfireGetIteractionText(On.Campfire.orig_GetInteractionText orig, Campfire self)
    {
        if (self.Lit && Character.localCharacter.data.currentItem == null)
        {
            return "sleep";
        }
        return orig(self);
    }

    private static bool PatchCampfireIsInteractible(On.Campfire.orig_IsInteractible orig, Campfire self, Character interactor)
    {
        if (self.state == Campfire.FireState.Lit && interactor.data.currentItem == null)
        {
            return true;
        }
        return orig(self, interactor);
    }

    private static bool PatchCampfireIsConstantlyInteractable(On.Campfire.orig_IsConstantlyInteractable orig, Campfire self, Character interactor)
    {
        if (self.state == Campfire.FireState.Lit && interactor.data.currentItem == null)
        {
            return true;
        }
        return orig(self, interactor);
    }

    private static float PatchCampfireInteractTime(On.Campfire.orig_GetInteractTime orig, Campfire self, Character interactor)
    {
        if (interactor.data.currentItem == null)
        {
            return 3f;
        }
        return orig(self, interactor);
    }

    private static void PatchCampfireInteract_CastFinished(On.Campfire.orig_Interact_CastFinished orig, Campfire self, Character interactor)
    {
        if (self.Lit && interactor.data.currentItem == null)
        {
            var dayNightManager = DayNightManager.instance;
            if (dayNightManager.isDay == 1)
            {
                dayNightManager.setTimeOfDay(24 + dayNightManager.dayEnd);
            }
            else
            {
                dayNightManager.setTimeOfDay(24 + dayNightManager.dayStart);
            }
            if (PhotonNetwork.IsMasterClient && (bool)GameUtils.instance && !GameUtils.instance.m_inAirport)
            {
                dayNightManager.syncTimer = 6f;
            }

        }
        else
        {
            orig(self, interactor);
        }
    }
}
