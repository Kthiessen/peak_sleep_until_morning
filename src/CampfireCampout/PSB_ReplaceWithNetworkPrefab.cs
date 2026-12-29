using System.Collections.Generic;
using System.Linq;
using PEAKLib.Core;
using UnityEngine;

namespace CampfireCampout;

class PSB_ReplaceWithNetworkPrefab : PostSpawnBehavior
{
    public string networkPrefabId = "";

    public override void RunBehavior(IEnumerable<GameObject> spawned)
    {
        NetworkHelper.ReplaceWithNetworkPrefab(spawned, networkPrefabId);
    }
}