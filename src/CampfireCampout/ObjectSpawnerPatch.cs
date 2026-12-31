using Photon.Pun;

using UnityEngine;
using UnityEngine.SceneManagement;

using PEAKLib.Core;
using PEAKLib.Items.UnityEditor;

using System.Collections;
using System.Collections.Generic;
using System.Linq;

using Zorro.Core;
using System;

namespace CampfireCampout;

public partial class Plugin
{
    // static string[] bundlesToLoad = ["mod_campouttent.peakbundle", "campout.peakbundle"];
    static string[] bundlesToLoad = ["mod_campouttent.peakbundle"];

    static bool hasObjectsSpawned = false;
    List<string> registeredItems = new List<string>();

    const string TENT_PREFAB = "0_Items/Diney.CampfireCampout:Campout_Tent";
    const string SLEEPING_BAG_PREFAB = "0_Items/Diney.CampfireCampout:Campout_SleepingBag";

    private void ObjectSpawner_Awake()
    {
        Logger.LogDebug("Loading Object Spawner");
        LoadAndRegisterBundle();

        SceneManager.sceneLoaded += ObjectSpawner_OnSceneLoaded;

        On.MountainProgressHandler.SetSegmentComplete += PatchMountainHandlerSetSegmentComplete;

        Logger.LogDebug("Loaded Object Spawner");
    }

    private void LoadAndRegisterBundle()
    {
        // Load the bundle
        Logger.LogDebug($"Trying to load bundle: [mod_campouttent.peakbundle]");

        UnityEngine.Object? LoadAndRegisterAssetInBundle(PeakBundle peakBundle, string assetName, Action<UnityEngine.Object>? modifyObject = null)
        {
            Logger.LogInfo(assetName);
            var asset = peakBundle.LoadAsset(assetName);

            if (asset is GameObject prefab)
            {
                modifyObject?.Invoke(asset);

                PEAKLib.Core.Extensions.ShaderExtensions.ReplaceShaders(prefab);
                Utils.LocalizationHelper.InitTranslations(prefab);
                NetworkPrefabManager.RegisterNetworkPrefab(peakBundle.Mod, "0_Items/", prefab);

                string guid = $"0_Items/{prefab.name}";
                registeredItems.Add(guid);
                Logger.LogDebug($"Successfully loaded the generic asset: {assetName}    [GUID: {guid}]");

                return prefab;
            }
            else if (asset is UnityItemContent itemContent)
            {
                modifyObject?.Invoke(asset);

                var registeredItem = peakBundle.Mod.Register(itemContent);
                string guid = $"0_Items/{registeredItem.Content.Name}";
                registeredItems.Add(guid);
                Logger.LogDebug($"Successfully loaded the peaklib item: {assetName}    [GUID: {guid}]");

                return itemContent;
            }
            else
            {
                Logger.LogError($"Something went wrong with loading asset: [{assetName}]");
                return null;
            }
        }

        this.LoadBundleWithName("mod_campouttent.peakbundle", peakBundle =>
        {
            var sleepingBag = LoadAndRegisterAssetInBundle(peakBundle, "assets/_mod/prefabs/campout_sleepingbag.prefab", prefab =>
            {
                if (prefab is GameObject sleepingBag)
                {
                    sleepingBag.AddComponent<SleepingBag>();

                    var photonView = sleepingBag.GetComponent<PhotonView>();
                    if (photonView == null)
                    {
                        photonView = sleepingBag.AddComponent<PhotonView>();
                    }
                    photonView.enabled = true;
                }
            });
            LoadAndRegisterAssetInBundle(peakBundle, "assets/_mod/prefabs/campout_tent.prefab", prefab =>
            {
                if (prefab is GameObject tent && sleepingBag is GameObject sleepingBagPrefab)
                {
                    tent.AddComponent<Tent>();

                    var photonView = tent.GetComponent<PhotonView>();
                    if (photonView == null)
                    {
                        photonView = tent.AddComponent<PhotonView>();
                    }
                    photonView.enabled = true;
                    photonView.observableSearch = PhotonView.ObservableSearch.AutoFindActive;
                    photonView.Synchronization = ViewSynchronization.UnreliableOnChange;

                    
                    var sleepingBagSpawnerObj = new GameObject("SleepingBagSpawner", [typeof(PropSpawner)]);
                    sleepingBagSpawnerObj.transform.SetParent(tent.transform);

                    var propSpawner = sleepingBagSpawnerObj.GetComponent<PropSpawner>();
                    propSpawner.transform.localPosition = Vector3.up * 3;
                    propSpawner.transform.eulerAngles = new Vector3(90, 0, 0);
                    propSpawner.props = [sleepingBagPrefab];
                    propSpawner.area = new Vector2(1.25f, 2.5f);
                    propSpawner.nrOfSpawns = 1;
                    propSpawner.minSpawnCount = 1;
                    propSpawner.layerType = HelperFunctions.LayerType.TerrainMap;
                    propSpawner.chanceToUseSpawner = 1;
                    propSpawner.modifiers = [
                        // new PSM_LookAtSpawner(),
                        new PSM_SetUpRotationToNormal()
                    ];
                    propSpawner.postConstraints = [
                        new PSCP_Custom()
                    ];
                    propSpawner.postSpawnBehaviors = [
                        new PSB_ReplaceWithNetworkPrefab{
                            networkPrefabId = SLEEPING_BAG_PREFAB
                        }
                    ];
                }
            });
        });
    }

    private void ObjectSpawner_OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        hasObjectsSpawned = false;
        if (scene.name == "Airport")
        {
            this.StartCoroutine(SpawnObjectsInAirport());
        }
        else if (GameUtils.instance != null && !GameUtils.instance.m_inAirport)
        {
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
            Vector3 position = new Vector3(-16.8101f, 0.5884f, 69.46f);
            Vector3 scale = new Vector3(0.3f, 0.3f, 0.3f);
            try
            {
                foreach (var prefabName in registeredItems)
                {
                    var obj = NetworkPrefabManager.SpawnNetworkPrefab(prefabName, position, Quaternion.Euler(0f, prefabName == TENT_PREFAB ? 258f : 271f, 0f));
                    obj.transform.localScale = scale; // TODO This does not sync with clients
                    Logger.LogDebug($"Spawned [{prefabName}] in airport!");
                }
                break;
            }
            catch (System.Exception ex)
            {
                hasObjectsSpawned = false;
                Logger.LogError("Airport spawn failed: " + ex);
                break;
            }
        }
    }

    private IEnumerator SpawnObjectsOnIsland()
    {
        for (int i = 0; i < 30; i++)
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

            var foundPrefab = NetworkPrefabManager.TryGetNetworkPrefab("0_Items/Diney.CampfireCampout:Campout_Tent", out var tentPrefab);
            if (!foundPrefab || tentPrefab == null)
            {
                Logger.LogError("Could not find tent prefab!");
                yield break;
            }

            Logger.LogDebug("Trying to find campfires");
            var campfireSegment = MapHandler.GetCampfireRoot((int)MapHandler.CurrentSegmentNumber);
            var campfire = campfireSegment?.transform.FindChildRecursive("Campfire")?.gameObject;

            if (campfire != null)
            {
                var campfireCollider = campfire.GetComponentInChildren<Collider>();
                var campfireObjects = campfireSegment?.transform.FindChildrenRecursiveWithSelector(c =>
                {
                    return c.gameObject.activeInHierarchy &&
                            c.transform.parent?.gameObject != campfireSegment.gameObject &&    // Weird edge case for (at least) alpine
                            c.gameObject.GetComponent<Collider>() != null &&
                            c.gameObject.layer == LayerMask.NameToLayer("Map");
                }).ConvertAll<GameObject>(c => c.transform.parent.gameObject).Distinct<GameObject>();

                Logger.LogDebug("Found Campfire! Creating tent spawner.");

                var tentSpawner = new GameObject("TentSpawner", [typeof(PropSpawner)]);
                tentSpawner.transform.position = campfire.transform.position;
                tentSpawner.transform.rotation = campfire.transform.rotation;
                tentSpawner.transform.SetParent(campfire.transform.parent, true);

                var propSpawner = tentSpawner.GetComponent<PropSpawner>();
                propSpawner.area = new Vector2(25, 25);
                propSpawner.nrOfSpawns = 1;
                propSpawner.minSpawnCount = 1;
                propSpawner.props = [tentPrefab];
                propSpawner.layerType = HelperFunctions.LayerType.TerrainMap;
                propSpawner.chanceToUseSpawner = 1;
                propSpawner.constraints = [
                    new PSC_CircleMask{
                        circleSize = 4.5f,
                        inverted = true,
                    },
                    ..campfireSegment?.transform.FindChildrenRecursiveWithSelector(c => ((string[])[
                        "CampfireFoodSpawner",
                        "GuidebookScrollSpawner",
                    ]).Contains(c.name) ||
                    (c.name.StartsWith("Backpack") && c.name.EndsWith("_Spawner")) ||
                    c.name.EndsWith("RespawnPoint")).ConvertAll<PSC_CircleMask>(c => new PSC_CircleMask{
                        offset = tentSpawner.transform.worldToLocalMatrix * c.position,
                        circleSize = 4f,
                        inverted = true
                    }) ?? [],
                    new PSC_Normal{ maxAngle = 20f},
                    new PSC_NearObject{
                        objects = campfireObjects.ToArray(),
                        radius = 3.5f,
                        inverted = true
                    },
                ];
                propSpawner.modifiers = [
                    new PSM_SetUpRotationToNormal(),
                ];
                
                propSpawner.postConstraints = [
                    new PSCP_Custom()
                ];

                Logger.LogDebug("Tent spawner created. Attempting to spawn tent");
                propSpawner.ExecuteImmediately();

                var spawnedProps = NetworkHelper.ReplaceWithNetworkPrefab(propSpawner.SpawnedProps, TENT_PREFAB);
                new PSB_ChildSpawners().RunBehavior(spawnedProps);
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
