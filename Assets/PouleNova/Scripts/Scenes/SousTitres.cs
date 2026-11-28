// Poule Nova — Affichage des sous-titres (TextMeshPro), avec taille réglable.
// Le nom du locuteur est écrit en toutes lettres (pas seulement une couleur).
// Les didascalies (locuteur vide) s'affichent en italique entre crochets.

using TMPro;
using UnityEngine;

namespace PouleNova
{
    public class SousTitres : MonoBehaviour
    {
        public CanvasGroup groupe;
        public TMP_Text texte;
        [Tooltip("Ligne d'aide sous le sous-titre : « [E] Continuer   [Retour] S'éloigner ».")]
        public TMP_Text aideCommandes;

        public float tailleDeBase = 34f;
        public Color couleurLocuteur = new Color(1f, 0.82f, 0.48f);

        string _couleurHex;
        bool _aideQuitter, _aideAvancer, _visible;
        bool _manette;

        void Awake()
        {
            _couleurHex = "#" + ColorUtility.ToHtmlStringRGB(couleurLocuteur);
            Appliquer();
            Masquer();
        }

        void OnEnable() { Reglages.Change += Appliquer; }
        void OnDisable() { Reglages.Change -= Appliquer; }

        void Update()
        {
            // Mettre à jour les touches affichées si le joueur change de périphérique.
            if (_visible && _manette != Touches.Manette) MajAide();
        }

        public void Afficher(LigneDialogue ligne, bool aideQuitter, bool aideAvancer)
        {
            if (ligne == null) return;
            texte.text = string.IsNullOrEmpty(ligne.locuteur)
                ? "<i>[" + ligne.texte + "]</i>"
                : "<b><color=" + _couleurHex + ">" + ligne.locuteur + " :</color></b> " + ligne.texte;
            _aideQuitter = aideQuitter;
            _aideAvancer = aideAvancer;
            _visible = true;
            MajAide();
            if (groupe != null) groupe.alpha = 1f;
            else gameObject.SetActive(true);
        }

        public void Masquer()
        {
            _visible = false;
            if (groupe != null) groupe.alpha = 0f;
            if (texte != null) texte.text = "";
            if (aideCommandes != null) aideCommandes.text = "";
        }

        void MajAide()
        {
            _manette = Touches.Manette;
            if (aideCommandes == null) return;
            string s = "";
            if (_aideAvancer) s += Touches.Remplacer("{interagir} Continuer");
            if (_aideQuitter) s += (s.Length > 0 ? "     " : "") + Touches.Remplacer("{quitter} S'éloigner");
            aideCommandes.text = s;
        }

        void Appliquer()
        {
            float e = Reglages.EchelleTexte;
            if (texte != null) texte.fontSize = tailleDeBase * e;
            if (aideCommandes != null) aideCommandes.fontSize = tailleDeBase * 0.65f * e;
        }
    }
}
