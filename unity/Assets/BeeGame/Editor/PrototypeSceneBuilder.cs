using System.IO;
using BeeGame.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeeGame.Editor
{
    /// <summary>
    /// Menu: BeeGame → Build Phase 1 Prototype Scene.
    /// Builds a playable test garden from simple shapes (no art needed yet):
    /// ground, ~90 flowers, a tree with a hive entrance, rocks, wind shelter, sun, bee and camera.
    /// Real art replaces the shapes in Phase 1 step 6.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        private const string Root = "Assets/BeeGame";
        private const string ScenePath = Root + "/Scenes/Phase1Prototype.unity";
        private const string MaterialFolder = Root + "/Materials";

        public const string PrototypeScenePath = ScenePath;

        [MenuItem("BeeGame/Build Phase 1 Prototype Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildScene();
        }

        /// <summary>Builds and saves the prototype scene without any dialogs (used by cloud builds).</summary>
        public static void BuildScene()
        {
            EnsureFolder(Root + "/Scenes");
            EnsureFolder(MaterialFolder);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            float u = WorldScale.UnitsPerMeter;
            var rng = new System.Random(12345);

            // --- Environment, sun, sky --------------------------------------------------
            new GameObject("World Environment").AddComponent<WorldEnvironment>();

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sunGo.AddComponent<SunLight>();
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.55f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.3f, 0.18f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.75f, 0.82f, 0.9f);
            RenderSettings.fogStartDistance = 15f * u;
            RenderSettings.fogEndDistance = 120f * u;

            // --- Ground (40 m × 40 m garden) ----------------------------------------------
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(4f * u, 1f, 4f * u); // a Plane is 10 units wide
            Paint(ground, "Grass", new Color(0.33f, 0.5f, 0.2f));
            ground.AddComponent<Landable>().kind = SurfaceKind.Ground;

            // --- Flowers -------------------------------------------------------------------
            var flowerRoot = new GameObject("Flowers").transform;
            Color[] petalColors =
            {
                new Color(1f, 1f, 1f),        // daisy-white
                new Color(0.98f, 0.85f, 0.15f), // dandelion-yellow
                new Color(0.6f, 0.45f, 0.85f),  // lavender-purple
                new Color(0.95f, 0.55f, 0.75f), // clover-pink
                new Color(0.35f, 0.5f, 0.95f)   // blue
            };
            for (int i = 0; i < 90; i++)
            {
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2);
                float dist = 1.5f + (float)rng.NextDouble() * 13f;
                Vector3 basePos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist) * u;
                float height = 0.12f + (float)rng.NextDouble() * 0.45f;    // metres
                float headRadius = 0.012f + (float)rng.NextDouble() * 0.025f;
                Color color = petalColors[rng.Next(petalColors.Length)];
                CreateFlower(flowerRoot, $"Flower {i:00}", basePos, height, headRadius, color, u);
            }

            // --- Tree with the hive ----------------------------------------------------------
            Vector3 treePos = new Vector3(6f, 0f, 6f) * u;
            var tree = new GameObject("Hive Tree").transform;
            tree.position = treePos;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(tree, false);
            trunk.transform.localScale = new Vector3(0.6f * u, 4f * u, 0.6f * u); // 8 m tall
            trunk.transform.localPosition = new Vector3(0f, 4f * u, 0f);
            Paint(trunk, "Bark", new Color(0.35f, 0.26f, 0.18f));
            trunk.AddComponent<Landable>().kind = SurfaceKind.Bark;

            var canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            canopy.name = "Canopy";
            canopy.transform.SetParent(tree, false);
            canopy.transform.localScale = new Vector3(6f * u, 4.5f * u, 6f * u);
            canopy.transform.localPosition = new Vector3(0f, 9f * u, 0f);
            Paint(canopy, "Leaves", new Color(0.2f, 0.42f, 0.16f));
            canopy.AddComponent<Landable>().kind = SurfaceKind.Plant;

            // Hive entrance: small dark hole on the south-east side, 3 m up (real bees prefer this).
            Vector3 entranceDir = new Vector3(1f, 0f, -1f).normalized;
            var entrance = GameObject.CreatePrimitive(PrimitiveType.Cube);
            entrance.name = "Hive Entrance";
            entrance.transform.SetParent(tree, false);
            entrance.transform.localPosition = new Vector3(0f, 3f * u, 0f) + entranceDir * 0.3f * u;
            entrance.transform.localRotation = Quaternion.LookRotation(entranceDir);
            entrance.transform.localScale = new Vector3(0.05f * u, 0.03f * u, 0.01f * u);
            Paint(entrance, "Entrance", new Color(0.05f, 0.04f, 0.03f));
            entrance.AddComponent<Landable>().kind = SurfaceKind.Hive;

            var shelter = new GameObject("Wind Shelter (tree)");
            shelter.transform.SetParent(tree, false);
            shelter.transform.localPosition = new Vector3(0f, 3f * u, 0f);
            var shelterBox = shelter.AddComponent<BoxCollider>();
            shelterBox.size = new Vector3(5f * u, 6f * u, 5f * u);
            shelterBox.isTrigger = true;
            shelter.AddComponent<WindShelter>().shelter = 0.6f;

            // --- Rocks and a puddle --------------------------------------------------------
            var rocks = new GameObject("Rocks").transform;
            for (int i = 0; i < 8; i++)
            {
                var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                rock.name = $"Rock {i}";
                rock.transform.SetParent(rocks, false);
                float a = (float)(rng.NextDouble() * Mathf.PI * 2);
                float d = 3f + (float)rng.NextDouble() * 12f;
                float s = 0.1f + (float)rng.NextDouble() * 0.4f;
                rock.transform.position = new Vector3(Mathf.Cos(a) * d, s * 0.25f, Mathf.Sin(a) * d) * u;
                rock.transform.localScale = new Vector3(s, s * 0.6f, s * 0.8f) * u;
                Paint(rock, "Rock", new Color(0.5f, 0.5f, 0.48f));
                rock.AddComponent<Landable>().kind = SurfaceKind.Rock;
            }

            var puddle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            puddle.name = "Puddle";
            puddle.transform.position = new Vector3(-5f, 0.002f, 4f) * u;
            puddle.transform.localScale = new Vector3(1.2f * u, 0.002f * u, 0.8f * u);
            Paint(puddle, "Water", new Color(0.25f, 0.4f, 0.55f));
            UseFlatBoxCollider(puddle);
            puddle.AddComponent<Landable>().kind = SurfaceKind.Water;

            // --- Bee ---------------------------------------------------------------------
            BeeController bee = CreateBee(new Vector3(0f, 0.05f, 0f) * u, u);

            // --- Camera ------------------------------------------------------------------
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 1500f;
            cam.fieldOfView = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.76f, 0.92f);
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<BeeCamera>();
            follow.target = bee;
            camGo.transform.position = bee.transform.position + new Vector3(0f, 0.3f, -1f);

            Selection.activeGameObject = bee.gameObject;
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            Debug.Log($"[BeeGame] Prototype scene saved to {ScenePath}. Press Play. Keys: W/S speed, A/D turn, Space/Shift climb, F take off/land.");
        }

        private static void CreateFlower(Transform parent, string name, Vector3 basePos, float heightM, float headRadiusM, Color color, float u)
        {
            var flower = new GameObject(name).transform;
            flower.SetParent(parent, false);
            flower.position = basePos;

            var stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stem.name = "Stem";
            stem.transform.SetParent(flower, false);
            stem.transform.localScale = new Vector3(0.004f * u, heightM * 0.5f * u, 0.004f * u);
            stem.transform.localPosition = new Vector3(0f, heightM * 0.5f * u, 0f);
            Paint(stem, "Stem", new Color(0.25f, 0.55f, 0.2f));
            stem.AddComponent<Landable>().kind = SurfaceKind.Plant;

            var head = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            head.name = "Blossom";
            head.transform.SetParent(flower, false);
            head.transform.localScale = new Vector3(headRadiusM * 2f * u, 0.002f * u, headRadiusM * 2f * u);
            head.transform.localPosition = new Vector3(0f, heightM * u, 0f);
            Paint(head, $"Petal {ColorUtility.ToHtmlStringRGB(color)}", color);
            UseFlatBoxCollider(head);
            head.AddComponent<Landable>().kind = SurfaceKind.Flower;

            var centre = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            centre.name = "Centre";
            centre.transform.SetParent(head.transform, false);
            centre.transform.localScale = new Vector3(0.35f, 1.5f, 0.35f);
            centre.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            Object.DestroyImmediate(centre.GetComponent<Collider>());
            Paint(centre, "Flower Centre", new Color(0.95f, 0.7f, 0.1f));
        }

        private static BeeController CreateBee(Vector3 position, float u)
        {
            var root = new GameObject("Bee");
            root.transform.position = position;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);       // lie along the forward axis
            body.transform.localScale = new Vector3(0.0055f * u, 0.0065f * u, 0.0055f * u); // ~13 mm long
            Paint(body, "Bee Body", new Color(0.85f, 0.6f, 0.1f));

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            Object.DestroyImmediate(head.GetComponent<Collider>());
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.0005f * u, 0.0068f * u);
            head.transform.localScale = Vector3.one * 0.0045f * u;
            Paint(head, "Bee Head", new Color(0.12f, 0.1f, 0.08f));

            Transform leftWing = CreateWing(root.transform, "Left Wing", -1f, u);
            Transform rightWing = CreateWing(root.transform, "Right Wing", 1f, u);

            root.AddComponent<BeeInput>();
            var controller = root.AddComponent<BeeController>();
            var wings = root.AddComponent<BeeWings>();
            wings.bee = controller;
            wings.leftWing = leftWing;
            wings.rightWing = rightWing;
            root.AddComponent<BeeDebugHud>().bee = controller;
            return controller;
        }

        private static Transform CreateWing(Transform parent, string name, float side, float u)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = new Vector3(side * 0.0015f * u, 0.0025f * u, 0.002f * u);

            var wing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wing.name = "Membrane";
            Object.DestroyImmediate(wing.GetComponent<Collider>());
            wing.transform.SetParent(pivot, false);
            wing.transform.localPosition = new Vector3(side * 0.0045f * u, 0f, -0.001f * u);
            wing.transform.localScale = new Vector3(0.009f * u, 0.0002f * u, 0.004f * u);
            Paint(wing, "Wing", new Color(0.85f, 0.9f, 1f, 0.35f), transparent: true);
            return pivot;
        }

        /// <summary>
        /// A flattened cylinder's default capsule collider turns into a ball; use a thin box instead
        /// so landing on a blossom or puddle feels flat.
        /// </summary>
        private static void UseFlatBoxCollider(GameObject go)
        {
            var capsule = go.GetComponent<CapsuleCollider>();
            if (capsule != null) Object.DestroyImmediate(capsule);
            go.AddComponent<BoxCollider>();
        }

        // --- Materials (saved as assets so the scene keeps them) ---------------------------

        private static void Paint(GameObject go, string materialName, Color color, bool transparent = false)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = GetMaterial(materialName, color, transparent);
        }

        private static Material GetMaterial(string name, Color color, bool transparent)
        {
            string safe = string.Join("_", name.Split(Path.GetInvalidFileNameChars()));
            string path = $"{MaterialFolder}/{safe}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader) { name = safe };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.2f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.2f);
            if (transparent) MakeTransparent(mat);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void MakeTransparent(Material mat)
        {
            if (mat.HasProperty("_Surface"))
            {
                // URP Lit
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else if (mat.HasProperty("_Mode"))
            {
                // Built-in Standard
                mat.SetFloat("_Mode", 3f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
