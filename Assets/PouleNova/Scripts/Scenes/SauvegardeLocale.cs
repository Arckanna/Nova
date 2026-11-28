// Poule Nova — Sauvegarde locale (fichier JSON) de l'étape, des souvenirs et des réglages.
// Emplacement Windows : %USERPROFILE%\AppData\LocalLow\<Société>\<Produit>\poulenova_sauvegarde.json
// L'écriture passe par un fichier temporaire pour ne jamais laisser une sauvegarde à moitié écrite.

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PouleNova
{
    [Serializable]
    public class DonneesSauvegarde
    {
        public int version = 1;
        public EtapeScene etape = EtapeScene.Debut;
        public List<string> souvenirs = new List<string>();

        // Réglages (conservés quand on recommence une partie)
        public float echelleTexte = 1f;
        public bool avanceAutomatique = true;
    }

    public static class SauvegardeLocale
    {
        const string NomFichier = "poulenova_sauvegarde.json";
        static DonneesSauvegarde _donnees;

        public static string Chemin => Path.Combine(Application.persistentDataPath, NomFichier);
        public static bool Existe => File.Exists(Chemin);

        public static DonneesSauvegarde Donnees
        {
            get
            {
                if (_donnees == null) _donnees = Lire() ?? new DonneesSauvegarde();
                return _donnees;
            }
        }

        static DonneesSauvegarde Lire()
        {
            try
            {
                if (!File.Exists(Chemin)) return null;
                var d = JsonUtility.FromJson<DonneesSauvegarde>(File.ReadAllText(Chemin));
                if (d != null && d.souvenirs == null) d.souvenirs = new List<string>();
                return d;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Poule Nova : sauvegarde illisible, on repart de zéro. " + e.Message);
                return null;
            }
        }

        public static void Ecrire()
        {
            try
            {
                string tmp = Chemin + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Donnees, true));
                if (File.Exists(Chemin)) File.Replace(tmp, Chemin, null);
                else File.Move(tmp, Chemin);
            }
            catch (Exception e)
            {
                Debug.LogError("Poule Nova : impossible d'écrire la sauvegarde. " + e.Message);
            }
        }

        public static void EnregistrerEtape(EtapeScene etape)
        {
            Donnees.etape = etape;
            Ecrire();
        }

        public static void AjouterSouvenir(string identifiant)
        {
            if (string.IsNullOrEmpty(identifiant) || Donnees.souvenirs.Contains(identifiant)) return;
            Donnees.souvenirs.Add(identifiant);
            Ecrire();
        }

        /// <summary>Nouvelle partie : efface la progression mais garde les réglages.
        /// Le menu principal doit demander confirmation avant d'appeler ceci.</summary>
        public static void EffacerProgression()
        {
            Donnees.etape = EtapeScene.Debut;
            Donnees.souvenirs.Clear();
            Ecrire();
        }

        /// <summary>Oublie le cache mémoire (utile en éditeur quand le fichier a été supprimé à la main).</summary>
        public static void Recharger() { _donnees = null; }
    }

    /// <summary>Réglages d'accessibilité liés au texte, sauvegardés avec la partie.</summary>
    public static class Reglages
    {
        public const float EchelleMin = 0.8f, EchelleMax = 2f;

        public static event Action Change;

        public static float EchelleTexte
        {
            get => Mathf.Clamp(SauvegardeLocale.Donnees.echelleTexte, EchelleMin, EchelleMax);
            set
            {
                SauvegardeLocale.Donnees.echelleTexte = Mathf.Clamp(value, EchelleMin, EchelleMax);
                SauvegardeLocale.Ecrire();
                Change?.Invoke();
            }
        }

        /// <summary>Si faux, chaque ligne de dialogue attend que le joueur appuie sur Interagir.</summary>
        public static bool AvanceAutomatique
        {
            get => SauvegardeLocale.Donnees.avanceAutomatique;
            set
            {
                SauvegardeLocale.Donnees.avanceAutomatique = value;
                SauvegardeLocale.Ecrire();
                Change?.Invoke();
            }
        }
    }
}
