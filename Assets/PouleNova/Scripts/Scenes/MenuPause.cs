// Poule Nova — Menu pause (Échap / Start) : reprendre, « Nova est coincée », taille du texte,
// avance automatique des dialogues, quitter. Le temps est figé pendant la pause.
// Les boutons appellent les méthodes publiques ci-dessous (événement OnClick).

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PouleNova
{
    public class MenuPause : MonoBehaviour
    {
        public GameObject panneau;
        [Tooltip("Bouton sélectionné à l'ouverture (navigation à la manette).")]
        public GameObject premierBouton;
        public TMP_Text libelleTaille;
        public TMP_Text libelleAvance;

        public static bool EnPause { get; private set; }

        float _echelleTemps = 1f;
        bool _reverrouiller;

        void Start()
        {
            if (panneau != null) panneau.SetActive(false);
        }

        void Update()
        {
            var input = NovaScene.Input;
            bool pause = input != null && input.PausePressed;

            // Rendre le curseur à NovaCamera une image après la reprise, sinon elle verrait
            // le même appui sur Échap et déverrouillerait aussitôt le curseur.
            if (_reverrouiller && !pause)
            {
                _reverrouiller = false;
                var cam = NovaScene.Camera;
                if (cam != null) cam.lockCursor = true;
            }

            if (pause) Basculer();
        }

        public void Basculer()
        {
            if (EnPause) Reprendre();
            else Ouvrir();
        }

        public void Ouvrir()
        {
            if (EnPause) return;
            EnPause = true;
            _echelleTemps = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            AudioListener.pause = true;

            var cam = NovaScene.Camera;
            if (cam != null)
            {
                cam.lockCursor = false;      // NovaCamera ne reprend pas la main pendant la pause
                cam.SetCursorLocked(false);
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (panneau != null) panneau.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(premierBouton);
            MajLibelles();
        }

        public void Reprendre()
        {
            if (!EnPause) return;
            EnPause = false;
            Time.timeScale = _echelleTemps;
            AudioListener.pause = false;
            if (panneau != null) panneau.SetActive(false);

            var cam = NovaScene.Camera;
            if (cam != null)
            {
                cam.SetCursorLocked(true);
                _reverrouiller = true;
            }
        }

        /// <summary>« Nova est coincée » : retour au dernier point sûr.</summary>
        public void RevenirAuPointSur()
        {
            Reprendre();
            if (NovaScene.PointSur != null) NovaScene.PointSur.Respawn();
        }

        public void AgrandirTexte() { Reglages.EchelleTexte += 0.1f; MajLibelles(); }
        public void ReduireTexte() { Reglages.EchelleTexte -= 0.1f; MajLibelles(); }

        public void BasculerAvanceAutomatique()
        {
            Reglages.AvanceAutomatique = !Reglages.AvanceAutomatique;
            MajLibelles();
        }

        public void QuitterLeJeu()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void MajLibelles()
        {
            if (libelleTaille != null) libelleTaille.text = "Taille du texte : " + Mathf.RoundToInt(Reglages.EchelleTexte * 100f) + " %";
            if (libelleAvance != null) libelleAvance.text = "Dialogues : " + (Reglages.AvanceAutomatique ? "avance automatique" : "j'appuie pour continuer");
        }

        void OnDestroy()
        {
            if (EnPause)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
                EnPause = false;
            }
        }
    }
}
