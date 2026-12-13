# Fusion de scène, ajustements de gameplay et HUD : plan d'implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `ZircliX_Scene` jouable avec les assets du LD, la boucle de jeu, l'étape « Talk », des déblocages immédiats, un couvercle animé, des objets bien orientés en main et le HUD réel branché.

**Architecture:** Logique testable dans le gameplay existant (`Customer`, `ReputationManager`, `DayCycle`) ; nouvelles briques fines : `IInteractionPrompt`, `PlayerControlLock`, `MachineLid`, `OrderSentence` (pur). L'UI vit dans `Gameplay/UI` : un `UiCatalog` (SO données → prefabs d'items) et une vue par panneau du `HUD.prefab`, qui écoutent les événements du jeu. La scène est assemblée par un script d'éditeur jetable dans la copie de travail.

**Tech Stack:** Unity 6000.6.11f1, C#, uGUI + TextMeshPro, Input System, Unity Test Framework 1.8, batchmode sur une copie.

**Spec:** `docs/superpowers/specs/2026-12-13-scene-merge-hud-design.md`

## Global Constraints

- Ne modifier **que** `Assets/Scenes/ZircliX_Scene.unity` comme scène. Jamais la scène LD.
- Ne pas modifier les prefabs de toppings : `Assets/Project/Prefabs/Toppings/*`, `Assets/Project/Prefabs/UI/Icons/Toppings_Icons/*`, et les items de toppings de `Assets/Project/Prefabs/UI/Items/Orders/` (Candy_Cane, Chocolate_Chips, Cinnamon, Marsmallow, Orange_Slices, Star_Candy, Whipped_Cream_Icon). Les données de toppings (`Resources/Cooking/Toppings`) ne sont pas touchées non plus.
- Commentaires/tooltips/docs XML en français ; textes affichés en jeu en anglais.
- `Awaitable` + `destroyCancellationToken`, pas de coroutines (hors tests). Données SO : `[field: SerializeField] ... { get; private set; }`.
- Ne jamais reparenter un `Carryable` à la main.
- Chaque nouveau fichier/dossier reçoit un `.meta` avec un GUID neuf ; avant toute recopie, vérifier qu'aucun GUID copié n'existe déjà ailleurs dans le dépôt.
- Fichiers source en UTF-8 avec BOM et CRLF.
- Pas de commit : l'utilisateur committe lui-même.

## Méthode de travail (toutes les tâches)

- Dépôt : `C:\Users\lolof\Documents\GitHub\CozyGame`. Copie Unity : `...\scratchpad\proj` (`$PROJ`), à rafraîchir au début (robocopy du dépôt `Assets`, `Packages`, `ProjectSettings` vers `$PROJ`, en excluant `Assets\Editor\ClaudeSetup`).
- Scripts du workspace (`.superpowers/sdd/2026-12-13-scene-merge-hud/`) : `run-tests.ps1 <EditMode|PlayMode> [filtre]` (synchronise `Assets\Scripts` et `Assets\Tests`), `run-all.sh`, `exec.ps1 -Method X` (méthode d'éditeur dans la copie), `mkmeta.py`, `normalize.py`.
- Un test passe quand le XML a `result="Passed"` et que le log n'a pas d'`error CS`.

## Review Focus

1. Clic sur le client avec une tasse **avant** d'avoir pris la commande → il parle, la tasse reste en main. Test : `Interact_BeforeTalk_WithCup_TalksAndKeepsCup` (tâche 2).
2. Plusieurs recettes débloquées d'un coup → une bannière par recette, l'une après l'autre. Test : `Banner_TwoRecipes_ShowsBothInTurn` (tâche 5).
3. Carnet ouvert au moment où la journée se termine → fermer le carnet ne reverrouille pas le curseur tant que le récap est affiché. Test : `Lock_TwoOwners_ReleasesOnlyWhenBothDone` (tâche 3).
4. Client suivant → panneau de commande et dialogue vides jusqu'à son « Talk ». Test : `OrderPanel_NextCustomer_HiddenUntilTalk` (tâche 5).
5. Recette débloquée carnet fermé → le carnet rouvert affiche les nouveaux compteurs. Test : `RecipeBook_ReopenedAfterUnlock_UpdatesCounts` (tâche 5).

---

### Task 1: Déblocages immédiats et progression de niveau

**Files:**
- Modify: `Assets/Scripts/Gameplay/Progression/ReputationManager.cs`, `ReputationProgress.cs`, `Assets/Scripts/Gameplay/Days/DayCycle.cs`, `DayStats.cs`, `DayRecap.cs`
- Test: `Assets/Tests/PlayMode/ProgressionAndEventsTests.cs`, `DayCycleTests.cs`, `Assets/Tests/EditMode/ReputationProgressTests.cs`

**Interfaces:**
- Produces: `ReputationManager.AddReputation(int)` applique aussitôt les niveaux atteints (événement `Unlocked` par élément) ; `float ReputationProgress.LevelProgress(IReadOnlyList<ReputationLevel>)` (0→1 entre le seuil du niveau courant et le suivant, 1 au dernier) exposé par `ReputationManager.LevelProgress` ; événement `ReputationManager.LevelChanged(int)`. `DayStats.RecordUnlock(UnlockableData)` ; `DayRecap.NewUnlocks` = déblocages de la journée.

- [ ] Tests RED : `AddReputation_ReachingThreshold_UnlocksImmediately` (Unlocked levé avant toute fin de journée, `IsUnlocked` vrai), `DayRecap_ListsUnlocksOfTheDay`, `LevelProgress_HalfwayBetweenThresholds_IsHalf` (seuils 0/30, réputation 15 → 0,5 ; dernier niveau → 1). Adapter le test existant qui attendait les déblocages en fin de journée.
- [ ] Lancer : RED attendu sur ces tests.
- [ ] Implémenter ; `DayCycle` s'abonne à `Unlocked` pour `Stats.RecordUnlock` et n'appelle plus `ApplyLevelUps` en fin de journée.
- [ ] `run-all.sh` : tout vert.

### Task 2: Prise de commande (« Talk ») et phrase du client

**Files:**
- Modify: `Assets/Scripts/Gameplay/Clients/Customer.cs`, `CustomerManager.cs`
- Create: `Assets/Scripts/Gameplay/Clients/OrderSentence.cs`
- Test: `Assets/Tests/PlayMode/CustomerTests.cs`, `TestWorld.cs` (`ServeWholeOrder` fait d'abord `TakeOrder`), `Assets/Tests/EditMode/OrderSentenceTests.cs`

**Interfaces:**
- Produces: `bool Customer.OrderTaken`, `void Customer.TakeOrder()`, événement `Customer.OrderTakenEvent` relayé par `CustomerManager.OrderTaken(Customer)` ; `CanServe` exige `OrderTaken` ; `Interact` : pas encore pris → `TakeOrder`, sinon `Serve`. `static string OrderSentence.Build(IReadOnlyList<(string drink, IReadOnlyList<string> toppings)> drinks)`.
- Phrases : 1 boisson sans topping « Hello! I'd love a mulled wine, please. » ; avec toppings « ... a hot white chocolate with whipped cream and marshmallows, please. » ; 2 boissons « ... a mulled wine with cinnamon and a hot cider, please. » (noms en minuscules, « an » devant voyelle).

- [ ] Tests RED : `Customer_BeforeTalk_RefusesCup`, `Customer_TakeOrder_RaisesEventOnce`, `Interact_BeforeTalk_WithCup_TalksAndKeepsCup`, `Manager_RelaysOrderTaken` ; EditMode `Build_OneDrinkNoTopping`, `Build_ToppingsJoinedWithAnd`, `Build_TwoDrinks`, `Build_UsesAnBeforeVowel`.
- [ ] RED vérifié, implémentation, `run-all.sh` vert.

### Task 3: Prompts d'interaction et gel du joueur

**Files:**
- Create: `Assets/Scripts/Gameplay/Interaction/IInteractionPrompt.cs`, `Assets/Scripts/Gameplay/Character/PlayerControlLock.cs`
- Modify: `Customer.cs`, `OpenSign.cs`, `ItemSource.cs`, `Carryable.cs`, `ItemSlot.cs`, `Machine.cs`, `Container.cs`, `PlayerInteraction.cs`
- Test: `Assets/Tests/PlayMode/PromptAndLockTests.cs`

**Interfaces:**
- Produces: `interface IInteractionPrompt { string GetPrompt(PlayerInteraction interactor); }` — Talk / Serve / Open the stand / Take / Put down / Pour / Heat / Fill the cup / Add. `PlayerInteraction.TryGetTarget` inchangé ; `OnInteract`/`OnRelease` ignorés si le composant est désactivé. `PlayerControlLock` (sur le joueur) : `Lock(object owner)`, `Unlock(object owner)`, `bool IsLocked` — verrouillé : `PlayerCam`, `PlayerMovement`, `PlayerInteraction` désactivés, curseur libre et visible.

- [ ] Tests RED : `Prompt_Customer_TalkThenServe`, `Prompt_Machine_PourThenFill`, `Interaction_Disabled_IgnoresInteract`, `Lock_DisablesControlsAndFreesCursor`, `Lock_TwoOwners_ReleasesOnlyWhenBothDone`.
- [ ] RED vérifié, implémentation, `run-all.sh` vert.

### Task 4: Couvercle du Pot

**Files:**
- Create: `Assets/Scripts/Gameplay/Cooking/Machines/MachineLid.cs`
- Test: `Assets/Tests/PlayMode/MachineLidTests.cs`

**Interfaces:**
- Produces: `MachineLid` (champs `machine` — vide : parent —, `lid`, `openOffset` (Vector3, position locale ajoutée), `openRotation` (Vector3 euler ajouté), `moveDuration` 0,3 s) ; `bool IsOpen` ; fermé (pose de départ) seulement en `Working`, ouvert sinon.

- [ ] Tests RED : `Lid_StartsOpen_WhenEmpty`, `Lid_ClosesWhileWorking_OpensWhenReady` (pose finale vérifiée après l'animation).
- [ ] RED vérifié, implémentation, `run-all.sh` vert. (Le composant est posé sur `Pot.prefab` à la tâche 6.)

### Task 5: HUD

**Files:**
- Create: `Assets/Scripts/Gameplay/UI/UiCatalog.cs`, `HudLocator.cs` (trouve DayCycle/CustomerManager/ReputationManager/PlayerInteraction), `TimePanelView.cs`, `ReputationPanelView.cs`, `ObjectiveView.cs`, `InteractionPromptView.cs`, `DialogueView.cs`, `DrinkOrderView.cs`, `NewRecipeBannerView.cs`, `RecipeBookView.cs`, `DayCompleteView.cs`
- Modify: `Assets/Scripts/Gameplay/CozyGame.Gameplay.asmdef` (+ `Unity.TextMeshPro`, `UnityEngine.UI`), `Assets/Project/Inputs/PlayerInputs.inputactions` (action `RecipeBook` sur `<Keyboard>/r`), `Assets/Project/Prefabs/UI/Menus/HUD.prefab` (vues + positions Figma), `Drink Order Panel.prefab` (VerticalLayoutGroup pour les lignes)
- Create asset: `Assets/Project/UI/UI Catalog.asset`
- Test: `Assets/Tests/PlayMode/HudTests.cs`

**Interfaces:**
- `UiCatalog` : `RecipeEntry { RecipeData Recipe; string DisplayName; GameObject OrderItem; GameObject SmallIcon; GameObject BookItem; }`, `ToppingEntry { ToppingData Topping; string DisplayName; GameObject OrderItem; }`, `BookSection { MachineData Machine; string Title; RecipeData[] Recipes; GameObject LockedItem; }` ; `bool TryGet(RecipeData, out RecipeEntry)`, `TryGet(ToppingData, out ToppingEntry)`, `string NameOf(UnlockableData)`.
- Correspondances : Mulled Wine→Mulled_Wine_Item/Icon_S/Recipe_Mulled_Wine_Item ; Hot Cider→Mulled_Cider ; Hot Apple Juice→Hot_Apple_Juice ; Hot Chocolate→Hot_Chocolate_Item/Hot_Milk_Chocolate ; White Hot Chocolate→Hot_White_Chocolate ; Eggnog→Eggnog. Toppings : Cream→Whipped_Cream_Icon, Marshmallow→Marsmallow_Item, Cinnamon Stick→Cinnamon_Item, Chocolate Shavings→Chocolate_Chips_Item, Orange Slices→Orange_Slices_Item, Candy Cane→Candy_Cane_Item, Sugar Stars→Star_Candy_Item. Sections : Pot (Mulled Wine, Hot Cider, Hot Apple Juice ; Recipe_Pot_Locked_Item), Milk Warmer (Hot Chocolate, Eggnog, White Hot Chocolate ; Recipe_Milk_Warmer_Locked_Item).
- Comportements : voir spec §3 (objectifs, prompts, ✓/✗, bannière 3 s en file, carnet R + croix avec `PlayerControlLock`, récap + « Next Day » → `ConfirmRecap`).

- [ ] Tests RED (HUD.prefab instancié sous un Canvas, monde de test avec DayCycle/CustomerManager/ReputationManager/joueur) : `Time_ShowsClock`, `Reputation_ShowsLevelAndProgress`, `Objective_FollowsDayAndCustomer`, `OrderPanel_NextCustomer_HiddenUntilTalk`, `OrderPanel_TwoDrinks_TwoRows`, `OrderPanel_ServedDrink_ShowsResult`, `Dialogue_ShowsSentenceOnTalk`, `Banner_TwoRecipes_ShowsBothInTurn`, `RecipeBook_ToggleLocksPlayer`, `RecipeBook_ReopenedAfterUnlock_UpdatesCounts`, `DayComplete_ShowsStatsAndNextDayConfirms`.
- [ ] RED vérifié, implémentation (catalogue et prefab HUD montés par script d'éditeur dans la copie, positions relevées sur le frame « HUD Redesign »), rendu de contrôle du HUD, `run-all.sh` vert.

### Task 6: Assemblage de ZircliX_Scene, couvercle et objets en main

**Files:**
- Modify: `Assets/Scenes/ZircliX_Scene.unity`, `Assets/Project/Prefabs/Machines/Pot.prefab` (+ `MachineLid`), prefabs transportables hors toppings (`Ingredients/*.prefab`, `Tasse.prefab`, prefabs des boîtes d'ingrédients si transportés) — `heldRotation`
- Rename/Modify: `Assets/Tests/PlayMode/LevelDesignSceneTests.cs` → `GameSceneTests.cs` (scène `ZircliX_Scene`)

- [ ] Tests RED (`GameSceneTests`) : `Scene_IsWired` (boucle, panneau, HUD, 8 gates, catalogue), `Scene_SignAndCustomer_AreReachableFromTheCounter`, `Scene_CustomerArrivesFromTheFront` (le point d'arrivée est devant la fenêtre : |x − x_fenêtre| < 0,5, z plus grand), `Scene_PlaysADay` (avec Talk), `Scene_PotHasLid`.
- [ ] Script `SceneMergeSetup.Run` (copie seulement) : LD comme base, report de « Boucle de jeu » et « Panneau Open » depuis ZircliX, gates, terrain, masque, points client de face, HUD + EventSystem, HUD de debug désactivé ; sauvegarde sur le chemin de ZircliX (GUID vérifié inchangé).
- [ ] Rendus en main de chaque objet transportable ; corriger `heldRotation` jusqu'à ce que chacun soit droit, face vers le joueur ; rendu du Pot ouvert/fermé.
- [ ] `run-all.sh` vert ; vérif GUID ; recopie des seuls fichiers modifiés/créés (+ `.meta`).
