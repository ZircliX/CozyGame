using System.Linq;
using CozyGame.Gameplay.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CozyGame.Tests.EditMode
{
    /// <summary>Le contour de l'objet visé est branché : passe de rendu dans les renderers URP, composant sur le HUD.</summary>
    public class InteractionOutlineSetupTests
    {
        [TestCase("Assets/Settings/PC_Renderer.asset")]
        [TestCase("Assets/Settings/Mobile_Renderer.asset")]
        public void Renderer_HasOutlineFeature(string path)
        {
            // Par nom de type : le test ne dépend pas d'URP.
            Object feature = AssetDatabase.LoadAllAssetsAtPath(path).FirstOrDefault(asset => asset != null && asset.GetType().Name == "InteractionOutlineFeature");
            Assert.IsNotNull(feature, $"Pas de passe de contour dans {path}");

            var serialized = new SerializedObject(feature);
            Assert.IsTrue(serialized.FindProperty("m_Active").boolValue, "Passe active.");
            Assert.IsNotNull(serialized.FindProperty("maskShader").objectReferenceValue, "Shader de masque assigné.");
            Assert.IsNotNull(serialized.FindProperty("compositeShader").objectReferenceValue, "Shader de composition assigné.");
            Assert.AreEqual(Color.white, serialized.FindProperty("color").colorValue, "Contour blanc.");

            var renderer = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(path));
            SerializedProperty features = renderer.FindProperty("m_RendererFeatures");
            bool listed = Enumerable.Range(0, features.arraySize).Any(i => features.GetArrayElementAtIndex(i).objectReferenceValue == feature);
            Assert.IsTrue(listed, "La passe est dans la liste des features du renderer.");
        }

        [Test]
        public void Hud_HasInteractionHighlight()
        {
            var hud = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project/Prefabs/UI/Menus/HUD.prefab");
            Assert.IsNotNull(hud, "HUD.prefab introuvable");
            Assert.IsNotNull(hud.GetComponentInChildren<InteractionHighlight>(true), "Le HUD pilote le contour.");
        }
    }
}
