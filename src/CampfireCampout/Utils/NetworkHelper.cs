using System.Collections.Generic;
using PEAKLib.Core;
using UnityEngine;

namespace CampfireCampout;

public class NetworkHelper
{
    public static IEnumerable<GameObject> ReplaceWithNetworkPrefab(IEnumerable<GameObject> gameObjects, string networkPrefabId)
    {
        bool prefabFound = NetworkPrefabManager.HasNetworkPrefab(networkPrefabId);
        if (prefabFound)
        {
            var retVal = new List<GameObject>();
            foreach (var spawnedObj in gameObjects)
            {
                var newObj = NetworkPrefabManager.SpawnNetworkPrefab(networkPrefabId, spawnedObj.transform.position, spawnedObj.transform.rotation);
                // newObj.transform.parent = spawnedObj.transform.parent;  // TODO This does not sync with clients
                retVal.Add(newObj);

                Object.DestroyImmediate(spawnedObj);
            }

            return retVal.ToArray();
        }
        return gameObjects;
    }
}