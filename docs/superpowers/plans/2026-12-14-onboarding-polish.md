# Onboarding du jour 1 et polish — plan d'implémentation

> Exécution : inline (superpowers:executing-plans), pas de commit (l'utilisateur commite).

**Goal:** jour 1 scripté avec missions, fin de journée animée, corrections d'interaction et polish UI/VFX.
**Architecture:** règles de gameplay dans Gameplay/Days et Gameplay/Interaction (sans UI), vues dans Gameplay/UI branchées
par événements ; assets (HUD, prefabs, scène) modifiés en batchmode sur la copie du projet puis recopiés.
**Tech Stack:** Unity 6000.6, uGUI/TMP, DOTween (+ DOTween.Modules), Unity Test Framework.
**Spec:** docs/superpowers/specs/2026-12-14-onboarding-polish-design.md

## Global Constraints
- Ne pas modifier les prefabs de toppings, leurs icônes, leurs items de commande, `Resources/Cooking/Toppings`.
- Scène modifiable : `ZircliX_Scene.unity` uniquement ; `Gameplay_CookingTest_Level_Design.unity` intact.
- Textes en jeu en anglais ; commentaires / tooltips en français ; fichiers en UTF-8 BOM + CRLF ; `Awaitable`, pas de coroutines.

## Review Focus
- Jour 2 après le tutoriel : retour au jeu normal (commandes aléatoires, réputation, plusieurs clients).
- Un déblocage pendant que le carnet est déjà ouvert, ou pendant le récap.
- Clic droit maintenu en visant une tasse garnie avec les mains vides (vider les toppings) vs mains pleines (lâcher).
- Objets cachés par `UnlockGate` repris ou posés au moment où ils se cachent.
- HUD sans scène de jeu (vues qui ne trouvent pas `TutorialDay`).

---

### Task 1 : règles du jour 1 (`TutorialDay`, `DayCycle`, `CustomerManager`, `CustomerOrder`)
- `DayCycle.ReputationFrozen` (bool) : aucune réputation ajoutée ; `DayCycle.CloseEarly()` : stoppe les clients, état Closing,
  fin immédiate s'il n'y a personne.
- `CustomerManager.SetScriptedOrder(CustomerOrder)` : la prochaine commande est celle-ci.
- `CustomerOrder.Greeting` (string, null = phrase générée) utilisé par `DialogueView`.
- `TutorialDay` : jour 1 → gel réputation, commande scriptée, `CloseEarly` à l'arrivée du client ; `IsActive`, `CurrentMission`,
  `MissionChanged`, `RecipeIntroduced` (après la prise de commande).
- Tests PlayMode `TutorialDayTests` : Day1_ScriptedMulledWine_OneCustomer_DayEndsWhenServed, Day1_ReputationStaysZero,
  Day1_MissionsFollowTheFlow, Day2_BackToNormal, Day1_OrderTaken_IntroducesTheRecipe.

### Task 2 : missions dans le bandeau (`ObjectiveView`)
- Affiche `TutorialDay.CurrentMission` seulement si le tutoriel est actif ; rappel des touches après 5 s sans bouger.
- Tests `HudTests` : Objective_HiddenOutsideTutorial, Objective_ShowsTutorialMission, Objective_IdlePlayer_ShowsMoveHint
  (remplacent Objective_FollowsDayAndCustomer / Objective_AfterMidnight_ServeTheLastCustomer).

### Task 3 : interaction (maintien, cercle, indications, triggers)
- `PlayerInteraction` : clic droit court ne lâche plus ; maintenu `holdDuration` → lâche ; `HoldProgress` couvre les deux.
- `IInteractionHint.GetHint` ; `Machine` : « Heating... », « Bring an empty cup », « Bring a bottle ».
- `Carryable` : colliders en triggers.
- Vue `HoldRingView` (Image radiale autour du viseur) ; `InteractionPromptView` affiche l'indication.
- Tests : Release_ShortClick_KeepsItem, Release_Held_DropsItem_AndFillsProgress, Prompt_ReadyMachineWithoutCup_ShowsHint,
  PlacedCup_DoesNotPushThePlayer, HoldRing_FillsWhileHolding.

### Task 4 : disponibilité des ingrédients
- `ReputationManager.IsAvailable(UnlockableData)` (débloqué, ou ingrédient d'une recette débloquée) ; `UnlockGate` l'utilise.
- Tests : UnlockGate_Ingredient_ShownWhenARecipeUsingItUnlocks, IsAvailable_*.

### Task 5 : animations de déblocage, carnet sans repli
- `NewRecipeBannerView` → recettes et toppings, vol de l'icône vers le carnet, puis `RecipeBookView.OpenAt(recipes)`.
- `RecipeBookView` : plus de repli ; `Highlighted` (les fiches mises en avant).
- `UiCatalog.ToppingEntry.SmallIcon`.
- Tests : Banner_Recipe_FliesToBookThenOpensIt, Banner_Topping_Shown_BookStaysClosed, RecipeBook_HeadersDoNotCollapse.

### Task 6 : ticket, fin de journée
- `DrinkOrderView` : glissement bas/haut (DOTween), caché après la commande complète.
- `DayEndView`/`DayCompleteView` : fondu, délai, pop ; `StoreShutter` (scène) descend au récap, remonte au jour suivant.
- Tests : OrderPanel_SlidesUpAndHides_WhenOrderComplete, DayComplete_FadeThenRecap, Shutter_LowersOnRecap_RaisesNextDay.

### Task 7 : fumée
- `SteamVfx` : émet selon la machine (Working/Ready) ou la tasse (remplie). Prefab `Prefabs/VFX/Cartoon Smoke.prefab`.
- Tests : Steam_Machine_EmitsWhileHeatingAndReady, Steam_Cup_EmitsWhenFilled.

### Task 8 : assets (batchmode) et vérifications
- HUD (cercle, fondu, prompt, pops, survol), Drink Order Panel (espacement), Interaction_Panel, UI Catalog, Client.prefab (capsule),
  Pot/Tasse/Milk Warmer (fumée), scène (TutorialDay, UnlockGates, panneau retourné, store).
- Rendus de contrôle ; suites EditMode + PlayMode vertes ; recopie avec contrôle des GUID.
