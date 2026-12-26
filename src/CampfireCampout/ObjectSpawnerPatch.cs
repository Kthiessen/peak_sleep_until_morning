using Photon.Pun;

using UnityEngine;
using UnityEngine.SceneManagement;

using PEAKLib.Core;
using PEAKLib.Items.UnityEditor;

using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace CampfireCampout;

public partial class Plugin
{
    // static string[] bundlesToLoad = ["mod_campouttent.peakbundle", "campout.peakbundle"];
    static string[] bundlesToLoad = ["mod_campouttent.peakbundle"];
    Dictionary<string, bool> bundlesLoaded = new Dictionary<string, bool>();

    static bool hasObjectsSpawned = false;
    List<string> registeredItems = new List<string>();
    List<GameObject> spawnedObjects = new List<GameObject>();

    int spawnIteration = 0;

    private void ObjectSpawner_Awake()
    {
        Logger.LogDebug("Loading Object Spawner");
        foreach (var bundleName in bundlesToLoad)
        {
            bundlesLoaded.Add(bundleName, false);
        }
        LoadAndRegisterAllBundles();

        SceneManager.sceneLoaded += ObjectSpawner_OnSceneLoaded;

        Logger.LogDebug("Loaded Object Spawner");
    }

    private void LoadAndRegisterAllBundles()
    {
        foreach (var bundleName in bundlesToLoad)
        {
            LoadAndRegisterBundle(bundleName);
        }
    }

    private void LoadAndRegisterBundle(string bundleName)
    {
        bundlesLoaded[bundleName] = false;

        // Load the bundle
        Logger.LogDebug($"Trying to load bundle: [{bundleName}]");
        this.LoadBundleWithName(bundleName, peakBundle =>
        {
            var assets = peakBundle.GetAllAssetNames();
            foreach (var assetName in assets)
            {
                Logger.LogInfo(assetName);
                var asset = peakBundle.LoadAsset(assetName);

                if (asset is GameObject)
                {
                    var prefab = (GameObject)(object)asset;
                    prefab.name = $"{spawnIteration}_{prefab.name}"; // So that we can re-register a new batch of the same asset bundle at runtime

                    PEAKLib.Core.Extensions.ShaderExtensions.ReplaceShaders(prefab);
                    Utils.LocalizationHelper.InitTranslations(prefab);
                    NetworkPrefabManager.RegisterNetworkPrefab(peakBundle.Mod, "0_Items/", prefab);

                    string guid = $"0_Items/{prefab.name}";
                    registeredItems.Add(guid);
                    Logger.LogDebug($"Successfully loaded the generic asset: {assetName}    [GUID: {guid}]");
                }
                else if (asset is UnityItemContent)
                {
                    var itemContent = (UnityItemContent)(object)asset;
                    itemContent.ItemPrefab.name = $"{spawnIteration}_{itemContent.ItemPrefab.name}"; // So that we can re-register a new batch of the same asset bundle at runtime

                    var registeredItem = peakBundle.Mod.Register(itemContent);
                    string guid = $"0_Items/{registeredItem.Content.Name}";
                    registeredItems.Add(guid);
                    Logger.LogDebug($"Successfully loaded the peaklib item: {assetName}    [GUID: {guid}]");
                }
                else
                {
                    Logger.LogError($"Something went wrong with loading asset: [{assetName}]");
                }
            }


            bundlesLoaded[bundleName] = true;
        });
    }

    private void ObjectSpawner_OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        hasObjectsSpawned = false;
        Logger.LogInfo($"Scene Loaded {scene.name}");
        if (scene.name == "Airport")
        {
            this.StartCoroutine(SpawnObjectsInAirport());
        }
        if (scene.name == "Wilisland")
        {

        }
    }

    private void ObjectSpawner_OnDestroy()
    {
        SceneManager.sceneLoaded -= ObjectSpawner_OnSceneLoaded;
    }

    private IEnumerator SpawnObjectsInAirport()
    {
        for (int i = 0; i < 30; i++)
        {
            yield return new WaitForSeconds(1f);
            if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient)
            {
                Logger.LogDebug("Not master instance");
                continue;
            }
            if (hasObjectsSpawned)
            {
                break;
            }
            hasObjectsSpawned = true;
            Vector3 position = new Vector3(-8f, 0.57f, 67.4f);
            try
            {
                foreach (var prefabName in registeredItems)
                {
                    var obj = NetworkPrefabManager.SpawnNetworkPrefab(prefabName, position, Quaternion.Euler(0f, 90f, 0f));
                    spawnedObjects.Add(obj);
                    Logger.LogInfo($"Spawned [{prefabName}] in airport!");
                }
                break;
            }
            catch (System.Exception ex)
            {
                hasObjectsSpawned = false;
                Logger.LogInfo("Airport spawn failed: " + ex);
                break;
            }
        }
    }

}