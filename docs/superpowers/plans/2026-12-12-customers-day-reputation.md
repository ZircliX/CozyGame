# Clients, journée et réputation : plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Boucle de jeu jouable sans UI : clients qui commandent 1-2 boissons notées selon le GDD, journée 18h-minuit lancée par un panneau, récap de fin de journée, réputation avec table ordonnée de déblocages.

**Architecture:** Logique pure et testable en classes C# simples (`DrinkEvaluator`, `CustomerOrder`, `ReputationProgress`, `DayStats`), enveloppée par des composants de scène fins (`Customer`, `CustomerManager`, `ReputationManager`, `DayCycle`, `OpenSign`, `UnlockGate`) reliés par références sérialisées et événements C#. L'UI future lit les événements ; seul `CookingDebugHUD` les affiche.

**Tech Stack:** Unity 6000.6.11f1, C#, Input System, Unity Test Framework 1.8 (NUnit), batchmode sur une copie du projet.

**Spec:** `docs/superpowers/specs/2026-12-12-customers-day-reputation-design.md`

## Global Constraints

- Commentaires, tooltips et docs XML **en français** ; textes du HUD de debug en anglais comme l'existant.
- Async avec `Awaitable` + `destroyCancellationToken`, jamais de coroutines (sauf `IEnumerator` des tests `[UnityTest]`).
- Données SO : `[field: SerializeField] public X Y { get; private set; }`.
- Ne jamais reparenter un `Carryable` à la main : `Release()` / `AttachTo` uniquement.
- Tout le code de jeu dans `CozyGame.Gameplay` ; pas de DOTween, pas de `SceneService` Helteix.
- Pas d'argent nulle part.
- Barème : base juste +10 / fausse −10 ; topping demandé présent +5 / oublié −5 ; topping en trop −5 ; réussite si score > 0.
- Journée 18h → 24h en 300 s ; 30 % de commandes à 2 boissons ; 0 à 2 toppings distincts par boisson ; 1 s avant le premier client, 3 s entre deux clients.
- Chaque nouveau fichier (`.cs`, `.asmdef`, dossier) reçoit un `.meta` écrit à la main avec un GUID neuf (`uuid4().hex`), pour que le GUID soit le même dans le projet et dans la copie.
- Pas de commit : l'utilisateur committe lui-même.

## Méthode de travail (toutes les tâches)

- Code écrit dans le dépôt : `C:\Users\lolof\Documents\GitHub\CozyGame`.
- Copie de travail Unity : `C:\Users\lolof\AppData\Local\Temp\claude\3811fc386c9fb539\c3565866-b532-42b9-8c60-c150360a8b60\scratchpad\proj` (`$PROJ`).
- Avant chaque lancement de tests, synchroniser : `robocopy <repo>\Assets\Scripts $PROJ\Assets\Scripts /MIR` et idem `Assets\Tests`, `Assets\Resources`.
- Tests EditMode : `Unity.exe -batchmode -nographics -projectPath $PROJ -runTests -testPlatform EditMode -testResults $SCRATCH\editmode.xml -logFile $SCRATCH\editmode.log`
- Tests PlayMode : idem avec `-testPlatform PlayMode` (et `-testFilter <NomComplet>` pour un seul test).
- Un test « passe » quand le XML de résultats a `result="Passed"` pour lui et que le log n'a aucune erreur de compilation (`error CS`).

## Review Focus

1. Tasse servie avec seulement des toppings ou vide → le client refuse (pas de note). Test : `Customer_CanServe_RejectsEmptyOrToppingOnlyCup` (tâche 4).
2. Deux boissons commandées, servies dans l'ordre inverse → chaque tasse va à la bonne boisson. Test : `Serve_TwoDrinks_MatchesBestDrinkRegardlessOfOrder` (tâche 2).
3. Minuit avec un client présent non servi → la journée attend, aucun nouveau client, récap après son départ. Test : `Midnight_CustomerPresent_WaitsUntilServed` (tâche 5).
4. Table où un seuil est atteint pour plusieurs niveaux d'un coup, puis réputation qui baisse → tout est débloqué une seule fois, rien n'est perdu. Tests : `ApplyLevelUps_SkipsSeveralLevelsAtOnce`, `LosingReputation_KeepsUnlocks` (tâche 1).
5. Aucun topping débloqué (début de partie) ou `maxToppings` supérieur au nombre disponible → commandes valides sans planter. Tests : `Generate_NoToppingsUnlocked_DrinksHaveNoToppings`, `Generate_MaxToppingsAboveAvailable_ClampsToAvailable` (tâche 2).

---

### Task 1: Réputation (données, état runtime) + assemblies de test

**Files:**
- Create: `Assets/Scripts/Gameplay/Progression/` (+ `.meta` dossier), `UnlockableData.cs`, `ReputationLevel.cs`, `ReputationTable.cs`, `ReputationProgress.cs`
- Modify: `Assets/Scripts/Gameplay/Cooking/Ingredients/IngredientData.cs`, `Assets/Scripts/Gameplay/Cooking/Recipes/RecipeData.cs`, `Assets/Scripts/Gameplay/Cooking/Machines/MachineData.cs`
- Create: `Assets/Tests/EditMode/CozyGame.Tests.EditMode.asmdef`, `TestData.cs`, `ReputationProgressTests.cs`

**Interfaces:**
- Produces:
  - `abstract class UnlockableData : ScriptableObject { public abstract string DisplayName { get; } }` (namespace `CozyGame.Gameplay.Progression`). `IngredientData`, `RecipeData`, `MachineData` en héritent ; `DisplayName` = `Name` (ou `MachineName`), sinon le nom de l'asset. `RequiredLevel` supprimé des deux classes.
  - `[Serializable] class ReputationLevel { int RequiredReputation; UnlockableData[] Unlocks; ReputationLevel(); ReputationLevel(int requiredReputation, params UnlockableData[] unlocks) }`
  - `class ReputationTable : ScriptableObject { ReputationLevel[] Levels }`, menu `CozyGame/Reputation Table` ; `OnValidate` avertit si les seuils ne sont pas croissants.
  - `[Serializable] class ReputationProgress { int Reputation; int Level /* -1 avant tout ApplyLevelUps */; IReadOnlyList<UnlockableData> Unlocked; bool IsUnlocked(UnlockableData); void AddReputation(int amount) /* plancher 0 */; List<UnlockableData> ApplyLevelUps(IReadOnlyList<ReputationLevel> levels) /* niveaux Level+1.. tant que Reputation >= seuil ; renvoie les nouveaux éléments, ordre de la table, sans doublon */ }`
  - Test asmdef `CozyGame.Tests.EditMode` : références `CozyGame.Gameplay`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner` ; `includePlatforms: ["Editor"]`, `overrideReferences: true`, `precompiledReferences: ["nunit.framework.dll"]`, `defineConstraints: ["UNITY_INCLUDE_TESTS"]`, `autoReferenced: false`.
  - `static class TestData` : `Recipe(string)`, `Ingredient(string)`, `Topping(string)`, `Machine(string)` chargent `Resources/Cooking/...` (ex : `TestData.Recipe("Mulled Wine")`) et échouent le test si l'asset manque.

- [ ] **Step 1: Écrire `ReputationProgressTests`** avec la table L0(0 : Pot, Mulled Wine), L1(30 : Cream, Cinnamon Stick), L2(80 : Hot Cider) :
  - `ApplyLevelUps_Initially_UnlocksLevelZeroOnly` : renvoie `[Pot, Mulled Wine]`, `Level == 0`, `IsUnlocked(Cream) == false`.
  - `AddReputation_DoesNotUnlockUntilApplyLevelUps` : après init, `AddReputation(35)` → `IsUnlocked(Cream) == false` ; `ApplyLevelUps` → `[Cream, Cinnamon Stick]`, `Level == 1`.
  - `ApplyLevelUps_SkipsSeveralLevelsAtOnce` : `AddReputation(100)` → `[Cream, Cinnamon Stick, Hot Cider]`, `Level == 2`.
  - `AddReputation_NeverBelowZero` : `AddReputation(-10)` → `Reputation == 0`.
  - `LosingReputation_KeepsUnlocks` : +35, apply, −20 → `Reputation == 15`, `Level == 1`, `IsUnlocked(Cream)`, `ApplyLevelUps` renvoie une liste vide.
  - `ApplyLevelUps_ItemInTwoLevels_UnlockedOnce` : Cream dans L0 et L1 → `Unlocked` contient Cream une seule fois.
- [ ] **Step 2: Lancer les tests EditMode** → échec de compilation (types absents).
- [ ] **Step 3: Implémenter** les fichiers ci-dessus.
- [ ] **Step 4: Lancer les tests EditMode** → 6 tests passés, aucune erreur `error CS` (les assets existants se chargent toujours avec la nouvelle classe de base).

### Task 2: Commandes et notation

**Files:**
- Create: `Assets/Scripts/Gameplay/Clients/OrderedDrink.cs`, `DrinkResult.cs`, `DrinkEvaluator.cs`, `OrderSettings.cs`, `CustomerOrder.cs`
- Test: `Assets/Tests/EditMode/DrinkEvaluatorTests.cs`, `CustomerOrderTests.cs`

**Interfaces:**
- Consumes: `TestData` (tâche 1).
- Produces (namespace `CozyGame.Gameplay.Clients`) :
  - `class OrderedDrink { RecipeData Recipe; IReadOnlyList<ToppingData> Toppings; DrinkResult Result /* null tant que non servie */; bool IsServed; OrderedDrink(RecipeData recipe, IEnumerable<ToppingData> toppings) }`
  - `class DrinkResult { OrderedDrink Ordered; bool BaseCorrect; int Score; IReadOnlyList<ToppingData> CorrectToppings, MissingToppings, ExtraToppings; bool IsSuccess => Score > 0 }`
  - `static class DrinkEvaluator { const int BaseRight = 10, BaseWrong = -10, ToppingRight = 5, ToppingWrong = -5; DrinkResult Evaluate(OrderedDrink ordered, IReadOnlyList<IngredientData> ingredients, IReadOnlyList<ToppingData> toppings); bool IsSameBase(IReadOnlyList<IngredientData> expected, IReadOnlyList<IngredientData> actual) /* multiensemble */ }`
  - `[Serializable] class OrderSettings { float TwoDrinksChance = 0.3f; int MinToppings = 0; int MaxToppings = 2; OrderSettings(); OrderSettings(float twoDrinksChance, int minToppings, int maxToppings) }`
  - `class CustomerOrder { IReadOnlyList<OrderedDrink> Drinks; bool IsComplete; CustomerOrder(IEnumerable<OrderedDrink> drinks); DrinkResult Serve(IReadOnlyList<IngredientData> ingredients, IReadOnlyList<ToppingData> toppings) /* meilleure boisson restante (score max, égalité → la première), null si complète */; static CustomerOrder Generate(IReadOnlyList<RecipeData> recipes, IReadOnlyList<ToppingData> toppings, OrderSettings settings, System.Random random) /* ArgumentException si aucune recette */ }`

- [ ] **Step 1: Écrire `DrinkEvaluatorTests`** (Vin chaud = `[Wine]`, Lait de poule = `[Milk, Eggs, Sugar, Spices]`) :
  - `RightBase_TwoRequestedToppingsPresent_Scores20` : demandé `[Cream, Cinnamon Stick]`, tasse `[Wine]` + `[Cream, Cinnamon Stick]` → 20, `BaseCorrect`, `IsSuccess`.
  - `RightBase_OneToppingMissing_Scores5` : demandé `[Cream]`, aucun topping → 5, `MissingToppings == [Cream]`, `IsSuccess`.
  - `RightBase_MissingAndExtraTopping_Scores0_IsFailure` : demandé `[Cream]`, tasse `[Orange Slices]` → 0, `!IsSuccess`, Missing `[Cream]`, Extra `[Orange Slices]`.
  - `WrongBase_RequestedToppingPresent_ScoresMinus5` : tasse `[Cider]` + `[Cream]` → −5, `!BaseCorrect`.
  - `Eggnog_AdditionsInAnyOrder_BaseIsRight` : tasse `[Milk, Spices, Eggs, Sugar]` → `BaseCorrect`.
  - `Eggnog_MissingAddition_BaseIsWrong` : tasse `[Milk, Eggs, Sugar]` → −10.
  - `ExtraIngredient_BaseIsWrong` : tasse `[Wine, Sugar]` → `!BaseCorrect`.
  - `DuplicateTopping_SecondCopyCountsAsExtra` : demandé `[Cream]`, tasse `[Cream, Cream]` → 10, Extra `[Cream]`.
- [ ] **Step 2: Écrire `CustomerOrderTests`** :
  - `Serve_TwoDrinks_MatchesBestDrinkRegardlessOfOrder` : commande `[Vin chaud, Lait de poule]` sans toppings ; servir d'abord le lait de poule → `result.Ordered.Recipe == Eggnog`, score 10 ; puis le vin → Mulled Wine ; `IsComplete`.
  - `Serve_WhenComplete_ReturnsNull`.
  - `Generate_UsesOnlyGivenRecipesAndToppings_WithinLimits` : seeds 0..199, recettes `[Mulled Wine, Hot Cider]`, toppings `[Cream, Cinnamon Stick, Orange Slices]`, `new OrderSettings(0.3f, 0, 2)` → 1 ou 2 boissons, recettes et toppings dans les listes, toppings distincts, ≤ 2 ; sur les 200, des commandes à 1 et à 2 boissons apparaissent.
  - `Generate_NoToppingsUnlocked_DrinksHaveNoToppings`.
  - `Generate_MaxToppingsAboveAvailable_ClampsToAvailable` : toppings `[Cream]`, `new OrderSettings(0f, 2, 2)` → chaque boisson a exactement `[Cream]`.
  - `Generate_NoRecipes_Throws` → `ArgumentException`.
- [ ] **Step 3: Lancer les tests EditMode** → échec de compilation.
- [ ] **Step 4: Implémenter** (tirage des toppings : Fisher-Yates partiel sur une copie de la liste).
- [ ] **Step 5: Lancer les tests EditMode** → tous passés.

### Task 3: Ingrédients utilisés + gestionnaire de réputation + verrous de scène

**Files:**
- Create: `Assets/Scripts/Gameplay/Cooking/CookingEvents.cs`, `Assets/Scripts/Gameplay/Progression/ReputationManager.cs`, `UnlockGate.cs`
- Modify: `Machine.cs` (`StartWork` lève l'événement), `Container.cs` (`Interact` lève l'événement après un `TryAdd` réussi ; **pas** dans `TryAdd`, que `Machine.Fill` appelle aussi)
- Create: `Assets/Tests/PlayMode/CozyGame.Tests.PlayMode.asmdef`, `TestWorld.cs`, `ProgressionAndEventsTests.cs`

**Interfaces:**
- Consumes: tâche 1.
- Produces:
  - `static class CookingEvents { static event Action<IngredientData> IngredientUsed; static void RaiseIngredientUsed(IngredientData ingredient) /* null ignoré */ }` + remise à zéro `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`.
  - `class ReputationManager : MonoBehaviour { ReputationTable Table; int Reputation; int Level; ReputationProgress Progress; event Action<int> ReputationChanged; event Action<UnlockableData> Unlocked; bool IsUnlocked(UnlockableData); List<T> GetUnlocked<T>() where T : UnlockableData; void AddReputation(int amount); IReadOnlyList<UnlockableData> ApplyLevelUps() }` — initialisation paresseuse (premier accès ou `Awake`) qui applique le niveau 0 sans lever `Unlocked`.
  - `class UnlockGate : MonoBehaviour { UnlockableData Unlock; }` — champs `unlock`, `reputation` (repli : `FindFirstObjectByType`) ; s'abonne dans `Awake`, se désabonne dans `OnDestroy`, `gameObject.SetActive(IsUnlocked)`. Sans `unlock` ou sans manager : reste visible.
  - PlayMode asmdef `CozyGame.Tests.PlayMode` : références `CozyGame.Gameplay`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `Unity.InputSystem` ; `overrideReferences: true`, `precompiledReferences: ["nunit.framework.dll"]`, `defineConstraints: ["UNITY_INCLUDE_TESTS"]`, `autoReferenced: false`.
  - `static class TestWorld` : `SetField(object target, string name, object value)` (réflexion, remonte les classes de base) ; `PlayerInteraction CreatePlayer()` (Hands avec `holdPoint` enfant, `viewPoint`) ; `Container CreateCup(params IngredientData[] content)` ; `ReputationTable CreateTable(params ReputationLevel[] levels)` ; `Ingredient CreateHeldIngredient(IngredientData data)` ; `Load<T>` identique à `TestData`.

- [ ] **Step 1: Écrire `ProgressionAndEventsTests`** :
  - `Machine_BuiltInIngredient_RaisesIngredientUsed` : machine avec `Milk Warmer`, `Interact(player)` → l'événement reçoit `Milk`.
  - `Container_ToppingAddedByHand_RaisesIngredientUsed` : joueur tenant un `Ingredient` Cream, `cup.Interact(player)` → reçoit `Cream`.
  - `Machine_FillCup_DoesNotRaiseAgain` : après la chauffe (WorkDuration réglé à 0 via `SetField` sur une copie de `MachineData`), remplir une tasse ne relève pas l'événement.
  - `UnlockGate_HidesUntilUnlocked` : table L0(Mulled Wine), L1(10 : Cream) ; gate sur Cream → objet inactif ; `AddReputation(10)` + `ApplyLevelUps()` → actif, et `Unlocked` a été levé avec Cream.
  - `ReputationManager_GetUnlocked_FiltersByType` : `GetUnlocked<RecipeData>() == [Mulled Wine]`, `GetUnlocked<ToppingData>()` vide.
- [ ] **Step 2: Lancer les tests PlayMode** → échec de compilation.
- [ ] **Step 3: Implémenter.**
- [ ] **Step 4: Lancer les tests PlayMode** → tous passés ; relancer EditMode → toujours verts.

### Task 4: Client et gestionnaire de clients

**Files:**
- Create: `Assets/Scripts/Gameplay/Clients/Customer.cs`, `CustomerManager.cs`
- Test: `Assets/Tests/PlayMode/CustomerTests.cs`

**Interfaces:**
- Consumes: tâches 2 et 3.
- Produces:
  - `class Customer : MonoBehaviour, IInteractable { enum CustomerState { Arriving, Waiting, Leaving }; CustomerOrder Order; CustomerState State; event Action<Customer> ArrivedAtWindow; event Action<Customer, DrinkResult> DrinkServed; event Action<Customer> Left /* juste avant Destroy */; void Begin(CustomerOrder order, Vector3 windowPosition, Vector3 exitPosition); bool CanServe(Container cup) /* Waiting, tasse non nulle avec ≥ 1 ingrédient, commande incomplète */; DrinkResult Serve(Container cup) /* note AVANT de lâcher la tasse (Carryable.Release), part quand la commande est complète */ }`. `moveSpeed` = 2 m/s, déplacement `Vector3.MoveTowards` par `Awaitable.NextFrameAsync(destroyCancellationToken)`, regarde dans la direction du trajet. `CanInteract` : `Hands.TryGetHeld(out Container cup) && CanServe(cup)`.
  - `class CustomerManager : MonoBehaviour { Customer Current; bool AcceptingCustomers; event Action<Customer> CustomerArrived /* à la fenêtre */; event Action<Customer, DrinkResult> DrinkServed; event Action<Customer> CustomerLeft; void StartAccepting() /* minuteur = firstCustomerDelay */; void StopAccepting() }` — champs `customerPrefab`, `spawnPoint`, `windowPoint`, `exitPoint`, `reputation`, `orderSettings`, `firstCustomerDelay = 1`, `delayBetweenCustomers = 3`. Un seul client à la fois ; recettes et toppings via `reputation.GetUnlocked<T>()` ; aucune recette → un avertissement, pas de client. Le clone est activé (`SetActive(true)`) après `Instantiate`, pour accepter un modèle inactif.

- [ ] **Step 1: Écrire `CustomerTests`** :
  - `Customer_CanServe_RejectsEmptyOrToppingOnlyCup` : tasse vide → false ; tasse avec seulement Cream → false ; tasse `[Wine]` → true.
  - `Customer_ServedAllDrinks_LeavesAndRaisesEvents` : commande Vin chaud, points confondus ; `Serve([Wine])` → score 10, `DrinkServed` levé, `State == Leaving`, puis `Left` levé et objet détruit.
  - `Customer_Interact_WithHeldCup_ServesAndEmptiesHands` : joueur tenant une tasse `[Wine]` → `Interact` ; `Hands.IsHolding == false`, tasse vidée.
  - `Customer_NotServableWhileArriving` : fenêtre à 50 m → `CanServe` false pendant l'arrivée.
  - `CustomerManager_SpawnsOneCustomerAtATime_FromUnlockedRecipes` : table L0(Mulled Wine), délais 0 → un seul `Customer` dans la scène, toutes ses boissons sont Vin chaud ; pas de nouveau client avant `CustomerLeft` ; après `StopAccepting`, plus aucun.
- [ ] **Step 2: Lancer** → échec de compilation.
- [ ] **Step 3: Implémenter.**
- [ ] **Step 4: Lancer les tests PlayMode** → tous passés.

### Task 5: Journée, statistiques, récap, panneau

**Files:**
- Create: `Assets/Scripts/Gameplay/Day/` (+ `.meta`), `DayCycle.cs`, `DayStats.cs`, `DayRecap.cs`, `OpenSign.cs`
- Test: `Assets/Tests/PlayMode/DayCycleTests.cs`

**Interfaces:**
- Consumes: tâches 3 et 4.
- Produces (namespace `CozyGame.Gameplay.Day`) :
  - `class DayStats { int CustomersServed, DrinksRight, DrinksWrong, TotalScore; IReadOnlyDictionary<IngredientData, int> IngredientsUsed; void RecordDrink(DrinkResult); void RecordCustomerServed(); void RecordIngredient(IngredientData) }`
  - `class DayRecap { int Day, CustomersServed, DrinksRight, DrinksWrong, TotalScore, ReputationGained, Reputation, Level; IReadOnlyDictionary<IngredientData, int> IngredientsUsed; IReadOnlyList<UnlockableData> NewUnlocks; DayRecap(int day, DayStats stats, int reputationGained, int reputation, int level, IReadOnlyList<UnlockableData> newUnlocks) }` (copie défensive).
  - `class DayCycle : MonoBehaviour { enum DayState { Closed, Open, Closing, Recap }; int Day /* 1 */; DayState State; float Hour /* 18 → 24 */; string Clock /* "HH:MM", 24h → "00:00" */; DayStats Stats; DayRecap LastRecap; bool CanOpen; event Action<DayState> StateChanged; event Action<DayRecap> DayEnded; event Action<int> DayStarted; void OpenStand(); void ConfirmRecap() }` — champs `customers`, `reputation` (repli `GetComponent`), `dayDuration = 300`, `startHour = 18`, `endHour = 24`. Règles : chaque boisson → `Stats.RecordDrink` + `reputation.AddReputation(score)` ; client parti avec commande complète → `RecordCustomerServed` ; `IngredientUsed` compté sauf en `Recap` ; à minuit `StopAccepting` puis `Closing`, `EndDay` dès qu'aucun client n'est présent ; `EndDay` = `ApplyLevelUps` puis récap (`ReputationGained` = réputation fin − début de journée) ; `ConfirmRecap` = jour +1, horloge 18:00, stats neuves, `Closed`.
  - `class OpenSign : MonoBehaviour, IInteractable` — champs `dayCycle`, `pivot`, `openRotation = (0, 180, 0)` (rotation locale ajoutée à la rotation de départ), `flipDuration = 0.3` ; `CanInteract` = `dayCycle.CanOpen` ; `Interact` = `OpenStand()` ; pivote vers ouvert en `Open`/`Closing`, fermé en `Closed`/`Recap`.

- [ ] **Step 1: Écrire `DayCycleTests`** (boucle construite : table L0(Mulled Wine), L1(10 : Cream) ; délais clients 0 ; `dayDuration` 2 s ; helper `ServeWholeOrder(Customer)` qui crée les tasses justes) :
  - `Closed_NoCustomerUntilSignClicked` : 0,5 s après le départ, `State == Closed`, `Clock == "18:00"`, aucun client ; `sign.CanInteract` vrai ; `sign.Interact(player)` → `Open`, `CanInteract` faux.
  - `FullDay_OpenServeMidnightRecapConfirm` : ouvrir, servir chaque client jusqu'au récap (timeout 10 s), un `CookingEvents.RaiseIngredientUsed(Wine)` simulé → récap : `Day == 1`, `CustomersServed >= 1`, `DrinksRight >= CustomersServed`, `DrinksWrong == 0`, `IngredientsUsed[Wine] >= 1`, `NewUnlocks` contient Cream, `ReputationGained == TotalScore` ; `ConfirmRecap()` → `Day == 2`, `Closed`, `Clock == "18:00"`, stats remises à zéro.
  - `Midnight_CustomerPresent_WaitsUntilServed` : ouvrir, attendre un client à la fenêtre, ne pas servir, attendre 2,5 s → `State == Closing`, même client toujours là, aucun autre ; le servir → `Recap` après son départ.
  - `Recap_IngredientsUsedDuringRecap_NotCounted`.
- [ ] **Step 2: Lancer** → échec de compilation.
- [ ] **Step 3: Implémenter.**
- [ ] **Step 4: Lancer les tests PlayMode** → tous passés.

### Task 6: HUD de debug

**Files:**
- Modify: `Assets/Scripts/Gameplay/Debugging/CookingDebugHUD.cs`

**Interfaces:**
- Consumes: `DayCycle`, `CustomerManager`, `ReputationManager` (trouvés au scan périodique existant).

- [ ] **Step 1: Ajouter au panneau** : `Day N - HH:MM - <state>` (+ « click the sign to open » en Closed), `Reputation: X (level Y)`, la commande du client courant (chaque boisson : recette + toppings, ou `served (+score)`).
- [ ] **Step 2: Récap** : boîte centrée en `Recap` avec tous les champs de `DayRecap` (ingrédients par `DisplayName` × nombre, déblocages) et `Press Enter to continue` ; `Update` : `Keyboard.current?.enterKey.wasPressedThisFrame` → `ConfirmRecap()`.
- [ ] **Step 3: Compiler** (lancer les tests EditMode) → aucune erreur `error CS`.

### Task 7: Assets et scène `Gameplay_CookingTest_Level_Design`

**Files:**
- Create (via script d'éditeur jetable dans `$PROJ/Assets/Editor/ClaudeSetup/`, non recopié) : `Assets/Resources/Progression/Reputation Table.asset`, `Assets/Project/Prefabs/Clients/Client (placeholder).prefab`
- Modify: `Assets/Scenes/Gameplay_CookingTest_Level_Design.unity`
- Test: `Assets/Tests/PlayMode/LevelDesignSceneTests.cs`

- [ ] **Step 1: Relever la disposition** de la scène (positions du joueur, comptoir, marmites, bacs, bornes de la structure) et faire un rendu vue de dessus + vue joueur.
- [ ] **Step 2: Script de mise en place** (`GameLoopSetup.Run`) :
  - Créer la table : niveaux et seuils exacts de la spec (0 / 30 / 80 / 140 / 210 / 300 / 400 / 500 / 600).
  - Créer le prefab client : racine `Customer` + `CapsuleCollider` (hauteur 1,6, rayon 0,35, centre y 0,8), corps et tête en sphères sans collider.
  - Dans la scène, créer « Boucle de jeu » : `ReputationManager` (table), `CustomerManager` (prefab, points), `DayCycle`, avec les enfants « Arrivée client », « Fenêtre client », « Sortie client ». La fenêtre doit être visable à moins de 2,5 m du joueur derrière le comptoir.
  - Créer le panneau : `OpenSign` + cube pivotant, face verte côté ouvert, face rouge côté fermé, avec un collider.
  - Ajouter un `UnlockGate` sur chaque « Bac de … » (topping lu dans le prefab de son `ItemSource`) et sur l'instance du Chauffe Lait.
  - Modifier la scène en place, sans rien régénérer.
- [ ] **Step 3: Écrire `LevelDesignSceneTests`** (chargement par `EditorSceneManager.LoadSceneAsyncInPlayMode`) :
  - `Scene_IsWired` : un exemplaire de chaque manager et du panneau ; Chauffe Lait et 7 bacs inactifs au départ ; Vin chaud débloqué.
  - `Scene_PlaysADay` : `dayDuration` mis à 3 s, ouvrir via le panneau, servir chaque client, récap atteint, `ConfirmRecap` → jour 2.
- [ ] **Step 4: Lancer la mise en place puis les tests PlayMode** → tous passés ; rendu vue joueur pour vérifier panneau, client à la fenêtre.
- [ ] **Step 5: Recopier dans le dépôt** : scène (après avoir vérifié que celle du dépôt n'a pas changé depuis la copie, par hash), table, prefab, avec leurs `.meta`.
- [ ] **Step 6: Lancer toute la suite** (EditMode + PlayMode) une dernière fois sur la copie synchronisée → tout est vert.
