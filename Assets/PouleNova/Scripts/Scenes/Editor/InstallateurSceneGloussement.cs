// Poule Nova — Outil d'éditeur : installe la scène « Le gloussement et la petite chaise »
// dans la maquette grise ouverte (menu Poule Nova > Construire la maquette grise).
//
// Menu Unity : Poule Nova > Installer la scène du gloussement
// Retrouve par leur nom : Nova (tag), Ingenieur_provisoire (+ enfant Tete), PlaceIngenieur,
// ChaiseDeNova (+ Repere_ChaiseDeNova), Repere_Confidence. Ajoute les composants, les repères,
// le trajet, l'interface (sous-titres, objectif, indication, pause) et relie les données.
// Relancer l'outil remplace ce qu'il a créé. Si la maquette est reconstruite, relancer l'outil.
// Ce fichier DOIT rester dans un dossier nommé "Editor".

using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PouleNova.EditorTools
{
    public static class InstallateurSceneGloussement
    {
        const string Donnees = "Assets/PouleNova/Donnees/Scene01_GloussementChaise/";
        const string NomRacine = "Scene_GloussementChaise";
        const string NomUI = "UI_Scene_GloussementChaise";

        static readonly List<string> _manques = new List<string>();

        [MenuItem("Poule Nova/Installer la scène du gloussement")]
        public static void Installer()
        {
            _manques.Clear();

            // ---------------------------------------------------------- Objets de la maquette
            GameObject nova = null;
            try { nova = GameObject.FindWithTag("Nova"); } catch (UnityException) { }
            var ing = Trouver("Ingenieur_provisoire");
            var place = Trouver("PlaceIngenieur");
            var chaiseGo = Trouver("ChaiseDeNova");
            if (nova == null) _manques.Add("Nova (objet avec le tag « Nova »)");
            if (nova == null || ing == null || place == null || chaiseGo == null)
            {
                EditorUtility.DisplayDialog("Poule Nova",
                    "Objets introuvables dans la scène ouverte :\n• " + string.Join("\n• ", _manques) +
                    "\n\nOuvre d'abord la maquette (Poule Nova > Construire la maquette grise).", "OK");
                return;
            }
            var reperChaise = chaiseGo.transform.Find("Repere_ChaiseDeNova");
            var reperConfidence = Trouver("Repere_Confidence", obligatoire: false);

            // ---------------------------------------------------------- Données
            var confidence = Charger<Dialogue>("Confidence_Pluie");
            var depart = Charger<Dialogue>("Sequence_DepartMess");
            var seqChaise = Charger<Dialogue>("Sequence_Chaise");
            var fin = Charger<Dialogue>("Sequence_Fin");
            var reactions = Charger<ReactionsGloussement>("ReactionsIngenieur");
            var textes = Charger<TextesEtapes>("TextesEtapes_GloussementChaise");

            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
                EditorUtility.DisplayDialog("Poule Nova",
                    "TextMeshPro n'est pas encore prêt : les textes seraient invisibles.\n\n" +
                    "Fais Window > TextMeshPro > Import TMP Essential Resources, puis relance cet outil.", "OK");

            // ---------------------------------------------------------- Nettoyage d'une installation précédente
            var ancienne = GameObject.Find(NomRacine);
            if (ancienne != null) Undo.DestroyObjectImmediate(ancienne);
            var ancienneUI = GameObject.Find(NomUI);
            if (ancienneUI != null) Undo.DestroyObjectImmediate(ancienneUI);

            var racine = new GameObject(NomRacine).transform;
            Undo.RegisterCreatedObjectUndo(racine.gameObject, "Installer la scène du gloussement");

            // ---------------------------------------------------------- Nova
            var expr = Composant<NovaExpressions>(nova);
            expr.visuel = nova.transform.Find("Visuel provisoire");
            expr.animator = nova.GetComponentInChildren<Animator>();
            expr.source = Composant<AudioSource>(nova);
            expr.source.playOnAwake = false;
            expr.source.spatialBlend = 0.6f;
            Composant<NovaGloussement>(nova);
            var interacteur = Composant<NovaInteracteur>(nova);

            // ---------------------------------------------------------- Ingénieur
            var ingenieur = Composant<Ingenieur>(ing);
            ingenieur.reactions = reactions;
            ingenieur.tete = ing.transform.Find("Tete");
            if (ingenieur.tete != null)
            {
                var r = Composant<RetourInteraction>(ingenieur.tete.gameObject);
                r.cible = ingenieur.tete;
                r.amplitude = 0.08f;
                ingenieur.retourEcoute = r;
            }

            Transform ti = ing.transform;
            Vector3 devant = ti.forward;  // l'ingénieur assis regarde vers le sud, vers la serre
            var posteSerre = Repere("Repere_PosteIngenieur_Serre", racine, ti.position, ti.rotation);

            // Place debout à côté de sa chaise au mess, tournée vers la table.
            Vector3 versTable = Vector3.forward;
            var tPlace = place.transform;
            var posteMess = Repere("Repere_PosteIngenieur_Mess", racine,
                Sol(tPlace.position - versTable * 0.75f), Quaternion.LookRotation(versTable));

            // Trajet : se lever, longer le nord de la serre, porte nord, couloir, entrée du mess.
            var chemin = new GameObject("Trajet_VersMess").transform;
            chemin.SetParent(racine, false);
            var points = new List<Transform>
            {
                Repere("Point_1_SeLever", chemin, Sol(ti.position + devant * 0.9f), ti.rotation),
                Repere("Point_2_VersPorte", chemin, new Vector3(0.6f, 0f, 10.5f), Quaternion.identity),
                Repere("Point_3_Porte", chemin, new Vector3(0f, 0f, 12.6f), Quaternion.identity),
                Repere("Point_4_FinCouloir", chemin, new Vector3(0f, 0f, 23.4f), Quaternion.identity),
                Repere("Point_5_EntreeMess", chemin, new Vector3(0.9f, 0f, 25.6f), Quaternion.identity),
                posteMess
            };

            // ---------------------------------------------------------- Graines
            var grainesGo = new GameObject("TasDeGraines");
            grainesGo.transform.SetParent(racine, false);
            grainesGo.transform.position = Sol(ti.position + devant * 0.8f + ti.right * 0.25f) + Vector3.up * 0.01f;
            var boite = Trouver("Boite de graines", obligatoire: false);
            Material materiauGraines = boite != null && boite.GetComponent<Renderer>() != null ? boite.GetComponent<Renderer>().sharedMaterial : null;
            var morceaux = new List<GameObject>();
            for (int i = 0; i < 6; i++)
            {
                var m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                m.name = "Graines " + (i + 1);
                Object.DestroyImmediate(m.GetComponent<Collider>());
                m.transform.SetParent(grainesGo.transform, false);
                float a = i * 60f * Mathf.Deg2Rad;
                m.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.07f, 0.015f, Mathf.Sin(a) * 0.07f);
                m.transform.localScale = new Vector3(0.07f, 0.03f, 0.07f);
                Couleur(m, materiauGraines);
                morceaux.Add(m);
            }
            var graines = grainesGo.AddComponent<TasDeGraines>();
            graines.verbe = "Picorer";
            graines.rayon = 0.9f;
            graines.morceaux = morceaux.ToArray();
            graines.retour = grainesGo.AddComponent<RetourInteraction>();
            graines.retour.amplitude = 0.3f;

            // ---------------------------------------------------------- Zone de confidence
            var zoneGo = new GameObject("ZoneConfidence");
            zoneGo.transform.SetParent(racine, false);
            zoneGo.transform.position = reperConfidence != null ? reperConfidence.transform.position : Sol(ti.position + devant * 0.85f);
            var zone = zoneGo.AddComponent<ZoneConfidence>();
            zone.verbe = "Rester l'écouter";
            zone.dialogue = confidence;
            zone.ingenieur = ingenieur;
            zone.rayonZone = 1.6f;
            zone.rayon = 1.6f;

            // ---------------------------------------------------------- Petite chaise
            var chaise = Composant<PetiteChaise>(chaiseGo);
            chaise.verbe = "Se poser";
            chaise.pointAssise = reperChaise != null ? reperChaise
                : Repere("Repere_ChaiseDeNova", chaiseGo.transform, chaiseGo.transform.position + Vector3.up * 0.46f, Quaternion.identity);
            chaise.retour = Composant<RetourInteraction>(chaiseGo);
            chaise.retour.amplitude = 0.06f;

            // ---------------------------------------------------------- Points sûrs
            var surs = new GameObject("PointsSurs").transform;
            surs.SetParent(racine, false);
            Vector3 pres = Sol(ti.position + devant * 1.2f - ti.right * 0.6f) + Vector3.up * 0.05f;
            Quaternion versIng = Quaternion.LookRotation(Plat(ti.position - pres));
            var pointsSurs = new List<ScenarioGloussementChaise.PointSurEtape>
            {
                PointSur(EtapeScene.Debut, Repere("Sur_Debut", surs, nova.transform.position, nova.transform.rotation)),
                PointSur(EtapeScene.GrainesServies, Repere("Sur_PresIngenieur", surs, pres, versIng)),
                PointSur(EtapeScene.MonterSurLaChaise, Repere("Sur_EntreeMess", surs, new Vector3(1.2f, 0.05f, 25.6f), Quaternion.identity)),
                PointSur(EtapeScene.Terminee, Repere("Sur_PresChaise", surs, Sol(chaise.pointAssise.position + Vector3.right * 0.6f - Vector3.forward * 0.4f) + Vector3.up * 0.05f, Quaternion.identity)),
            };

            // ---------------------------------------------------------- Interface
            CreerInterface(out var sousTitres, out var objectif, out var indication, out var menu, out var compteur);
            interacteur.indication = indication;

            // ---------------------------------------------------------- Systèmes
            var systemes = new GameObject("Systemes").transform;
            systemes.SetParent(racine, false);
            var lecteur = systemes.gameObject.AddComponent<LecteurDialogue>();
            lecteur.sousTitres = sousTitres;
            var scenario = systemes.gameObject.AddComponent<ScenarioGloussementChaise>();
            scenario.ingenieur = ingenieur;
            scenario.graines = graines;
            scenario.zoneConfidence = zone;
            scenario.chaise = chaise;
            scenario.visuelChaise = chaiseGo;
            scenario.posteIngenieurSerre = posteSerre;
            scenario.posteIngenieurMess = posteMess;
            scenario.cheminVersMess = points;
            scenario.pointsSurs = pointsSurs;
            scenario.textes = textes;
            scenario.sequenceDepart = depart;
            scenario.sequenceChaise = seqChaise;
            scenario.sequenceFin = fin;
            scenario.lecteur = lecteur;
            scenario.affichageObjectif = objectif;
            var mesure = systemes.gameObject.AddComponent<MesureImages>();
            mesure.compteur = compteur;
            mesure.scenario = scenario;

            EditorSceneManager.MarkSceneDirty(nova.scene);
            Selection.activeGameObject = systemes.gameObject;

            string msg = "Scène installée. Sauvegarde la scène (Ctrl+S) puis lance le jeu.\n\n" +
                         "Pour tester depuis le début à chaque fois : coche « Ignorer Sauvegarde En Editeur » sur Systemes.";
            if (_manques.Count > 0) msg += "\n\nÀ vérifier :\n• " + string.Join("\n• ", _manques);
            EditorUtility.DisplayDialog("Poule Nova", msg, "OK");
        }

        // ================================================================= Interface

        static GameObject CreerInterface(out SousTitres sousTitres, out AffichageObjectif objectif,
            out IndicationInteraction indication, out MenuPause menu, out TMP_Text compteur)
        {
            var go = new GameObject(NomUI, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(go, "Interface");
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var rt = go.transform;

            AssurerEventSystem();

            // Objectif (haut gauche)
            var obj = Panneau("Objectif", rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -40), new Vector2(900, 140), new Vector2(0, 1), null);
            objectif = obj.gameObject.AddComponent<AffichageObjectif>();
            objectif.objectif = Texte("Texte objectif", obj, "", 30, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -60), Vector2.zero);
            objectif.aide = Texte("Texte aide", obj, "", 24, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -140), new Vector2(0, -64));
            objectif.aide.color = new Color(1f, 0.92f, 0.7f);

            // Souvenir (haut centre)
            var souv = Panneau("Souvenir", rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(1000, 150), new Vector2(0.5f, 1), new Color(0.08f, 0.06f, 0.12f, 0.85f));
            objectif.groupeSouvenir = souv.gameObject.AddComponent<CanvasGroup>();
            objectif.groupeSouvenir.blocksRaycasts = false;
            objectif.souvenirTitre = Texte("Titre", souv, "", 30, TextAlignmentOptions.Center, new Vector2(0, 0.55f), new Vector2(1, 1), new Vector2(20, 0), new Vector2(-20, -10));
            objectif.souvenirTitre.color = new Color(1f, 0.82f, 0.48f);
            objectif.souvenirTexte = Texte("Texte", souv, "", 24, TextAlignmentOptions.Center, new Vector2(0, 0), new Vector2(1, 0.55f), new Vector2(30, 10), new Vector2(-30, 0));

            // Sous-titres (bas centre)
            var st = Panneau("SousTitres", rt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(1400, 190), new Vector2(0.5f, 0), new Color(0f, 0f, 0f, 0.65f));
            sousTitres = st.gameObject.AddComponent<SousTitres>();
            sousTitres.groupe = st.gameObject.AddComponent<CanvasGroup>();
            sousTitres.groupe.blocksRaycasts = false;
            sousTitres.texte = Texte("Texte", st, "", 34, TextAlignmentOptions.Center, new Vector2(0, 0.25f), new Vector2(1, 1), new Vector2(30, 0), new Vector2(-30, -10));
            sousTitres.aideCommandes = Texte("Aide commandes", st, "", 22, TextAlignmentOptions.BottomRight, new Vector2(0, 0), new Vector2(1, 0.25f), new Vector2(30, 8), new Vector2(-30, 0));
            sousTitres.aideCommandes.color = new Color(0.85f, 0.85f, 0.85f);

            // Indication d'interaction (suit l'objet)
            var ind = Panneau("Indication", rt, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, null);
            indication = ind.gameObject.AddComponent<IndicationInteraction>();
            var bulle = Panneau("Bulle", ind, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(320, 56), new Vector2(0.5f, 0f), new Color(0.1f, 0.1f, 0.12f, 0.85f));
            indication.bulle = bulle;
            indication.texte = Texte("Texte", bulle, "", 28, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bulle.gameObject.SetActive(false);

            // Compteur d'images (F3)
            compteur = Texte("Compteur images (F3)", rt, "", 22, TextAlignmentOptions.TopRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-260, -60), new Vector2(-20, -20));

            // Menu pause
            menu = go.AddComponent<MenuPause>();
            var fond = Panneau("Pause", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), new Color(0f, 0f, 0f, 0.7f));
            fond.offsetMin = fond.offsetMax = Vector2.zero;
            menu.panneau = fond.gameObject;
            var col = Panneau("Colonne", fond, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 640), new Vector2(0.5f, 0.5f), null);
            var vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlHeight = vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            Texte("Titre", col, "Pause", 44, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero)
                .gameObject.AddComponent<LayoutElement>().preferredHeight = 70;
            menu.premierBouton = Bouton("Reprendre", col, menu.Reprendre).gameObject;
            Bouton("Nova est coincée", col, menu.RevenirAuPointSur);
            menu.libelleTaille = Texte("Taille du texte", col, "Taille du texte : 100 %", 26, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            menu.libelleTaille.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;
            Bouton("Texte plus grand", col, menu.AgrandirTexte);
            Bouton("Texte plus petit", col, menu.ReduireTexte);
            menu.libelleAvance = Bouton("Dialogues : avance automatique", col, menu.BasculerAvanceAutomatique).GetComponentInChildren<TMP_Text>();
            Bouton("Quitter le jeu", col, menu.QuitterLeJeu);
            fond.gameObject.SetActive(false);

            return go;
        }

        static RectTransform Panneau(string nom, Transform parent, Vector2 ancreMin, Vector2 ancreMax, Vector2 position, Vector2 taille, Vector2 pivot, Color? fond)
        {
            var go = new GameObject(nom, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = ancreMin; r.anchorMax = ancreMax; r.pivot = pivot;
            r.sizeDelta = taille; r.anchoredPosition = position;
            if (fond.HasValue) go.AddComponent<Image>().color = fond.Value;
            return r;
        }

        static TMP_Text Texte(string nom, Transform parent, string contenu, float taille, TextAlignmentOptions alignement,
            Vector2 ancreMin, Vector2 ancreMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(nom, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = contenu;
            t.fontSize = taille;
            t.alignment = alignement;
            t.color = Color.white;
            t.raycastTarget = false;
            var r = t.rectTransform;
            r.anchorMin = ancreMin; r.anchorMax = ancreMax;
            r.offsetMin = offsetMin; r.offsetMax = offsetMax;
            return t;
        }

        static Button Bouton(string libelle, Transform parent, UnityAction action)
        {
            var go = new GameObject("Bouton " + libelle, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.22f, 0.24f, 0.3f, 1f);
            go.AddComponent<LayoutElement>().preferredHeight = 64;
            var b = go.GetComponent<Button>();
            var c = b.colors;
            c.selectedColor = c.highlightedColor = new Color(0.95f, 0.75f, 0.4f);
            b.colors = c;
            UnityEventTools.AddPersistentListener(b.onClick, action);
            var t = Texte("Libellé", go.transform, libelle, 28, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            t.color = Color.white;
            return b;
        }

        static void AssurerEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
            Undo.RegisterCreatedObjectUndo(es, "EventSystem");
        }

        // ================================================================= Outils

        static GameObject Trouver(string nom, bool obligatoire = true)
        {
            var go = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => t.name == nom && t.gameObject.scene.IsValid())
                .Select(t => t.gameObject).FirstOrDefault();
            if (go == null && obligatoire) _manques.Add(nom);
            return go;
        }

        static T Charger<T>(string nom) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(Donnees + nom + ".asset");
            if (a == null) _manques.Add("Donnée " + Donnees + nom + ".asset");
            return a;
        }

        static T Composant<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : Undo.AddComponent<T>(go);
        }

        static Transform Repere(string nom, Transform parent, Vector3 position, Quaternion rotation)
        {
            var t = new GameObject(nom).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(position, rotation);
            return t;
        }

        static ScenarioGloussementChaise.PointSurEtape PointSur(EtapeScene e, Transform t) =>
            new ScenarioGloussementChaise.PointSurEtape { etape = e, point = t };

        static Vector3 Sol(Vector3 p) { p.y = 0f; return p; }
        static Vector3 Plat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 0.0001f ? v : Vector3.forward; }

        static void Couleur(GameObject go, Material m)
        {
            // Réutilise le matériau de la boîte de graines de la maquette (sinon matériau par défaut).
            var r = go.GetComponent<Renderer>();
            if (r != null && m != null) r.sharedMaterial = m;
        }
    }
}
