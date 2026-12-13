# Fusion de scène, ajustements de gameplay et HUD — design

Date : 2026-12-13. Validé par l'utilisateur via le topo et ses réponses dans la conversation.

## Intention

Avoir une scène jouable avec les vrais assets : `ZircliX_Scene` reprend le level design à jour de
`Gameplay_CookingTest_Level_Design` et garde la boucle de jeu, plus le HUD réel (prefabs de Maena) branché
sur le jeu, placé selon le Figma « Cozy Winter Game Jam » (frame « HUD Redesign », 1920×1080).

## Périmètre

### 1. Fusion de scènes
- Seule `Assets/Scenes/ZircliX_Scene.unity` est modifiée (son GUID est conservé). La scène LD n'est pas touchée.
- Base : tout le contenu de la scène LD (décorations, « Pile de tasses » source infinie, « Zone de toppings »,
  « Zone de Cooking », « Snowball », matériaux...).
- Reportés depuis ZircliX tels quels : « Boucle de jeu » (avec ses réglages) et « Panneau Open » (avec les
  matériaux vert/rouge choisis par l'utilisateur).
- Réappliqués : `UnlockGate` sur les 7 bacs de toppings et le Chauffe Lait, terrain sur le calque Ignore Raycast
  et exclu du masque d'interaction du joueur.
- Ajoutés : Canvas du HUD (`HUD.prefab`) + EventSystem (Input System UI module). Le HUD de debug est désactivé.

### 2. Gameplay
- **Prendre la commande (« Talk »)** : le client arrive à la fenêtre sans commande affichée. Clic gauche sur
  lui (mains vides ou non) : il « parle » — la bulle de dialogue affiche sa phrase, la commande apparaît dans le
  panneau. Ensuite seulement il accepte les tasses. Phrase générée depuis la commande :
  « Hello! I'd love a hot white chocolate with whipped cream and marshmallows, please. »
- **Arrivée de face** : le client apparaît droit devant la fenêtre (~10 m), marche vers le stand en le regardant ;
  servi, il fait demi-tour et repart par le même chemin.
- **Réputation** : chaque boisson ajoute ses points, et un seuil atteint débloque **immédiatement** le niveau
  (bacs/machines qui apparaissent, recettes et toppings disponibles pour les commandes suivantes). Le récap
  garde la liste des déblocages de la journée.
- **Couvercle du Pot** : posé décalé sur le haut du pot (ouvert) quand la marmite est vide ou prête ; fermé
  pendant la chauffe ; petite animation.
- **Objets portés** : chaque objet transportable (bouteilles, tasse, ingrédients en cuillère/boîte/œufs) est
  droit en main, face visible vers le joueur : correction de `heldRotation` sur leurs prefabs.

### 3. HUD (uGUI + TextMeshPro, prefabs existants)
Positions selon le frame « HUD Redesign » (CanvasScaler : référence 1920×1080).
- **Commande** (haut gauche) : une ligne « Order Icons » instanciée par boisson (boisson + « + » + toppings),
  dans un VerticalLayoutGroup. Avec une boisson le panneau dépasse en haut de l'écran ; avec deux il est
  entièrement visible. Après service, la ligne montre ✓ (réussie) ou ✗ (ratée) sur l'icône de la boisson.
  Caché tant que la commande n'est pas prise.
- **Objectif** (haut centre, Onboarding Panel) : Open the stand → Wait for a customer → Take the customer's order
  → Prepare the order → (après minuit) Serve the last customer. Caché pendant le récap.
- **Réputation** (haut droite) : numéro de niveau (niveau + 1) et barre de progression vers le seuil suivant
  (pleine au dernier niveau). **Heure** en dessous (« 18:30 »).
- **Viseur + action** (centre) : icône souris gauche + verbe de l'action possible sur la cible (Talk, Serve,
  Open the stand, Take, Put down, Pour, Heat, Fill the cup, Add). Caché si rien à faire.
- **Dialogue** (bas centre) : phrase du client après « Talk », cachée quand il part.
- **Carnet de recettes** (bas droite, touche **R**) : overlay listant les recettes par machine
  (« Pot (1/3) »), les verrouillées en « ??? / Not discovered yet ». Curseur libéré et joueur figé pendant
  l'ouverture ; R ou la croix referme.
- **Nouvelle recette** : bannière « New Recipe Unlocked » quelques secondes à chaque recette débloquée.
- **Fin de journée** : overlay avec uniquement les lignes du prefab — clients servis, commandes parfaites
  (boissons réussies, score > 0), réputation gagnée — plus niveau et barre. Bouton « Next Day » →
  `DayCycle.ConfirmRecap()`. Curseur libéré et joueur figé pendant l'overlay.

## Contraintes
- Ne pas modifier les prefabs de toppings (`Prefabs/Toppings/*`, `UI/Icons/Toppings_Icons/*`, items de
  toppings dans `UI/Items/Orders/*`) : un collègue travaille dessus. Ils sont seulement instanciés.
- Correspondance données → prefabs d'UI dans un ScriptableObject dédié (`UiCatalog`), pour ne toucher ni aux
  données de toppings ni aux prefabs d'items.
- Conventions du projet : `Awaitable`, `[field: SerializeField]`, commentaires en français, textes du jeu en
  anglais (comme le Figma).
- Travail en batchmode sur une copie ; ne recopier que les fichiers voulus, avec leurs `.meta`, en vérifiant
  que les GUID des nouveaux fichiers ne collent à aucun existant.

## Approches considérées
- Fusion : (a) reconstruire ZircliX depuis la scène LD et y reporter la boucle de jeu — retenu, le LD étant
  la plus grosse partie ; (b) remplacer objet par objet les éléments de ZircliX — plus fragile (références
  croisées, objets transformés en prefabs par le LD).
- Icônes : (a) catalogue SO données → prefabs d'items existants — retenu ; (b) champ `Icon` sur les données —
  écarté, toucherait les assets de toppings.

## Laissé à l'implémentation
- Positions exactes relevées sur le Figma, emplacement du point d'arrivée selon le décor, durées d'animation.
