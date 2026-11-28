# Scène 1 du prototype : le gloussement et la petite chaise

Première scène jouable du prototype. Nova glousse près de l'ingénieur assis à l'écart dans la serre. Il réagit et lui verse des graines. Elle reste près de lui, il lui confie que la pluie lui manque, puis il l'emmène au mess où elle monte sur sa petite chaise.

Tous les textes sont en français, affichés en sous-titres, et stockés dans des ScriptableObjects modifiables sans toucher au code.

> **Important : le code n'a pas encore été compilé dans Unity.** Il a été écrit et relu avec soin, mais je n'ai pas Unity sous la main. À la première ouverture, si la Console affiche une erreur rouge, copie-moi le premier message et je corrige.

## Installer (5 minutes)

Les fichiers sont déjà rangés dans le projet `PouleNova` du dossier partagé :

```
Assets/PouleNova/Scripts/Scenes/          les scripts de la scène (namespace PouleNova)
Assets/PouleNova/Scripts/Scenes/Editor/   l'outil d'installation
Assets/PouleNova/Donnees/Scene01_GloussementChaise/   les textes (ScriptableObjects)
```

1. Ouvre le projet, puis la maquette (**Poule Nova → Construire la maquette grise** si ce n'est pas déjà fait).
2. Si Unity ne l'a pas encore proposé : **Window → TextMeshPro → Import TMP Essential Resources** (sinon les textes sont invisibles).
3. Menu **Poule Nova → Installer la scène du gloussement**. L'outil retrouve dans la maquette Nova, `Ingenieur_provisoire`, `PlaceIngenieur` et `ChaiseDeNova`. Il ajoute ensuite les composants, le trajet de l'ingénieur, les graines, la zone de confidence, l'interface (sous-titres, objectif, indications, pause) et relie les textes.
4. **Ctrl+S**, puis **Play**.

Si tu reconstruis la maquette, relance l'étape 3. Pour rejouer depuis le début à chaque test, sélectionne l'objet `Scene_GloussementChaise/Systemes` et coche **Ignorer Sauvegarde En Editeur**, ou fais un clic droit sur le composant Scénario puis **Effacer la sauvegarde**.

## Déroulé et commandes

| Étape (sauvegardée) | Ce que fait le joueur | Ce qui se passe |
|---|---|---|
| Début | Traverse la serre et **glousse** (A en AZERTY, bouton haut à la manette) près de l'ingénieur | Il se retourne : « Évidemment. Toi, tu es contente de me voir tant que j'ai ça. » et verse des graines |
| Graines servies | **Picore** trois fois (E, bouton gauche) | Les graines disparaissent une à une |
| Rejoindre l'ingénieur | **Reste** près de lui 1,5 s | La confidence sur la pluie démarre (environ 1 min). E fait avancer le texte |
| Suivre au mess | Suit l'ingénieur par la porte nord et le couloir | Il s'arrête et l'appelle si elle traîne |
| Monter sur la chaise | **Saute** (Espace) sur l'assise à 45 cm | « C'est une adaptation ergonomique… », puis le souvenir « Secret professionnel » |
| Terminée | Exploration libre | Nova peut redescendre de sa chaise |

Pendant la confidence, s'éloigner ou appuyer sur **Retour arrière** (bouton droit à la manette) la met en pause. Quand Nova revient, l'ingénieur dit « Te revoilà. Bon… où j'en étais. » et reprend au dernier passage marqué.

**Échap / Start** ouvre la pause : Reprendre, Nova est coincée, taille du texte (80 à 200 %), avance automatique des dialogues ou non, Quitter. **F3** affiche le compteur d'images.

## Modifier un texte

Dans Unity, clique sur un fichier de `Donnees/Scene01_GloussementChaise/` : chaque ligne a un locuteur, un texte, un geste de Nova et une case « point de reprise ». Laisse le locuteur vide pour une didascalie (affichée en italique entre crochets). Dans les objectifs, `{glousser}`, `{interagir}`, `{sauter}`, `{quitter}` sont remplacés par la touche du clavier ou de la manette utilisée.

Le script complet, avec la source de chaque réplique dans le récit, est dans [Textes_Scene01_GloussementChaise.md](Textes_Scene01_GloussementChaise.md), à côté de ce fichier. Il est produit, avec les assets, par `generer_donnees.py` (lancer `python3 generer_donnees.py ../..` depuis ce dossier pour tout régénérer après avoir modifié les textes dans le script ; cela écrase les modifications faites dans l'inspecteur).

## Les 7 critères de recette

| # | Critère du cahier des charges | Ce que fait la scène | Comment le vérifier |
|---|---|---|---|
| 1 | Trajet serre-mess ×10 sans traverser un mur ni rester bloqué | Rien de la scène ne ferme le passage. L'ingénieur suit un trajet balisé et attend Nova. La chaise reste cachée jusqu'à ce qu'il la montre. | Faire 10 fois la scène jusqu'au mess (nouvelle partie à chaque fois). Noter tout blocage et sa position. Le gros du critère dépend du contrôleur de Nova et de la maquette. |
| 2 | Sauts obligatoires au clavier et à la manette, sans perte après un raté | Le seul saut obligatoire est la chaise (45 cm). Un raté fait retomber Nova au sol, sans rien perdre. Après 20 s près de la chaise, l'indication « Se poser » propose un bond assisté. R ou « Nova est coincée » ramène au dernier point sûr. | Rater exprès 3 fois, puis réussir, au clavier puis à la manette. |
| 3 | Chaque objet interactif a une indication, chaque action un retour | Graines : « [E] Picorer ». Ingénieur : « [E] Rester l'écouter » si la confidence a été quittée. Chaise : « [E] Se poser ». Chaque action fait rebondir l'objet (et joue un son s'il est fourni). Le gloussement fait rebondir Nova et la tête de l'ingénieur. | Approcher chaque objet, vérifier l'indication, agir, constater le retour. |
| 4 | Une confidence peut être quittée puis relancée sans bloquer la mission | S'éloigner ou Retour arrière l'interrompt. L'ingénieur dit une réplique, et la ligne atteinte est mémorisée. Revenir la relance au dernier point de reprise. | Quitter au début, au milieu, à l'avant-dernière ligne. Revenir à chaque fois et finir. |
| 5 | Après fermeture et relance, l'étape et ses objets sont restaurés | Sauvegarde JSON à chaque étape (`%USERPROFILE%\AppData\LocalLow\Poule Nova\Poule Nova\poulenova_sauvegarde.json`). Au chargement : graines servies ou mangées, chaise visible ou non, ingénieur à sa place, Nova sur le point sûr de l'étape. | Quitter le jeu à chaque étape (build Windows), relancer, vérifier. À l'étape « Suivre au mess », l'ingénieur repart de la serre. |
| 6 | 3 testeurs, au moins 2 finissent sans explication orale | Objectif toujours affiché, aide avec la vraie touche après 25 s sur la même étape, aide sous les sous-titres (« [E] Continuer   [Retour arrière] S'éloigner »). | Faire jouer 3 personnes sans rien dire. Noter où elles hésitent et si elles finissent. |
| 7 | Mesurer les performances et noter les chutes prolongées | `MesureImages` note toute chute sous 60 img/s de plus d'1 s, avec l'étape en cours. Un rapport `perf_<date>.csv` est écrit en quittant, dans le même dossier que la sauvegarde. | Jouer la scène sur le PC de référence, ouvrir le CSV. |

## Suppositions (à corriger si besoin)

- **Deux soirs réunis en un.** Dans le récit, la confidence (chapitre I) et la chaise (chapitre II-Bis) se passent à des semaines d'écart. Le cahier des charges demande de condenser : l'ingénieur emmène donc Nova au mess juste après la confidence. Sa réplique « C'est une adaptation ergonomique… », adressée au commandant dans le récit, est ici dite à Nova.
- **Nom affiché : « L'ingénieur ».** Le récit ne lui donne pas de nom.
- **Touche pour quitter une confidence : Retour arrière / bouton droit.** Le cahier des charges ne la précise pas. A et Q sont déjà pris (glousser, se déplacer), et Échap ouvre la pause.
- **Aide « après inactivité » = après 25 s sur la même étape**, réglable dans `AffichageObjectif`.
- **Trois coups de bec** pour finir les graines, réglable dans `TasDeGraines`.
- **Pas de sons fournis.** Les emplacements existent (`NovaExpressions`, `RetourInteraction`) ; en attendant, le retour est visuel. Si l'Animator de Nova a des Triggers nommés comme les gestes (`Cot`, `PencherTete`, `Picorer`…), ils sont joués automatiquement.
- **L'ingénieur provisoire glisse sur son trajet** sans animation de marche ni collisions. Le trajet est fait pour la maquette actuelle : on peut déplacer les points `Trajet_VersMess` dans la scène.
- **Un mur arrête le gloussement, pas un meuble** (objets de moins de 1,8 m ignorés), pour que « le même espace » marche sans calque dédié.
