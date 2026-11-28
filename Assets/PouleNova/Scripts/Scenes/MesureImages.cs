// Poule Nova — Mesure des performances pour le critère de recette n° 7.
// Note chaque chute prolongée sous la cible (par défaut 60 images/s pendant plus d'1 s)
// et écrit un rapport CSV en quittant : perf_<date>.csv dans le dossier de sauvegarde.
// F3 affiche ou masque le compteur à l'écran.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PouleNova
{
    public class MesureImages : MonoBehaviour
    {
        public float cibleImagesParSeconde = 60f;
        [Tooltip("Une chute n'est notée que si elle dure au moins ce temps (s).")]
        public float dureeMinChute = 1f;
        [Tooltip("Compteur à l'écran (facultatif).")]
        public TMP_Text compteur;
        public ScenarioGloussementChaise scenario;

        readonly List<string> _chutes = new List<string>();
        float _lisse = 60f, _debutChute = -1f, _minChute, _total, _prochainAffichage;
        int _images;
        bool _rapportEcrit;

        void Start()
        {
            if (compteur != null) compteur.gameObject.SetActive(false);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            _images++;
            _total += dt;
            _lisse = Mathf.Lerp(_lisse, 1f / dt, 0.1f);

            if (_lisse < cibleImagesParSeconde * 0.95f)
            {
                if (_debutChute < 0f) { _debutChute = Time.unscaledTime; _minChute = _lisse; }
                _minChute = Mathf.Min(_minChute, _lisse);
            }
            else FermerChute();

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame && compteur != null)
                compteur.gameObject.SetActive(!compteur.gameObject.activeSelf);
#endif
            if (compteur != null && compteur.gameObject.activeSelf && Time.unscaledTime >= _prochainAffichage)
            {
                compteur.text = Mathf.RoundToInt(_lisse) + " img/s";
                _prochainAffichage = Time.unscaledTime + 0.5f;
            }
        }

        void FermerChute()
        {
            if (_debutChute < 0f) return;
            float duree = Time.unscaledTime - _debutChute;
            if (duree >= dureeMinChute)
            {
                string etape = scenario != null ? scenario.Etape.ToString() : "-";
                _chutes.Add(Mathf.RoundToInt(_debutChute) + ";" + Mathf.RoundToInt(duree * 1000f) + ";" + Mathf.RoundToInt(_minChute) + ";" + etape);
            }
            _debutChute = -1f;
        }

        void OnApplicationQuit() { EcrireRapport(); }
        void OnDestroy() { EcrireRapport(); }

        void EcrireRapport()
        {
            if (_rapportEcrit || _images == 0) return;
            _rapportEcrit = true;
            FermerChute();
            var sb = new StringBuilder();
            sb.AppendLine("Poule Nova - rapport de performances");
            sb.AppendLine("Date;" + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            sb.AppendLine("Processeur;" + SystemInfo.processorType);
            sb.AppendLine("Carte graphique;" + SystemInfo.graphicsDeviceName);
            sb.AppendLine("Mémoire (Mo);" + SystemInfo.systemMemorySize);
            sb.AppendLine("Résolution;" + Screen.width + "x" + Screen.height);
            sb.AppendLine("Cible (img/s);" + Mathf.RoundToInt(cibleImagesParSeconde));
            sb.AppendLine("Durée mesurée (s);" + Mathf.RoundToInt(_total));
            sb.AppendLine("Moyenne (img/s);" + Mathf.RoundToInt(_images / Mathf.Max(0.001f, _total)));
            sb.AppendLine("Chutes prolongées;" + _chutes.Count);
            sb.AppendLine();
            sb.AppendLine("Début (s);Durée (ms);Minimum (img/s);Étape");
            foreach (var c in _chutes) sb.AppendLine(c);
            try
            {
                string chemin = Path.Combine(Application.persistentDataPath, "perf_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv");
                File.WriteAllText(chemin, sb.ToString(), new UTF8Encoding(true));
                Debug.Log("Poule Nova : rapport de performances écrit dans " + chemin);
            }
            catch (Exception e) { Debug.LogWarning("Poule Nova : rapport de performances non écrit. " + e.Message); }
        }
    }
}
