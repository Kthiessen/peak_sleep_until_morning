using BepInEx;
using BepInEx.Logging;
using PEAKLib.Core;
using PEAKLib.Items;
using UnityEngine.SceneManagement;
using Photon.Pun;
using UnityEngine;
using PEAKLib.Items.UnityEditor;
using System.Collections;
using System.Collections.Generic;
using ExitGames.Client.Photon.StructWrapping;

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
        Logger.LogInfo("Loading Campfire Patch");
        InitCampfirePatch();
        Logger.LogInfo("Loaded Campfire Patch");

        Logger.LogInfo("Loading Tent Spawner");
        InitTentSpawner();
        Logger.LogInfo("Loading Tent Spawner");

        // Log our awake here so we can see it in LogOutput.log file
        Logger.LogInfo($"Plugin {Name} is loaded4!");
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    #region CampfirePatch
    private void InitCampfirePatch()
    {
        On.Campfire.GetInteractionText += PatchCampfireGetIteractionText;
        On.Campfire.IsInteractible += PatchCampfireIsInteractible;
        On.Campfire.IsConstantlyInteractable += PatchCampfireIsConstantlyInteractable;
        On.Campfire.GetInteractTime += PatchCampfireInteractTime;
        On.Campfire.Interact_CastFinished += PatchCampfireInteract_CastFinished;
    }

    private string PatchCampfireGetIteractionText(On.Campfire.orig_GetInteractionText orig, Campfire self)
    {
        if (self.Lit && Character.localCharacter.data.currentItem == null)
        {
            return "sleep";
        }
        return orig(self);
    }

    private bool PatchCampfireIsInteractible(On.Campfire.orig_IsInteractible orig, Campfire self, Character interactor)
    {
        if (self.state == Campfire.FireState.Lit && interactor.data.currentItem == null)
        {
            return true;
        }
        return orig(self, interactor);
    }

    private bool PatchCampfireIsConstantlyInteractable(On.Campfire.orig_IsConstantlyInteractable orig, Campfire self, Character interactor)
    {
        if (self.state == Campfire.FireState.Lit && interactor.data.currentItem == null)
        {
            return true;
        }
        return orig(self, interactor);
    }

    private float PatchCampfireInteractTime(On.Campfire.orig_GetInteractTime orig, Campfire self, Character interactor)
    {
        if (interactor.data.currentItem == null)
        {
            return 3f;
        }
        return orig(self, interactor);
    }

    private void PatchCampfireInteract_CastFinished(On.Campfire.orig_Interact_CastFinished orig, Campfire self, Character interactor)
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
    #endregion

    #region TentSpawner

    static bool tentSpawned = false;
    static List<string> registeredItems = new List<string>();

    private void InitTentSpawner()
    {
        // Load the bundle
        this.LoadBundleWithName("mod_campouttent.peakbundle", peakBundle =>
        {
            var assets = peakBundle.GetAllAssetNames();
            foreach (var assetName in assets)
            {
                Logger.LogInfo(assetName);
                var asset = peakBundle.LoadAsset(assetName);

                GameObject prefab = null!;

                if (asset is GameObject)
                {
                    prefab = (GameObject)(object)asset;
                }
                else if (asset is UnityItemContent)
                {
                    prefab = ((UnityItemContent)(object)asset).ItemPrefab;
                }

                if (prefab != null)
                {
                    PEAKLib.Core.Extensions.ShaderExtensions.ReplaceShaders(prefab);
                    Utils.LocalizationHelper.InitTranslations(prefab);
                    NetworkPrefabManager.RegisterNetworkPrefab(peakBundle.Mod, prefab);
                    registeredItems.Add(prefab.name);
                    Logger.LogInfo($"Successfully loaded the asset: {assetName}    [GUID: {prefab.name}]");
                }
                else
                {
                    Logger.LogError($"Something went wrong with loading asset: [{assetName}]");
                }
            }
        });

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        tentSpawned = false;
        Logger.LogInfo($"Scene Loaded {scene.name}");
        if (scene.name == "Airport")
        {
            this.StartCoroutine(SpawnTentInAirport());
        }
        if (scene.name == "Wilisland")
        {

        }
    }

    private IEnumerator SpawnTentInAirport()
    {
        for (int i = 0; i < 30; i++)
        {
            Logger.LogInfo("Waiting");
            yield return new WaitForSeconds(1f);
            if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient)
            {
                Logger.LogInfo("Not master instance");
                continue;
            }
            Logger.LogInfo("Looking for Chess");
            GameObject chess = GameObject.Find("Chess");
            if (!((Object)(object)chess == (Object)null))
            {
                if (tentSpawned)
                {
                    break;
                }
                tentSpawned = true;
                Vector3 position = new Vector3(-8f, 0.57f, 67.4f);
                try
                {
                    foreach (var prefabName in registeredItems)
                    {
                        PhotonNetwork.InstantiateRoomObject(prefabName, position, Quaternion.Euler(0f, 90f, 0f));
                        Logger.LogInfo($"Spawned [{prefabName}] in airport!");
                    }
                    break;
                }
                catch (System.Exception ex)
                {
                    tentSpawned = false;
                    Logger.LogInfo("Airport spawn failed: " + ex);
                    break;
                }
            }
        }
    }
    #endregion

}
