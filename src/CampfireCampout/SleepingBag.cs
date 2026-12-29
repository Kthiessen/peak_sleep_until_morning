using UnityEngine;
using Photon.Pun;
using Zorro.Core;

namespace CampfireCampout;

class SleepingBag : MonoBehaviour, IInteractible, IInteractibleConstant
{
    private Renderer mainRenderer = null!;

    public bool holdOnFinish => false;

    private void Awake()
    {
        mainRenderer = transform.FindChildRecursive("G_SleepingBag").GetComponent<Renderer>();
    }

    public Vector3 Center()
    {
        return mainRenderer.bounds.center;
    }

    public string GetInteractionText()
    {
        var dayNightManager = DayNightManager.instance;
        string restUntil = dayNightManager.isDay == 1 ? "Night" : "Morning";
        return $"Rest until {restUntil}";
    }

    public string GetName()
    {
        return "Sleeping Bag";
    }

    public Transform GetTransform()
    {
        return base.transform;
    }

    public void HoverEnter()
    {
    }

    public void HoverExit()
    {
    }

    public void Interact(Character interactor)
    {
    }

    public bool IsInteractible(Character interactor)
    {
        return true;
    }

    public bool IsConstantlyInteractable(Character interactor)
    {
        return true;
    }

    public float GetInteractTime(Character interactor)
    {
        return 2f;
    }

    public void Interact_CastFinished(Character interactor)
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

    public void CancelCast(Character interactor)
    {
    }

    public void ReleaseInteract(Character interactor)
    {
    }
}