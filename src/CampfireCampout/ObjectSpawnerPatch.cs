using Photon.Pun;

using UnityEngine;
using UnityEngine.SceneManagement;

using PEAKLib.Core;
using PEAKLib.Items.UnityEditor;

using System.Collections;
using System.Collections.Generic;
using System.Linq;

using Peak;
using Zorro.Core;

namespace CampfireCampout;

public partial class Plugin
{
    // static string[] bundlesToLoad = ["mod_campouttent.peakbundle", "campout.peakbundle"];
    static string[] bundlesToLoad = ["mod_campouttent.peakbundle"];
    Dictionary<string, bool> bundlesLoaded = new Dictionary<string, bool>();

    static bool hasObjectsSpawned = false;
    List<string> registeredItems = new List<string>();
    List<GameObject> spawnedObjects = new List<GameObject>();

    private void ObjectSpawner_Awake()
    {
        Logger.LogDebug("Loading Object Spawner");
        foreach (var bundleName in bundlesToLoad)
        {
            bundlesLoaded.Add(bundleName, false);
        }
        LoadAndRegisterAllBundles();

        SceneManager.sceneLoaded += ObjectSpawner_OnSceneLoaded;

        On.MountainProgressHandler.SetSegmentComplete += PatchMountainHandlerSetSegmentComplete;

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
        else if (GameUtils.instance != null && !GameUtils.instance.m_inAirport)
        {
            Logger.LogInfo("Starting coroutine to spawn island objects");
            this.StartCoroutine(SpawnObjectsOnIsland());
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

    private IEnumerator SpawnObjectsOnIsland()
    {
        for (int i =0; i < 30; i++)
        {
            yield return new WaitForSeconds(1f);
            Logger.LogInfo("Trying to spawn island objects");
            if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient)
            {
                Logger.LogDebug("Not master instance");
                continue;
            }
            if (hasObjectsSpawned)
            {
                break;
            }

            var foundPrefab = NetworkPrefabManager.TryGetNetworkPrefab("0_Items/Diney.CampfireCampout:Mod_CampoutTent", out var prefab);
            if (!foundPrefab || prefab == null)
            {
                Logger.LogError("Could not find tent prefab!");
                yield break;
            }

            Logger.LogInfo("Trying to find campfires");
            var campfireSegment = MapHandler.GetCampfireRoot((int)MapHandler.CurrentSegmentNumber);
            var campfire = campfireSegment?.transform.FindChildRecursive("Campfire")?.gameObject;

            if (campfire != null)
            {
                var campfireObjects = campfireSegment?.transform.FindChildrenRecursiveWithSelector(c =>
                {
                    return  c.gameObject.activeInHierarchy &&
                            c.gameObject.GetComponent<Collider>() != null &&
                            c.gameObject.layer == LayerMask.NameToLayer("Map");
                }).ConvertAll<GameObject>(c => c.transform.parent.gameObject).Distinct();
                campfireObjects.Append(campfire);

                Logger.LogInfo("Found Campfire! Creating tent spawner.");
                Logger.LogInfo($"Campfire parent {campfire.transform.parent.name}");

                var tentSpawner = new GameObject("TentSpawner", typeof(PropSpawner));
                tentSpawner.transform.position = campfire.transform.position;
                tentSpawner.transform.rotation = campfire.transform.rotation;
                tentSpawner.transform.SetParent(campfire.transform.parent, true);

                var propSpawner = tentSpawner.GetComponent<PropSpawner>();
                propSpawner.area = new Vector2(25, 25);
                propSpawner.nrOfSpawns = 1;
                propSpawner.minSpawnCount = 1;
                propSpawner.props = [prefab];
                propSpawner.layerType = HelperFunctions.LayerType.Terrain;
                propSpawner.chanceToUseSpawner = 1;
                propSpawner.modifiers = [
                    new PSM_SetUpRotationToNormal()
                ];
                propSpawner.constraints = [
                    new PSC_Normal{ maxAngle = 15f},
                    new PSC_NearObject{
                        objects = campfireObjects?.ToArray(),
                        radius = 4f,
                        inverted = true
                    },
                ];

                Logger.LogInfo("Tent spawner created. Attempting to spawn tent");
                propSpawner.Execute();
            }
            hasObjectsSpawned = true;
        }
    }

    private void PatchMountainHandlerSetSegmentComplete(On.MountainProgressHandler.orig_SetSegmentComplete orig, MountainProgressHandler self, int segment)
    {
        orig(self, segment);
        hasObjectsSpawned = false;
        StartCoroutine(SpawnObjectsOnIsland());
    }
}