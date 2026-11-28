// Poule Nova — Outil d'éditeur : construit en un clic la maquette grise du prototype
// (serre, couloir central, coin du mess) et prépare le projet (URP, nom du produit, scène de build).
//
// Menu Unity : Poule Nova > Construire la maquette grise
// Ce fichier DOIT rester dans un dossier nommé "Editor".
//
// Repères (1 unité = 1 mètre, y = 0 au niveau du sol, +Z = nord) :
//   Serre        x -8 → 8,  z 0 → 12,  plafond 4,5 m
//   Couloir      x -1,5 → 1,5, z 12 → 24, plafond 2,8 m
//   Coin du mess x -6 → 6,  z 24 → 33, plafond 3 m
// Nova mesure environ 0,5 m : tout est à l'échelle humaine, vu "à hauteur de poule".
// Relancer le menu reconstruit la scène de zéro : ne modifie pas la scène générée à la main,
// modifie plutôt ce script (ou duplique la scène sous un autre nom avant d'y travailler).

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PouleNova.EditorTools
{
    public static class MaquetteGrise
    {
        const string Racine = "Assets/PouleNova";
        const string DossierMat = Racine + "/Materiaux/Maquette";
        const string DossierRendu = Racine + "/Rendu";
        const string CheminScene = Racine + "/Scenes/Maquette_Serre_Couloir_Mess.unity";

        const float Ep = 0.3f; // épaisseur des murs

        static Dictionary<string, Material> _mats;

        // ------------------------------------------------------------------ Menu

        [MenuItem("Poule Nova/Construire la maquette grise", priority = 0)]
        public static void Construire()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(CheminScene) != null &&
                !EditorUtility.DisplayDialog("Poule Nova",
                    "La maquette existe déjà. La reconstruire ? (la scène sera écrasée)", "Reconstruire", "Annuler"))
                return;

            AssurerDossier(Racine + "/Materiaux");
            AssurerDossier(DossierMat);
            AssurerDossier(DossierRendu);
            AssurerDossier(Racine + "/Scenes");

            PreparerProjet();
            CreerMateriaux();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ReglerAmbiance();

            var env = new GameObject("Environnement").transform;
            ConstruireExterieur(Groupe("Exterieur", env));
            ConstruireSerre(Groupe("Serre", env));
            ConstruireCouloir(Groupe("Couloir", env));
            ConstruireMess(Groupe("Mess", env));

            var personnages = new GameObject("Personnages").transform;
            CreerIngenieur(personnages, new Vector3(5.4f, 0f, 11.25f), 180f);

            var nova = CreerNova(new Vector3(-6.3f, 0.05f, 1.8f), 45f);
            CreerCamera(nova);

            EditorSceneManager.SaveScene(scene, CheminScene);
            AjouterAuBuild(CheminScene);
            Selection.activeGameObject = nova;
            Debug.Log($"[Poule Nova] Maquette grise construite : {CheminScene}. Appuie sur Play.");
        }

        // ------------------------------------------------------------------ Projet

        static void PreparerProjet()
        {
            PlayerSettings.companyName = "Poule Nova";
            PlayerSettings.productName = "Poule Nova";

            // Rendu URP : si aucun pipeline n'est affecté (projet créé sans le modèle "Universal 3D"),
            // on crée un asset URP minimal et on l'active.
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset))
            {
                string cheminAsset = DossierRendu + "/PouleNova_URP.asset";
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(cheminAsset);
                if (asset == null)
                {
                    var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, DossierRendu + "/PouleNova_URP_Renderer.asset");
                    asset = UniversalRenderPipelineAsset.Create(renderer);
                    AssetDatabase.CreateAsset(asset, cheminAsset);
                    AssetDatabase.SaveAssets();
                }
                GraphicsSettings.defaultRenderPipeline = asset;
                Debug.Log("[Poule Nova] URP activé avec " + cheminAsset);
            }

            // Nouvel Input System : vérifie le réglage "Active Input Handling".
            var reglages = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (reglages != null && reglages.Length > 0)
            {
                var so = new SerializedObject(reglages[0]);
                var prop = so.FindProperty("activeInputHandler");
                // 0 = ancien système seulement, 1 = Input System seulement, 2 = les deux
                if (prop != null && prop.intValue == 0)
                {
                    prop.intValue = 2;
                    so.ApplyModifiedProperties();
                    EditorUtility.DisplayDialog("Poule Nova",
                        "Le nouvel Input System vient d'être activé (réglage « Both »). " +
                        "Ferme et rouvre Unity pour qu'il soit pris en compte.", "OK");
                }
            }

            AssurerTag("Nova");
        }

        static void AjouterAuBuild(string chemin)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != chemin).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(chemin, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ------------------------------------------------------------------ Matériaux

        static void CreerMateriaux()
        {
            _mats = new Dictionary<string, Material>();
            Mat("Sol", new Color(0.42f, 0.44f, 0.47f));
            Mat("Mur", new Color(0.74f, 0.76f, 0.79f));
            Mat("Plafond", new Color(0.58f, 0.6f, 0.63f));
            Mat("Metal", new Color(0.55f, 0.58f, 0.62f), metal: 0.7f, lisse: 0.55f);
            Mat("Bac", new Color(0.86f, 0.87f, 0.89f));
            Mat("Vegetal", new Color(0.36f, 0.62f, 0.32f));
            Mat("Nid", new Color(0.78f, 0.64f, 0.38f));
            Mat("Accessoire", new Color(0.95f, 0.72f, 0.2f));      // objets clés du prototype
            Mat("PorteFermee", new Color(0.33f, 0.37f, 0.45f));
            Mat("Regolithe", new Color(0.4f, 0.4f, 0.39f));
            Mat("Panneau", new Color(0.25f, 0.3f, 0.38f));
            Mat("Plume", new Color(0.97f, 0.95f, 0.9f));
            Mat("Bec", new Color(1f, 0.6f, 0.1f));
            Mat("Crete", new Color(0.85f, 0.15f, 0.15f));
            Mat("Combinaison", new Color(0.36f, 0.47f, 0.72f));
            Mat("Peau", new Color(0.86f, 0.7f, 0.58f));
            Mat("LampeCulture", new Color(0.9f, 0.6f, 0.95f), emission: 2.5f);   // LED horticoles roses
            Mat("LampeChaude", new Color(1f, 0.85f, 0.65f), emission: 2f);
            Mat("LampeFroide", new Color(0.85f, 0.92f, 1f), emission: 1.6f);
            Mat("Terre", new Color(0.25f, 0.48f, 0.9f), emission: 0.6f);
            MatVerre("Verre", new Color(0.75f, 0.88f, 1f, 0.15f));
        }

        static Material Mat(string nom, Color c, float metal = 0f, float lisse = 0.3f, float emission = 0f)
        {
            string chemin = $"{DossierMat}/{nom}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            bool nouveau = m == null;
            if (nouveau)
            {
                var s = Shader.Find("Universal Render Pipeline/Lit");
                if (s == null) s = Shader.Find("Standard");
                m = new Material(s);
            }
            m.color = c;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", lisse);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (nouveau) AssetDatabase.CreateAsset(m, chemin);
            else EditorUtility.SetDirty(m);
            _mats[nom] = m;
            return m;
        }

        static void MatVerre(string nom, Color c)
        {
            var m = Mat(nom, c, lisse: 0.95f);
            // Surface transparente URP
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        // ------------------------------------------------------------------ Ambiance

        static void ReglerAmbiance()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.2f, 0.21f, 0.25f);

            // Soleil rasant : la Lune n'a pas d'atmosphère, la lumière est dure et blanche.
            var soleil = new GameObject("Soleil").AddComponent<Light>();
            soleil.type = LightType.Directional;
            soleil.color = new Color(1f, 0.98f, 0.95f);
            soleil.intensity = 2f;
            soleil.shadows = LightShadows.Soft;
            soleil.transform.rotation = Quaternion.Euler(18f, -35f, 0f);
            RenderSettings.sun = soleil;
        }

        // ------------------------------------------------------------------ Extérieur

        static void ConstruireExterieur(Transform p)
        {
            // Sol lunaire sous les modules (les modules sont sur pilotis, plancher à y = 0).
            BoiteMinMax("Regolithe", p, new Vector3(-300, -1.5f, -300), new Vector3(300, -0.6f, 300), "Regolithe");

            // Quelques cratères (sphères aplaties) et rochers pour les vues par les hublots.
            var alea = new System.Random(7);
            for (int i = 0; i < 40; i++)
            {
                float ang = (float)alea.NextDouble() * Mathf.PI * 2f;
                float dist = 25f + (float)alea.NextDouble() * 150f;
                float taille = 2f + (float)alea.NextDouble() * 14f;
                var pos = new Vector3(Mathf.Cos(ang) * dist, -0.6f, 6f + Mathf.Sin(ang) * dist);
                Forme(PrimitiveType.Sphere, "Cratere", p, pos, new Vector3(taille, taille * 0.12f, taille), "Regolithe", collision: false);
            }

            // La Terre, visible par le hublot nord du mess et par celui de la serre.
            Forme(PrimitiveType.Sphere, "Terre", p, new Vector3(60f, 110f, 420f), Vector3.one * 45f, "Terre", collision: false, statique: false);
        }

        // ------------------------------------------------------------------ Serre

        static void ConstruireSerre(Transform p)
        {
            const float x0 = -8f, x1 = 8f, z0 = 0f, z1 = 12f, h = 4.5f;
            Dalle("Sol", p, x0, x1, z0, z1, 0f, "Sol");
            Dalle("Plafond", p, x0, x1, z0, z1, h, "Plafond");

            MurX("Mur sud", p, z0, x0, x1, h, "Mur", Hublot(0f, 3f, 1.1f, 2.6f));
            MurX("Mur nord", p, z1, x0, x1, h, "Mur", Porte(0f, 2.4f, 2.6f));
            MurZ("Mur ouest", p, x0, z0, z1, h, "Mur");
            MurZ("Mur est", p, x1, z0, z1, h, "Mur", Hublot(6f, 4f, 1.0f, 3.0f));

            // Bacs hydroponiques : quatre rangées, allée centrale de 6 m vers le couloir.
            var bacs = Groupe("Bacs hydroponiques", p);
            float[] rangees = { -6.2f, -3.6f, 3.6f, 6.2f };
            var alea = new System.Random(42);
            foreach (float x in rangees)
            {
                var rangee = Groupe($"Rangee x={x}", bacs);
                BoiteMinMax("Pied", rangee, new Vector3(x - 0.45f, 0f, 3.1f), new Vector3(x + 0.45f, 0.6f, 9.4f), "Metal");
                BoiteMinMax("Bac", rangee, new Vector3(x - 0.55f, 0.6f, 3f), new Vector3(x + 0.55f, 0.8f, 9.5f), "Bac");
                // Plantes sans collision : Nova peut se faufiler dans le feuillage.
                for (float z = 3.4f; z < 9.3f; z += 0.65f)
                {
                    float ph = 0.2f + (float)alea.NextDouble() * 0.35f;
                    float dx = ((float)alea.NextDouble() - 0.5f) * 0.4f;
                    Forme(PrimitiveType.Sphere, "Plante", rangee, new Vector3(x + dx, 0.8f + ph * 0.5f, z),
                        new Vector3(0.38f, ph, 0.38f), "Vegetal", collision: false);
                }
                // Rampe de LED horticoles suspendue.
                BoiteMinMax("Lampe de culture", rangee, new Vector3(x - 0.2f, 2.6f, 3.2f), new Vector3(x + 0.2f, 2.66f, 9.3f), "LampeCulture", collision: false);
                BoiteMinMax("Suspente A", rangee, new Vector3(x - 0.01f, 2.66f, 3.5f), new Vector3(x + 0.01f, h, 3.52f), "Metal", collision: false);
                BoiteMinMax("Suspente B", rangee, new Vector3(x - 0.01f, 2.66f, 9.0f), new Vector3(x + 0.01f, h, 9.02f), "Metal", collision: false);
            }

            var lumieres = Groupe("Lumieres", p);
            Lumiere("Culture ouest sud", lumieres, new Vector3(-4.9f, 3.4f, 4.5f), new Color(1f, 0.82f, 0.95f), 2.5f, 8f);
            Lumiere("Culture ouest nord", lumieres, new Vector3(-4.9f, 3.4f, 8.5f), new Color(1f, 0.82f, 0.95f), 2.5f, 8f);
            Lumiere("Culture est sud", lumieres, new Vector3(4.9f, 3.4f, 4.5f), new Color(1f, 0.82f, 0.95f), 2.5f, 8f);
            Lumiere("Culture est nord", lumieres, new Vector3(4.9f, 3.4f, 8.5f), new Color(1f, 0.82f, 0.95f), 2.5f, 8f);
            Lumiere("Allee", lumieres, new Vector3(0f, 4f, 6f), new Color(1f, 0.93f, 0.85f), 2f, 10f);

            // Coin du nid (sud-ouest) : point de départ de Nova (chapitre 1).
            var nid = Groupe("Coin du nid", p);
            BoiteMinMax("Caisse du nid", nid, new Vector3(-7.85f, 0f, 0.15f), new Vector3(-6.9f, 0.3f, 1.3f), "Metal");
            Forme(PrimitiveType.Cylinder, "Nid", nid, new Vector3(-7.35f, 0.34f, 0.72f), new Vector3(0.7f, 0.04f, 0.7f), "Nid");
            Forme(PrimitiveType.Sphere, "Bord du nid", nid, new Vector3(-7.35f, 0.37f, 0.72f), new Vector3(0.75f, 0.12f, 0.75f), "Nid", collision: false);
            Repere("Repere_Nid", nid, new Vector3(-7.35f, 0.4f, 0.72f));

            // Petit parcours vers le perchoir (chapitre 1) : caisse basse, caisse haute, perchoir.
            var parcours = Groupe("Parcours du perchoir", p);
            BoiteMinMax("Caisse basse (0,4 m)", parcours, new Vector3(-5.2f, 0f, 0.6f), new Vector3(-4.4f, 0.4f, 1.6f), "Metal");
            BoiteMinMax("Caisse haute (0,9 m)", parcours, new Vector3(-3.9f, 0f, 0.6f), new Vector3(-3.1f, 0.9f, 1.6f), "Metal");
            BoiteMinMax("Poteau gauche", parcours, new Vector3(-2.75f, 0f, 1.0f), new Vector3(-2.65f, 1.4f, 1.1f), "Metal");
            BoiteMinMax("Poteau droit", parcours, new Vector3(-1.45f, 0f, 1.0f), new Vector3(-1.35f, 1.4f, 1.1f), "Metal");
            BoiteMinMax("Perchoir (1,4 m)", parcours, new Vector3(-2.8f, 1.4f, 0.85f), new Vector3(-1.3f, 1.48f, 1.25f), "Accessoire");
            Repere("Repere_Perchoir", parcours, new Vector3(-2.05f, 1.5f, 1.05f));

            // Étagère escaladable contre le mur sud (côté est).
            var etagere = Groupe("Etagere", p);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.5f * (i + 1);
                BoiteMinMax($"Tablette {y:0.0} m", etagere, new Vector3(3f, y - 0.04f, 0.15f), new Vector3(7f, y, 0.65f), "Metal");
            }
            BoiteMinMax("Montant ouest", etagere, new Vector3(2.95f, 0f, 0.15f), new Vector3(3.05f, 1.6f, 0.65f), "Metal");
            BoiteMinMax("Montant est", etagere, new Vector3(6.95f, 0f, 0.15f), new Vector3(7.05f, 1.6f, 0.65f), "Metal");

            // Coin de l'ingénieur (chapitre 2, confidence) : banc au fond nord-est, à l'écart.
            var coin = Groupe("Coin de l'ingenieur", p);
            BoiteMinMax("Banc", coin, new Vector3(4.2f, 0.4f, 10.9f), new Vector3(6.6f, 0.46f, 11.6f), "Metal");
            BoiteMinMax("Pied du banc ouest", coin, new Vector3(4.3f, 0f, 11f), new Vector3(4.4f, 0.4f, 11.5f), "Metal");
            BoiteMinMax("Pied du banc est", coin, new Vector3(6.4f, 0f, 11f), new Vector3(6.5f, 0.4f, 11.5f), "Metal");
            BoiteMinMax("Boite de graines", coin, new Vector3(4.4f, 0.46f, 11.1f), new Vector3(4.7f, 0.58f, 11.35f), "Accessoire");
            Forme(PrimitiveType.Cylinder, "Reservoir d'eau", coin, new Vector3(7.25f, 0.8f, 11.25f), new Vector3(0.9f, 0.8f, 0.9f), "Metal");
            Repere("Repere_Confidence", coin, new Vector3(5.4f, 0.05f, 10.4f));

            // Deux panneaux facultatifs inspirés du prologue (abeilles, serre terrestre).
            var panneaux = Groupe("Panneaux du prologue (facultatifs)", p);
            BoiteMinMax("Panneau_Abeilles", panneaux, new Vector3(-7.85f, 0.9f, 9.6f), new Vector3(-7.8f, 2.1f, 10.8f), "Panneau", collision: false);
            BoiteMinMax("Panneau_SerreTerrestre", panneaux, new Vector3(-7.85f, 0.9f, 7.6f), new Vector3(-7.8f, 2.1f, 8.8f), "Panneau", collision: false);
        }

        // ------------------------------------------------------------------ Couloir

        static void ConstruireCouloir(Transform p)
        {
            const float x0 = -1.5f, x1 = 1.5f, z0 = 12f, z1 = 24f, h = 2.8f;
            // Le sol du couloir s'arrête au ras des sols voisins (pas de recouvrement qui scintille).
            Dalle("Sol", p, x0, x1, z0 + Ep, z1 - Ep, 0f, "Sol");
            Dalle("Plafond", p, x0, x1, z0, z1, h, "Plafond");

            // Mur ouest : porte de l'atelier (fermée pour le prototype).
            MurZ("Mur ouest", p, x0, z0 + Ep / 2, z1 - Ep / 2, h, "Mur", Porte(19f, 1.4f, 2.2f));
            BoiteMinMax("Porte atelier (fermee)", p, new Vector3(x0 - 0.05f, 0f, 18.3f), new Vector3(x0 + 0.05f, 2.2f, 19.7f), "PorteFermee");
            // Mur est : hublot bas, à hauteur de poule, et porte du poste de commande (fermée).
            MurZ("Mur est", p, x1, z0 + Ep / 2, z1 - Ep / 2, h, "Mur", Hublot(15.5f, 1.2f, 0.25f, 1.3f), Porte(21f, 1.4f, 2.2f));
            BoiteMinMax("Porte poste de commande (fermee)", p, new Vector3(x1 - 0.05f, 0f, 20.3f), new Vector3(x1 + 0.05f, 2.2f, 21.7f), "PorteFermee");

            // Encadrements des sas aux deux extrémités.
            Encadrement("Sas serre", p, z0, 2.4f, 2.6f);
            Encadrement("Sas mess", p, z1, 2.4f, 2.6f);

            // Petits obstacles : une goulotte de câbles à enjamber et des caisses de rangement.
            BoiteMinMax("Goulotte de cables", p, new Vector3(x0, 0f, 17.4f), new Vector3(-0.2f, 0.2f, 17.7f), "Metal");
            BoiteMinMax("Caisse de rangement", p, new Vector3(0.6f, 0f, 13.0f), new Vector3(1.4f, 0.6f, 14.0f), "Metal");
            BoiteMinMax("Petite caisse", p, new Vector3(0.75f, 0.6f, 13.2f), new Vector3(1.25f, 0.95f, 13.7f), "Metal");
            BoiteMinMax("Main courante ouest", p, new Vector3(x0 + 0.15f, 0.95f, z0 + 0.4f), new Vector3(x0 + 0.2f, 1.0f, 18.0f), "Metal", collision: false);

            BoiteMinMax("Bandeau lumineux", p, new Vector3(-0.15f, h - 0.04f, z0 + 0.5f), new Vector3(0.15f, h, z1 - 0.5f), "LampeFroide", collision: false);
            var lumieres = Groupe("Lumieres", p);
            Lumiere("Couloir sud", lumieres, new Vector3(0f, 2.5f, 15f), new Color(0.88f, 0.94f, 1f), 1.6f, 7f);
            Lumiere("Couloir nord", lumieres, new Vector3(0f, 2.5f, 21f), new Color(0.88f, 0.94f, 1f), 1.6f, 7f);
        }

        // ------------------------------------------------------------------ Mess

        static void ConstruireMess(Transform p)
        {
            const float x0 = -6f, x1 = 6f, z0 = 24f, z1 = 33f, h = 3f;
            Dalle("Sol", p, x0, x1, z0, z1, 0f, "Sol");
            Dalle("Plafond", p, x0, x1, z0, z1, h, "Plafond");
            MurX("Mur sud", p, z0, x0, x1, h, "Mur", Porte(0f, 2.4f, 2.6f));
            MurX("Mur nord", p, z1, x0, x1, h, "Mur", Hublot(0f, 5f, 0.9f, 2.3f));
            MurZ("Mur ouest", p, x0, z0, z1, h, "Mur");
            MurZ("Mur est", p, x1, z0, z1, h, "Mur");

            // Longue table métallique (plateau à 0,78 m) avec sa poutre de support centrale.
            var table = Groupe("Table", p);
            BoiteMinMax("Plateau", table, new Vector3(-2.5f, 0.72f, 27.9f), new Vector3(2.5f, 0.78f, 29.1f), "Metal");
            BoiteMinMax("Pied ouest", table, new Vector3(-2.0f, 0f, 28.2f), new Vector3(-1.85f, 0.72f, 28.8f), "Metal");
            BoiteMinMax("Pied est", table, new Vector3(1.85f, 0f, 28.2f), new Vector3(2.0f, 0.72f, 28.8f), "Metal");
            BoiteMinMax("Support de la table", table, new Vector3(-2.0f, 0.25f, 28.42f), new Vector3(2.45f, 0.33f, 28.58f), "Metal");

            // Chaises magnétiques : trois de chaque côté. La place de l'ingénieur est au sud, à l'est.
            var chaises = Groupe("Chaises", p);
            float[] xs = { -1.6f, 0f, 1.6f };
            foreach (float x in xs)
            {
                Chaise(x == 1.6f ? "PlaceIngenieur" : $"Chaise sud x={x}", chaises, new Vector3(x, 0f, 27.3f), true);
                Chaise($"Chaise nord x={x}", chaises, new Vector3(x, 0f, 29.7f), false);
            }

            // La petite chaise de Nova, boulonnée au support de la table, à côté de l'ingénieur.
            // Assise à 0,45 m (à la demande du fil de la scène de la chaise), mini-gamelle intégrée.
            var cn = Groupe("ChaiseDeNova", chaises);
            cn.position = new Vector3(2.35f, 0f, 27.55f);
            BoiteMinMax("Bras de fixation", cn, new Vector3(-0.04f, 0.25f, 0.12f), new Vector3(0.04f, 0.33f, 0.95f), "Metal", local: true);
            BoiteMinMax("Pied", cn, new Vector3(-0.03f, 0f, -0.03f), new Vector3(0.03f, 0.41f, 0.03f), "Metal", local: true);
            BoiteMinMax("Assise", cn, new Vector3(-0.17f, 0.41f, -0.17f), new Vector3(0.17f, 0.45f, 0.17f), "Accessoire", local: true);
            BoiteMinMax("Dossier", cn, new Vector3(-0.17f, 0.45f, -0.19f), new Vector3(0.17f, 0.65f, -0.16f), "Accessoire", local: true);
            Forme(PrimitiveType.Cylinder, "Mini-gamelle", cn, new Vector3(0f, 0.04f, 0.2f), new Vector3(0.16f, 0.03f, 0.16f), "Metal", local: true);
            Repere("Repere_ChaiseDeNova", cn, new Vector3(0f, 0.46f, 0f), local: true);

            // Le coin cuisine contre le mur est.
            var cuisine = Groupe("Cuisine", p);
            BoiteMinMax("Plan de travail", cuisine, new Vector3(5.2f, 0f, 25f), new Vector3(5.85f, 0.92f, 30f), "Bac");
            BoiteMinMax("Placards hauts", cuisine, new Vector3(5.45f, 1.6f, 25f), new Vector3(5.85f, 2.3f, 30f), "Metal");
            BoiteMinMax("Rehydrateur", cuisine, new Vector3(5.2f, 0f, 30.4f), new Vector3(5.85f, 1.8f, 31.4f), "Metal");

            // Bol métallique de Nova, dans un coin du module de vie.
            Forme(PrimitiveType.Cylinder, "Bol de Nova", p, new Vector3(-5.4f, 0.04f, 32.4f), new Vector3(0.22f, 0.04f, 0.22f), "Metal");

            // Le premier œuf conservé sous cloche (élément de décor).
            var oeuf = Groupe("Premier oeuf sous cloche", p);
            BoiteMinMax("Socle", oeuf, new Vector3(-3.4f, 0f, 32.3f), new Vector3(-3.0f, 1.0f, 32.7f), "Metal");
            Forme(PrimitiveType.Sphere, "Oeuf", oeuf, new Vector3(-3.2f, 1.04f, 32.5f), new Vector3(0.05f, 0.065f, 0.05f), "Plume", collision: false);
            Forme(PrimitiveType.Cylinder, "Cloche", oeuf, new Vector3(-3.2f, 1.1f, 32.5f), new Vector3(0.2f, 0.1f, 0.2f), "Verre");

            BoiteMinMax("Plafonnier", p, new Vector3(-2f, h - 0.04f, 28.2f), new Vector3(2f, h, 28.8f), "LampeChaude", collision: false);
            var lumieres = Groupe("Lumieres", p);
            Lumiere("Table ouest", lumieres, new Vector3(-2.5f, 2.6f, 28.5f), new Color(1f, 0.84f, 0.65f), 2.2f, 7f);
            Lumiere("Table est", lumieres, new Vector3(2.5f, 2.6f, 28.5f), new Color(1f, 0.84f, 0.65f), 2.2f, 7f);
            Lumiere("Cuisine", lumieres, new Vector3(4.5f, 2.6f, 31.5f), new Color(1f, 0.88f, 0.72f), 1.5f, 6f);
        }

        static void Chaise(string nom, Transform parent, Vector3 pos, bool dosAuSud)
        {
            var c = Groupe(nom, parent);
            c.position = pos;
            float dos = dosAuSud ? -1f : 1f;
            BoiteMinMax("Pied", c, new Vector3(-0.04f, 0f, -0.04f), new Vector3(0.04f, 0.42f, 0.04f), "Metal", local: true);
            BoiteMinMax("Assise", c, new Vector3(-0.23f, 0.42f, -0.23f), new Vector3(0.23f, 0.48f, 0.23f), "Metal", local: true);
            var a = new Vector3(-0.23f, 0.48f, 0.2f * dos);
            var b = new Vector3(0.23f, 0.95f, 0.24f * dos);
            BoiteMinMax("Dossier", c, Vector3.Min(a, b), Vector3.Max(a, b), "Metal", local: true);
        }

        // ------------------------------------------------------------------ Personnages

        static void CreerIngenieur(Transform parent, Vector3 pos, float lacet)
        {
            // Silhouette provisoire d'un humain assis (1,8 m debout). Seul le torse a une collision.
            var ing = new GameObject("Ingenieur_provisoire").transform;
            ing.SetParent(parent, false);
            ing.SetPositionAndRotation(pos, Quaternion.Euler(0f, lacet, 0f));
            Forme(PrimitiveType.Capsule, "Torse", ing, new Vector3(0f, 0.86f, -0.05f), new Vector3(0.45f, 0.38f, 0.32f), "Combinaison", local: true);
            Forme(PrimitiveType.Cube, "Cuisses", ing, new Vector3(0f, 0.53f, 0.22f), new Vector3(0.36f, 0.14f, 0.5f), "Combinaison", collision: false, local: true);
            Forme(PrimitiveType.Cube, "Jambes", ing, new Vector3(0f, 0.25f, 0.45f), new Vector3(0.32f, 0.5f, 0.13f), "Combinaison", collision: false, local: true);
            var tete = Groupe("Tete", ing);
            tete.localPosition = new Vector3(0f, 1.38f, -0.03f);
            Forme(PrimitiveType.Sphere, "Visage", tete, Vector3.zero, Vector3.one * 0.24f, "Peau", collision: false, local: true);
            Forme(PrimitiveType.Cube, "Nez (sens du regard)", tete, new Vector3(0f, 0f, 0.12f), new Vector3(0.04f, 0.05f, 0.05f), "Peau", collision: false, local: true);
            // Pas de "static" : la tête doit pouvoir se tourner vers Nova en jeu.
            foreach (var t in ing.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
        }

        static GameObject CreerNova(Vector3 pos, float lacet)
        {
            // Même gabarit que la scène de test du saut (fil "sauts en faible gravité").
            var nova = new GameObject("Nova");
            nova.tag = "Nova";
            nova.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, lacet, 0f));
            var cc = nova.AddComponent<CharacterController>();
            cc.height = 0.5f;
            cc.radius = 0.2f;
            cc.center = new Vector3(0f, 0.25f, 0f);
            cc.stepOffset = 0.15f;
            cc.skinWidth = 0.02f;
            cc.minMoveDistance = 0f;
            cc.slopeLimit = 45f;
            nova.AddComponent<NovaInput>();
            nova.AddComponent<NovaController>();
            nova.AddComponent<NovaSafePoint>();

            var v = Groupe("Visuel provisoire", nova.transform);
            Forme(PrimitiveType.Sphere, "Corps", v, new Vector3(0f, 0.22f, -0.03f), new Vector3(0.36f, 0.32f, 0.44f), "Plume", collision: false, local: true);
            Forme(PrimitiveType.Sphere, "Tete", v, new Vector3(0f, 0.42f, 0.15f), Vector3.one * 0.18f, "Plume", collision: false, local: true);
            Forme(PrimitiveType.Cube, "Bec", v, new Vector3(0f, 0.41f, 0.26f), new Vector3(0.05f, 0.04f, 0.08f), "Bec", collision: false, local: true);
            Forme(PrimitiveType.Cube, "Crete", v, new Vector3(0f, 0.53f, 0.14f), new Vector3(0.03f, 0.07f, 0.1f), "Crete", collision: false, local: true);
            Forme(PrimitiveType.Sphere, "Queue", v, new Vector3(0f, 0.33f, -0.24f), new Vector3(0.14f, 0.2f, 0.1f), "Plume", collision: false, local: true);
            Forme(PrimitiveType.Cube, "Patte gauche", v, new Vector3(-0.07f, 0.04f, 0f), new Vector3(0.03f, 0.08f, 0.03f), "Bec", collision: false, local: true);
            Forme(PrimitiveType.Cube, "Patte droite", v, new Vector3(0.07f, 0.04f, 0f), new Vector3(0.03f, 0.08f, 0.03f), "Bec", collision: false, local: true);
            foreach (var t in v.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            return nova;
        }

        static void CreerCamera(GameObject nova)
        {
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.01f, 0.02f); // ciel noir lunaire
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1000f;
            camGo.transform.position = nova.transform.position + new Vector3(0f, 1.2f, -2.5f);

            var novaCam = camGo.AddComponent<NovaCamera>();
            novaCam.target = nova.transform;
            novaCam.input = nova.GetComponent<NovaInput>();
            nova.GetComponent<NovaController>().cameraTransform = camGo.transform;
        }

        // ------------------------------------------------------------------ Outils de construction

        struct Ouverture
        {
            public float centre, largeur, bas, haut;
            public bool vitree;
        }

        static Ouverture Porte(float centre, float largeur, float haut) =>
            new Ouverture { centre = centre, largeur = largeur, bas = 0f, haut = haut };

        static Ouverture Hublot(float centre, float largeur, float bas, float haut) =>
            new Ouverture { centre = centre, largeur = largeur, bas = bas, haut = haut, vitree = true };

        /// <summary>Mur orienté est-ouest (le long de X), centré sur z, avec ouvertures.</summary>
        static void MurX(string nom, Transform p, float z, float x0, float x1, float h, string mat, params Ouverture[] ouv)
        {
            var g = Groupe(nom, p);
            Mur(g, x0 - Ep / 2, x1 + Ep / 2, h, mat, ouv,
                (a, b) => BoiteMinMax("Pan", g, new Vector3(a.x, a.y, z - Ep / 2), new Vector3(b.x, b.y, z + Ep / 2), mat),
                (a, b) => BoiteMinMax("Vitre", g, new Vector3(a.x, a.y, z - 0.02f), new Vector3(b.x, b.y, z + 0.02f), "Verre"));
        }

        /// <summary>Mur orienté nord-sud (le long de Z), centré sur x, avec ouvertures.</summary>
        static void MurZ(string nom, Transform p, float x, float z0, float z1, float h, string mat, params Ouverture[] ouv)
        {
            var g = Groupe(nom, p);
            Mur(g, z0 - Ep / 2, z1 + Ep / 2, h, mat, ouv,
                (a, b) => BoiteMinMax("Pan", g, new Vector3(x - Ep / 2, a.y, a.x), new Vector3(x + Ep / 2, b.y, b.x), mat),
                (a, b) => BoiteMinMax("Vitre", g, new Vector3(x - 0.02f, a.y, a.x), new Vector3(x + 0.02f, b.y, b.x), "Verre"));
        }

        // a/b : coins (position le long du mur, hauteur) d'un rectangle.
        static void Mur(Transform g, float debut, float fin, float h, string mat, Ouverture[] ouv,
            System.Action<Vector2, Vector2> pan, System.Action<Vector2, Vector2> vitre)
        {
            float cur = debut;
            foreach (var o in ouv.OrderBy(ouverture => ouverture.centre))
            {
                float a = o.centre - o.largeur / 2f, b = o.centre + o.largeur / 2f;
                if (a > cur) pan(new Vector2(cur, 0f), new Vector2(a, h));
                if (o.bas > 0f) pan(new Vector2(a, 0f), new Vector2(b, o.bas));
                if (o.haut < h) pan(new Vector2(a, o.haut), new Vector2(b, h));
                if (o.vitree) vitre(new Vector2(a, o.bas), new Vector2(b, o.haut)); // vitre avec collision : on ne sort pas
                cur = b;
            }
            if (cur < fin) pan(new Vector2(cur, 0f), new Vector2(fin, h));
        }

        static void Encadrement(string nom, Transform p, float z, float largeur, float haut)
        {
            var g = Groupe(nom, p);
            float e = 0.12f;
            BoiteMinMax("Montant ouest", g, new Vector3(-largeur / 2 - e, 0f, z - 0.25f), new Vector3(-largeur / 2, haut, z + 0.25f), "PorteFermee");
            BoiteMinMax("Montant est", g, new Vector3(largeur / 2, 0f, z - 0.25f), new Vector3(largeur / 2 + e, haut, z + 0.25f), "PorteFermee");
            BoiteMinMax("Linteau", g, new Vector3(-largeur / 2 - e, haut, z - 0.25f), new Vector3(largeur / 2 + e, haut + e, z + 0.25f), "PorteFermee");
        }

        /// <summary>Sol (dessus à y) ou plafond (dessous à y) couvrant un module, murs compris.</summary>
        static void Dalle(string nom, Transform p, float x0, float x1, float z0, float z1, float y, string mat)
        {
            bool sol = y <= 0f;
            BoiteMinMax(nom, p, new Vector3(x0 - Ep / 2, sol ? y - 0.2f : y, z0 - Ep / 2),
                new Vector3(x1 + Ep / 2, sol ? y : y + 0.2f, z1 + Ep / 2), mat);
        }

        static GameObject BoiteMinMax(string nom, Transform parent, Vector3 min, Vector3 max, string mat,
            bool collision = true, bool local = false) =>
            Forme(PrimitiveType.Cube, nom, parent, (min + max) * 0.5f, max - min, mat, collision, local: local);

        static GameObject Forme(PrimitiveType type, string nom, Transform parent, Vector3 pos, Vector3 echelle, string mat,
            bool collision = true, bool statique = true, bool local = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = nom;
            go.transform.SetParent(parent, false);
            if (local) go.transform.localPosition = pos;
            else go.transform.position = pos;
            go.transform.localScale = echelle;
            go.GetComponent<Renderer>().sharedMaterial = _mats[mat];
            if (!collision) Object.DestroyImmediate(go.GetComponent<Collider>());
            if (statique) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static Transform Groupe(string nom, Transform parent)
        {
            var t = new GameObject(nom).transform;
            t.SetParent(parent, false);
            return t;
        }

        static void Repere(string nom, Transform parent, Vector3 pos, bool local = false)
        {
            // Point vide nommé, pour placer plus tard objectifs, déclencheurs et caméras de scène.
            var t = new GameObject(nom).transform;
            t.SetParent(parent, false);
            if (local) t.localPosition = pos;
            else t.position = pos;
        }

        static void Lumiere(string nom, Transform parent, Vector3 pos, Color c, float intensite, float portee)
        {
            var l = new GameObject(nom).AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.position = pos;
            l.type = LightType.Point;
            l.color = c;
            l.intensity = intensite;
            l.range = portee;
            l.shadows = LightShadows.None;
        }

        static void AssurerDossier(string chemin)
        {
            if (AssetDatabase.IsValidFolder(chemin)) return;
            int i = chemin.LastIndexOf('/');
            AssurerDossier(chemin.Substring(0, i));
            AssetDatabase.CreateFolder(chemin.Substring(0, i), chemin.Substring(i + 1));
        }

        static void AssurerTag(string tag)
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
