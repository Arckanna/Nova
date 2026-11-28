# Poule Nova : projet Unity du prototype

Première version du projet : la base technique et la maquette grise (serre, couloir, coin du mess).
Les décors sont des formes simples ; ils servent à régler les déplacements, la caméra et les distances
avant tout travail graphique.

## Ce qu'il te faut

- **Unity 6.3 LTS** (série 6000.3), installé avec Unity Hub, module « Windows Build Support (Mono) » coché.
- Rien d'autre : les paquets (URP, Input System, uGUI/TextMeshPro, navigation IA) sont déclarés dans
  `Packages/manifest.json` et Unity les télécharge à la première ouverture.

## Ouvrir le projet (première fois)

1. Copie le dossier `PouleNova` sur ton PC (par exemple `Documents/Unity/PouleNova`).
2. Unity Hub → **Add** → **Add project from disk** → choisis le dossier `PouleNova`.
3. Choisis ta version Unity 6.3 LTS quand le Hub la demande, puis ouvre. La première ouverture prend
   plusieurs minutes (import des paquets).
4. Si Unity demande d'activer le nouveau système d'entrées et de redémarrer, réponds **Yes**.
5. Menu **Poule Nova → Construire la maquette grise**. L'outil :
   - active le rendu URP s'il ne l'est pas déjà,
   - crée les matériaux gris dans `Assets/PouleNova/Materiaux/Maquette/`,
   - construit et enregistre la scène `Assets/PouleNova/Scenes/Maquette_Serre_Couloir_Mess.unity`,
   - l'ajoute en première position des scènes du build Windows.
6. Lance ensuite **Poule Nova → Installer la scène du gloussement** (documentation dans
   `Docs/Scene01_GloussementChaise/`) pour ajouter le gloussement, la confidence et la chaise.
7. Appuie sur **Play**. Nova démarre près de son nid, dans le coin sud-ouest de la serre.

> Si le menu « Poule Nova » n'apparaît pas, regarde la fenêtre **Console** : une erreur de compilation
> bloque les menus. Copie-moi le premier message rouge.

## Commandes (scripts de Nova)

| Action | Clavier (AZERTY / QWERTY) | Manette |
|---|---|---|
| Se déplacer | Z Q S D / W A S D, ou flèches | stick gauche |
| Caméra | souris | stick droit |
| Sauter (appuyer de nouveau en l'air : battement d'ailes) | Espace | bouton bas (A / Croix) |
| Courir | Maj gauche | clic stick gauche ou gâchette droite |
| Interagir | E | bouton gauche (X / Carré) |
| Glousser | A (AZERTY) / Q (QWERTY) | bouton haut (Y / Triangle) |
| Retour au dernier point sûr | R | Select / Share |
| Pause | Échap | Start / Options |

Les touches sont lues par **position** sur le clavier : le même réglage marche en AZERTY et en QWERTY.

## Organisation des dossiers

```
Assets/PouleNova/
  Editor/            outils d'éditeur (MaquetteGrise.cs, NovaSceneDeTest.cs)
  Scripts/Nova/      déplacement, saut, caméra, entrées, points sûrs de Nova
  Scripts/Scenes/    scène du gloussement, de la confidence et de la chaise, menu pause
                     (Editor/InstallateurSceneGloussement.cs)
  Donnees/Scene01_GloussementChaise/   dialogues et étapes de la scène, en données éditables
  Materiaux/         matériaux (Maquette/ = matériaux gris de la maquette)
  Rendu/             réglages URP créés par l'outil si besoin
  Scenes/            scènes Unity
```

Tout le code est dans l'espace de noms `PouleNova`.

## Plan de la maquette

1 unité Unity = 1 mètre. Sol à y = 0. Le nord est vers +Z. Voir aussi `Plan_maquette.png`.

| Espace | Dimensions | Plafond | Contenu |
|---|---|---|---|
| Serre | 16 × 12 m (x −8→8, z 0→12) | 4,5 m | 4 rangées de bacs hydroponiques (0,8 m), LED horticoles, nid (sud-ouest), parcours caisse 0,4 m → caisse 0,9 m → perchoir 1,4 m, étagère escaladable, banc de l'ingénieur au fond nord-est, 2 hublots, 2 panneaux du prologue |
| Couloir central | 3 × 12 m (x −1,5→1,5, z 12→24) | 2,8 m | sas aux deux bouts, goulotte de câbles à enjamber (0,2 m), caisses, hublot bas à hauteur de poule, portes fermées de l'atelier et du poste de commande |
| Coin du mess | 12 × 9 m (x −6→6, z 24→33) | 3 m | longue table (plateau 0,78 m), 6 chaises magnétiques, place de l'ingénieur, petite chaise de Nova (assise 0,45 m, mini-gamelle), cuisine, bol de Nova, premier œuf sous cloche, grand hublot avec vue sur la Terre |

Objets nommés que d'autres scripts retrouvent par leur nom (ne pas les renommer ni les déplacer) :
`Nova`, `Main Camera`, `Ingenieur_provisoire` (et son enfant `Tete`), `PlaceIngenieur`, `ChaiseDeNova`,
`Repere_ChaiseDeNova`, `Repere_Confidence`, `Boite de graines`. Les portes serre→couloir et couloir→mess
doivent rester en x = 0.
Repères vides pour placer les futurs objectifs : `Repere_Nid`, `Repere_Perchoir`, `Repere_Confidence`,
`Repere_ChaiseDeNova`.

**Important** : relancer le menu reconstruit la scène de zéro. Pour retoucher le décor à la main, duplique
d'abord la scène (Ctrl+D dans la fenêtre Project) et travaille sur la copie.

## Figer la version

À la première ouverture, Unity écrit `ProjectSettings/ProjectVersion.txt` et
`Packages/packages-lock.json`. Garde ces deux fichiers : ils figent la version exacte d'Unity et des paquets,
comme le demande le cahier des charges.

## Versionner le projet

Les fichiers `.gitignore` et `.gitattributes` sont prêts pour un dépôt Git (GitHub par exemple).
Le dossier `Library/` ne doit jamais être versionné : Unity le reconstruit.
