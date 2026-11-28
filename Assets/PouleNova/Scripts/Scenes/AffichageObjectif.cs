// Poule Nova — Objectif discret en haut de l'écran, aide après un moment sans progrès,
// et bandeau « Souvenir débloqué ».

using System.Collections;
using TMPro;
using UnityEngine;

namespace PouleNova
{
    public class AffichageObjectif : MonoBehaviour
    {
        public TMP_Text objectif;
        public TMP_Text aide;
        [Tooltip("Secondes passées sur la même étape avant d'afficher l'aide.")]
        public float delaiAide = 25f;

        [Header("Souvenir")]
        public CanvasGroup groupeSouvenir;
        public TMP_Text souvenirTitre;
        public TMP_Text souvenirTexte;
        public float dureeSouvenir = 7f;

        [Header("Tailles")]
        public float tailleObjectif = 30f;
        public float tailleAide = 24f;

        TexteEtape _etape;
        float _depuis;
        bool _aideVisible, _manette;

        void Awake()
        {
            if (groupeSouvenir != null) groupeSouvenir.alpha = 0f;
            if (aide != null) aide.text = "";
        }

        void OnEnable() { Reglages.Change += Appliquer; Appliquer(); }
        void OnDisable() { Reglages.Change -= Appliquer; }

        void Appliquer()
        {
            float e = Reglages.EchelleTexte;
            if (objectif != null) objectif.fontSize = tailleObjectif * e;
            if (aide != null) aide.fontSize = tailleAide * e;
            if (souvenirTitre != null) souvenirTitre.fontSize = tailleObjectif * e;
            if (souvenirTexte != null) souvenirTexte.fontSize = tailleAide * e;
        }

        public void Definir(TexteEtape etape)
        {
            _etape = etape;
            _depuis = 0f;
            _aideVisible = false;
            Rafraichir();
        }

        void Update()
        {
            if (_etape == null) return;
            _depuis += Time.deltaTime;
            if (!_aideVisible && !string.IsNullOrEmpty(_etape.aide) && _depuis >= delaiAide)
            {
                _aideVisible = true;
                Rafraichir();
            }
            if (_manette != Touches.Manette) Rafraichir();
        }

        void Rafraichir()
        {
            _manette = Touches.Manette;
            if (objectif != null) objectif.text = _etape != null ? Touches.Remplacer(_etape.objectif) : "";
            if (aide != null) aide.text = _aideVisible && _etape != null ? Touches.Remplacer(_etape.aide) : "";
        }

        public void AfficherSouvenir(string titre, string texte)
        {
            if (groupeSouvenir == null) return;
            if (souvenirTitre != null) souvenirTitre.text = "Souvenir débloqué : " + titre;
            if (souvenirTexte != null) souvenirTexte.text = texte;
            StopAllCoroutines();
            StartCoroutine(Fondu());
        }

        IEnumerator Fondu()
        {
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime) { groupeSouvenir.alpha = t / 0.5f; yield return null; }
            groupeSouvenir.alpha = 1f;
            yield return new WaitForSeconds(dureeSouvenir);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { groupeSouvenir.alpha = 1f - t; yield return null; }
            groupeSouvenir.alpha = 0f;
        }
    }
}
