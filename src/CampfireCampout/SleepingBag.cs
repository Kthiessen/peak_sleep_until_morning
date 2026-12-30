using UnityEngine;
using Photon.Pun;
using Zorro.Core;
using System.Collections;
using System.Collections.Generic;

namespace CampfireCampout;

class SleepingBag : MonoBehaviour, IInteractible, IInteractibleConstant
{
    private Renderer mainRenderer = null!;

    public bool holdOnFinish => false;

    private bool isSleeping = false;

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
        return !isSleeping;
    }

    public bool IsConstantlyInteractable(Character interactor)
    {
        return !isSleeping;
    }

    public float GetInteractTime(Character interactor)
    {
        return 2f;
    }

    public void Interact_CastFinished(Character interactor)
    {
        StartCoroutine(SleepRoutine());
    }

    public void CancelCast(Character interactor)
    {
    }

    public void ReleaseInteract(Character interactor)
    {
    }

    private void AdvanceTimeToNextSegment()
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

    private IEnumerator SleepRoutine()
    {
        isSleeping = true;
        StartCoroutine(WakeUp());

        IEnumerable<Character> characterList;
        if (GameUtils.instance.m_inAirport)
        {
            characterList = [Character.localCharacter];
        } else
        {
            characterList = PlayerHandler.GetAllPlayerCharacters();
        }

        foreach (var character in characterList)
        {
            if (!character.data.dead && !character.data.fullyPassedOut)
            {
                character.Fall(5f);
            }
        }
        yield return new WaitForSeconds(1f);
        Transitions.instance.PlayTransition(TransitionType.PassOut, () => {
            AdvanceTimeToNextSegment();
            foreach (var character in characterList)
            {
                character.GetComponentInChildren<EyeBlinkController>()?.eyeOpenValue = 0.05f;
            }
        }, 0.5f, 0.5f);
    }

    private IEnumerator WakeUp()
    {
        yield return new WaitForSeconds(7f);
        isSleeping = false;
    }
}