using System.Collections.Generic;
using UnityEngine;

namespace RocketRescue.World
{
    public static class PrototypeState
    {
        static readonly HashSet<RocketModuleType> Installed = new();

        public static bool HasLaunched { get; private set; }
        public static bool ExpeditionStarted { get; private set; }
        public static void StartExpedition() => ExpeditionStarted = true;
        public static bool HasFailed { get; private set; }
        public static string FailureTitle { get; private set; } = "ROCKET DESTROYED";
        public static bool IsFinished => HasLaunched || HasFailed;
        public static bool FlightActive { get; private set; }
        public static int FireRemaining { get; private set; }
        public static bool LaunchSequenceActive { get; private set; }
        public static int LaunchStep { get; private set; }
        public static bool HadLaunchError { get; private set; }
        public static bool NavigationPuzzleActive { get; private set; }
        public static bool NavigatorUnlocked { get; private set; }
        public static bool HadNavigationError { get; private set; }
        public static int NavigationPuzzleStep { get; private set; }
        static readonly int[] NavigationOrder = new int[3];
        public static int RequiredNavigationRune => NavigationOrder[Mathf.Clamp(NavigationPuzzleStep, 0, 2)];
        static readonly RocketModuleType[] LaunchOrder =
            { RocketModuleType.Engine, RocketModuleType.Fuel, RocketModuleType.Navigator };
        public static RocketModuleType RequiredLaunchAction => LaunchOrder[Mathf.Clamp(LaunchStep, 0, LaunchOrder.Length - 1)];
        public static int InstalledCount => Installed.Count;
        public static int RequiredCount => 3;
        public static bool ReadyToLaunch => Installed.Count == RequiredCount;

        public static void Reset()
        {
            Installed.Clear();
            ExpeditionStarted = false;
            HasLaunched = false;
            HasFailed = false;
            FailureTitle = "ROCKET DESTROYED";
            LaunchSequenceActive = false;
            LaunchStep = 0;
            HadLaunchError = false;
            FlightActive = false;
            FireRemaining = 0;
            NavigationPuzzleActive = false;
            NavigatorUnlocked = false;
            HadNavigationError = false;
            NavigationPuzzleStep = 0;
        }

        public static bool IsInstalled(RocketModuleType type) => Installed.Contains(type);
        public static void Install(RocketModuleType type) => Installed.Add(type);
        public static void Launch()
        {
            if (ReadyToLaunch && !HasFailed) HasLaunched = true;
        }
        public static void Fail(string title = "ROCKET DESTROYED")
        {
            if (IsFinished) return;
            FailureTitle = title;
            FlightActive = false;
            LaunchSequenceActive = false;
            HasFailed = true;
        }
        public static void BeginFlight()
        {
            if (HasFailed) return;
            FlightActive = true;
            FireRemaining = 3;
        }
        public static bool ApplyExtinguisherBlast()
        {
            if (!FlightActive || FireRemaining <= 0) return false;
            FireRemaining--;
            if (FireRemaining > 0) return false;
            FlightActive = false;
            HasLaunched = true;
            return true;
        }
        public static void BeginNavigationPuzzle(int first, int second, int third)
        {
            if (NavigatorUnlocked || IsFinished) return;
            NavigationOrder[0] = first;
            NavigationOrder[1] = second;
            NavigationOrder[2] = third;
            NavigationPuzzleStep = 0;
            HadNavigationError = false;
            NavigationPuzzleActive = true;
        }
        public static bool ApplyNavigationRune(int rune)
        {
            if (!NavigationPuzzleActive || NavigatorUnlocked || IsFinished) return false;
            if (rune != RequiredNavigationRune)
            {
                NavigationPuzzleStep = 0;
                HadNavigationError = true;
                return false;
            }
            NavigationPuzzleStep++;
            HadNavigationError = false;
            if (NavigationPuzzleStep < 3) return false;
            NavigationPuzzleActive = false;
            NavigatorUnlocked = true;
            return true;
        }
        public static string NavigationRuneName(int rune) => rune switch
        {
            0 => "ORANGE",
            1 => "GREEN",
            2 => "BLUE",
            _ => "UNKNOWN"
        };
        public static void BeginLaunchSequence()
        {
            if (!ReadyToLaunch || IsFinished) return;
            LaunchSequenceActive = true;
            LaunchStep = 0;
        }
        public static bool ApplyLaunchAction(RocketModuleType action)
        {
            if (!LaunchSequenceActive || IsFinished) return false;
            if (action != RequiredLaunchAction)
            {
                LaunchStep = 0;
                HadLaunchError = true;
                return false;
            }
            LaunchStep++;
            if (LaunchStep < LaunchOrder.Length) return false;
            LaunchSequenceActive = false;
            return true;
        }
        public static void ApplyLaunchSequence(int step, bool active, bool hadError)
        {
            LaunchStep = step;
            LaunchSequenceActive = active;
            HadLaunchError = hadError;
        }
        public static string LaunchActionName(RocketModuleType type) => type switch
        {
            RocketModuleType.Engine => "PRIME ENGINE",
            RocketModuleType.Fuel => "OPEN FUEL VALVE",
            RocketModuleType.Navigator => "ALIGN NAVIGATION",
            _ => type.ToString().ToUpperInvariant()
        };

        public static string DisplayName(RocketModuleType type) => type switch
        {
            RocketModuleType.Engine => "Engine",
            RocketModuleType.Fuel => "Fuel Cell",
            RocketModuleType.Navigator => "Navigation Core",
            _ => type.ToString()
        };
    }
}
