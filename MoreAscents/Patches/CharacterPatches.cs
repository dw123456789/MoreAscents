using BepInEx.Logging;
using HarmonyLib;
using Peak.Afflictions;
using UnityEngine.TextCore.Text;

namespace MoreAscents.Patches;

public class CharacterPatches {
    [HarmonyPatch(typeof(CharacterMovement), "CheckFallDamage")]
    public static class CheckFallDamage {
        public static bool InFallDamage = false;

        [HarmonyPrefix]
        public static void Prefix(CharacterMovement __instance) {
            InFallDamage = true;
        }

        [HarmonyPostfix]
        public static void Postfix(CharacterMovement __instance) {
            InFallDamage = false;
        }
    }

    [HarmonyPatch(typeof(CharacterGrabbing), "Reach")]
    public static class Reach {
        public static Character character;

        [HarmonyPrefix]
        public static void Prefix(CharacterGrabbing __instance) {
            character = __instance.GetComponent<Character>();

        }

        [HarmonyPostfix]
        public static void Postfix() {
            character = null;
        }
    }

    [HarmonyPatch(typeof(Character), "RPCA_PassOut")]
    public static class RPCA_PassOut {
        [HarmonyPostfix]
        public static void Prefix(Character __instance) {
            foreach (AscentGimmick gimmick in AscentGimmickHandler.gimmicks) {
                if (!gimmick.active)
                    continue;
                gimmick.CharacterPassedOut(__instance);
            }
        }
    }

    [HarmonyPatch(typeof(CharacterAfflictions), "UpdateNormalStatuses")]
    public static class CharacterAfflictions_UpdateNormalStatuses {
        public static bool InUpdateNormalStatuses = false;

        [HarmonyPrefix]
        public static void Prefix(CharacterAfflictions __instance) {
            foreach (AscentGimmick gimmick in AscentGimmickHandler.gimmicks) {
                if (!gimmick.active)
                    continue;
                gimmick.OnUpdateNormalStatuses(__instance.character);
            }

            InUpdateNormalStatuses = true;
        }

        [HarmonyPostfix]
        public static void Postfix() {
            InUpdateNormalStatuses = false;
        }
    }

    [HarmonyPatch(typeof(CharacterAfflictions), "ApplyStatusesFromFloatArray")]
    public static class CharacterAfflictions_ApplyStatusesFromFloatArray {
        public static bool InApplyStatusesFromFloatArray = false;
        [HarmonyPrefix] public static void Prefix(CharacterAfflictions __instance) => InApplyStatusesFromFloatArray = true;
        [HarmonyPostfix] public static void Postfix() => InApplyStatusesFromFloatArray = false;
    }

    [HarmonyPatch(typeof(CharacterAfflictions), "SetAll")]
    public static class CharacterAfflictions_SetAll {
        public static bool InSetAll = false;
        [HarmonyPrefix] public static void Prefix(CharacterAfflictions __instance) => InSetAll = true;
        [HarmonyPostfix] public static void Postfix() => InSetAll = false;
    }

    [HarmonyPatch(typeof(Affliction_Chaos), "OnApplied")]
    public static class Pandora_OnApplied {
        public static bool InPandoraReroll = false;
        [HarmonyPrefix] public static void Prefix(CharacterAfflictions __instance) => InPandoraReroll = true;
        [HarmonyPostfix] public static void Postfix() => InPandoraReroll = false;
    }

    [HarmonyPatch(typeof(CheckpointFlag), "Initialize")]
    public static class Character_TryCheckpoint {
        [HarmonyPostfix]
        public static void Postfix(CheckpointFlag __instance) {
            // on checkpoint respawn grant some crab damage to prevent infinite duping with generosity
            if (AscentGimmickHandler.IsGimmickActive<AfflictionGimmick>()) { // but only if the affliction gimmick is active
                bool isSkelly = __instance.planterCharacter.data.isSkeleton;
                // skeletons are not affected by crab, so make it a lot of curse instead in that case
                __instance.currentStatuses[(int)(isSkelly ? CharacterAfflictions.STATUSTYPE.Curse : CharacterAfflictions.STATUSTYPE.Crab)] += (isSkelly ? 5 : 1) * 0.1f;
            }
        }
    }

    [HarmonyPatch(typeof(CharacterAfflictions), "AddStatus")]
    public static class AddStatus {
        [HarmonyPrefix]
        public static void Prefix(CharacterAfflictions __instance, ref float amount, CharacterAfflictions.STATUSTYPE statusType) {
            float totalMultiplier = 1f;
            foreach (AscentGimmick gimmick in AscentGimmickHandler.gimmicks) {
                if (gimmick.active) {
                    totalMultiplier += gimmick.AfflictionMultiplier(__instance, statusType, amount);
                }
            }
            amount *= totalMultiplier;
        }

        [HarmonyPostfix]
        public static void Postfix(CharacterAfflictions __instance, bool __result, float amount, CharacterAfflictions.STATUSTYPE statusType) {
            if (!__result)
                return;

            if (CheckFallDamage.InFallDamage && statusType == CharacterAfflictions.STATUSTYPE.Injury) {
                foreach (AscentGimmick gimmick in AscentGimmickHandler.gimmicks) {
                    if (gimmick.active) {
                        gimmick.OnCharacterFall(__instance.character);
                    }
                }
            }
        }
    }
}