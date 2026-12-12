# Clients, journée et réputation : design

Validé le 2026-12-12. Source des règles : GDD « CozyGame - GDD » (barème) et décisions de l'utilisateur qui priment sur le GDD.

## Intention

Rendre la boucle principale jouable de bout en bout **avant que l'UI existe** : un client commande, le joueur prépare avec les machines actuelles, sert, est noté ; une journée de 18h à minuit se termine par un récapitulatif, puis la journée suivante commence. Tout ce que l'UI affichera plus tard (commande, heure, récap, déblocages) sort sous forme d'**événements et de données** ; seul le HUD de debug existant les affiche pour tester.

## Objectifs

- Un client à la fois, qui commande 1 ou 2 boissons (chacune avec des toppings), reçoit les boissons une par une, puis part ; le suivant arrive.
- Notation de chaque boisson avec le barème du GDD.
- Journée 18h → 00h (~5 min réelles), lancée par un clic sur le panneau « Open », terminée toute seule.
- Récap de fin de journée : clients servis, ingrédients utilisés, boissons réussies, boissons ratées (+ score, réputation, déblocages).
- Système de réputation : table ordonnée de déblocages (ScriptableObject) + état runtime de ce qui est débloqué.

## Non-objectifs

- Aucune UI (bulle de commande, ticket, écran de récap) : uniquement le HUD de debug.
- **Pas d'argent** : il a été retiré du jeu, la réputation est la seule progression. Pas de boutique ni d'améliorations.
- Pas de tutoriel du jour 1, pas de pop-up « Nouvelle recette » ni de carnet, pas de patience des clients, pas de sauvegarde sur disque.
- Pas de porte pour finir la journée : elle se termine toute seule.

## Anti-objectifs

- Mettre de la logique d'affichage dans les systèmes de jeu (l'UI doit pouvoir se brancher sans les modifier).
- Deux sources de vérité pour les déblocages.
- Faire apparaître des choses en plein service.

## Contraintes

- Conventions du projet (voir `CLAUDE.md`) : commentaires et tooltips en français, `Awaitable` plutôt que coroutines, propriétés `[field: SerializeField] ... { get; private set; }` dans les données, passer par `AttachTo`/`Release` pour les `Carryable`.
- Le code va dans l'assembly `CozyGame.Gameplay` (pas de DOTween : il n'est pas référençable depuis l'asmdef).
- La scène est modifiée par Claude en batchmode sur une copie du projet, puis recopiée (l'éditeur de l'utilisateur garde le projet ouvert).

## Approches considérées

1. **Données de déblocage** — retenu : une classe de base abstraite `UnlockableData : ScriptableObject` dont héritent `IngredientData`, `RecipeData` et `MachineData`. Le champ de la table n'accepte alors que ces types dans l'inspecteur. Écarté : une liste de `ScriptableObject` quelconques (aucun filtre dans l'inspecteur, erreurs de saisie possibles).
2. **État runtime** — retenu : une classe C# `[Serializable]` simple (`ReputationProgress`) tenue par un composant de scène, visible dans l'inspecteur et prête pour une sauvegarde JSON. Écarté : un ScriptableObject modifié en jeu (il garde ses valeurs d'une partie à l'autre dans l'éditeur, source de bugs).
3. **Accès entre systèmes** — retenu : références sérialisées entre composants, câblées par Claude dans la scène. Écarté : les `SceneService` de Helteix (`TryGetFirst`/`Instance` ne renvoient pas l'instance trouvée, et un log à chaque activation).

## Règles de jeu

### Journée
- États : **Fermé** (18:00, horloge arrêtée) → clic sur le panneau → **Ouvert** (l'horloge avance de 18h à 24h en `dayDuration` = 300 s, les clients arrivent) → minuit → **Fermeture** (plus de nouveau client ; le client présent attend d'être servi) → départ du dernier client (ou personne présent) → **Récap** → `ConfirmRecap()` (« OK ») → jour +1, retour à **Fermé**.
- Le panneau n'est cliquable qu'en état Fermé. Il pivote pour montrer Open / Fermé.
- Les ingrédients utilisés sont comptés du début de la journée (état Fermé inclus : on peut préparer avant d'ouvrir) jusqu'au récap. Pendant le récap, rien n'est compté.
- `Time.timeScale` n'est pas touché ; pendant le récap, l'horloge et les clients sont à l'arrêt, le joueur peut bouger (l'UI décidera plus tard de bloquer les contrôles).

### Clients et commandes
- Un seul client à la fois. Il apparaît à un point d'arrivée, glisse jusqu'à la fenêtre, attend, puis repart vers un point de sortie et disparaît. Le suivant arrive `delayBetweenCustomers` (3 s) après le départ du précédent ; le premier `firstCustomerDelay` (1 s) après l'ouverture.
- Commande : 1 boisson, ou 2 avec `twoDrinksChance` = 30 %. Chaque boisson = une recette tirée parmi les **recettes débloquées** (deux fois la même recette possible) + de `minToppings` (0) à `maxToppings` (2) toppings **distincts** tirés parmi les **toppings débloqués** (bornés par le nombre disponible).
- Servir : tasse contenant une boisson (au moins un ingrédient) en main, clic gauche sur le client qui attend. La boisson est notée **avant** que la tasse soit lâchée (`Carryable.Release` : une tasse créée par la pile disparaît, une tasse de la scène retourne à sa place et se vide).
- Avec 2 boissons, l'ordre ne compte pas : la tasse est comparée à chaque boisson restante et attribuée à celle qui donne le meilleur score (égalité → la première).
- Une fois toutes ses boissons reçues, le client part. Il compte alors comme « client servi ».

### Notation (GDD)
- **Base** = boisson + ajouts dans la tasse. Juste si les ingrédients de la tasse sont exactement ceux de `RecipeData.Ingredients`, en multiensemble, ordre libre : +10, sinon −10.
- **Toppings** : chaque topping demandé présent +5 (une occurrence consommée), oublié −5 ; chaque topping non demandé ou en double en trop −5.
- **Réussie** si le score est > 0.

### Réputation et déblocages
- `ReputationTable` (ScriptableObject, menu `CozyGame/Reputation Table`, asset `Assets/Resources/Progression/Reputation Table.asset`) : liste **ordonnée** de niveaux ; chaque niveau = `RequiredReputation` (total cumulé) + `Unlocks` (toppings, recettes, machines). Le niveau 0 est le contenu de départ.
- `ReputationProgress` (runtime) : `Reputation` (points), `Level` (plus haut niveau atteint), `Unlocked` (liste).
- Le score de chaque boisson s'ajoute aux points **immédiatement** (plancher à 0, une boisson ratée fait baisser).
- Les nouveaux niveaux sont appliqués **en fin de journée** (avant le récap) : chaque niveau dont le seuil est atteint débloque ses éléments, qui sont listés dans le récap. Le niveau ne redescend jamais et un déblocage n'est jamais perdu.
- Effets : les clients ne commandent que des recettes et toppings débloqués ; un composant `UnlockGate` cache un objet de la scène tant que l'élément associé n'est pas débloqué (bacs de toppings, Chauffe Lait). Les bouteilles et ajouts restent toujours en rayon.
- Le champ `RequiredLevel` de `IngredientData` et `RecipeData` (inutilisé) est supprimé : la table est la seule source de vérité.
- Table par défaut (seuils provisoires, éléments « à définir » du GDD placés provisoirement) :

| Niv. | Réputation | Débloque |
|---|---|---|
| 0 | 0 | Marmite, Vin chaud |
| 1 | 30 | Chantilly, Cannelle en bâton, Tranches d'orange |
| 2 | 80 | Cidre chaud |
| 3 | 140 | Guimauves |
| 4 | 210 | Jus de pomme chaud |
| 5 | 300 | Chauffe Lait, Chocolat chaud, Chocolat chaud blanc, Lait de poule |
| 6 | 400 | Copeaux de chocolat |
| 7 | 500 | Sucre d'orge |
| 8 | 600 | Étoiles en sucre |

### Récap
`DayRecap` (données en lecture seule) : jour, clients servis, boissons réussies, boissons ratées, score total, réputation gagnée sur la journée, réputation et niveau en fin de journée, ingrédients utilisés (ingrédient → nombre), nouveaux déblocages.

Ingrédient « utilisé » : chaque bouteille versée dans une machine, chaque chauffe du Chauffe Lait (son lait intégré), chaque ajout ou topping posé dans une tasse par le joueur. Les boissons jetées comptent.

## Architecture

Tout dans `CozyGame.Gameplay`.

| Dossier / classe | Rôle |
|---|---|
| `Progression/UnlockableData` | Base abstraite des données débloquables, `DisplayName` pour l'affichage. |
| `Progression/ReputationTable` | Table ordonnée des niveaux (SO). |
| `Progression/ReputationProgress` | État runtime pur (points, niveau, débloqués), logique testable. |
| `Progression/ReputationManager` | Composant de scène : tient l'état, expose `AddReputation`, `ApplyLevelUps`, `IsUnlocked`, `GetUnlocked<T>`, événements `ReputationChanged`, `Unlocked`. |
| `Progression/UnlockGate` | Cache son GameObject tant que son élément n'est pas débloqué. |
| `Cooking/CookingEvents` | Événement statique `IngredientUsed`, levé par `Machine` (chauffe) et `Container` (ajout à la main). |
| `Clients/OrderedDrink`, `CustomerOrder` | Commande : boissons demandées, génération aléatoire (`System.Random` injectable). |
| `Clients/DrinkEvaluator`, `DrinkResult` | Notation pure (barème GDD), testable. |
| `Clients/Customer` | Le client : déplacement, réception des boissons (`IInteractable`), événements. |
| `Clients/CustomerManager` | Fait venir un client à la fois tant que l'arrivée est autorisée ; relaie `CustomerArrived`, `DrinkServed`, `CustomerLeft`. |
| `Day/DayCycle` | Machine à états de la journée, horloge, statistiques, orchestration (réputation sur chaque boisson, déblocages en fin de journée), `OpenStand()`, `ConfirmRecap()`, événements `StateChanged`, `DayEnded(DayRecap)`. |
| `Day/DayStats`, `DayRecap` | Accumulation pendant la journée, instantané en fin de journée. |
| `Day/OpenSign` | Panneau cliquable (`IInteractable`), pivote selon l'état. |
| `Debugging/CookingDebugHUD` | Affiche aussi heure, état, commande, réputation, récap ; Entrée = « OK ». |

## Scène (`Gameplay_CookingTest_Level_Design`)

- Un GameObject « Boucle de jeu » avec `DayCycle`, `CustomerManager`, `ReputationManager` (table assignée), et ses enfants : points d'arrivée, fenêtre, sortie.
- Prefab client provisoire (bonhomme de neige en primitives : deux sphères, collider capsule).
- Panneau provisoire (cube avec une face verte « Open » et une face rouge « Fermé ») près du comptoir.
- `UnlockGate` sur chaque bac de toppings et sur le Chauffe Lait.

## Tests

- EditMode : `DrinkEvaluator` (exemples du GDD), `ReputationProgress` (seuils, plancher, déblocages en fin de journée), génération de commande.
- PlayMode : journée complète dans la scène (durée raccourcie) : ouvrir, servir, minuit, récap, « OK ».

## Laissé au constructeur

Vitesse et trajectoire des clients, valeurs par défaut exactes des réglages, placement précis des objets provisoires dans la scène, présentation du HUD de debug.
