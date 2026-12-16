# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Projet

Jeu Unity « cozy » d'hiver : le joueur tient un stand et prépare des boissons chaudes (marmite, chauffe-lait, machine à café) pour des clients. Vue à la première personne, interaction au clic.

- **Unity 6000.6.11f1**, URP 17, Input System, Cinemachine, AI Navigation, ProBuilder, DOTween (Pro), BroAudio.
- Packages du registre scopé Helteix (`https://upm.pckgs.io`) : `com.helteix.singletons` (`Singleton<T>`), `com.helteix.tools`.
- **Hot Reload** (`com.singularitygroup.hotreload`) est installé et désactive l'Auto Refresh d'Unity : un fichier modifié hors de l'éditeur n'apparaît qu'après **Ctrl+R** dans Unity (et une scène ouverte modifiée sur disque demande à être rechargée).
- Commentaires, tooltips et docs XML du code sont **en français** : garder cette convention.

## Commandes

Pas de pipeline CLI ni de tests existants. L'éditeur est installé dans `C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe`. Le mode batch ne peut pas tourner sur le projet tant que l'éditeur l'a ouvert : travailler sur une copie du projet (dans le scratchpad), puis recopier uniquement les fichiers modifiés avec leur `.meta`.

```bash
# Compilation / exécution d'une méthode d'éditeur
Unity.exe -batchmode -nographics -quit -projectPath <copie> -executeMethod <Namespace.Classe.Methode> -logFile <log>

# Tests (Unity Test Framework 1.8) ; -testFilter pour un seul test
Unity.exe -batchmode -nographics -projectPath <copie> -runTests -testPlatform PlayMode -testFilter <NomComplet> -testResults <results.xml> -logFile <log>
```

Scènes de build (`ProjectSettings/EditorBuildSettings.asset`) : `Assets/Scenes/Menu.unity`, `Assets/Scenes/Gameplay.unity`. `Gameplay_CookingTest*.unity` et `Test_Dydou.unity` sont des scènes de test / level design.

## Architecture

### Assemblies (`Assets/Scripts`)
- `CozyGame.Core` : sans dépendance. `GameController` (statique) charge `Resources/GameMetrics.asset` avant le chargement de scène ; `GameMetrics.Global` y donne accès (noms des scènes Menu/Game).
- `CozyGame.Gameplay` : référence Core, Input System, Helteix.Singletons, Helteix.Tools. Tout le gameplay.
- `CozyGame.Editor` : outils d'éditeur. `CupDebrisBuilder` (menu `CozyGame/Rebuild Cup Debris`) découpe le modèle de la tasse en morceaux ; à relancer si ce modèle change.
- `ZTools.*` : bibliothèque interne réutilisable (Logger, ObjectiveSystem, RewardSystem + samples), indépendante du jeu.
- `Assets/Externals`, `Assets/Plugins` : tiers (vTabs/vHierarchy/vFolders/vInspector, DOTween). Ne pas modifier.

### Système d'interaction (`Gameplay/Interaction`, `Gameplay/Character`)
- `PlayerInteraction` lance un rayon depuis la caméra. Clic gauche → `IInteractable.Interact` sur la cible ; clic droit → lâche l'objet tenu, ou, maintenu sur une cible, `IHoldInteractable.HoldInteract`. `CanInteract` sert à la fois de garde et pour l'UI. `AimPoint` donne le point visé.
- `Carryable` : tout objet transportable. Pas de physique libre : il est toujours tenu par un `ICarryHolder` (`Hands` ou `ItemSlot`), ou retourne seul à sa position d'origine quand il est lâché/utilisé. Créé par une `ItemSource` (`Carryable.Spawn`), il est détruit au lieu de revenir. Le `Carryable` notifie son détenteur via `ICarryHolder.OnItemRemoved` (dans `Detach`), ce qui garde les deux côtés synchronisés : passer par `AttachTo`/`Release`, ne jamais reparenter un Carryable à la main.
- Seule exception, définitive : une tasse tirée de la pile et jetée (clic droit maintenu) est lancée par `Throwable`. Son vol est calculé (SphereCast à chaque frame, il ignore les triggers et le joueur) ; à l'impact elle laisse ses `Debris` (Rigidbody, couche `Ignore Raycast`), qui s'effacent en fondu.
- Les colliders d'un objet tenu sont désactivés (le rayon ne le touche pas) ; un `ItemSlot` plein désactive son propre collider pour que les objets posés restent visables.
- Les comportements sont des composants séparés sur le même GameObject : `Carryable` gère le transport, `Ingredient`/`Container` le contenu (`[RequireComponent(typeof(Carryable))]`). Pour lire ce que tient le joueur : `Hands.TryGetHeld(out T)`.
- Orientation en main : `Hands` tourne l'objet vers l'œil (le point de prise est décalé à droite de la caméra), puis applique `Carryable.heldRotation`, un décalage propre au modèle (-90° en Y pour les bouteilles, dont l'étiquette est modélisée sur le côté).

### Cuisine (`Gameplay/Cooking`)
- Données en ScriptableObjects (menu `CozyGame/...`), rangées dans `Assets/Resources/Cooking/{Ingredients,Toppings,Machines,Recipes}` : `IngredientData` (bouteille/base), sous-types `ToppingData` et `CupAdditionData` (poudre, œuf, sucre, épices), `MachineData`, `RecipeData`. Les propriétés utilisent `[field: SerializeField] ... { get; private set; }`.
- Flux : bouteille (`Ingredient`) versée dans une `Machine`, ou simple clic si la machine a un `MachineData.BuiltInIngredient` (le Chauffe Lait fournit son lait, il n'y a pas de bouteille de lait) → `Working` pendant `MachineData.WorkDuration` (via `Awaitable`, annulé par `destroyCancellationToken`) → `Ready` → tasse vide en main remplie. Ensuite, dans la tasse posée (`Container`) : ajouts (`CupAdditionData`, seulement si déjà remplie) et toppings. Une tasse jetée garde son contenu jusqu'au bris ; une tasse de la scène lâchée retourne à sa place, vidée.
- `CoffeeMachine` étend `Machine` (surcharger `CanInteract` pour les règles spécifiques). `ContainerVisual` réagit à `Container.ContentChanged` ; `CookingDebugHUD` affiche l'état pour le debug.
- Le code asynchrone utilise `Awaitable` (Unity 6), pas de coroutines.

## Game design

La source de vérité est le board Miro « Cozy Winter Game » et le GDD Google Doc « CozyGame - GDD », mais seules certaines sections sont à jour (voir la mémoire du projet pour les sections validées et les règles qui priment sur le board).
