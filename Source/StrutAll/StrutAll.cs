// StrutAll - one-click auto-strut + rigid attachment for every part in the VAB/SPH.
// Target: KSP 1.12.4 / 1.12.5
using System.Collections.Generic;
using System.Reflection;
using KSP.UI.Screens;
using UnityEngine;

[assembly: AssemblyTitle("StrutAll")]
[assembly: AssemblyVersion("0.0.1.0")]
[assembly: AssemblyFileVersion("0.0.1.0")]
[assembly: KSPAssembly("StrutAll", 0, 0, 1)]

namespace StrutAll
{
    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public class StrutAllEditor : MonoBehaviour
    {
        static readonly Part.AutoStrutMode[] Modes =
            { Part.AutoStrutMode.Grandparent, Part.AutoStrutMode.Heaviest, Part.AutoStrutMode.Root };
        static readonly string[] ModeNames = { "Grandparent", "Heaviest", "Root" };

        // Robotic joint modules: strutting across these freezes them solid.
        static readonly HashSet<string> RoboticJoints = new HashSet<string>
        {
            "ModuleRoboticServoHinge", "ModuleRoboticRotationServo",
            "ModuleRoboticServoPiston", "ModuleRoboticServoRotor"
        };

        // Static = settings survive VAB <-> SPH <-> flight while the game is running.
        static int modeIndex = 0;
        static bool doAutoStrut = true;
        static bool doRigid = true;
        static bool skipRobotics = true;
        static bool applyToNew = false;

        const string LockId = "StrutAll_WindowLock";
        ApplicationLauncherButton button;
        Texture2D icon;
        bool showWindow;
        bool locked;
        Rect windowRect;
        readonly int windowId = "StrutAll".GetHashCode();
        string status = "";

        void Start()
        {
            windowRect = new Rect(Screen.width - 340, 120, 290, 0);
            GameEvents.onGUIApplicationLauncherReady.Add(AddButton);
            GameEvents.onGUIApplicationLauncherDestroyed.Add(RemoveButton);
            GameEvents.onEditorPartPlaced.Add(OnPartPlaced);
            if (ApplicationLauncher.Ready) AddButton();
        }

        void OnDestroy()
        {
            GameEvents.onGUIApplicationLauncherReady.Remove(AddButton);
            GameEvents.onGUIApplicationLauncherDestroyed.Remove(RemoveButton);
            GameEvents.onEditorPartPlaced.Remove(OnPartPlaced);
            RemoveButton();
            SetLock(false);
        }

        // ---------- toolbar button ----------
        void AddButton()
        {
            if (button != null || ApplicationLauncher.Instance == null) return;
            if (icon == null) icon = MakeIcon();
            button = ApplicationLauncher.Instance.AddModApplication(
                () => showWindow = true,
                () => { showWindow = false; SetLock(false); },
                null, null, null, null,
                ApplicationLauncher.AppScenes.VAB | ApplicationLauncher.AppScenes.SPH,
                icon);
        }

        void RemoveButton()
        {
            if (button != null && ApplicationLauncher.Instance != null)
                ApplicationLauncher.Instance.RemoveModApplication(button);
            button = null;
        }

        // Draws a little orange X-brace so there's no icon file to ship.
        static Texture2D MakeIcon()
        {
            const int s = 38;
            var t = new Texture2D(s, s, TextureFormat.ARGB32, false);
            var clear = new Color(0, 0, 0, 0);
            var c = new Color(1f, 0.6f, 0.1f, 1f);
            for (int x = 0; x < s; x++)
                for (int y = 0; y < s; y++)
                {
                    bool border = x < 3 || y < 3 || x >= s - 3 || y >= s - 3;
                    bool diag = Mathf.Abs(x - y) < 2 || Mathf.Abs(x - (s - 1 - y)) < 2;
                    t.SetPixel(x, y, border || diag ? c : clear);
                }
            t.Apply();
            return t;
        }

        // ---------- the actual work ----------
        static IEnumerable<Part> ShipParts()
        {
            var ship = EditorLogic.fetch != null ? EditorLogic.fetch.ship : null;
            return ship != null ? (IEnumerable<Part>)ship.parts : new List<Part>();
        }

        static bool IsRoboticJoint(Part p)
        {
            for (int i = 0; i < p.Modules.Count; i++)
                if (RoboticJoints.Contains(p.Modules[i].moduleName)) return true;
            return false;
        }

        static bool OnOrBelowRobotics(Part p)
        {
            for (Part cur = p; cur != null; cur = cur.parent)
                if (IsRoboticJoint(cur)) return true;
            return false;
        }

        void Apply(IEnumerable<Part> parts, bool on, bool quiet)
        {
            int strutChanged = 0, rigidChanged = 0, skipped = 0;
            Part root = EditorLogic.RootPart;

            foreach (Part p in parts)
            {
                if (p == null || p is CompoundPart) { skipped++; continue; } // struts & fuel lines
                if (skipRobotics && OnOrBelowRobotics(p)) { skipped++; continue; }

                if (doRigid && p.rigidAttachment != on)
                {
                    p.rigidAttachment = on;
                    rigidChanged++;
                }

                // Root can't strut to itself; Force* modes are set by the game for a reason - leave them.
                // AllowAutoStruts() is the game's own check (same one that hides the option in the PAW).
                if (doAutoStrut && p != root && p.autoStrutMode < Part.AutoStrutMode.ForceRoot && p.AllowAutoStruts())
                {
                    var target = on ? Modes[modeIndex] : Part.AutoStrutMode.Off;
                    if (p.autoStrutMode != target)
                    {
                        p.autoStrutMode = target;
                        try { p.UpdateAutoStrut(); } // refresh PAW text / strut preview
                        catch (System.Exception e) { Debug.LogWarning("[StrutAll] UpdateAutoStrut failed on " + p.name + ": " + e.Message); }
                        strutChanged++;
                    }
                }
            }

            if (!quiet)
            {
                if (EditorLogic.fetch != null && EditorLogic.fetch.ship != null)
                    GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
                status = string.Format("Auto-strut changed: {0}\nRigid changed: {1}\nSkipped: {2}",
                    strutChanged, rigidChanged, skipped);
            }
        }

        void OnPartPlaced(Part p)
        {
            if (!applyToNew || p == null) return;
            var set = new HashSet<Part>();
            Collect(p, set);
            foreach (Part sym in p.symmetryCounterparts) Collect(sym, set);
            Apply(set, true, true);
        }

        static void Collect(Part p, HashSet<Part> set)
        {
            if (p == null || !set.Add(p)) return;
            foreach (Part c in p.children) Collect(c, set);
        }

        // ---------- window ----------
        void Update()
        {
            if (!showWindow) { SetLock(false); return; }
            var mouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            SetLock(windowRect.Contains(mouse)); // stop clicks falling through to the ship
        }

        void SetLock(bool want)
        {
            if (want == locked || EditorLogic.fetch == null) return;
            if (want) EditorLogic.fetch.Lock(true, true, true, LockId);
            else EditorLogic.fetch.Unlock(LockId);
            locked = want;
        }

        void OnGUI()
        {
            if (!showWindow) return;
            windowRect = GUILayout.Window(windowId, windowRect, DrawWindow, "Strut All", GUILayout.Width(290));
        }

        void DrawWindow(int id)
        {
            GUILayout.BeginVertical();

            doAutoStrut = GUILayout.Toggle(doAutoStrut, " Auto-strut");
            if (doAutoStrut)
                modeIndex = GUILayout.Toolbar(modeIndex, ModeNames);

            doRigid = GUILayout.Toggle(doRigid, " Rigid attachment");
            skipRobotics = GUILayout.Toggle(skipRobotics, " Skip robotic joints + parts below them");
            applyToNew = GUILayout.Toggle(applyToNew, " Auto-apply to parts I place from now on");

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("ALL ON")) Apply(ShipParts(), true, false);
            if (GUILayout.Button("ALL OFF")) Apply(ShipParts(), false, false);
            GUILayout.EndHorizontal();

            if (status.Length > 0) GUILayout.Label(status);
            GUILayout.EndVertical();
            GUI.DragWindow();
        }
    }
}
