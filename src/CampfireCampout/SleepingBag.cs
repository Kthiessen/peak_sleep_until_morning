using UnityEngine;
using Photon.Pun;
using Zorro.Core;
using System.Collections;
using System.Collections.Generic;

namespace CampfireCampout;

class SleepingBag : MonoBehaviour, IInteractible, IInteractibleConstant
{
    private Renderer mainRenderer = null!;

    private PhotonView? photonView = null;

    static public float sleepUntil = 4f;
    static public float radius = 10f;

    public bool holdOnFinish => false;

    private bool isSleeping = false;

    private List<Character> _charactersInRadius = new List<Character>();

    private void Update()
    {
        StupidTextUpdate();
    }

    private void StupidTextUpdate()
    {
        if (GUIManager.instance.currentInteractable == this)
        {
            GUIManager.instance.RefreshInteractablePrompt();
        }
    }

    private void Awake()
    {
        photonView = GetComponent<PhotonView>();
        mainRenderer = transform.FindChildRecursive("G_SleepingBag").GetComponent<Renderer>();
    }

    public Vector3 Center()
    {
        return mainRenderer.bounds.center;
    }

    public string GetInteractionText()
    {
        if (GameUtils.instance.m_inAirport)
        {
            return "Doze off";
        }

        if (!EveryoneInRange(out var printout, radius))
        {
            return printout;
        }

        var dayNightManager = DayNightManager.instance;
        if (dayNightManager.timeOfDay > dayNightManager.dayEnd || dayNightManager.timeOfDay < sleepUntil)
        {
            return "Sleep until morning";
        }
        return "Sleep until next morning";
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
        if (EveryoneInRange(radius))
        {
            if (GameUtils.instance.m_inAirport)
            {
                StartCoroutine(SleepRoutine());
            }
            else
            {
                photonView?.RPC("RPC_SleepRoutine", RpcTarget.All);
            }
        }
    }

    public void CancelCast(Character interactor)
    {
    }

    public void ReleaseInteract(Character interactor)
    {
    }

    private void AdvanceTimeToNextSegment()
    {
        if (PhotonNetwork.IsMasterClient)
        {
            var dayNightManager = DayNightManager.instance;
            sleepUntil = Mathf.Clamp(sleepUntil, 0, 24f);

            if (dayNightManager.timeOfDay < sleepUntil)
            {
                dayNightManager.setTimeOfDay(sleepUntil);
            }
            else
            {
                dayNightManager.setTimeOfDay(24f + sleepUntil);
            }
            dayNightManager.GetComponent<PhotonView>().RPC("RPCA_SyncTime", RpcTarget.All, dayNightManager.dayCount, dayNightManager.timeOfDay);
        }
    }

    [PunRPC]
    private void RPC_SleepRoutine()
    {
        StartCoroutine(SleepRoutine());
    }

    private IEnumerator SleepRoutine()
    {
        isSleeping = true;
        StartCoroutine(WakeUp());

        var character = Character.localCharacter;

        if (!character.data.dead && !character.data.fullyPassedOut)
        {
            character.Fall(5f);
        }

        yield return new WaitForSeconds(1f);
        Transitions.instance.PlayTransition(TransitionType.PassOut, () => {
            AdvanceTimeToNextSegment();
            character.GetComponentInChildren<EyeBlinkController>()?.eyeOpenValue = 0.05f;
        }, 0.5f, 0.5f);
    }

    private IEnumerator WakeUp()
    {
        yield return new WaitForSeconds(7f);
        isSleeping = false;
    }

    public List<Character> PlayerCharactersInRadius(float radius)
    {
        _charactersInRadius.Clear();
        Vector3 position = base.transform.position;
        foreach (Character allPlayerCharacter in PlayerHandler.GetAllPlayerCharacters())
        {
            if (!allPlayerCharacter.data.dead && !(Vector3.Distance(position, allPlayerCharacter.Center) > radius))
            {
                _charactersInRadius.Add(allPlayerCharacter);
            }
        }
        return _charactersInRadius;
    }

    public bool EveryoneInRange(float range)
    {
        if (GameUtils.instance.m_inAirport)
        {
            return true;
        }

        List<Character> list = PlayerCharactersInRadius(range);
        foreach (Character allPlayerCharacter in PlayerHandler.GetAllPlayerCharacters())
        {
            if (!allPlayerCharacter.data.dead && !list.Contains(allPlayerCharacter))
            {
                return false;
            }
        }
        return true;
    }

    public bool EveryoneInRange(out string printout, float range)
    {
        printout = "";

        if (GameUtils.instance.m_inAirport)
        {
            return true;
        }

        bool flag = true;
        List<Character> list = PlayerCharactersInRadius(range);
        Vector3 position = base.transform.position;
        foreach (Character allPlayerCharacter in PlayerHandler.GetAllPlayerCharacters())
        {
            if (!allPlayerCharacter.data.dead && !list.Contains(allPlayerCharacter))
            {
                float num = Vector3.Distance(position, allPlayerCharacter.Center);
                flag = false;
                printout += $"\n{allPlayerCharacter.photonView.Owner.NickName} {Mathf.RoundToInt(num * CharacterStats.unitsToMeters)}m";
            }
        }
        if (!flag)
        {
            printout = "can't sleep with friends missing!" + "\n" + printout;
        }
        return flag;
    }

}