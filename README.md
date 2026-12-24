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

## Versions déjà compilées
GitHub compile le jeu pour Windows, Linux et macOS à chaque modification : ouvrez l'onglet **Actions**, cliquez sur la dernière exécution et téléchargez le fichier de votre système. Il n'y a pas besoin d'installer .NET.

La version web est mise à jour à chaque modification de la branche `main`. La première fois, choisissez **GitHub Actions** comme source dans **Settings > Pages**.

Pour la compiler soi-même : `dotnet workload install wasm-tools`, puis `dotnet publish web/DeadOpsArcade3D.Web.csproj -c Release`.

## Tests
Les tests vérifient les connexions entre tous les types de joueurs (PC, PC dont le pare-feu bloque l'UDP, navigateur) : arrivée, mouvements, tirs, scores, départ et perte du réseau. Fermez d'abord le jeu, car ils utilisent les mêmes ports, puis lancez dans le dossier du projet :
```bash
dotnet test
```
Ils durent moins d'une minute et n'ouvrent pas de fenêtre. GitHub les lance aussi à chaque modification, sous Linux et sous Windows.

## Comment jouer
Choisissez un pseudo au démarrage. Il est gardé pour la prochaine fois.

### Pour héberger une partie :
1. Allez dans **Héberger**, donnez un nom à la partie et cliquez sur **Héberger**.

### Pour héberger une partie avec Docker :
Le conteneur contient seulement le serveur : pas de fenêtre ni de carte graphique. Il fonctionne aussi sur un processeur ARM, comme celui d'un Raspberry Pi. Dans le dossier du projet :
```bash
docker compose up -d --build
```
Le nom de la partie se change dans `compose.yaml`.

- **Sous Linux**, la partie apparaît dans la liste de la page **Jouer**.
- **Sous Windows et macOS**, Docker bloque la recherche automatique. Lancez plutôt les commandes suivantes, puis rejoignez la partie avec l'adresse IP du PC :
  ```bash
  docker build -t dead-ops-3d-server .
  docker run -d -p 3855:3855 -p 3855:3855/udp dead-ops-3d-server "Nom de la partie"
  ```

Sans Docker, le jeu peut faire la même chose : `DeadOpsArcade3D --server "Nom de la partie"`.

### Pour rejoindre une partie :
1. Les parties du réseau local apparaissent toutes seules dans **Jouer**.
2. Cliquez sur une partie pour la rejoindre.

Si une partie n'apparaît pas, entrez l'adresse IP de l'hôte en bas de la page **Jouer**, puis cliquez sur **Rejoindre**.

### Pour jouer sur le serveur principal :
Dans **Jouer**, cliquez sur **Rejoindre le serveur principal**. Il fonctionne depuis n'importe où, sur PC comme dans un navigateur, iPhone et Firefox compris. Son adresse est dans `NetworkSettings.ONLINE_HOST`.

Le point sous le bouton indique si le serveur est en ligne, avec le nombre de joueurs. Un serveur accepte 32 joueurs au plus.

### Pour jouer dans un navigateur :
1. Sur le PC qui héberge, allez dans **Héberger** et cliquez sur **Copier le lien**, puis envoyez ce lien aux joueurs.
2. Ouvrez le lien dans **Chrome** ou **Edge**, sur le même réseau que l'hôte.
3. Si le navigateur demande l'accès au réseau local, acceptez.

La version web se trouve sur <https://mathorck.github.io/DeadOps3D/>. Elle permet de rejoindre une partie, mais pas d'en héberger une.

### Sur un téléphone ou une tablette :
La version web affiche des commandes tactiles. Tenez l'appareil à l'horizontale.

- **À gauche** : joystick pour marcher ; poussez-le à fond vers l'avant pour courir.
- **À droite** : glissez le doigt pour tourner la caméra, même depuis le bouton **Tirer**.
- **Accroupi** reste actif jusqu'au prochain appui. Gardez le doigt sur **Scores** pour voir la liste, et sur **Emotes** pour choisir une emote.

Pour rejoindre un PC du réseau local, il faut un appareil **Android** : sur iPhone et iPad, les navigateurs l'interdisent. Le serveur principal, lui, marche partout.

### Scores et emotes
- Gardez **Tab** pour voir les éliminations et les morts de chaque joueur.
- Gardez **E**, visez une emote avec la souris puis relâchez. Relâcher au centre annule. **Ctrl + 1 à 6** joue directement une emote.

### Personnage
Choisissez votre personnage dans l'onglet **Personnage** du menu principal : robot, astronaute ou pieuvre. Les autres joueurs vous voient avec ce personnage.

Tous les joueurs doivent avoir la même version du jeu, sinon ils ne se voient pas.

### Paramètres
Les paramètres s'ouvrent depuis le menu principal, ou avec **Échap** pendant la partie : fenêtre, limite d'images par seconde, résolution 3D, souris, volume et touches. Ils sont gardés dans `settings.json` ; supprimez ce fichier pour revenir aux valeurs de départ. **F11** passe du plein écran à une fenêtre.

Si le jeu est lent, baissez d'abord la **résolution 3D**.

## Images
Les images seront ajoutées prochainement pour illustrer l'interface utilisateur et le gameplay.

## Auteurs
### v1
La v1 de ce projet a été développé par l'équipe suivante :
- **Fahme Elias**
- **Mazyad Hussein**
- **Mazyad Mehdy**
- **Monnier Mathéo**
- **Calame Quentin**
- **Margotin Virgile**

### v2
- **Monnier Mathéo**
- **Claude Code**
---

## Remarques importantes

- Tous les joueurs doivent être sur le **même réseau local** et utiliser la **même version** du jeu.
- Sur le PC de l'hôte, le pare-feu doit autoriser le jeu : port **3855 en TCP et en UDP** (partie) et **3856 en UDP** (liste des serveurs). Sous Windows, acceptez la demande qui s'affiche la première fois. Si le port 3855 est bloqué en UDP, le jeu continue en TCP.
- Certains réseaux, par exemple un Wi-Fi public ou scolaire, empêchent les PC de communiquer entre eux. Utilisez alors un autre réseau ou un câble.

Amusez-vous bien et n'hésitez pas à partager vos retours !

## Sons

Les bruits de pas, de rechargement, de coups et d'impacts sont de vrais enregistrements libres de droits (CC0), passés dans un filtre au son de la PS1. Merci à leurs auteurs :

- [Metal Footsteps](https://freesound.org/people/mypantsfelldown/sounds/398937/), de mypantsfelldown, découpé par le jeu [Luanti](https://github.com/luanti-org/minetest_game) : les pas sur le métal, les sauts et l'atterrissage
- [Gun reload sounds](https://opengameart.org/content/gun-reload-sounds), de SpringySpringo : le rechargement
- [5 Hit Sounds + Dying](https://opengameart.org/content/5-hit-sounds-dying), de TinyWorlds : les coups reçus et la mort
- [Impact Sounds](https://kenney.nl/assets/impact-sounds), de Kenney : l'atterrissage et le signal d'une élimination
