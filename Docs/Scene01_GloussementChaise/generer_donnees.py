#!/usr/bin/env python3
"""Poule Nova — génère les ScriptableObjects (.asset + .meta) de la scène
« Le gloussement et la petite chaise » et le script lisible (Markdown),
à partir d'une seule source : les textes ci-dessous.

Usage : python3 generer_donnees.py <racine du projet Unity>   (ex. ../.. depuis Docs/Scene01_GloussementChaise)
Les GUID sont déterministes (dérivés du chemin), pour que les .asset retrouvent
leurs scripts même si on régénère.
"""
import hashlib
import os
import sys

RACINE = sys.argv[1] if len(sys.argv) > 1 else "."
SCRIPTS = "Assets/PouleNova/Scripts/Scenes"
DONNEES = "Assets/PouleNova/Donnees/Scene01_GloussementChaise"

I = "L'ingénieur"
NOVA = "Nova"
DIDA = ""  # didascalie

# Réactions de Nova (doit suivre l'enum ReactionNova)
R = {"Aucune": 0, "Cot": 1, "LeverTete": 2, "PencherTete": 3, "SApprocher": 4,
     "CoupDeBec": 5, "Picorer": 6, "LisserPlumes": 7, "SInstaller": 8}
# Étapes (doit suivre l'enum EtapeScene)
E = {"Debut": 0, "GrainesServies": 1, "RejoindreIngenieur": 2, "SuivreAuMess": 3,
     "MonterSurLaChaise": 4, "Terminee": 5}


def L(loc, texte, reaction="Aucune", reprise=False, pause=0.0, source=""):
    return {"locuteur": loc, "texte": texte, "reaction": reaction,
            "reprise": reprise, "pause": pause, "source": source}


# ----------------------------------------------------------------- TEXTES

CONFIDENCE = {
    "nom": "Confidence_Pluie",
    "identifiant": "confidence_pluie",
    "note": "Récit, chapitre I, p. 4-5 (« L'Oreille attentive de la serre »), condensé pour durer environ une minute. "
            "Les répliques de l'ingénieur sont reprises ou resserrées depuis le récit ; les gestes de Nova suivent le récit. "
            "Ajouts du jeu : lignes de reprise et d'interruption.",
    "lignes": [
        L(I, "Tu sais ce qui me manque le plus ?", "LeverTete", reprise=True, source="p. 4"),
        L(I, "La pluie.", source="p. 4"),
        L(I, "C'est idiot, hein ?", "PencherTete", source="p. 4"),
        L(I, "Le bruit contre les fenêtres. L'odeur quand elle tombe sur la terre chaude.", source="p. 5"),
        L(I, "Ici, tout est tellement… silencieux. Et parfois j'ai peur que ce silence finisse par devenir normal.", "SApprocher", pause=0.5, source="p. 5"),
        L(I, "Voilà. Maintenant je raconte mes états d'âme à une poule.", reprise=True, source="p. 5"),
        L(NOVA, "Cot.", "Cot", source="p. 5"),
        L(I, "Merci pour ton avis.", source="p. 5"),
        L(I, "Je suis censé être celui qui sait quoi faire. Quand quelque chose tombe en panne, c'est toujours : « On appelle le chef. »", reprise=True, source="p. 5, resserré"),
        L(I, "Mais il y a des jours où je n'en sais rien. Des jours où je suis fatigué.", source="p. 5, resserré"),
        L(I, "Et je ne peux pas vraiment leur dire.", "SApprocher", pause=0.5, source="p. 5"),
        L(DIDA, "Nova donne un petit coup de bec sur la fermeture de sa combinaison.", "CoupDeBec", source="p. 5"),
        L(I, "Hé. D'accord, d'accord. Je sais. Arrête de réfléchir et donne les graines.", source="p. 5"),
        L(I, "Je crois que ça m'a fait du bien de te le dire. Et toi, au moins, tu ne vas rien répéter.", reprise=True, source="p. 5, deux répliques réunies"),
        L(DIDA, "Nova émet un gloussement très sérieux.", "Cot", source="p. 5"),
        L(I, "Parfait. Secret professionnel.", source="p. 5"),
    ],
    "reprise": [L(I, "Te revoilà. Bon… où j'en étais.", source="ajout")],
    "interruption": [L(I, "Tu as raison, va. Ce n'est pas très passionnant.", source="ajout")],
}

DEPART = {
    "nom": "Sequence_DepartMess",
    "identifiant": "sequence_depart_mess",
    "note": "Transition ajoutée par le jeu. « Bonne nuit, Nova » vient du récit (p. 6) ; la chaise fabriquée "
            "sur ses heures de repos vient du chapitre II-Bis (p. 9). Le prototype réunit les deux soirs en un.",
    "lignes": [
        L(DIDA, "L'ingénieur se relève en s'étirant.", source="ajout"),
        L(I, "Bonne nuit, Nova… Non, attends. Viens avec moi au mess.", source="p. 6, détourné"),
        L(I, "J'ai fabriqué quelque chose pendant mes heures de repos.", source="d'après p. 9"),
    ],
    "reprise": [], "interruption": [],
}

CHAISE = {
    "nom": "Sequence_Chaise",
    "identifiant": "sequence_chaise",
    "note": "Chapitre II-Bis, p. 9 (« L'Adaptation ergonomique »). Dans le récit, la réplique s'adresse au commandant ; "
            "le prototype n'a pas de commandant, l'ingénieur la dit à Nova.",
    "lignes": [
        L(DIDA, "À côté de sa place, une minuscule chaise est boulonnée au support de la table.", source="p. 9"),
        L(I, "C'est une adaptation ergonomique pour membre d'équipage de petite taille.", source="p. 9"),
        L(I, "Avec une gamelle fixée dessous, pour que rien ne s'envole au premier battement d'ailes.", source="d'après p. 9"),
        L(I, "Vas-y. Elle est à toi.", source="ajout"),
    ],
    "reprise": [], "interruption": [],
}

FIN = {
    "nom": "Sequence_Fin",
    "identifiant": "sequence_fin",
    "note": "Gestes de Nova : p. 9. « Voilà. C'est officiel. » et « place à table » : p. 8. "
            "La paperasse : clin d'œil à la dernière réplique du commandant, p. 9.",
    "lignes": [
        L(DIDA, "Nova lisse ses plumes et se tourne vers la table.", "LisserPlumes", source="p. 9"),
        L(DIDA, "Elle pousse un petit gloussement d'une autorité tranquille.", "Cot", source="p. 9"),
        L(I, "Voilà. C'est officiel.", source="p. 8"),
        L(I, "Tu as gagné ta place à table.", source="p. 8, adressé à Nova"),
        L(I, "Reste à l'annoncer au commandant. Je sens qu'il va adorer la paperasse.", source="d'après p. 9"),
    ],
    "reprise": [], "interruption": [],
}

REACTIONS = {
    "nom": "ReactionsIngenieur",
    "delai": 4.0,
    "parEtape": [
        ("Debut", [L(I, "Évidemment. Toi, tu es contente de me voir tant que j'ai ça.", source="p. 4")]),
        ("GrainesServies", [L(I, "Oui, oui. Elles sont devant toi, tes graines.", source="ajout"),
                            L(I, "Picore. Je ne vais pas me sauver.", source="ajout")]),
        ("RejoindreIngenieur", [L(I, "Viens là. Tu veux rester un peu ?", source="ajout"),
                                L(I, "Moi non plus, je n'ai pas envie de rejoindre les autres tout de suite.", source="d'après p. 4")]),
        ("SuivreAuMess", [L(I, "Par ici, Nova.", source="ajout"),
                          L(I, "Oui, oui, c'est bien par là.", source="ajout")]),
        ("MonterSurLaChaise", [L(I, "Allez, hop. Elle est à ta taille.", source="ajout"),
                               L(I, "Je l'ai mesurée deux fois. Elle tiendra.", source="d'après p. 9")]),
        ("Terminee", [L(I, "Oui, je sais. Tu as gagné ta place à table.", source="p. 8"),
                      L(I, "Chut. Le commandant va croire que c'est moi qui t'ai appris à faire du bruit.", source="ajout")]),
    ],
    "attente": [L(I, "Tu viens ?", source="ajout"), L(I, "Nova ? C'est par ici.", source="ajout")],
}

ETAPES = {
    "nom": "TextesEtapes_GloussementChaise",
    "etapes": [
        ("Debut", "Attirer l'attention de l'ingénieur, assis près de l'enclos",
         "Approche-toi de lui et glousse avec {glousser}."),
        ("GrainesServies", "Picorer les graines",
         "Les graines sont à ses pieds. Approche-toi et appuie sur {interagir}."),
        ("RejoindreIngenieur", "Rester un moment près de l'ingénieur",
         "Tiens-toi tout près de lui, sans t'éloigner. Il finira par parler."),
        ("SuivreAuMess", "Suivre l'ingénieur jusqu'au mess",
         "Il passe par la porte nord de la serre, puis par le couloir. Il t'attend si tu traînes."),
        ("MonterSurLaChaise", "Monter sur ta petite chaise",
         "Saute avec {sauter} pour te poser sur l'assise. Reste près de la chaise si tu bloques : une aide apparaîtra."),
        ("Terminee", "Explorer librement la base", ""),
    ],
    "souvenirId": "secret_professionnel",
    "souvenirTitre": "Secret professionnel",
    "souvenirTexte": "Un soir, dans la serre, l'ingénieur en chef a parlé de la pluie. Nova n'a rien répété. "
                     "Ce soir-là, une petite chaise l'attendait au mess.",
}

# ------------------------------------------------------------- GÉNÉRATION


def guid(chemin):
    return hashlib.md5(("poulenova:" + chemin).encode("utf-8")).hexdigest()


def q(s):
    """Chaîne YAML entre guillemets, non-ASCII échappé comme le fait Unity."""
    out = []
    for ch in s:
        if ch == "\\":
            out.append("\\\\")
        elif ch == '"':
            out.append('\\"')
        elif ch == "\n":
            out.append("\\n")
        elif ord(ch) < 128:
            out.append(ch)
        else:
            out.append("\\u%04X" % ord(ch))
    return '"' + "".join(out) + '"'


def lignes_yaml(cle, lignes, indent):
    p = " " * indent
    if not lignes:
        return f"{p}{cle}: []\n"
    s = f"{p}{cle}:\n"
    for l in lignes:
        s += (f"{p}- locuteur: {q(l['locuteur'])}\n"
              f"{p}  texte: {q(l['texte'])}\n"
              f"{p}  reactionNova: {R[l['reaction']]}\n"
              f"{p}  pointDeReprise: {1 if l['reprise'] else 0}\n"
              f"{p}  pauseApres: {l['pause']}\n")
    return s


def entete(script, nom):
    return ("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n"
            "  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n"
            "  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 0}\n"
            "  m_Enabled: 1\n  m_EditorHideFlags: 0\n"
            f"  m_Script: {{fileID: 11500000, guid: {guid(SCRIPTS + '/' + script + '.cs')}, type: 3}}\n"
            f"  m_Name: {nom}\n  m_EditorClassIdentifier: \n")


def ecrire(chemin, contenu):
    complet = os.path.join(RACINE, chemin)
    os.makedirs(os.path.dirname(complet), exist_ok=True)
    with open(complet, "w", encoding="utf-8", newline="\n") as f:
        f.write(contenu)


def meta_asset(chemin):
    ecrire(chemin + ".meta", f"fileFormatVersion: 2\nguid: {guid(chemin)}\nNativeFormatImporter:\n"
           "  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")


def dialogue(d):
    chemin = f"{DONNEES}/{d['nom']}.asset"
    s = entete("Dialogue", d["nom"])
    s += f"  identifiant: {d['identifiant']}\n  noteAuteur: {q(d['note'])}\n"
    s += lignes_yaml("lignes", d["lignes"], 2)
    s += lignes_yaml("lignesReprise", d["reprise"], 2)
    s += lignes_yaml("lignesInterruption", d["interruption"], 2)
    ecrire(chemin, s)
    meta_asset(chemin)


def reactions(r):
    chemin = f"{DONNEES}/{r['nom']}.asset"
    s = entete("ReactionsGloussement", r["nom"])
    s += f"  delaiEntreReactions: {r['delai']}\n  parEtape:\n"
    for etape, lignes in r["parEtape"]:
        s += f"  - etape: {E[etape]}\n"
        s += lignes_yaml("repliques", lignes, 4)
    s += lignes_yaml("repliquesAttente", r["attente"], 2)
    ecrire(chemin, s)
    meta_asset(chemin)


def etapes(t):
    chemin = f"{DONNEES}/{t['nom']}.asset"
    s = entete("TextesEtapes", t["nom"])
    s += "  etapes:\n"
    for etape, obj, aide in t["etapes"]:
        s += f"  - etape: {E[etape]}\n    objectif: {q(obj)}\n    aide: {q(aide)}\n"
    s += (f"  souvenirIdentifiant: {t['souvenirId']}\n  souvenirTitre: {q(t['souvenirTitre'])}\n"
          f"  souvenirTexte: {q(t['souvenirTexte'])}\n")
    ecrire(chemin, s)
    meta_asset(chemin)


def metas_scripts():
    dossier = os.path.join(RACINE, SCRIPTS)
    for base, _, fichiers in os.walk(dossier):
        for f in fichiers:
            if not f.endswith(".cs"):
                continue
            rel = os.path.relpath(os.path.join(base, f), RACINE).replace(os.sep, "/")
            ecrire(rel + ".meta", f"fileFormatVersion: 2\nguid: {guid(rel)}\nMonoImporter:\n  externalObjects: {{}}\n"
                   "  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n"
                   "  userData: \n  assetBundleName: \n  assetBundleVariant: \n")


# ---------------------------------------------------------------- MARKDOWN

def md_lignes(lignes):
    s = ""
    for l in lignes:
        geste = f" *(Nova : {l['reaction']})*" if l["reaction"] != "Aucune" else ""
        rep = " ⟲" if l["reprise"] else ""
        src = f" — <sub>{l['source']}</sub>" if l["source"] else ""
        if l["locuteur"]:
            s += f"- **{l['locuteur']} :** {l['texte']}{geste}{rep}{src}\n"
        else:
            s += f"- *[{l['texte']}]*{geste}{rep}{src}\n"
    return s


def markdown():
    s = "# Scène 1 du prototype : le gloussement et la petite chaise\n\n"
    s += ("Texte de référence des sous-titres. **Ce fichier est généré** par `outils/generer_donnees.py`, "
          "qui produit aussi les ScriptableObjects du dossier `Donnees/Scene01_GloussementChaise/`. "
          "Pour changer un texte : modifier l'asset dans Unity (inspecteur), ou modifier le script Python puis le relancer.\n\n"
          "Légende : *(Nova : …)* geste ou son de Nova déclenché avec la ligne · ⟲ point de reprise si la confidence est quittée · "
          "« p. X » = page du récit, « ajout » = écrit pour le jeu.\n\n")
    s += "## Déroulé\n\n| Étape | Objectif affiché | Aide (après 25 s) |\n|---|---|---|\n"
    for etape, obj, aide in ETAPES["etapes"]:
        s += f"| {etape} | {obj} | {aide or '—'} |\n"
    s += "\n## Réactions au gloussement (ingénieur)\n\n"
    s += f"Une réplique au plus toutes les {REACTIONS['delai']:.0f} s ; il se retourne vers Nova à chaque gloussement.\n\n"
    for etape, lignes in REACTIONS["parEtape"]:
        s += f"**{etape}**\n\n" + md_lignes(lignes) + "\n"
    s += "**Pendant le trajet, s'il attend Nova**\n\n" + md_lignes(REACTIONS["attente"]) + "\n"
    for d, titre in ((CONFIDENCE, "Confidence : la pluie"), (DEPART, "Départ vers le mess"),
                     (CHAISE, "La petite chaise"), (FIN, "Fin de scène")):
        s += f"## {titre}\n\n*{d['note']}*\n\n" + md_lignes(d["lignes"]) + "\n"
        if d["reprise"]:
            s += "**Si Nova revient après s'être éloignée**\n\n" + md_lignes(d["reprise"]) + "\n"
        if d["interruption"]:
            s += "**Si Nova s'éloigne en pleine confidence**\n\n" + md_lignes(d["interruption"]) + "\n"
    s += f"## Souvenir débloqué\n\n**{ETAPES['souvenirTitre']}** : {ETAPES['souvenirTexte']}\n"
    chemin = os.path.join(os.path.dirname(os.path.abspath(__file__)), "Textes_Scene01_GloussementChaise.md")
    with open(chemin, "w", encoding="utf-8", newline="\n") as f:
        f.write(s)


if __name__ == "__main__":
    for d in (CONFIDENCE, DEPART, CHAISE, FIN):
        dialogue(d)
    reactions(REACTIONS)
    etapes(ETAPES)
    metas_scripts()
    markdown()
    print("Données générées dans", RACINE)
