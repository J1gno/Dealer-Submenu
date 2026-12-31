// Runs by itself once the menu is up, writes PASS/FAIL lines to %DS_DIR%/out.txt and quits.
// DS_SAVE = folder of a copied save with at least $20,000 online balance. Never point it at a real save.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using S1API.Vehicles;
using UnityEngine;
#if MONO
using TMPro; using ScheduleOne.Dialogue; using ScheduleOne.UI; using ScheduleOne.Persistence; using ScheduleOne.DevUtilities; using ScheduleOne.Vehicles; using ScheduleOne.Money; using ScheduleOne.NPCs.CharacterClasses;
using Buttons = System.Collections.Generic.List<ScheduleOne.UI.DialogueChoiceButton>;
#else
using Il2CppTMPro; using Il2CppScheduleOne.Dialogue; using Il2CppScheduleOne.UI; using Il2CppScheduleOne.Persistence; using Il2CppScheduleOne.DevUtilities; using Il2CppScheduleOne.Vehicles; using Il2CppScheduleOne.Money; using Il2CppScheduleOne.NPCs.CharacterClasses;
using Buttons = Il2CppSystem.Collections.Generic.List<Il2CppScheduleOne.UI.DialogueChoiceButton>;
#endif

[assembly: MelonInfo(typeof(DealerSubmenuTest.InGame), "Dealer Submenu test", "1.0.0", "J1gno")]
[assembly: MelonGame("TVGS", "Schedule I")]
[assembly: MelonOptionalDependencies("DealerSubmenu")]

namespace DealerSubmenuTest
{
    [HarmonyPatch(typeof(Input), nameof(Input.GetKey), typeof(KeyCode))]
    internal static class HeldKey
    {
        internal static KeyCode Key = KeyCode.None;
        private static void Postfix(KeyCode key, ref bool __result) { if (key == Key && Key != KeyCode.None) __result = true; }
    }

    public sealed class InGame : MelonMod
    {
        private const int Cars = 50;
        private const string Vanilla = "Shitbox,Veeper,Bruiser,Dinkler,Hounddog,Hotbox,Cheetah";
        private static readonly string Dir = Environment.GetEnvironmentVariable("DS_DIR");
        private static bool _started;
        private static int _failed;
        private static DialogueHandler_VehicleSalesman _jeremy;

        public override void OnInitializeMelon()
        {
            if (Dir == null) return;
            File.WriteAllText(Dir + "/out.txt", "");
            for (int i = 0; i < Cars; i++) VehicleRegistry.RegisterType(new VehicleTypeDefinition { Code = Code(i), BaseCode = "shitbox", Name = Name(i), Price = 100 + i });
        }

        public override void OnSceneWasInitialized(int index, string scene) { if (Dir != null && scene == "Menu" && !_started) { _started = true; MelonCoroutines.Start(Guard()); } }

        private static string Code(int i) => $"dstest_{i:00}";
        private static string Name(int i) => $"Test car {i:00}";
        private static void Say(string line) => File.AppendAllText(Dir + "/out.txt", line + "\n");
        private static void Check(string what, bool ok) { if (!ok) { _failed++; Say("     shown: " + string.Join(" | ", Shown())); } Say((ok ? "PASS " : "FAIL ") + what); }

        private static IEnumerator Guard()
        {
            var steps = new Stack<IEnumerator>();
            steps.Push(Run());
            while (steps.Count > 0)
            {
                object wait = null;
                try
                {
                    if (!steps.Peek().MoveNext()) { steps.Pop(); continue; }
                    wait = steps.Peek().Current;
                    if (wait is IEnumerator inner) { steps.Push(inner); continue; }
                }
                catch (Exception e) { _failed++; Say("FAIL " + e); break; }
                yield return wait;
            }
            Say("DONE failed=" + _failed);
            Application.Quit();
        }

        // Private in the Mono version, properties in the IL2CPP one.
        private static object Get(object o, string name)
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (var t = o.GetType(); t != null; t = t.BaseType)
            {
                var f = t.GetField(name, all); if (f != null) return f.GetValue(o);
                var p = t.GetProperty(name, all); if (p != null) return p.GetValue(o);
            }
            throw new MissingMemberException(o.GetType().Name, name);
        }

        private static DialogueCanvas Canvas => Singleton<DialogueCanvas>.Instance;
        private static string Text(DialogueChoiceButton b) => ((TMP_Text)Get(b, "_label")).text;
        private static List<DialogueChoiceButton> Visible() { var all = (Buttons)Get(Canvas, "_dialogueChoices"); var on = new List<DialogueChoiceButton>(); for (int i = 0; i < all.Count; i++) if (all[i].gameObject.activeSelf) on.Add(all[i]); return on; }
        private static List<string> Shown() => _jeremy == null ? new List<string>() : Visible().Select(Label).ToList();
        // By price: S1API's vehicle name does not reach the game's list in the IL2CPP version, there every test car says "Shitbox".
        private static string Label(DialogueChoiceButton b)
        {
            string text = Text(b);
            for (int i = 0; i < Cars; i++) if (text.Contains($"(${100 + i})")) return Name(i);
            return text.Split(new[] { " <color" }, StringSplitOptions.None)[0];
        }
        private static string Page => DialogueHandler.ActiveDialogueNode?.DialogueNodeLabel ?? "closed";
        private static bool IsMain => Page == "VEHICLE_CHOICE" && Vanilla.Split(',').All(Shown().Contains);
        private static WaitForSeconds Wait(float s) => new WaitForSeconds(s);

        private static IEnumerator Click(string text)
        {
            var button = Visible().FirstOrDefault(b => Label(b).StartsWith(text));
            Canvas.SkipNextRollout = true;
            if (button == null) Check("there is a button " + text, false); else button.Button.onClick.Invoke();
            yield return Wait(0.15f);
            Canvas.SkipNextRollout = false;
        }

        private static IEnumerator OpenList()
        {
            if (_jeremy.IsDialogueInProgress) { _jeremy.EndDialogue(); yield return Wait(0.2f); }
            var talk = Resources.FindObjectsOfTypeAll<Conversation>().First(c => c.name.Contains("Salesman") && c.name.Contains("Sell"));
            Canvas.SkipNextRollout = true;
            _jeremy.StartDialogue(talk, false, "ENTRY");
            yield return Wait(0.3f);
            yield return Click("I'd like to purchase");
        }

        private static IEnumerator Load()
        {
            LoadManager.TryLoadSaveInfo(Environment.GetEnvironmentVariable("DS_SAVE"), 2, out SaveInfo save);
            Singleton<LoadManager>.Instance.StartGame(save);
            float limit = Time.realtimeSinceStartup + 120;
            while (!Singleton<LoadManager>.Instance.IsGameLoaded && Time.realtimeSinceStartup < limit) yield return null;
            yield return Wait(3);
            _jeremy = UnityEngine.Object.FindObjectOfType<DialogueHandler_VehicleSalesman>();
        }

        private static IEnumerator Run()
        {
            yield return Wait(2);
            yield return Load();
            var listings = _jeremy.Salesman.Listings;
            void AddOldWay(string code) => listings.Add(new Jeremy.DealershipListing { vehicleCode = code });

            yield return OpenList();
            Check("no modded cars: the game's own list, unchanged", string.Join(",", Shown()) == Vanilla);

            DealerSubmenu.DealerApi.AddVehicle(Code(0));
            DealerSubmenu.DealerApi.AddVehicle(Code(0).ToUpper());
            DealerSubmenu.DealerApi.AddVehicle("dstest_missing_api");
            AddOldWay("dstest_missing_old");
            AddOldWay(Code(1)); AddOldWay(Code(1));
            yield return OpenList();
            Check("broken and double cars: 2 modded cars, vanilla cars intact", IsMain && Shown().Count == 8 && Shown()[0] == "Modded vehicles (2)");
            yield return Click("Modded");
            Check("submenu: API car, old-way car, Back", string.Join(",", Shown()) == Name(0) + "," + Name(1) + ",Back");
            yield return Click("Back");
            Check("Back shows the normal list", IsMain);
            bool threw = false; try { DealerSubmenu.DealerApi.AddVehicle(" "); } catch (ArgumentException) { threw = true; }
            Check("API refuses an empty code", threw);

            for (int i = 2; i < 5; i++) DealerSubmenu.DealerApi.AddVehicle(Code(i));
            yield return OpenList(); yield return Click("Modded");
            Check("5 cars: one page", Shown().Count == 6 && !Shown().Any(x => x.StartsWith("More")));
            DealerSubmenu.DealerApi.AddVehicle(Code(5));
            yield return OpenList(); yield return Click("Modded");
            Check("6 cars: two pages", Shown().Count == 6 && Shown()[4] == "More (1/2)");

            for (int i = 6; i < Cars; i++) if (i % 2 == 0) DealerSubmenu.DealerApi.AddVehicle(Code(i)); else AddOldWay(Code(i));
            yield return OpenList();
            Check("50 cars: vanilla cars intact", IsMain && Shown()[0] == "Modded vehicles (50)");
            yield return Click("Modded");
            var seen = new List<string>(); bool fits = true;
            for (int page = 0; page < 13; page++) { seen.AddRange(Shown().Where(x => x.StartsWith("Test"))); fits &= Shown().Count <= 6; yield return Click("More"); }
            Check("50 cars: every car on exactly one page, by price", seen.SequenceEqual(Enumerable.Range(0, Cars).Select(Name)));
            Check("50 cars: no page needs scrolling", fits);
            Check("More goes from the last page to the first", Shown()[0] == Name(0));

            yield return OpenList();
            Check("closed in the submenu, opens on the normal list", IsMain);
            var watch = System.Diagnostics.Stopwatch.StartNew(); int runs = 20;
            for (int i = 0; i < runs; i++) _jeremy.ShowNode(DialogueHandler.ActiveDialogueNode);
            Say($"     opening the list with 50 cars takes {watch.Elapsed.TotalMilliseconds / runs:0.00} ms");
            yield return Wait(1.5f);

#if MONO // the IL2CPP version reads the keys natively, where this test cannot hold one down
            yield return OpenList();
            yield return Press(KeyCode.Alpha1, "MODDED"); Check("key 1 opens the submenu", Shown()[0] == Name(0));
            yield return Press(KeyCode.Alpha5, "NEXT"); Check("key 5 is More", Shown()[0] == Name(4));
            yield return Press(KeyCode.Alpha6, "BACK"); Check("key 6 is Back", IsMain);
#endif

            yield return OpenList(); yield return Click("Modded"); yield return Click(Name(2));
            Check("a modded car leads to the confirm page", Page == "CONFIRM");
            yield return Click("Actually");
            Say("     after 'Actually, nevermind.': page " + Page);
            var vehicles = NetworkSingleton<VehicleManager>.Instance.AllVehicles; var money = NetworkSingleton<MoneyManager>.Instance;
            int before = vehicles.Count; float balance = money.onlineBalance;
            yield return OpenList(); yield return Click("Modded"); yield return Click("More"); yield return Click(Name(6)); yield return Click("Yes"); yield return Wait(2);
            Check("bought a car from page 2", vehicles.Count == before + 1 && vehicles[vehicles.Count - 1].VehicleCode == Code(6));
            Check("paid its price", Math.Abs(balance - money.onlineBalance - 106) < 0.01f);
            yield return OpenList(); yield return Click("Shitbox"); yield return Click("Yes"); yield return Wait(2);
            Check("bought a vanilla car", vehicles[vehicles.Count - 1].VehicleCode == "shitbox");

            if (_jeremy.IsDialogueInProgress) _jeremy.EndDialogue();
            _jeremy = null;
            Singleton<LoadManager>.Instance.ExitToMenu(false); yield return Wait(3);
            while (Singleton<LoadManager>.Instance.IsLoading) yield return null;
            yield return Wait(2); yield return Load(); yield return OpenList();
            Check("second save in one session: API cars are back, vanilla cars intact", IsMain && Shown()[0].StartsWith("Modded vehicles (") && Shown()[0] != "Modded vehicles (0)");
            Say("     " + Shown()[0]);
        }

        // The game reads held keys only while it waits for a choice, so press before the page is up and let go after.
        private static IEnumerator Press(KeyCode key, string what)
        {
            HeldKey.Key = key;
            Canvas.SkipNextRollout = true;
            _jeremy.ShowNode(DialogueHandler.ActiveDialogueNode);
            yield return Wait(0.2f);
            HeldKey.Key = KeyCode.None;
            yield return Wait(1.2f);
            Say($"     pressed {key} for {what}");
        }
    }
}
