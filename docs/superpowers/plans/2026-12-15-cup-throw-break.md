# Tasse jetée : lancer, bris et fondu — plan d'implémentation

> Exécution : inline (superpowers:executing-plans), pas de commit (l'utilisateur commite).

**Goal:** une tasse jetée, vide ou pleine, vole dans la direction du regard, se brise au premier obstacle solide avec le son
existant, et ses morceaux s'effacent en fondu.
**Architecture:** `Throwable` (vol balayé par SphereCast, donc jamais à travers un mur) sur la tasse ; `Debris` (Rigidbody +
fondu) sur un prefab de morceaux ; les morceaux sont découpés par un outil d'éditeur (`MeshSlicer` + `CupDebrisBuilder`).
**Tech Stack:** Unity 6000.6, URP 17, BroAudio, Unity Test Framework.
**Spec:** docs/superpowers/specs/2026-12-15-cup-throw-break-design.md

## Global Constraints
- Travailler sur la copie du scratchpad, recopier uniquement les fichiers modifiés avec leur `.meta`.
- Scène modifiable : `ZircliX_Scene.unity` uniquement. Ne pas toucher aux prefabs de toppings ni aux fichiers modifiés et non
  commités de l'utilisateur (`Props_Mat.mat`, `Spot_Light.prefab`, polices, ProjectSettings...).
- Commentaires et tooltips en français ; fichiers `.cs` en UTF-8 BOM + CRLF ; `Awaitable`, pas de coroutines.
- Débris : repos 1,5 s, fondu 1 s, 10 morceaux, couche `Ignore Raycast` (déjà exclue du rayon du joueur).

## Review Focus
- Joueur collé à un mur, la main dépassant de l'autre côté : bris immédiat, côté joueur.
- Tasse placée dans la scène (avec un emplacement d'origine) : elle y retourne, elle n'est pas détruite.
- Tasse lancée alors que le joueur avance ou saute dedans : jamais de bris sur lui, ni de débris qui le bloquent.
- Scène déchargée (retour au menu) pendant le vol ou le fondu : pas d'exception.
- Tasse lancée dans le vide par la fenêtre : elle finit par disparaître.

---

### Task 1 : lancer et bris (`Throwable`, `Carryable`, `Hands`, sons)
**Files:** Create `Assets/Scripts/Gameplay/Interaction/Throwable.cs` ; Modify `Carryable.cs`, `Hands.cs`, `GameSounds.cs` ;
Test : Create `Assets/Tests/PlayMode/ThrowableTests.cs`, Modify `SoundTests.cs`.

**Produces:**
- `Carryable.DisappearsOnRelease : bool` ; `internal void Carryable.LetGo()` (quitte son détenteur, sans collider ni parent,
  sans `Released` : le contenu reste visible).
- `Throwable.Throw(Transform eye, Transform thrower)`, `Throwable.IsFlying`, `event Action<Throwable> Broke`.
- `GameSounds.BreakSound(Carryable)` → `DrinkDiscard` pour une tasse, vide ou pleine.
- `Hands.Release()` lance si `DisappearsOnRelease` et `Throwable` présent, sinon comportement actuel.

- [x] Tests qui échouent : `Throw_FliesTowardsTheView`, `Throw_EmptiesTheHandsAtOnce`, `Throw_KeepsTheContentInFlight`,
  `Throw_BreaksOnASolidObstacle_WithTheSound` (vide et pleine, son joué 1 fois et à l'impact seulement),
  `Throw_AgainstAWall_BreaksOnThePlayersSide`, `Throw_GoesThroughTriggersAndThePlayer`, `Throw_Lost_DisappearsWithoutBreaking`,
  `Release_CupWithAHome_GoesBack`, `Serve_DoesNotThrow`.
- [x] Implémenter ; relancer `ThrowableTests`, `SoundTests`, `InteractionHoldTests`.

### Task 2 : débris (`Debris`)
**Files:** Create `Assets/Scripts/Gameplay/Interaction/Debris.cs` ; Test `ThrowableTests.cs`.

**Produces:** `Debris.Scatter(Vector3 impactVelocity, Vector3 normal, Vector3 center, Transform thrower)` ; `Throwable.debrisPrefab`.

- [x] Tests : `Debris_FadeThenDisappear` (opaque au repos, alpha décroissant, détruit), `Debris_DoNotBlockTheRayNorThePlayer`,
  `Debris_DestroyedDuringFade_NoException`.
- [x] Implémenter (alpha par `MaterialPropertyBlock`, matériau de fondu posé au début du fondu).

### Task 3 : découpe et assets
**Files:** Create `Assets/Scripts/Editor/MeshSlicer.cs`, `Assets/Scripts/Editor/CupDebrisBuilder.cs`,
`Assets/Project/Meshes/Cup_Debris.asset`, `Assets/Project/Materials/Cup_Debris_Fade.mat`,
`Assets/Project/Materials/Cup_Debris.physicMaterial`, `Assets/Project/Prefabs/Morceaux de tasse.prefab` ;
Modify `Assets/Project/Prefabs/Tasse.prefab` ; Test : Create `Assets/Tests/EditMode/CupDebrisTests.cs`.

**Produces:** `MeshSlicer.TrySlice(SliceMesh source, Plane plane, out SliceMesh front, out SliceMesh back) : bool` (section
rebouchée ; false si le plan ne coupe pas proprement) ; menu `CozyGame/Rebuild Cup Debris`.

- [x] Tests : `Slice_Cube_ClosedHalves` (volume conservé, maillages fermés), `Slice_PlaneOutside_Refused`,
  `Debris_MatchTheCup` (10 morceaux, boîte et volume de la tasse), `Debris_FadeMaterialIsTransparent`, `CupPrefab_IsWired`.
- [x] Implémenter, générer les assets en batchmode, relancer.

### Task 4 : plafond et vérification dans la vraie scène
**Files:** Modify `Assets/Scenes/ZircliX_Scene.unity` (un BoxCollider sur `Structure`) ; Test `GameSceneTests.cs`.

- [x] Tests : `ThrownCup_Up_StaysUnderTheCeiling`, `ThrownCup_BreaksOnFloorWallsAndCounter`.
- [x] Ajouter le collider en batchmode ; relire le diff de la scène.
- [x] Rendu en images (vol, bris, fondu) et contrôle visuel.
- [x] Suite complète EditMode + PlayMode, recopie dans le projet, vérification qu'aucun fichier de l'utilisateur n'a changé.
