using System.Collections;
using UnityEngine;

namespace MoreAscents;

public class OccultStatueGimmick : AscentGimmick {
    public override string GetTitle() {
        return "Ascent 13";
    }

    public override string GetDescription() {
        return "No more Revive Statues.";
    }

    public override void RespawnChestExisted(Spawner chest) {
        if (Plugin.ascent13Disabler.Value)
            return;

        // create a coroutine to remove the statues later on.
        // We need to do this as, apparently, bingbong doesnt spawn if the first statue is removed immediately??
        Plugin.Instance.StartCoroutine(DespawnStatueDelayed(chest));
    }

    private IEnumerator DespawnStatueDelayed(Spawner chest) {
        yield return new WaitForSeconds(45); // should be more than enough time for bingbong to spawn while also not revealing the statues to the player
        chest.gameObject?.SetActive(false); // ? because statue might have despawned when exiting out and starting a new run while those 45s are running
    }
}