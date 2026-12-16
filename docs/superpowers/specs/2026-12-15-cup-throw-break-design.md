# Tasse jetée : lancer, bris et fondu des débris — design

Validé par l'utilisateur le 2026-12-15 (conversation).

## Intention
Jeter une tasse doit être satisfaisant et donner le même retour qu'elle soit vide ou pleine. Aujourd'hui elle disparaît
sur place, et sans aucun son quand elle est vide (`GameSounds.ReleaseSound` réserve `DrinkDiscard` aux tasses non vides).

## Décisions
- **Lancer** : après le clic droit maintenu, la tasse part de la main dans la direction du regard, en cloche (gravité), en
  tournant sur elle-même, avec sa boisson et ses toppings visibles. Les mains sont libres aussitôt.
- **Impact** : au premier obstacle solide (sol, mur, comptoir, machine, client...), elle se brise et joue le son actuel
  (`DrinkDiscard`) à ce moment-là, plus au lâcher. Collé à un mur, elle se brise tout de suite, sans passer au travers.
- **Débris** : une dizaine de morceaux tirés du vrai modèle de la tasse tombent, rebondissent, restent environ 1,5 s, puis
  s'effacent en 1 s jusqu'à la transparence. Ils ne gênent ni le joueur, ni les clics.
- **Contenu** : la boisson et les toppings disparaissent à l'impact, sans éclaboussure.
- **Traversés** : le joueur et les objets posés (tasses, bouteilles : colliders en triggers).
- **Perdue dehors** : une tasse qui ne touche rien disparaît après quelques secondes, sans bris.
- **Plafond** : il n'a pas de collider ; une collision invisible est ajoutée dans la scène de jeu (`ZircliX_Scene`).

## Hors périmètre
- Aucun effet sur le client touché (ni réaction, ni réputation).
- Inchangé : servir un client (la tasse disparaît), ranger une bouteille, lâcher un topping ou un ajout.
- Pas de nouveau son : `DrinkDiscard` reste remplaçable dans `Resources/GameSounds.asset`.

## Contraintes
- `Carryable` garde son principe (jamais de physique libre tant qu'il est tenu, posé ou en retour) : seul le lancer en sort,
  et il est définitif.
- `Hands.Release` (geste du joueur) lance ; `Carryable.Release` (tasse servie, ingrédient utilisé) ne lance pas.
- Le matériau de la tasse (`Ingredients_Spoon_Mat`) est opaque et partagé avec d'autres objets : le fondu passe par un
  matériau transparent propre aux débris.
- Une tasse placée dans la scène (pas tirée de la pile) retourne à sa place comme avant : seule une tasse que l'UI annonce
  « Throw away » est lancée.
- Ne pas toucher aux prefabs de toppings (collègue), ni aux fichiers modifiés et non commités de l'utilisateur.

## Approches considérées
- **Morceaux découpés à l'avance** dans le modèle de la tasse par un outil d'éditeur, enregistrés en assets, animés par la
  physique d'Unity (retenu) : fidèle à la tasse, peu coûteux en jeu, rejouable si le modèle change.
- Particules génériques : plus simple, mais ne ressemble pas aux morceaux de la tasse.
- Découpe en direct à l'impact : plus lourde, demande un mesh lisible en jeu, résultat moins maîtrisé.

## Laissé au builder
Vitesse, rotation et léger angle du lancer ; forme exacte des morceaux ; force de dispersion ; délai de disparition d'une
tasse perdue.
