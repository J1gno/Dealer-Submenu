using System;
using Il2CppScheduleOne.Dialogue;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.UI;
using UnityEngine;
using UnityEngine.Localization.Settings;
using Choices = Il2CppSystem.Collections.Generic.List<Il2CppScheduleOne.Dialogue.DialogueChoiceData>;

namespace DealerSubmenu
{
    /// <summary>
    /// Stops a held number key from buying a car. The game asks whether a key is down, not whether it was just pressed,
    /// so holding 1 answers every page with its first choice, up to "Yes". While a key is still down on the confirm page,
    /// the game's list of choices is empty, which makes every choice invalid. Letting go puts the list back.
    /// </summary>
    internal static class KeyGuard
    {
        private static DialogueHandler_VehicleSalesman _handler; // null = nothing to guard
        private static Choices _hidden;
        private static bool _told;

        /// <summary>Call while the confirm page is being built. Its choices are hidden one frame later, once the game has read them.</summary>
        internal static void Watch(DialogueHandler_VehicleSalesman handler)
        {
            _handler = KeyDown() ? handler : null;
            _hidden = null;
            _told = false;
        }

        /// <summary>Runs before the page's text has rolled out, so before the game looks at the keys again.</summary>
        internal static void Update()
        {
            if (_handler is null) return;
            try
            {
                if (_handler == null || !_handler.IsDialogueInProgress || DialogueHandler.ActiveDialogueNode?.DialogueNodeLabel != Submenu.ConfirmPage) { _handler = null; return; }

                var canvas = Singleton<DialogueCanvas>.Instance;
                bool buttonsUp = !canvas._hasChoiceBeenSelected; // the game clears this when the text is done
                if (KeyDown())
                {
                    if (_hidden == null) { _hidden = _handler.CurrentChoices; _handler.CurrentChoices = new Choices(); }
                    if (!buttonsUp || _told) return;
                    _told = true;
                    canvas._dialogueChoices[0].SetChoiceValid(false, Texts.For(LocalizationSettings.SelectedLocale?.Identifier.Code).Release);
                    return;
                }

                var handler = _handler;
                Restore();
                if (!buttonsUp) return; // the game has not judged the choices yet
                for (int i = 0; i < handler.CurrentChoices.Count; i++)
                {
                    bool valid = handler.CheckChoice(handler.CurrentChoices[i].ChoiceLabel, out string reason);
                    canvas._dialogueChoices[i].SetChoiceValid(valid, reason);
                }
            }
            catch (Exception e)
            {
                Core.Log.Error("Waiting for the number key failed: " + e);
                Restore();
            }
        }

        private static void Restore()
        {
            if (_hidden != null && _handler != null) _handler.CurrentChoices = _hidden;
            _hidden = null;
            _handler = null;
        }

        private static bool KeyDown()
        {
            for (var key = KeyCode.Alpha1; key <= KeyCode.Alpha6; key++) // the keys the game reads
                if (Input.GetKey(key)) return true;
            return false;
        }
    }
}
