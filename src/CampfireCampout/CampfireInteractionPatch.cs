using Photon.Pun;

namespace CampfireCampout;

public partial class Plugin
{
    private void CampfireInteraction_Awake()
    {
        Logger.LogDebug("Loading Campfire Patch");
        InitCampfirePatch();
        Logger.LogDebug("Loaded Campfire Patch");
    }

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
}

