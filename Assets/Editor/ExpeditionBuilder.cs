using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace Evolvir.Editor
{
    public sealed partial class ExpeditionBuilder
    {
        public const string ZoneScenes = "Assets/Scenes/ExpeditionZones";
        public const string ScenePath = ZoneScenes + "/WasteBasin.unity";
        private const string Generated = "Assets/ExpeditionZones";
        private ExpeditionZone zone;
        private readonly List<FieldRegion> regions = new();
        private readonly List<FieldSite> sites = new();
        private readonly List<ExpeditionEnemy> enemies = new();
        private readonly Dictionary<string, Material> materials = new();
        private Transform world;
        private Transform props;
        private ExpeditionSession session;
        private ExpeditionContent content;

        [MenuItem("Evolvir/Open or Generate Expedition")]
        public static void OpenOrGenerate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Generate();
            EditorSceneManager.OpenScene(ScenePath);
        }

        public static string PathFor(ExpeditionZone destination) => ZoneScenes + "/" + destination + ".unity";

        public static void Generate()
        {
            ExpeditionContent.EnsureFolder(Generated);
            ExpeditionContent.EnsureFolder(ZoneScenes);
            var zones = (ExpeditionZone[])Enum.GetValues(typeof(ExpeditionZone));
            var content = new ExpeditionContent();
            foreach (var destination in zones)
            {
                string path = PathFor(destination);
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null ||
                    (destination == ExpeditionZone.WasteBasin &&
                        !File.ReadAllText(path).Contains("m_Name: Waste basin chase route")))
                    new ExpeditionBuilder().Build(destination, content);
            }

            var generated = zones.Select(PathFor).ToArray();
            EditorBuildSettings.scenes = generated.Select(path => new EditorBuildSettingsScene(path, true))
                .Concat(EditorBuildSettings.scenes.Where(item => item.path != "Assets/Scenes/Expedition.unity" &&
                    !generated.Contains(item.path))
                    .Select(item => new EditorBuildSettingsScene(item.path, false))).ToArray();
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            AssetDatabase.SaveAssets();
            Debug.Log("Evolvir expedition ready: " + ScenePath);
        }

        private void Build(ExpeditionZone destination, ExpeditionContent sharedContent)
        {
            zone = destination;
            content = sharedContent;
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/World.unity");
            var roots = scene.GetRootGameObjects();
            var player = roots.SelectMany(root => root.GetComponentsInChildren<PlayerController>(true)).Single();
            var input = roots.SelectMany(root => root.GetComponentsInChildren<PlayerInputHandler>(true)).Single();
            var rig = roots.SelectMany(root => root.GetComponentsInChildren<CameraController>(true)).Single();
            var inputModule = UnityEngine.Object.FindAnyObjectByType<InputSystemUIInputModule>();
            if (inputModule == null)
            {
                var eventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
                if (eventSystem == null)
                    eventSystem = new GameObject("Event System", typeof(EventSystem)).GetComponent<EventSystem>();
                var previous = eventSystem.GetComponent<StandaloneInputModule>();
                if (previous != null)
                    UnityEngine.Object.DestroyImmediate(previous);
                inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }
            ConfigureInterfaceInput(inputModule);

            Disable("Ground");
            Disable("Damage Zone");
            Disable("Sphere");
            Disable("Player  HUD");
            Disable("Direction");

            session = new GameObject("Expedition Session").AddComponent<ExpeditionSession>();
            session.zone = zone;
            session.player = player;
            session.input = input;
            session.cameraRig = rig;
            Vector3 entry = zone == ExpeditionZone.WasteBasin ? P(0, -42, 1.03f) : P(0, -17, 1.03f);
            session.spawn = Marker("Zone spawn", entry);
            session.refuge = session.spawn;
            player.transform.SetPositionAndRotation(entry, Quaternion.identity);
            rig.transform.position = rig.Target.position;
            rig.Pivot.rotation = Quaternion.identity;
            rig.MainCamera.transform.localPosition = CameraZoom.ExpeditionOffset;
            rig.MainCamera.transform.localRotation = CameraZoom.ExpeditionAngle;
            rig.MainCamera.farClipPlane = 190f;
            rig.MainCamera.cullingMask &= ~(1 << BiomasaPreview.Layer);
            rig.MainCamera.clearFlags = CameraClearFlags.SolidColor;
            rig.MainCamera.backgroundColor = new Color(0.105f, 0.14f, 0.15f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = rig.MainCamera.backgroundColor;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 25f;
            RenderSettings.fogEndDistance = 89f;

            world = new GameObject("Walkable terrain and obstacles").transform;
            props = new GameObject("Field markers and props").transform;
            BuildZone();
            BakeNavigation();
            MakePlayer();
            MakeEffects();
            session.regions = regions.ToArray();
            session.sites = sites.ToArray();
            session.enemies = enemies.ToArray();
            session.genomes = content.Genomes;
            session.contracts = content.Contracts;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, PathFor(zone)))
                throw new InvalidOperationException("Could not save zone " + zone);
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureInterfaceInput(InputSystemUIInputModule module)
        {
            const string path = "Assets/InputSystem_Actions.inputactions";
            module.actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
            var references = AssetDatabase.LoadAllAssetsAtPath(path).OfType<InputActionReference>()
                .Where(reference => reference.action?.actionMap.name == "UI").ToArray();
            InputActionReference Action(string name) => references.First(reference => reference.action.name == name);
            module.point = Action("Point");
            module.leftClick = Action("Click");
            module.rightClick = Action("RightClick");
            module.middleClick = Action("MiddleClick");
            module.scrollWheel = Action("ScrollWheel");
            module.move = Action("Navigate");
            module.submit = Action("Submit");
            module.cancel = Action("Cancel");
            module.trackedDevicePosition = Action("TrackedDevicePosition");
            module.trackedDeviceOrientation = Action("TrackedDeviceOrientation");
        }

        private void BakeNavigation()
        {
            var surface = world.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            if (surface.navMeshData == null)
                throw new InvalidOperationException("No expedition navigation could be baked.");
            string path = Generated + "/" + zone + "NavMesh.asset";
            var baked = surface.navMeshData;
            var previous = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if (previous == null) AssetDatabase.CreateAsset(baked, path);
            else
            {
                EditorUtility.CopySerialized(baked, previous);
                surface.navMeshData = previous;
                EditorUtility.SetDirty(previous);
            }
            EditorUtility.SetDirty(surface);
        }

        private void MakePlayer()
        {
            var body = session.player.gameObject;
            body.AddComponent<PlayerStamina>();
            var prototypeCollider = body.GetComponent<CapsuleCollider>();
            if (prototypeCollider != null)
                prototypeCollider.enabled = false;
            var renderer = body.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.enabled = false;
            body.layer = 2;

            Transform visual = Marker("Biomasa prototype", Vector3.zero, body.transform);
            session.playerVisual = visual;
            var skin = Material("biomasa", new Color(0.16f, 0.42f, 0.36f));
            var glowing = Material("organ", new Color(0.2f, 0.85f, 0.55f), 0.38f);
            Shape("Body", PrimitiveType.Capsule, visual, P(0, 0, 0), new Vector3(0.8f, 0.75f, 0.63f), skin);
            session.playerCore = Shape("Core", PrimitiveType.Sphere, visual, P(0, 0.31f, 0.18f),
                new Vector3(0.48f, 0.42f, 0.45f), glowing).GetComponent<Renderer>();
            Shape("Face", PrimitiveType.Sphere, visual, P(0, 0.36f, 0.44f), new Vector3(0.28f, 0.22f, 0.33f), glowing);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Shape("Forelimb", PrimitiveType.Capsule, visual, P(sign * 0.51f, 0.2f, -0.04f),
                    new Vector3(0.25f, 0.47f, 0.25f), skin);
                Shape("Leg", PrimitiveType.Capsule, visual, P(sign * 0.24f, -0.13f, -0.56f),
                    new Vector3(0.29f, 0.39f, 0.29f), skin);
            }

            AddPlayerForms(visual);
            session.mutationVisuals = new GameObject[Enum.GetValues(typeof(MutationSlot)).Length];
            foreach (MutationSlot slot in Enum.GetValues(typeof(MutationSlot)))
            {
                var attachment = Marker(slot.ToString(), Vector3.zero, visual);
                int index = (int)slot;
                float side = index % 2 == 0 ? -1 : 1;
                Vector3 point = slot switch
                {
                    MutationSlot.Skin => P(0, -0.30f, 0.24f),
                    MutationSlot.Muscles => P(0.49f, 0.13f, 0.2f),
                    MutationSlot.Skeleton => P(0, -0.38f, 0.70f),
                    MutationSlot.Limbs => P(-0.5f, -0.14f, -0.50f),
                    MutationSlot.Movement => P(-0.32f, -0.54f, -0.30f),
                    MutationSlot.Organs => P(0, 0.37f, -0.04f),
                    MutationSlot.Senses => P(0, 0.15f, 0.77f),
                    _ => P(0, 0.60f, 0.43f)
                };
                Shape(slot.ToString(), slot is MutationSlot.Skin or MutationSlot.Skeleton ? PrimitiveType.Cube : PrimitiveType.Sphere,
                    attachment, point, slot == MutationSlot.Skin ? new Vector3(0.85f, 0.50f, 0.31f) :
                    new Vector3(0.38f, 0.42f, 0.46f), glowing).transform.localRotation = Quaternion.Euler(0, side * 22f, 0);
                if (slot is MutationSlot.Muscles or MutationSlot.Limbs or MutationSlot.Movement)
                    Shape("Paired tissue", PrimitiveType.Sphere, attachment, new Vector3(-point.x, point.y, point.z),
                        new Vector3(0.38f, 0.42f, 0.46f), glowing);
                attachment.gameObject.SetActive(false);
                session.mutationVisuals[index] = attachment.gameObject;
            }
        }

        private void AddPlayerForms(Transform visual)
        {
            var slime = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Slime_Base_PS1.fbx");
            var legs = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Biomass_LegMutation_PS1 1.fbx");
            var locomotion = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Models/BiomassLocomotion.controller");
            if (slime == null || legs == null)
                return;

            foreach (var renderer in visual.GetComponentsInChildren<Renderer>())
                renderer.enabled = false;

            session.slimeForm = AddForm(slime, -0.74f);
            session.legMutationForm = AddForm(legs, -1f);
            // The animated FBX already carries Blender axis conversion on its armature.
            session.legMutationForm.localRotation = Quaternion.identity;
            session.legMutationForm.localScale = Vector3.one;
            var animator = session.legMutationForm.GetComponent<Animator>();
            if (animator == null)
                animator = session.legMutationForm.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = locomotion;
            animator.applyRootMotion = false;
            session.legMutationForm.gameObject.SetActive(false);

            Transform AddForm(GameObject asset, float height)
            {
                var form = ((GameObject)PrefabUtility.InstantiatePrefab(asset, visual)).transform;
                form.localPosition = Vector3.up * height;
                return form;
            }
        }

        private void MakeEffects()
        {
            session.dropPrefab = Effect<GenomeDrop>("Genome Sample", PrimitiveType.Cube,
                new Color(0.26f, 0.97f, 0.67f), new Vector3(0.48f, 0.64f, 0.48f));
            session.mutationPoolPrefab = Effect<GenomeDrop>("Reactive Pool", PrimitiveType.Cylinder,
                new Color(0.35f, 0.93f, 0.79f), new Vector3(2.5f, 0.04f, 2.5f));
            session.threatPrefab = Effect<Component>("Attack Telegraph", PrimitiveType.Cylinder,
                new Color(0.86f, 0.32f, 0.14f), new Vector3(1f, 0.02f, 1f));
            session.projectilePrefab = Effect<ExpeditionProjectile>("Bio Projectile", PrimitiveType.Sphere,
                new Color(0.58f, 1f, 0.24f), new Vector3(0.35f, 0.35f, 0.35f));
            session.hitPrefab = Effect<Component>("Strike Hit", PrimitiveType.Cube,
                new Color(0.95f, 0.7f, 0.34f), new Vector3(2.2f, 0.17f, 0.25f));
        }

        private GameObject Effect<T>(string name, PrimitiveType type, Color color, Vector3 size) where T : Component
        {
            string path = Generated + "/" + name.Replace(" ", "") + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;
            var root = new GameObject(name);
            Shape(name + " visual", type, root.transform, Vector3.zero, size, Material(name, color, 0.6f));
            if (typeof(T) != typeof(Component)) root.AddComponent<T>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private void Enemy(string id, string objective, int index, float x, float z)
        {
            EnemyDefinition definition = content.Enemies[index];
            var root = new GameObject(definition.displayName) { layer = 2 };
            root.transform.position = P(x, z);
            root.transform.rotation = Quaternion.Euler(0, 180f, 0);
            var actor = root.AddComponent<ExpeditionEnemy>();
            var agent = root.GetComponent<NavMeshAgent>();
            agent.enabled = false;
            bool large = definition.behavior is EnemyBehavior.Boss or EnemyBehavior.Pursuer;
            bool medium = definition.behavior == EnemyBehavior.Miniboss;
            agent.radius = large ? 0.9f : 0.39f;
            agent.height = large ? 2.6f : 1.5f;
            var body = root.AddComponent<CapsuleCollider>();
            body.radius = large ? 0.92f : 0.39f;
            body.height = large ? 2.8f : 1.28f;
            body.center = Vector3.up * (body.height * 0.5f);
            var model = Marker("Body", Vector3.zero, root.transform);
            float scale = large ? 2.5f : medium ? 1.65f : definition.behavior == EnemyBehavior.Armored ? 1.23f : 1f;
            model.localScale = Vector3.one * scale;
            var hide = Material("hide-" + index, definition.color, 0.01f);
            var core = Material("eye-" + index, Color.Lerp(definition.color, Color.yellow, 0.60f), 0.45f);
            Shape("Carapace", PrimitiveType.Sphere, model, P(0, -0.1f, 0.57f), new Vector3(1.15f, 0.88f, 1.57f), hide);
            Shape("Head", PrimitiveType.Sphere, model, P(0, 0.66f, 0.65f), new Vector3(0.7f, 0.55f, 0.7f), hide);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Shape("Eye", PrimitiveType.Sphere, model, P(sign * 0.19f, 0.92f, 0.7f), Vector3.one * 0.18f, core);
                Shape("Foreleg", PrimitiveType.Capsule, model, P(sign * 0.62f, 0.26f, 0.31f),
                    new Vector3(0.25f, 0.43f, 0.28f), hide).transform.localRotation = Quaternion.Euler(15, 0, sign * 27);
                Shape("Hindleg", PrimitiveType.Capsule, model, P(sign * 0.58f, -0.58f, 0.28f),
                    new Vector3(0.23f, 0.4f, 0.25f), hide).transform.localRotation = Quaternion.Euler(-27, 0, sign * 25);
                if (large)
                    Shape("Shoulder spike", PrimitiveType.Cube, model, P(sign * 0.49f, -0.2f, 0.99f),
                        new Vector3(0.28f, 0.65f, 0.3f), core).transform.localRotation = Quaternion.Euler(-30, 0, -sign * 26);
            }
            actor.Configure(id, objective, definition, model);
            enemies.Add(actor);
        }

        private FieldSite Site(string id, string name, SiteKind kind, float x, float z, string message, StoryStage stage,
            GenomeDefinition genome = null, int biomass = 0, int cells = 0, Faction faction = Faction.Institute)
        {
            Color color = kind switch
            {
                SiteKind.Lab => new Color(0.35f, 0.84f, 0.66f),
                SiteKind.Board => new Color(0.51f, 0.71f, 0.97f),
                SiteKind.Trader => new Color(0.9f, 0.7f, 0.3f),
                SiteKind.Exit => new Color(0.32f, 0.96f, 0.62f),
                _ => new Color(0.66f, 0.89f, 0.65f)
            };
            Transform marker = Marker(name, P(x, z), props);
            var site = marker.gameObject.AddComponent<FieldSite>();
            site.id = id; site.displayName = name; site.kind = kind; site.message = message; site.minimumStage = stage;
            site.genome = genome; site.biomass = biomass; site.cells = cells; site.faction = faction;
            sites.Add(site);
            Shape("Station", kind == SiteKind.Informant ? PrimitiveType.Capsule : PrimitiveType.Cube,
                marker, P(0, 0, 0.57f), new Vector3(0.95f, 1.15f, 0.8f), Material("site-base", new Color(0.21f, 0.27f, 0.29f)));
            Shape("Station light", PrimitiveType.Cube, marker, P(0, 0, 1.24f), new Vector3(0.72f, 0.16f, 0.63f),
                Material("site-" + kind, color, 0.8f));
            Sign(name, P(x, z, 1.83f), color, 0.25f);
            return site;
        }

        private FieldRegion Region(string id, string name, float x, float z, float w, float depth,
            Color tint, DamageKind hazard = DamageKind.Physical, float damage = 0)
        {
            var region = Marker(name, P(x, z), props).gameObject.AddComponent<FieldRegion>();
            region.id = id; region.displayName = name; region.size = new Vector2(w, depth);
            region.mapColor = tint; region.hazard = hazard; region.damagePerSecond = damage;
            regions.Add(region);
            return region;
        }

        private void Beacon(float x, float z, string material, Color color)
        {
            Shape("Azyl route beacon", PrimitiveType.Cylinder, props, P(x, z, 0.5f), new Vector3(0.23f, 0.48f, 0.23f),
                Material("wall", Color.gray));
            Shape("Signal", PrimitiveType.Sphere, props, P(x, z, 1.02f), Vector3.one * 0.43f, Material(material, color, 0.9f));
        }

        private void Sign(string message, Vector3 position, Color color, float size)
        {
            var marker = Marker(message, position, props);
            marker.rotation = Quaternion.Euler(30f, 0, 0);
            var label = marker.gameObject.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.font = font;
            marker.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            label.text = message;
            label.color = color;
            label.characterSize = size;
            label.fontSize = 36;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
        }

        private GameObject Solid(string name, float x, float z, float w, float depth, float height, string material,
            Color color, float? center = null) => Shape(name, PrimitiveType.Cube, world, P(x, z, center ?? height / 2),
            new Vector3(w, height, depth), Material(material, color), true);

        private Material Material(string id, Color color, float glow = 0f)
        {
            if (materials.TryGetValue(id, out Material cached))
                return cached;
            string path = Generated + "/" + id.Replace(" ", "") + ".mat";
            var result = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (result == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) throw new InvalidOperationException("URP Lit shader is missing.");
                result = new Material(shader);
                AssetDatabase.CreateAsset(result, path);
            }
            result.color = color;
            result.SetFloat("_Smoothness", 0.24f);
            if (glow > 0f)
            {
                result.EnableKeyword("_EMISSION");
                result.SetColor("_EmissionColor", color * glow);
            }
            materials.Add(id, result);
            EditorUtility.SetDirty(result);
            return result;
        }

        private static GameObject Shape(string name, PrimitiveType primitive, Transform parent, Vector3 localPoint,
            Vector3 size, Material material, bool solid = false)
        {
            var item = GameObject.CreatePrimitive(primitive);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = localPoint;
            item.transform.localScale = size;
            item.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!solid) UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());
            return item;
        }

        private static Transform Marker(string name, Vector3 position, Transform parent = null)
        {
            var marker = new GameObject(name).transform;
            marker.SetParent(parent, false);
            marker.localPosition = position;
            return marker;
        }

        private static Vector3 P(float x, float z, float y = 0) => new(x, y, z);

        private static void Disable(string name)
        {
            var target = GameObject.Find(name);
            if (target != null) target.SetActive(false);
        }
    }
}
