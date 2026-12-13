using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CozyGame.Gameplay.Character;
using CozyGame.Gameplay.Clients;
using CozyGame.Gameplay.Cooking;
using CozyGame.Gameplay.Interaction;
using CozyGame.Gameplay.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CozyGame.Tests.PlayMode
{
    /// <summary>
    /// Construction d'objets de jeu pour les tests PlayMode. Les composants sont créés sur un GameObject inactif,
    /// configurés (champs privés sérialisés par réflexion), puis activés pour que leur Awake voie leur configuration.
    /// </summary>
    public static class TestWorld
    {
        private static readonly HashSet<GameObject> PreexistingRoots = new();

        /// <summary>À appeler dans [SetUp] : mémorise ce qui existe déjà (le lanceur de tests).</summary>
        public static void Begin()
        {
            PreexistingRoots.Clear();
            PreexistingRoots.UnionWith(SceneManager.GetActiveScene().GetRootGameObjects());
        }

        /// <summary>À appeler dans [TearDown] : détruit tout ce que le test a créé, immédiatement.</summary>
        public static void End()
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (!PreexistingRoots.Contains(root))
                    Object.DestroyImmediate(root);
            }
        }

        /// <summary>Attend (frame par frame) que la condition soit vraie ; échoue le test au-delà du délai.</summary>
        public static IEnumerator WaitFor(Func<bool> condition, float timeout = 5f, string message = null)
        {
            float elapsed = 0f;
            while (!condition())
            {
                if (elapsed > timeout)
                    Assert.Fail(message ?? $"Condition non remplie après {timeout} s.");

                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        /// <summary>Attend que le client soit à la fenêtre, puis lui sert exactement ce qu'il a commandé.</summary>
        public static IEnumerator ServeWholeOrder(Customer customer)
        {
            yield return WaitFor(() => customer.State == Customer.CustomerState.Waiting);
            customer.TakeOrder();
            foreach (OrderedDrink drink in new List<OrderedDrink>(customer.Order.Drinks))
            {
                Container cup = CreateCup(drink.Recipe.Ingredients);
                foreach (ToppingData topping in drink.Toppings)
                    cup.TryAdd(topping);

                customer.Serve(cup);
            }
        }

        public static object GetField(object target, string fieldName)
        {
            for (Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null)
                    return field.GetValue(target);
            }

            Assert.Fail($"Champ {fieldName} introuvable sur {target.GetType().Name}");
            return null;
        }

        public static void SetField(object target, string fieldName, object value)
        {
            for (Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field == null)
                    continue;

                field.SetValue(target, value);
                return;
            }

            Assert.Fail($"Champ {fieldName} introuvable sur {target.GetType().Name}");
        }

        public static RecipeData Recipe(string assetName) => Load<RecipeData>($"Cooking/Recipes/{assetName}");
        public static IngredientData Ingredient(string assetName) => Load<IngredientData>($"Cooking/Ingredients/{assetName}");
        public static ToppingData Topping(string assetName) => Load<ToppingData>($"Cooking/Toppings/{assetName}");
        public static MachineData Machine(string assetName) => Load<MachineData>($"Cooking/Machines/{assetName}");

        public static T Load<T>(string path) where T : Object
        {
            T asset = Resources.Load<T>(path);
            Assert.IsNotNull(asset, $"Asset introuvable : Resources/{path}");
            return asset;
        }

        /// <summary>Crée un GameObject inactif avec le composant demandé, laisse le test le configurer, puis l'active.</summary>
        public static T Create<T>(string name, Action<T> configure = null, Vector3 position = default) where T : Component
        {
            var gameObject = new GameObject(name);
            gameObject.SetActive(false);
            gameObject.transform.position = position;
            T component = gameObject.AddComponent<T>();
            configure?.Invoke(component);
            gameObject.SetActive(true);
            return component;
        }

        /// <summary>Joueur minimal (mains + interaction), placé loin de tout pour que son rayon ne touche rien.</summary>
        public static PlayerInteraction CreatePlayer() => Create<PlayerInteraction>("Test Player", player =>
        {
            Transform view = new GameObject("View").transform;
            view.SetParent(player.transform, false);
            Transform holdPoint = new GameObject("Hold Point").transform;
            holdPoint.SetParent(view, false);
            holdPoint.localPosition = new Vector3(0.3f, -0.2f, 0.5f);

            SetField(player.GetComponent<Hands>(), "holdPoint", holdPoint);
            SetField(player, "viewPoint", view);
        }, new Vector3(0f, 500f, 0f));

        public static Container CreateCup(params IngredientData[] content)
        {
            Container cup = Create<Container>("Test Cup");
            foreach (IngredientData item in content)
                Assert.IsTrue(cup.TryAdd(item), $"Impossible d'ajouter {item.name} dans la tasse de test");

            return cup;
        }

        public static Ingredient CreateIngredient(IngredientData data) =>
            Create<Ingredient>($"Test {data.name}", ingredient => SetField(ingredient, "data", data));

        public static ReputationTable CreateTable(params ReputationLevel[] levels)
        {
            var table = ScriptableObject.CreateInstance<ReputationTable>();
            SetField(table, "<Levels>k__BackingField", levels);
            return table;
        }

        public static ReputationManager CreateReputation(ReputationTable table) =>
            Create<ReputationManager>("Test Reputation", manager => SetField(manager, "table", table));
    }
}
