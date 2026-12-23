# Dead Ops 3D

## Description
Il s'agit d'un **FPS multijoueur** en mode **tous contre tous** (Deathmatch), développé en **C#** en utilisant la bibliothèque graphique **Raylib**. Ce projet a été conçu et réalisé pour les **portes ouvertes du CPNE-TI 2025**.

## Prérequis
- **SDK .NET 10** (nécessaire pour la compilation du jeu).

## Comment installer le jeu

1. **Téléchargez le fichier ZIP** :
   - [Télécharger le ZIP](https://git.s2.rpn.ch/MonnierM/fps-multijoueur-raylib/-/archive/main/fps-multijoueur-raylib-main.zip)
   
2. **Décompressez le fichier ZIP** dans le répertoire de votre choix.

3. **Compiler le jeu** :
   - Ouvrez un terminal dans le dossier où vous avez décompressé les fichiers.
   - Exécutez la commande suivante pour compiler le jeu :
     ```bash
     cd chemin/vers/mon/dossier
     dotnet build
     ```

4. **Lancer le jeu** :
   ```bash
   dotnet run --project fps-multijoueur-raylib
   ```
   Il n'y a rien d'autre à installer ni à configurer.

## Comment jouer
Choisissez un pseudo au démarrage. Il est gardé pour la prochaine fois.

### Pour héberger une partie :
1. Allez dans **Heberger**, donnez un nom au serveur et appuyez sur Entrée.

### Pour rejoindre une partie :
1. Les parties du réseau local apparaissent toutes seules dans **Jouer**.
2. Cliquez sur une partie pour la rejoindre.

Si une partie n'apparaît pas, entrez l'adresse IP de l'hôte dans **Direct Connect** puis appuyez sur Entrée.

### Personnage
Choisissez votre personnage dans l'onglet **Personnage** du menu principal : robot, astronaute ou pieuvre. Les autres joueurs vous voient avec ce personnage.

Tous les joueurs doivent avoir la même version du jeu, sinon ils ne se voient pas.

### Paramètres
Les paramètres s'ouvrent depuis le menu principal, ou avec **Échap** pendant la partie : fenêtre, limite d'images par seconde, résolution 3D, souris, volume et touches. Ils sont gardés dans `settings.json` ; supprimez ce fichier pour revenir aux valeurs de départ. **F11** passe du plein écran à une fenêtre.

Si le jeu est lent, baissez d'abord la **résolution 3D**.

## Images
Les images seront ajoutées prochainement pour illustrer l'interface utilisateur et le gameplay.

## Auteurs
Ce projet a été développé par l'équipe suivante :
- **Fahme Elias**
- **Mazyad Hussein**
- **Mazyad Mehdy**
- **Monnier Mathéo**
- **Calame Quentin**
- **Margotin Virgile**

---

## Remarques importantes

- Tous les joueurs doivent être sur le **même réseau local** et utiliser la **même version** du jeu.
- Sur le PC de l'hôte, le pare-feu doit autoriser le jeu : port **3855 en TCP** (partie) et **3856 en UDP** (liste des serveurs). Sous Windows, acceptez la demande qui s'affiche la première fois.
- Certains réseaux, par exemple un Wi-Fi public ou scolaire, empêchent les PC de communiquer entre eux. Utilisez alors un autre réseau ou un câble.

Amusez-vous bien et n'hésitez pas à partager vos retours !

