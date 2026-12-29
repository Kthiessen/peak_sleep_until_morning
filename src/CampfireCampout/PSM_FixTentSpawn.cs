using UnityEngine;

namespace CampfireCampout;

public class PSM_FixTentAngle : PropSpawnerMod
{
    public override void ModifyObject(GameObject spawned, PropSpawner.SpawnData spawnData)
    {
        Vector3 upAxis = spawned.transform.up;

        Plugin.Logger.LogDebug(spawned.transform.up.ToString());

        Plane tentPlane = new Plane(upAxis, spawned.transform.position);
        Ray propSpawnerRay = new Ray(spawnData.spawnerTransform.position, Vector3.down);

        bool didHit = tentPlane.Raycast(propSpawnerRay, out float hitDistance);

        if (didHit)
        {
            // Look at spawn
            Vector3 targetPoint = spawnData.spawnerTransform.position + Vector3.down * hitDistance;
            spawned.transform.rotation = Quaternion.LookRotation(targetPoint - spawned.transform.position);
        }
    }
}
