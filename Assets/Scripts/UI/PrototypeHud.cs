using RocketRescue.Interaction;
using RocketRescue.Networking;
using RocketRescue.Player;
using RocketRescue.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RocketRescue.UI
{
    public sealed class PrototypeHud : MonoBehaviour
    {
        PlayerInteractor player;
        GUIStyle title;
        GUIStyle prompt;
        GUIStyle small;
        GUIStyle panel;
        Texture2D panelTexture;
        Texture2D buttonTexture;
        Texture2D buttonHoverTexture;
        NetworkSession networkSession;

        public void Bind(PlayerInteractor interactor, NetworkSession session)
        {
            player = interactor;
            networkSession = session;
        }

        public void SetPlayer(PlayerInteractor interactor) => player = interactor;

        void Awake()
        {
            panelTexture = SolidTexture(new Color(0.035f, 0.11f, 0.14f, 0.92f));
            buttonTexture = SolidTexture(new Color(0.10f, 0.31f, 0.34f, 0.96f));
            buttonHoverTexture = SolidTexture(new Color(0.20f, 0.60f, 0.56f, 0.98f));
            title = new GUIStyle { fontSize = 28, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(0.62f, 0.94f, 0.84f);
            prompt = new GUIStyle(title) { fontSize = 20 };
            small = new GUIStyle { fontSize = 16 };
            small.normal.textColor = new Color(0.88f, 0.94f, 1f);
        }

        void Update()
        {
            if (PrototypeState.IsFinished && Input.GetKeyDown(KeyCode.R))
            {
                if (NetworkPlayerAvatar.LocalInstance != null)
                    NetworkPlayerAvatar.LocalInstance.RequestReturnToLobby();
                else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        void OnGUI()
        {
            if (panel == null)
            {
                panel = new GUIStyle(GUI.skin.box) { fontSize = 19, alignment = TextAnchor.UpperLeft, padding = new RectOffset(24, 24, 22, 22) };
                panel.normal.textColor = Color.white;
                panel.normal.background = panelTexture;
                GUI.skin.box.normal.background = panelTexture;
                GUI.skin.box.normal.textColor = new Color(0.88f, 0.96f, 0.92f);
                GUI.skin.button.normal.background = buttonTexture;
                GUI.skin.button.hover.background = buttonHoverTexture;
                GUI.skin.button.active.background = buttonHoverTexture;
                GUI.skin.button.normal.textColor = Color.white;
                GUI.skin.textField.normal.background = panelTexture;
                GUI.skin.textField.normal.textColor = Color.white;
            }

            if (!PrototypeState.ExpeditionStarted)
            {
                DrawLobby();
                return;
            }

            if (!PrototypeState.IsFinished)
            {
                GUI.color = new Color(1f, 0.69f, 0.38f);
                GUI.Label(new Rect(Screen.width / 2f - 10f, Screen.height / 2f - 16f, 20f, 30f), "+", prompt);
                GUI.color = Color.white;
                if (player != null && !string.IsNullOrEmpty(player.CurrentPrompt))
                    GUI.Label(new Rect(Screen.width / 2f - 260f, Screen.height - 120f, 520f, 40f), player.CurrentPrompt, prompt);

                // Reserve the left column for health, stamina and weather.
                Matrix4x4 previousMatrix = GUI.matrix;
                float scale = Mathf.Clamp((Screen.width - 360f) / 900f, 0.35f, 1f);
                GUIUtility.ScaleAroundPivot(Vector2.one * scale, new Vector2(Screen.width / 2f, 0f));
                GUI.matrix = Matrix4x4.Translate(new Vector3(165f, 0f, 0f)) * GUI.matrix;
                string objective = PrototypeState.FlightActive
                    ? $"ENGINE FIRE — EXTINGUISHER BLASTS REQUIRED: {PrototypeState.FireRemaining}"
                    : PrototypeState.ReadyToLaunch
                        ? "ALL MODULES INSTALLED — FIND THE LAUNCH PANEL"
                        : $"REPAIR THE ROCKET: {PrototypeState.InstalledCount}/{PrototypeState.RequiredCount}";
                title.normal.textColor = PrototypeState.ReadyToLaunch ? new Color(0.35f, 1f, 0.5f) : Color.white;
                GUI.Label(new Rect(Screen.width / 2f - 450f, 24f, 900f, 42f), objective, title);
                if (PrototypeState.LaunchSequenceActive)
                {
                    string warning = PrototypeState.HadLaunchError ? "CHECKLIST RESET — " : string.Empty;
                    GUI.Label(new Rect(Screen.width / 2f - 360f, 68f, 720f, 34f),
                        $"{warning}{PrototypeState.LaunchStep + 1}/3: {PrototypeState.LaunchActionName(PrototypeState.RequiredLaunchAction)}", prompt);
                }
                else if (!PrototypeState.FlightActive && !PrototypeState.ReadyToLaunch)
                {
                    string guidance = PrototypeState.NavigationPuzzleActive
                        ? $"RUIN SIGNAL {PrototypeState.NavigationPuzzleStep + 1}/3 — PRESS {PrototypeState.NavigationRuneName(PrototypeState.RequiredNavigationRune)}"
                        : player != null && player.HeldItem != null
                        ? "BRING THE MODULE TO ITS MATCHING COLORED ROCKET SOCKET"
                        : "HOLD Q TO SCAN FOR MISSING ROCKET MODULES";
                    if (PrototypeState.HadNavigationError)
                        guidance = $"WRONG RUNE — SEQUENCE RESET · PRESS {PrototypeState.NavigationRuneName(PrototypeState.RequiredNavigationRune)}";
                    if (PrototypeState.NavigationPuzzleActive && !ExpeditionRules.CanReadSignal(player == null ? null : player.transform))
                        guidance = "ASK YOUR TEAMMATE AT THE SIGNAL CONSOLE FOR THE NEXT RUNE";
                    GUI.Label(new Rect(Screen.width / 2f - 390f, 68f, 780f, 32f), guidance, prompt);
                }
                GUI.matrix = previousMatrix;
                string controls = PrototypeState.FlightActive
                    ? player != null && player.HasExtinguisher
                        ? "EXTINGUISHER EQUIPPED · RMB spray while aiming at the fire"
                        : "E take extinguisher · RMB spray while aiming at the fire"
                    : "WASD · Shift · Space · E interact · Q scanner · LMB use/throw · RMB repulsor · G drop · Tab status · Esc multiplayer";
                GUI.Label(new Rect(22f, Screen.height - 54f, 920f, 30f), controls, small);
                DrawHealth();
                DrawStamina();
                DrawInventory();
                if (!PrototypeState.FlightActive) DrawDisasterStatus();
                FirstPersonController localController = player == null ? null : player.GetComponent<FirstPersonController>();
                if (localController != null && !localController.IsCursorLocked) DrawNetworkPanel();
                if (Input.GetKey(KeyCode.Q) && !PrototypeState.FlightActive) DrawScanner();
            }

            if (Input.GetKey(KeyCode.Tab) && !PrototypeState.IsFinished)
            {
                string status = "ROCKET STATUS\n\n" +
                    ModuleLine(RocketModuleType.Engine) + "\n" +
                    ModuleLine(RocketModuleType.Fuel) + "\n" +
                    ModuleLine(RocketModuleType.Navigator) + "\n\n" +
                    (PrototypeState.ReadyToLaunch ? "ROCKET READY TO LAUNCH" : "FIND THE REMAINING MODULES");
                GUI.Box(new Rect(Screen.width / 2f - 220f, Screen.height / 2f - 150f, 440f, 300f), status, panel);
            }

            if (PrototypeState.HasLaunched)
            {
                GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), string.Empty);
                title.fontSize = 42;
                title.normal.textColor = new Color(0.35f, 1f, 0.5f);
                GUI.Label(new Rect(Screen.width / 2f - 430f, Screen.height / 2f - 90f, 860f, 60f), "EXPEDITION COMPLETE", title);
                prompt.normal.textColor = Color.white;
                GUI.Label(new Rect(Screen.width / 2f - 320f, Screen.height / 2f, 640f, 45f), "The rocket escaped · [R] New expedition", prompt);
                title.fontSize = 28;
            }

            if (PrototypeState.HasFailed)
            {
                GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), string.Empty);
                title.fontSize = 42;
                title.normal.textColor = new Color(1f, 0.25f, 0.12f);
                GUI.Label(new Rect(Screen.width / 2f - 430f, Screen.height / 2f - 90f, 860f, 60f), PrototypeState.FailureTitle, title);
                prompt.normal.textColor = Color.white;
                GUI.Label(new Rect(Screen.width / 2f - 320f, Screen.height / 2f, 640f, 45f), "The expedition failed · [R] Try again", prompt);
                title.fontSize = 28;
            }
        }

        static Texture2D SolidTexture(Color color)
        {
            Texture2D texture = new(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        static string ModuleLine(RocketModuleType type)
        {
            Carryable module = FindModule(type);
            string condition = module == null || PrototypeState.IsInstalled(type) ? string.Empty
                : module.IsBroken ? " — BROKEN"
                : $" — CONDITION {module.Integrity}/{module.MaximumIntegrity}";
            return $"{(PrototypeState.IsInstalled(type) ? "✓" : "○")}  {PrototypeState.DisplayName(type)}{condition}";
        }

        void DrawHealth()
        {
            NetworkPlayerAvatar avatar = NetworkPlayerAvatar.LocalInstance;
            OfflinePlayerHealth offline = OfflinePlayerHealth.Instance;
            int currentHealth = avatar != null ? avatar.Health : offline != null ? offline.Health : 3;
            int currentLives = avatar != null ? avatar.Lives : offline != null ? offline.Lives : 3;
            bool downed = avatar != null ? avatar.IsDowned : offline != null && offline.IsDowned;
            string sections = $"{currentHealth}/3";
            GUI.Label(new Rect(22f, 22f, 320f, 28f), $"HEALTH  {sections}   LIVES {currentLives}", small);
            if (!downed) return;

            string message = currentLives <= 0
                ? avatar != null && !PrototypeState.HasFailed
                    ? "NO LIVES REMAINING — SPECTATING A TEAMMATE"
                    : "NO LIVES REMAINING"
                : avatar != null ? "DOWNED — A TEAMMATE MUST REVIVE YOU" : "DOWNED — RESPAWNING AT THE ROCKET";
            GUI.Box(new Rect(Screen.width / 2f - 270f, Screen.height / 2f - 55f, 540f, 110f), message, panel);
        }

        void DrawInventory()
        {
            PlayerInventory inventory = player == null ? null : player.GetComponent<PlayerInventory>();
            if (inventory == null) return;
            float width = 210f;
            float startX = Screen.width / 2f - width - 6f;
            for (int slot = 0; slot < 2; slot++)
            {
                bool selected = inventory.SelectedSlot == slot;
                InventoryItemType type = inventory.GetType(slot);
                int count = inventory.GetCount(slot);
                string amount = count > 1 ? $" x{count}" : string.Empty;
                string label = $"{slot + 1}  {PlayerInventory.DisplayName(type)}{amount}";
                Color previous = GUI.color;
                GUI.color = selected ? new Color(0.35f, 1f, 0.65f) : new Color(0.7f, 0.76f, 0.82f);
                GUI.Box(new Rect(startX + slot * (width + 12f), Screen.height - 92f, width, 34f), label);
                GUI.color = previous;
            }
        }

        void DrawStamina()
        {
            FirstPersonController controller = player == null ? null : player.GetComponent<FirstPersonController>();
            if (controller == null) return;
            float value = Mathf.Clamp01(controller.StaminaNormalized);
            Rect background = new(22f, 80f, 210f, 18f);
            GUI.Box(background, string.Empty);
            Color previous = GUI.color;
            GUI.color = value < 0.2f ? new Color(1f, 0.35f, 0.2f) : new Color(0.25f, 0.85f, 1f);
            GUI.Box(new Rect(background.x + 3f, background.y + 3f, (background.width - 6f) * value, background.height - 6f), string.Empty);
            GUI.color = previous;
            GUI.Label(new Rect(background.x + background.width + 8f, background.y - 3f, 120f, 24f), "STAMINA", small);
        }

        void DrawScanner()
        {
            if (player == null) return;
            Rect area = new(Screen.width / 2f - 300f, Screen.height / 2f - 175f, 600f, 350f);
            GUI.Box(area, "SUIT SCANNER — MISSING MODULES", panel);
            int row = 0;
            DrawScannerModule(RocketModuleType.Engine, "WRECK", new Color(1f, 0.45f, 0.15f), area, ref row);
            DrawScannerModule(RocketModuleType.Fuel, "CREATURE NEST", new Color(0.45f, 1f, 0.3f), area, ref row);
            DrawScannerModule(RocketModuleType.Navigator, "RUINS", new Color(0.7f, 0.4f, 1f), area, ref row);
            if (row == 0)
                GUI.Label(new Rect(area.x + 30f, area.y + 100f, area.width - 60f, 40f), "ALL MODULES INSTALLED", prompt);
            GUI.Label(new Rect(area.x + 30f, area.y + area.height - 48f, area.width - 60f, 26f),
                "Directions are approximate · release Q to close", small);
        }

        void DrawScannerModule(RocketModuleType type, string landmark, Color color, Rect area, ref int row)
        {
            if (PrototypeState.IsInstalled(type)) return;
            Carryable module = FindModule(type);
            if (module == null) return;
            Vector3 offset = module.transform.position - player.transform.position;
            Vector3 flatOffset = Vector3.ProjectOnPlane(offset, Vector3.up);
            Vector3 flatForward = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up);
            float angle = Vector3.SignedAngle(flatForward, flatOffset, Vector3.up);
            string direction = Mathf.Abs(angle) <= 35f ? "AHEAD"
                : Mathf.Abs(angle) >= 145f ? "BEHIND"
                : angle < 0f ? "LEFT" : "RIGHT";
            float distance = flatOffset.magnitude;
            string range = distance < 7f ? "NEAR" : distance < 16f ? "MEDIUM" : "FAR";
            string movement = module.IsCarried ? " · MOVING" : string.Empty;
            string locked = type == RocketModuleType.Navigator && !PrototypeState.NavigatorUnlocked ? " · LOCKED" : string.Empty;
            Color previous = small.normal.textColor;
            small.normal.textColor = color;
            GUI.Label(new Rect(area.x + 30f, area.y + 66f + row * 70f, area.width - 60f, 30f),
                $"{PrototypeState.DisplayName(type).ToUpperInvariant()} — {direction} · {range}{movement}{locked}", small);
            small.normal.textColor = previous;
            GUI.Label(new Rect(area.x + 48f, area.y + 94f + row * 70f, area.width - 80f, 26f),
                $"SIGNAL SOURCE: {landmark}", small);
            row++;
        }

        static Carryable FindModule(RocketModuleType type)
        {
            foreach (Carryable module in FindObjectsByType<Carryable>(FindObjectsSortMode.None))
                if (module.ModuleType == type) return module;
            return null;
        }

        void DrawDisasterStatus()
        {
            DisasterController disaster = DisasterController.Instance;
            if (disaster == null) return;
            Color previousColor = small.normal.textColor;
            small.normal.textColor = disaster.Stage >= DisasterStage.Storm
                ? new Color(1f, 0.35f, 0.2f)
                : new Color(1f, 0.78f, 0.35f);
            GUI.Label(new Rect(22f, 50f, 430f, 28f),
                $"METEOR STORM: {disaster.Stage.ToString().ToUpperInvariant()}   ROCKET {disaster.RocketIntegrity}/3", small);
            small.normal.textColor = previousColor;
        }

        void DrawNetworkPanel()
        {
            if (networkSession == null) return;
            Rect area = new(Screen.width - 314f, 18f, 296f, networkSession.IsRunning ? 112f : 232f);
            GUI.Box(area, "MULTIPLAYER");
            GUI.Label(new Rect(area.x + 12f, area.y + 28f, 232f, 24f), networkSession.Status, small);

            if (networkSession.IsRunning)
            {
                if (!string.IsNullOrEmpty(networkSession.JoinCode))
                    GUI.Label(new Rect(area.x + 12f, area.y + 54f, 272f, 24f), $"JOIN CODE: {networkSession.JoinCode}", small);
                if (GUI.Button(new Rect(area.x + 12f, area.y + 80f, 272f, 25f), "Disconnect"))
                    networkSession.Shutdown();
                return;
            }

            GUI.enabled = !networkSession.IsBusy;
            if (GUI.Button(new Rect(area.x + 12f, area.y + 56f, 272f, 30f), "Create Relay Game"))
                networkSession.StartRelayHost();

            networkSession.JoinCode = GUI.TextField(new Rect(area.x + 12f, area.y + 94f, 154f, 26f), networkSession.JoinCode).ToUpperInvariant();
            if (GUI.Button(new Rect(area.x + 174f, area.y + 92f, 110f, 30f), "Join Relay"))
                networkSession.StartRelayClient();

#if UNITY_WEBGL && !UNITY_EDITOR
            GUI.Label(new Rect(area.x + 12f, area.y + 130f, 272f, 44f), "Browser hosting uses Relay.", small);
#else
            GUI.Label(new Rect(area.x + 12f, area.y + 130f, 272f, 22f), "Direct LAN fallback", small);
            networkSession.Address = GUI.TextField(new Rect(area.x + 12f, area.y + 154f, 272f, 24f), networkSession.Address);
            if (GUI.Button(new Rect(area.x + 12f, area.y + 186f, 130f, 30f), "LAN Host"))
                networkSession.StartHost();
            if (GUI.Button(new Rect(area.x + 154f, area.y + 186f, 130f, 30f), "LAN Join"))
                networkSession.StartClient();
#endif
            GUI.enabled = true;
        }

        void DrawLobby()
        {
            Rect area = new(20f, 140f, 340f, 340f);
            GUI.Box(area, "EXPEDITION CREW", panel);
            float y = area.y + 60f;
            var local = NetworkPlayerAvatar.LocalInstance;
            if (local != null && local.IsSpawned)
            {
                bool allReady = true;
                foreach (var avatar in FindObjectsByType<NetworkPlayerAvatar>(FindObjectsSortMode.None))
                {
                    if (!avatar.IsSpawned) continue;
                    GUI.Label(new Rect(area.x + 20f, y, 300f, 26f),
                        $"CREW {avatar.OwnerClientId + 1}{(avatar.IsOwner ? " (YOU)" : "")} — {(avatar.IsReady ? "READY" : "WAITING")}", small);
                    y += 30f;
                    allReady &= avatar.IsReady;
                }
                if (GUI.Button(new Rect(area.x + 20f, y + 10f, 300f, 32f), local.IsReady ? "Not ready" : "Ready")) local.ToggleReady();
                if (local.IsServer)
                {
                    ExpeditionRules.QuickTest = GUI.Toggle(new Rect(area.x + 20f, y + 50f, 300f, 25f), ExpeditionRules.QuickTest, "Quick test (35-second stages)");
                    GUI.enabled = allReady;
                    if (GUI.Button(new Rect(area.x + 20f, y + 82f, 300f, 32f), "Start expedition")) local.StartReadyExpedition();
                    GUI.enabled = true;
                }
            }
            else
            {
                GUI.Label(new Rect(area.x + 20f, y, 300f, 45f), "Create a crew, join a game, or play solo.", small);
                bool connecting = networkSession != null && (networkSession.IsRunning || networkSession.IsBusy);
                GUI.enabled = !connecting;
                ExpeditionRules.QuickTest = GUI.Toggle(new Rect(area.x + 20f, y + 55f, 300f, 25f), ExpeditionRules.QuickTest, "Quick test (35-second stages)");
                if (GUI.Button(new Rect(area.x + 20f, y + 90f, 300f, 32f), "Start solo expedition")) PrototypeState.StartExpedition();
                GUI.enabled = true;
            }
            DrawNetworkPanel();
        }
    }
}
