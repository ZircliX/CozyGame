# Onboarding du jour 1, fin de journée et polish — design

Validé par l'utilisateur le 2026-12-14 (conversation), d'après sa liste de retours et le flow Miro « Flow - Onboarding ».

## Intention
Le jour 1 apprend à jouer avec un seul client scripté (vieux bonhomme de neige, Mulled Wine), puis le jeu « normal »
commence le jour 2. Le reste de la liste corrige des défauts ressentis en jeu et ajoute du polish (animations UI, fumée).

## Décisions
- **Jour 1 = tutoriel** (composant `TutorialDay` sur la boucle de jeu) :
  - un seul client, commande scriptée : 1 Mulled Wine sans topping, réplique Miro
    « Oh, I'm so happy to see that the shop has reopened! To celebrate, I'm going to indulge in a good mulled wine, please! » ;
  - réputation bloquée à 0 (aucun point gagné ni perdu) ;
  - la journée se termine dès que ce client est servi ;
  - après la prise de commande, le Mulled Wine est « découvert » avec l'animation de déblocage (le carnet s'ouvre tout seul dessus).
- **Missions** (bandeau `Onboarding Panel`, seulement pendant le tutoriel), une à la fois, en anglais :
  Open the stand → Talk to the customer → Pour the wine into the pot → Wait for the wine to heat up → Fill a cup from the pot →
  Serve the customer. Pas de mission « carnet » (il s'ouvre seul). Si le joueur ne bouge pas au début, le bandeau rappelle les
  touches de déplacement (texte tiré du binding, donc ZQSD en AZERTY). Hors tutoriel, pas de bandeau.
- **Fin de journée** : un store descend devant la fenêtre et l'écran fonce (noir ~60 %), puis le récap apparaît ; le store
  remonte à la journée suivante. Aucun modèle de store n'existe : store provisoire (boîte texturée) à remplacer.
- **Déblocages** : bannière (cache puis nom), l'icône glisse vers le carnet en bas à droite, puis le carnet s'ouvre et met en
  avant les recettes débloquées. Les toppings ont la même animation (« New Topping Unlocked! »), sans ouvrir le carnet
  (il ne contient pas de toppings).
- **Ticket de commande** : glisse vers le bas à la prise de commande, vers le haut une fois la commande complète (après un court
  temps pour lire les coches). Deux boissons : plus d'espace entre les lignes.
- **Visibilité** : un ingrédient de la scène n'apparaît que s'il est disponible : débloqué lui-même (toppings) ou utilisé par une
  recette débloquée (bouteilles, poudres, œufs, sucre, épices).
- **Interaction** :
  - prompt (icône + texte) sans décalage : layout piloté par le groupe, plus de ContentSizeFitter imbriqué ;
  - indication quand on vise une machine sans pouvoir agir (« Heating... », « Bring an empty cup », « Bring a bottle ») ;
  - lâcher l'objet tenu demande un clic droit maintenu ; toute action maintenue remplit un cercle autour du viseur ;
  - poser une tasse ne pousse plus le joueur (colliders des objets transportables en triggers) ;
  - collider du client plus haut et plus large (la tête est visable).
- **Panneau Open** : face verte côté client quand le stand est ouvert.
- **Carnet** : plus de repli des sections.
- **Fumée cartoon** (ParticleSystem, bouffées en sphères) au-dessus des machines qui chauffent / sont prêtes et des tasses remplies.
- **Polish UI** : apparition des panneaux (pop / fondu, DOTween), survol des boutons.

## Approches considérées
- Onboarding piloté par un composant dédié branché sur les événements existants (retenu) vs un système de quêtes générique
  (`ZTools.ObjectiveSystem`) : trop lourd pour 6 étapes, et le reste du jeu n'a pas d'objectifs.
- Animations UI avec DOTween (retenu, déjà dans le projet) vs `Awaitable` maison : DOTween gère easing, séquences et kill.

## Laissé au builder
Durées d'animation, forme du store provisoire, réglages fins des particules.
