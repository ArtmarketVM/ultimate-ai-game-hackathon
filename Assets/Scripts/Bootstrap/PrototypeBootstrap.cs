using RocketRescue.Interaction;
using RocketRescue.Networking;
using RocketRescue.Player;
using RocketRescue.UI;
using RocketRescue.World;
using RocketRescue.Audio;
using UnityEngine;

namespace RocketRescue.Bootstrap
{
    public static class PrototypeBootstrap
    {
        static readonly Color Ground = new(0.18f, 0.32f, 0.27f);
        static readonly Color Rock = new(0.33f, 0.22f, 0.38f);
        static readonly Color Rocket = new(0.72f, 0.68f, 0.59f);
        static readonly Color Accent = new(1f, 0.37f, 0.08f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Build()
        {
            if (Object.FindFirstObjectByType<FirstPersonController>() != null) return;
            PrototypeState.Reset();
            CreateLighting();
            CreateWorld();
            new GameObject("Meteor Disaster").AddComponent<DisasterController>();
            PlayerInteractor player = CreatePlayer();
            NetworkSession session = NetworkSession.GetOrCreate();
            new GameObject("Prototype HUD").AddComponent<PrototypeHud>().Bind(player, session);
        }

        static void CreateLighting()
        {
            RenderSettings.ambientLight = new Color(0.35f, 0.48f, 0.62f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.12f, 0.25f, 0.32f);
            RenderSettings.fogDensity = 0.0085f;
            GameObject sun = new("Sun");
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.78f, 0.62f);
            light.intensity = 1.25f;
            sun.transform.rotation = Quaternion.Euler(38f, -35f, 0f);
        }

        static void CreateWorld()
        {
            GameObject collisionGround = Primitive("Alien Ground Collider", PrimitiveType.Cube,
                new Vector3(0f, -0.5f, 0f), new Vector3(50f, 1f, 50f), Ground);
            collisionGround.GetComponent<Renderer>().enabled = false;
            AlienEnvironmentBuilder.Build();

            CreateRocket(new Vector3(0f, 0f, 13f));
            CreateFlightDeck();
            CreateModule("Heavy Engine Module", RocketModuleType.Engine, new Vector3(-11f, 1.1f, -7f), Accent, true);
            CreateModule("Fuel Cell", RocketModuleType.Fuel, new Vector3(13f, 0.9f, -1f), new Color(0.42f, 0.92f, 0.22f), false);
            CreateModule("Navigation Core", RocketModuleType.Navigator, new Vector3(-13f, 0.9f, 8f), new Color(0.55f, 0.22f, 0.95f), false);
            CreateThiefNest(new Vector3(15f, 0f, -2f));
            CreateRuinPuzzle();
            CreateSmallPickup(1, InventoryItemType.Medkit, new Vector3(2.2f, 0.45f, -9f));
            CreateSmallPickup(2, InventoryItemType.Medkit, new Vector3(-10f, 0.45f, -4f));
            CreateSmallPickup(3, InventoryItemType.Medkit, new Vector3(-12f, 0.45f, 10f));
            CreateSmallPickup(4, InventoryItemType.RepairKit, new Vector3(4f, 0.45f, -8f));
            CreateSmallPickup(5, InventoryItemType.RepairKit, new Vector3(-8f, 0.45f, 4f));

            DecorativePrimitive("Fuel Beacon", PrimitiveType.Cylinder, new Vector3(13f, 2f, 1f), new Vector3(0.4f, 4f, 0.4f), new Color(0.25f, 0.9f, 0.45f));
        }

        static void CreateFlightDeck()
        {
            Vector3 center = new(0f, 30f, 0f);
            Primitive("Flight Deck Floor", PrimitiveType.Cube, center - Vector3.up * 0.5f,
                new Vector3(12f, 1f, 12f), new Color(0.18f, 0.2f, 0.24f));
            Primitive("Flight Deck Front", PrimitiveType.Cube, center + new Vector3(0f, 2.5f, 5.8f),
                new Vector3(12f, 5f, 0.4f), new Color(0.3f, 0.32f, 0.38f));
            Primitive("Flight Deck Back", PrimitiveType.Cube, center + new Vector3(0f, 2.5f, -5.8f),
                new Vector3(12f, 5f, 0.4f), new Color(0.3f, 0.32f, 0.38f));
            Primitive("Flight Deck Left", PrimitiveType.Cube, center + new Vector3(-5.8f, 2.5f, 0f),
                new Vector3(0.4f, 5f, 12f), new Color(0.3f, 0.32f, 0.38f));
            Primitive("Flight Deck Right", PrimitiveType.Cube, center + new Vector3(5.8f, 2.5f, 0f),
                new Vector3(0.4f, 5f, 12f), new Color(0.3f, 0.32f, 0.38f));

            GameObject fire = Primitive("Engine Fire", PrimitiveType.Sphere, center + new Vector3(2f, 1.2f, 2.5f),
                Vector3.one * 2.4f, new Color(1f, 0.2f, 0.02f));
            fire.AddComponent<FlightFire>();

            GameObject station = new("Extinguisher Station");
            station.transform.position = center + new Vector3(-3f, 1f, -1f);
            Primitive("Extinguisher", PrimitiveType.Cylinder, station.transform.position,
                new Vector3(0.55f, 1.4f, 0.55f), new Color(0.85f, 0.08f, 0.05f), station.transform);
            BoxCollider trigger = station.AddComponent<BoxCollider>();
            trigger.size = new Vector3(1.5f, 2f, 1.5f);
            station.AddComponent<ExtinguisherStation>();
        }

        static void CreateThiefNest(Vector3 nest)
        {
            DecorativePrimitive("Thief Nest", PrimitiveType.Cylinder, nest + Vector3.up * 0.15f,
                new Vector3(4.5f, 0.3f, 4.5f), new Color(0.38f, 0.14f, 0.28f));

            Vector3 monsterPosition = nest + new Vector3(2.5f, 0.9f, 0f);
            GameObject monster = Primitive("Thief Monster", PrimitiveType.Capsule, monsterPosition,
                new Vector3(1.15f, 1.25f, 1.15f), new Color(0.66f, 0.18f, 0.72f));
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject eye = DecorativePrimitive("Eye", PrimitiveType.Sphere,
                    monsterPosition + new Vector3(side * 0.24f, 0.35f, 0.52f), Vector3.one * 0.22f, Color.white);
                eye.transform.SetParent(monster.transform, true);
                GameObject pupil = DecorativePrimitive("Pupil", PrimitiveType.Sphere,
                    monsterPosition + new Vector3(side * 0.24f, 0.35f, 0.64f), Vector3.one * 0.09f, Color.black);
                pupil.transform.SetParent(monster.transform, true);
            }
            RuntimeModelVisual.HideRenderers(monster.transform);
            RuntimeModelVisual.Attach(monster.transform, "Art/World/Monster", 1.8f, -0.9f);
            monster.AddComponent<ThiefMonster>().Configure(nest + Vector3.up * 0.9f);
        }

        static void CreateRuinPuzzle()
        {
            CreateRuinPanel("Ruin Signal Console", new Vector3(-13f, 1f, 4.8f), new Color(0.15f, 0.75f, 0.9f), -1);
            CreateRuinPanel("Orange Rune", new Vector3(-15.2f, 1f, 6.5f), new Color(1f, 0.38f, 0.08f), 0);
            CreateRuinPanel("Green Rune", new Vector3(-13f, 1f, 6.5f), new Color(0.3f, 0.9f, 0.25f), 1);
            CreateRuinPanel("Blue Rune", new Vector3(-10.8f, 1f, 6.5f), new Color(0.15f, 0.45f, 1f), 2);
        }

        static void CreateRuinPanel(string name, Vector3 position, Color color, int rune)
        {
            GameObject panel = new(name);
            panel.transform.position = position;
            Primitive("Rune Surface", PrimitiveType.Cube, position, new Vector3(1.2f, 1.2f, 0.35f), color, panel.transform);
            BoxCollider trigger = panel.AddComponent<BoxCollider>();
            trigger.size = new Vector3(1.4f, 1.4f, 0.8f);
            panel.AddComponent<RuinPuzzlePanel>().Configure(rune);
        }

        static bool IsProtectedArea(Vector3 point)
        {
            Vector2 p = new(point.x, point.z);
            Vector2[] centers =
            {
                new(-11f, -7f), new(13f, -1f), new(-13f, 8f), new(0f, 13f), new(0f, -12f)
            };
            foreach (Vector2 center in centers)
                if (Vector2.Distance(p, center) < 4f) return true;
            return false;
        }

        static PlayerInteractor CreatePlayer()
        {
            GameObject player = new("Player");
            player.transform.position = new Vector3(0f, 1.1f, -12f);
            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            GameObject cameraObject = new("Player Camera");
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 75f;
            cameraObject.AddComponent<AudioListener>();
            player.AddComponent<FirstPersonController>();
            player.AddComponent<PlayerFootstepAudio>();
            PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
            player.AddComponent<PlayerInventory>();
            player.AddComponent<OfflinePlayerHealth>();
            return interactor;
        }

        static void CreateSmallPickup(int id, InventoryItemType type, Vector3 position)
        {
            GameObject pickup = new($"{type} Pickup {id}");
            pickup.transform.position = position;
            Color color = type == InventoryItemType.Medkit ? new Color(0.9f, 0.12f, 0.12f)
                : type == InventoryItemType.RepairKit ? new Color(1f, 0.75f, 0.12f)
                : new Color(0.15f, 0.75f, 1f);
            Primitive("Item", PrimitiveType.Cube, position, new Vector3(0.65f, 0.45f, 0.8f), color, pickup.transform);
            BoxCollider trigger = pickup.AddComponent<BoxCollider>();
            trigger.size = Vector3.one * 1.2f;
            pickup.AddComponent<WorldItemPickup>().Configure(id, type);
        }

        static void CreateRocket(Vector3 origin)
        {
            GameObject root = new("Damaged Rocket");
            root.transform.position = origin;
            GameObject hull = Primitive("Hull", PrimitiveType.Cylinder, origin + Vector3.up * 4.2f, new Vector3(3.8f, 7f, 3.8f), Rocket, root.transform);
            GameObject nose = Primitive("Nose", PrimitiveType.Cylinder, origin + Vector3.up * 8.3f, new Vector3(2.9f, 2.6f, 2.9f), Accent, root.transform);
            hull.GetComponent<Renderer>().enabled = false;
            nose.GetComponent<Renderer>().enabled = false;
            for (int i = -1; i <= 1; i += 2)
            {
                GameObject booster = Primitive("Booster", PrimitiveType.Cylinder, origin + new Vector3(i * 2.35f, 2.4f, 0f), new Vector3(1.5f, 4.8f, 1.5f), i < 0 ? Accent : new Color(0.16f, 0.38f, 0.62f), root.transform);
                booster.GetComponent<Renderer>().enabled = false;
            }
            GameObject window = Primitive("Window", PrimitiveType.Sphere, origin + new Vector3(0f, 5.2f, -1.78f), new Vector3(1.15f, 1.15f, 0.28f), new Color(0.1f, 0.7f, 0.92f), root.transform);
            window.GetComponent<Renderer>().enabled = false;
            GameObject rocketModel = RuntimeModelVisual.Attach(root.transform, "Art/World/Rocket", 10f);
            if (rocketModel != null)
                rocketModel.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            CreateSocket(origin + new Vector3(-1.45f, 1.25f, -2.2f), RocketModuleType.Engine, Accent, 1.2f);
            CreateSocket(origin + new Vector3(0f, 1.25f, -2.35f), RocketModuleType.Fuel, new Color(0.42f, 0.92f, 0.22f), 0.8f);
            CreateSocket(origin + new Vector3(1.45f, 1.25f, -2.2f), RocketModuleType.Navigator, new Color(0.55f, 0.22f, 0.95f), 0.8f);

            GameObject panel = new("Launch Panel");
            panel.transform.position = origin + new Vector3(0f, 2.6f, -2.2f);
            Primitive("Launch Button", PrimitiveType.Cube, panel.transform.position, new Vector3(0.85f, 0.65f, 0.25f), new Color(0.08f, 0.35f, 0.48f), panel.transform);
            panel.AddComponent<LaunchPanel>();

            CreatePreflightPanel(origin + new Vector3(-3.3f, 1.1f, -3.2f), RocketModuleType.Engine, Accent);
            CreatePreflightPanel(origin + new Vector3(0f, 1.1f, -4f), RocketModuleType.Fuel, new Color(0.42f, 0.92f, 0.22f));
            CreatePreflightPanel(origin + new Vector3(3.3f, 1.1f, -3.2f), RocketModuleType.Navigator, new Color(0.55f, 0.22f, 0.95f));
        }

        static void CreatePreflightPanel(Vector3 position, RocketModuleType action, Color color)
        {
            GameObject panel = new($"{action} Preflight Panel");
            panel.transform.position = position;
            Primitive("Control", PrimitiveType.Cube, position, new Vector3(1.3f, 1.5f, 0.45f), color, panel.transform);
            BoxCollider trigger = panel.AddComponent<BoxCollider>();
            trigger.size = new Vector3(1.5f, 1.8f, 1f);
            panel.AddComponent<PreflightPanel>().Configure(action);
        }

        static void CreateSocket(Vector3 position, RocketModuleType type, Color color, float radius)
        {
            GameObject socket = new($"{type} Socket");
            socket.transform.position = position;
            socket.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Primitive("Socket Marker", PrimitiveType.Cylinder, position, new Vector3(radius * 2f, 0.18f, radius * 2f), color, socket.transform);
            SphereCollider trigger = socket.AddComponent<SphereCollider>();
            trigger.radius = radius;
            trigger.isTrigger = true;
            socket.AddComponent<InstallSocket>().Configure(type);
        }

        static void CreateModule(string name, RocketModuleType type, Vector3 position, Color color, bool heavy)
        {
            PrimitiveType shape = type == RocketModuleType.Navigator ? PrimitiveType.Sphere : PrimitiveType.Cylinder;
            Vector3 scale = type == RocketModuleType.Engine ? new Vector3(2.4f, 3.2f, 2.4f) : new Vector3(1.45f, 2f, 1.45f);
            GameObject module = Primitive(name, shape, position, scale, color);
            if (type != RocketModuleType.Navigator) module.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            RocketModuleVisualBuilder.Build(module, type);
            Rigidbody body = module.AddComponent<Rigidbody>();
            body.mass = heavy ? 18f : 3f;
            body.linearDamping = 0.2f;
            module.AddComponent<Carryable>().Configure(type, heavy);
        }

        static GameObject Primitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color, Transform parent = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            if (parent != null) go.transform.SetParent(parent, true);
            Renderer renderer = go.GetComponent<Renderer>();
            Shader shader = Shader.Find("Standard");
            if (shader == null)
            {
                Debug.LogError("Required Standard shader is missing from the player build.");
                return go;
            }
            renderer.material = new Material(shader);
            renderer.material.color = color;
            return go;
        }

        static GameObject DecorativePrimitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            GameObject decoration = Primitive(name, type, position, scale, color);
            Collider collider = decoration.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }
            return decoration;
        }
    }
}
