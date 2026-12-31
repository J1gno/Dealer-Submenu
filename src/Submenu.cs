using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
#if IL2CPP
using Il2CppScheduleOne.Dialogue;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.NPCs.CharacterClasses;
using Il2CppScheduleOne.Vehicles;
#else
using ScheduleOne.Dialogue;
using ScheduleOne.DevUtilities;
using ScheduleOne.NPCs.CharacterClasses;
using ScheduleOne.Vehicles;
#endif

namespace DealerSubmenu
{
    /// <summary>
    /// Moves the modded cars on Jeremy's list into their own menu. The game has 10 dialogue buttons and drops every
    /// choice after that. Each menu is the same dialogue page, linked to itself and filled with other choices.
    /// </summary>
    [HarmonyPatch]
    internal static class Submenu
    {
        private const string ListPage = "VEHICLE_CHOICE", ConfirmPage = "CONFIRM";
        private const string Open = "DEALERSUBMENU_OPEN", Next = "DEALERSUBMENU_NEXT", Back = "DEALERSUBMENU_BACK";
        private const int Rows = 6; // fits without scrolling, and the game's number keys stop at 6

        // Protected in the Mono version, so not callable directly.
        private static readonly MethodInfo CreateLink = AccessTools.Method(typeof(DialogueHandler), "CreateRuntimeLink",
            new[] { typeof(string), typeof(DialogueChoiceData), typeof(string) });

        private static readonly HashSet<string> Vanilla = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> Reported = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static int _page = -1; // -1 = Jeremy's normal list

        /// <summary>
        /// Reads the game's own cars when the scene has just loaded, before mods add theirs. Not a hook on Jeremy.Awake:
        /// in the IL2CPP version other characters share that compiled method, so the hook would run on them too.
        /// </summary>
        internal static void RememberVanilla()
        {
            Vanilla.Clear();
            _page = -1;
            var jeremy = UnityEngine.Object.FindObjectOfType<Jeremy>(true);
            if (jeremy == null) { Core.Log.Warning("Jeremy was not found, so his list stays as the game makes it."); return; }
            foreach (var listing in jeremy.Listings) Vanilla.Add(listing.vehicleCode);
        }

        /// <summary>Runs after the car mods' own hooks. One listing without a car would break the whole list.</summary>
        [HarmonyPatch(typeof(DialogueHandler_VehicleSalesman), "ModifyChoiceList"), HarmonyPrefix, HarmonyPriority(Priority.Last)]
        private static void CleanListings(DialogueHandler_VehicleSalesman __instance, string dialogueLabel)
        {
            if (dialogueLabel != ListPage) return;
            try
            {
                var listings = __instance.Salesman.Listings;
                foreach (string code in DealerApi.Added) listings.Add(new Jeremy.DealershipListing { vehicleCode = code });

                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < listings.Count; i++)
                {
                    string code = listings[i]?.vehicleCode;
                    bool exists = !string.IsNullOrEmpty(code) && NetworkSingleton<VehicleManager>.Instance.GetVehiclePrefab(code) != null;
                    if (!exists && Reported.Add(code ?? "")) Core.Log.Warning($"Left out '{code}': the game has no car with this vehicle code.");
                    if (!exists || !seen.Add(code)) listings.RemoveAt(i--);
                }
            }
            catch (Exception e) { Core.Log.Error("Checking Jeremy's cars failed: " + e); }
        }

        [HarmonyPatch(typeof(DialogueHandler_VehicleSalesman), "ModifyChoiceList"), HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void BuildList(DialogueHandler_VehicleSalesman __instance, string dialogueLabel)
        {
            if (dialogueLabel != ListPage)
            {
                if (dialogueLabel != ConfirmPage) _page = -1;
                return;
            }
            try { ShowPage(__instance); }
            catch (Exception e) { Core.Log.Error("Building the modded vehicles menu failed: " + e); }
        }

        private static void ShowPage(DialogueHandler_VehicleSalesman handler)
        {
            if (Vanilla.Count == 0) return; // Jeremy was not found: keep the game's list

            var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var listing in handler.Salesman.Listings) listed.Add(listing.vehicleCode);

            var choices = handler.CurrentChoices;
            var modded = new List<DialogueChoiceData>();
            foreach (var choice in choices)
                if (listed.Contains(choice.ChoiceLabel) && !Vanilla.Contains(choice.ChoiceLabel)) modded.Add(choice);
            if (modded.Count == 0) { _page = -1; return; }

            if (_page < 0)
            {
                foreach (var car in modded) choices.Remove(car);
                AddLink(handler, $"Modded vehicles ({modded.Count})", Open, 0);
                return;
            }

            int perPage = modded.Count < Rows ? Rows - 1 : Rows - 2; // room for "Back", and for "More" when needed
            int pages = (modded.Count + perPage - 1) / perPage;
            _page %= pages;
            choices.Clear();
            for (int i = _page * perPage; i < Math.Min(modded.Count, (_page + 1) * perPage); i++) choices.Add(modded[i]);
            if (pages > 1) AddLink(handler, $"More ({_page + 1}/{pages})", Next, choices.Count);
            AddLink(handler, "Back", Back, choices.Count);
        }

        /// <summary>The game follows the choice's link after this, which shows the list again with the new page.</summary>
        [HarmonyPatch(typeof(DialogueHandler_VehicleSalesman), "ChoiceCallback"), HarmonyPrefix]
        private static void Choose(string choiceLabel)
        {
            if (choiceLabel == Open) _page = 0;
            else if (choiceLabel == Next) _page++;
            else if (choiceLabel == Back) _page = -1;
        }

        private static void AddLink(DialogueHandler_VehicleSalesman handler, string text, string label, int at)
        {
            var choice = new DialogueChoiceData(text, label);
            CreateLink.Invoke(handler, new object[] { ListPage, choice, ListPage });
            handler.CurrentChoices.Insert(at, choice);
        }
    }
}
