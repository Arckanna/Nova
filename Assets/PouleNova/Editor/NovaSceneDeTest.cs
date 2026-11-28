// Poule Nova — Outil d'éditeur : fabrique en un clic une scène grise pour essayer les sauts.
// Menu Unity : Poule Nova > Créer la scène de test du saut
// Ce fichier DOIT rester dans un dossier nommé "Editor".

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PouleNova.EditorTools
{
    public static class NovaSceneDeTest
    {
        const string Root = "Assets/PouleNova";
        const string MatFolder = Root + "/Materiaux";
        const string SceneFolder = Root + "/Scenes";

        [MenuItem("Poule Nova/Créer la scène de test du saut")]
        public static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder("Assets", "PouleNova");
            EnsureFolder(Root, "Materiaux");
            EnsureFolder(Root, "Scenes");
            EnsureTag("Nova");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var matSol = Mat("Sol", new Color(0.55f, 0.57f, 0.6f));
            var matMur = Mat("Mur", new Color(0.8f, 0.82f, 0.85f));
            var matPlateforme = Mat("Plateforme", new Color(0.35f, 0.65f, 0.45f));
            var matPlafond = Mat("Plafond", new Color(0.45f, 0.45f, 0.55f));
            var matPlume = Mat("Plume", new Color(0.97f, 0.95f, 0.9f));
            var matBec = Mat("Bec", new Color(1f, 0.6f, 0.1f));
            var matCrete = Mat("Crete", new Color(0.85f, 0.15f, 0.15f));

            var decor = new GameObject("Decor").transform;

            // Sol de 30 x 30 m, dessus à y = 0.
            Box("Sol", decor, new Vector3(0, -0.5f, 0), new Vector3(30, 1, 30), matSol);

            // Murs sur trois côtés (le côté est reste ouvert sur le vide pour tester la chute).
            Box("Mur Nord", decor, new Vector3(0, 1.5f, 15.25f), new Vector3(30.5f, 3, 0.5f), matMur);
            Box("Mur Sud", decor, new Vector3(0, 1.5f, -15.25f), new Vector3(30.5f, 3, 0.5f), matMur);
            Box("Mur Ouest", decor, new Vector3(-15.25f, 1.5f, 0), new Vector3(0.5f, 3, 30), matMur);

            // Escalier de plateformes : 0,5 / 1 / 1,5 / 2 / 2,5 m.
            for (int i = 0; i < 5; i++)
            {
                float h = 0.5f * (i + 1);
                Box($"Marche {h:0.0} m", decor, new Vector3(-8 + i * 2.5f, h * 0.5f, 6), new Vector3(1.5f, h, 1.5f), matPlateforme);
            }

            // Plateformes séparées par des trous de 2, 3 et 4 m (au-dessus du sol : un raté ne coûte rien).
            float x = -10f;
            float[] gaps = { 2f, 3f, 4f };
            Box("Ilot depart", decor, new Vector3(x, 0.5f, -6), new Vector3(2, 1, 2), matPlateforme);
            foreach (float gap in gaps)
            {
                x += 2f + gap;
                Box($"Ilot apres trou {gap} m", decor, new Vector3(x, 0.5f, -6), new Vector3(2, 1, 2), matPlateforme);
            }

            // Couloir étroit (1,2 m) à plafond bas (1,3 m) : test de la caméra et des sauts sous plafond.
            Box("Couloir mur gauche", decor, new Vector3(-12.6f, 0.75f, -12), new Vector3(0.3f, 1.5f, 6), matMur);
            Box("Couloir mur droit", decor, new Vector3(-11.1f, 0.75f, -12), new Vector3(0.3f, 1.5f, 6), matMur);
            Box("Couloir plafond", decor, new Vector3(-11.85f, 1.45f, -12), new Vector3(1.8f, 0.2f, 6), matPlafond);

            // Rampe à 20°.
            var rampe = Box("Rampe 20 degres", decor, new Vector3(6, 0.9f, 8), new Vector3(3, 0.3f, 6), matPlateforme);
            rampe.transform.rotation = Quaternion.Euler(-20f, 0f, 0f);

            // Passerelle au-dessus du vide (côté est) : une chute fait réapparaître au dernier point sûr.
            Box("Passerelle 1", decor, new Vector3(17, -0.25f, 0), new Vector3(3, 0.5f, 2), matPlateforme);
            Box("Passerelle 2", decor, new Vector3(22, 0.25f, 0), new Vector3(2, 0.5f, 2), matPlateforme);
            Box("Passerelle 3", decor, new Vector3(27, 0.75f, 0), new Vector3(2, 0.5f, 2), matPlateforme);

            // Grand bloc pour tester la caméra qui se rapproche contre un mur.
            Box("Pilier", decor, new Vector3(3, 1.5f, -3), new Vector3(1, 3, 1), matMur);

            // --- Nova ---
            var nova = new GameObject("Nova");
            nova.tag = "Nova";
            nova.transform.position = new Vector3(0, 0.05f, 0);
            var cc = nova.AddComponent<CharacterController>();
            cc.height = 0.5f;
            cc.radius = 0.2f;
            cc.center = new Vector3(0, 0.25f, 0);
            cc.stepOffset = 0.15f;
            cc.skinWidth = 0.02f;
            cc.minMoveDistance = 0f;
            cc.slopeLimit = 45f;
            nova.AddComponent<NovaInput>();
            var ctrl = nova.AddComponent<NovaController>();
            nova.AddComponent<NovaSafePoint>();

            // Silhouette provisoire : corps, tête, bec, crête (sans colliders).
            var visuel = new GameObject("Visuel provisoire").transform;
            visuel.SetParent(nova.transform, false);
            Shape(PrimitiveType.Sphere, "Corps", visuel, new Vector3(0, 0.22f, -0.03f), new Vector3(0.36f, 0.32f, 0.44f), matPlume);
            Shape(PrimitiveType.Sphere, "Tete", visuel, new Vector3(0, 0.42f, 0.15f), new Vector3(0.18f, 0.18f, 0.18f), matPlume);
            Shape(PrimitiveType.Cube, "Bec", visuel, new Vector3(0, 0.41f, 0.26f), new Vector3(0.05f, 0.04f, 0.08f), matBec);
            Shape(PrimitiveType.Cube, "Crete", visuel, new Vector3(0, 0.53f, 0.14f), new Vector3(0.03f, 0.07f, 0.1f), matCrete);
            Shape(PrimitiveType.Sphere, "Queue", visuel, new Vector3(0, 0.33f, -0.24f), new Vector3(0.14f, 0.2f, 0.1f), matPlume);

            // --- Caméra ---
            var camGo = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera", typeof(Camera));
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0, 1.2f, -2.5f);
            var novaCam = camGo.AddComponent<NovaCamera>();
            novaCam.target = nova.transform;
            ctrl.cameraTransform = camGo.transform;

            string path = SceneFolder + "/TestSautNova.unity";
            EditorSceneManager.SaveScene(scene, path);
            Selection.activeGameObject = nova;
            Debug.Log($"[Poule Nova] Scène de test créée : {path}. Appuie sur Play.");
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.isStatic = true;
            return go;
        }

        static void Shape(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = m;
        }

        static Material Mat(string name, Color c)
        {
            string path = $"{MatFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            Shader s = null;
            if (GraphicsSettings.currentRenderPipeline != null) s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            m = new Material(s) { color = c };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}")) AssetDatabase.CreateFolder(parent, child);
        }

        static void EnsureTag(string tag)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var tags = so.FindProperty("tags");
            for (int i = 0; i < tags.arraySize; i++)
                if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            so.ApplyModifiedProperties();
        }
    }
}
