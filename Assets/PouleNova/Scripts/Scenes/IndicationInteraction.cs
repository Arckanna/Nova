// Poule Nova — Indication « [E] Picorer » affichée au-dessus de l'objet interactif le plus proche.
// À placer sur un élément d'un Canvas en mode Screen Space - Overlay.

using TMPro;
using UnityEngine;

namespace PouleNova
{
    public class IndicationInteraction : MonoBehaviour
    {
        [Tooltip("Bulle à déplacer (fond + texte).")]
        public RectTransform bulle;
        public TMP_Text texte;
        public float tailleDeBase = 28f;
        [Tooltip("Caméra du jeu. Par défaut : Camera.main.")]
        public Camera cam;

        Interactif _cible;
        string _dernierTexte;

        void OnEnable() { Reglages.Change += Appliquer; Appliquer(); }
        void OnDisable() { Reglages.Change -= Appliquer; }

        void Appliquer()
        {
            if (texte != null) texte.fontSize = tailleDeBase * Reglages.EchelleTexte;
        }

        public void Montrer(Interactif cible)
        {
            _cible = cible;
            if (cible == null && bulle != null) bulle.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (_cible == null || bulle == null) return;
            var c = cam != null ? cam : Camera.main;
            if (c == null) return;

            Vector3 ecran = c.WorldToScreenPoint(_cible.PositionIndication);
            bool devant = ecran.z > 0f;
            if (bulle.gameObject.activeSelf != devant) bulle.gameObject.SetActive(devant);
            if (!devant) return;
            bulle.position = new Vector3(ecran.x, ecran.y, 0f);

            string s = Touches.Remplacer("{interagir} ") + _cible.Verbe;
            if (s != _dernierTexte && texte != null) { texte.text = s; _dernierTexte = s; }
        }
    }
}
