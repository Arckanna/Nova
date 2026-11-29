# Poule Nova

Jeu d'aventure en 3D, réalisé avec Unity. On y joue **Nova**, la première poule d'une colonie lunaire,
au milieu de cinq astronautes : l'ingénieur en chef, la biologiste, le pilote, le médecin et le commandant.
Nova saute en faible gravité, glousse, picore et écoute les confidences de l'équipage.
Le ton est comique et bienveillant : pas de combat, pas de mort.

- Jeu solo, vue à la troisième personne, en français
- PC Windows, clavier et souris ou manette
- Le jeu complet comptera 5 chapitres. Ce dépôt contient pour l'instant le **prototype** : la serre, le couloir
  et le coin du mess, avec une première scène jouable.

## Ce qu'il te faut

- **Unity 6.3 LTS** (série 6000.3), installé avec Unity Hub, avec le module « Windows Build Support (Mono) ».
- **Git**, ou GitHub Desktop.

Les paquets (URP, nouvel Input System, uGUI/TextMeshPro, navigation IA) sont listés dans
`Packages/manifest.json` : Unity les télécharge tout seul à la première ouverture.

## Ouvrir le projet

1. Clone le dépôt :
   ```
   git clone https://github.com/Arckanna/Nova.git
   ```
2. Unity Hub → **Add** → **Add project from disk** → choisis le dossier `Nova` que tu viens de cloner
   (celui qui contient `Assets/` et `Packages/`).
3. Choisis Unity 6.3 LTS quand le Hub la demande, puis ouvre. La première ouverture prend plusieurs minutes.
4. Si Unity propose d'activer le nouveau système d'entrées et de redémarrer, réponds **Yes**.
   S'il propose d'importer les ressources TextMeshPro, accepte (sinon : **Window → TextMeshPro → Import TMP
   Essential Resources**).
5. Menu **Poule Nova → Construire la maquette grise**, puis **Poule Nova → Installer la scène du gloussement**.
6. **Ctrl+S**, puis **Play**.

> Si le menu « Poule Nova » n'apparaît pas, ouvre la fenêtre **Console** : une erreur de compilation bloque les
> menus. Le code n'a encore jamais été compilé dans un vrai Unity, alors une première erreur est possible.

### Après la première ouverture : committer les fichiers créés par Unity

Unity crée des fichiers à garder dans le dépôt :

- les fichiers **`.meta`** des scripts qui n'en ont pas encore (`Scripts/Nova/` et `Editor/`), ainsi que ceux
  des nouveaux dossiers, scènes et matériaux ;
- le dossier **`ProjectSettings/`**, dont `ProjectSettings/ProjectVersion.txt` qui fige la version d'Unity ;
- **`Packages/packages-lock.json`**, qui fige la version des paquets.

Un fichier `.meta` contient l'identifiant qu'Unity utilise pour relier les objets entre eux. S'il manque dans le
dépôt, chaque copie du projet en invente un autre et les liens se cassent. Après la première ouverture :

```
git add -A
git commit -m "Fichiers créés par Unity à la première ouverture"
git push
```

Les dossiers `Library/`, `Temp/`, `Logs/`, `UserSettings/` et `Build/` sont reconstruits par Unity : le
`.gitignore` les exclut déjà.

## Commandes

| Action | Clavier (AZERTY / QWERTY) | Manette |
|---|---|---|
| Se déplacer | Z Q S D / W A S D, ou flèches | stick gauche |
| Caméra | souris | stick droit |
| Sauter (de nouveau en l'air : battement d'ailes) | Espace | bouton bas (A / Croix) |
| Courir | Maj gauche | clic stick gauche ou gâchette droite |
| Interagir | E | bouton gauche (X / Carré) |
| Glousser | A (AZERTY) / Q (QWERTY) | bouton haut (Y / Triangle) |
| Quitter une confidence | Retour arrière | bouton droit (B / Rond) |
| Retour au dernier point sûr | R | Select / Share |
| Pause | Échap | Start / Options |
| Compteur d'images | F3 | |

## Structure des dossiers

```
Assets/PouleNova/
  Editor/                              outils d'éditeur : maquette grise, scène de test du saut
  Scripts/Nova/                        déplacement, saut, caméra, entrées et points sûrs de Nova
  Scripts/Scenes/                      gloussement, confidence, petite chaise, sous-titres, pause, sauvegarde
  Scripts/Scenes/Editor/               outil d'installation de la scène du gloussement
  Donnees/Scene01_GloussementChaise/   dialogues et étapes de la scène (ScriptableObjects modifiables)
  Materiaux/, Rendu/, Scenes/          créés par les outils à la première utilisation
Docs/Scene01_GloussementChaise/        documentation et textes de la scène 1, script de génération des données
Packages/manifest.json                 liste des paquets Unity
Plan_maquette.png                      plan de la maquette grise
LISEZMOI.md                            détail de la maquette grise (dimensions, objets nommés)
```

Tout le code est dans l'espace de noms `PouleNova`.

## Scènes

Les scènes ne sont pas encore dans le dépôt : elles sont **construites par des menus** d'Unity, à partir du code.

| Menu | Ce qu'il fait |
|---|---|
| **Poule Nova → Construire la maquette grise** | Construit `Assets/PouleNova/Scenes/Maquette_Serre_Couloir_Mess.unity` : serre (16 × 12 m), couloir (3 × 12 m) et coin du mess (12 × 9 m) en formes simples, avec Nova et un ingénieur provisoire. L'ajoute en tête des scènes du build. |
| **Poule Nova → Installer la scène du gloussement** | Ajoute à la maquette la scène 1 : Nova glousse près de l'ingénieur, picore les graines qu'il lui verse, écoute sa confidence sur la pluie, le suit au mess et saute sur sa petite chaise. |
| **Poule Nova → Créer la scène de test du saut** | Crée une petite scène pour régler les sauts en faible gravité. |

Attention : relancer **Construire la maquette grise** reconstruit la scène de zéro. Pour retoucher le décor à la
main, duplique d'abord la scène (Ctrl+D dans la fenêtre Project) et travaille sur la copie.

## Pour aller plus loin

- [LISEZMOI.md](LISEZMOI.md) : plan détaillé de la maquette et objets à ne pas renommer.
- [Docs/Scene01_GloussementChaise/LISEZMOI_Scene01.md](Docs/Scene01_GloussementChaise/LISEZMOI_Scene01.md) :
  déroulé de la scène 1, modification des textes, critères de recette du cahier des charges.
- [Docs/Scene01_GloussementChaise/Textes_Scene01_GloussementChaise.md](Docs/Scene01_GloussementChaise/Textes_Scene01_GloussementChaise.md) :
  tous les dialogues de la scène 1.
