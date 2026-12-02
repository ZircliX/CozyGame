using UnityEngine;

namespace ZTools.ObjectiveSystem.Core
{
    public static class ObjectiveUtils
    {
        public static T GetHandlerByData<T>(this ObjectiveData objectiveData) where T : class, IObjectiveHandler
        {
            IObjectiveHandler handler = objectiveData.GetHandler();

            foreach (IObjectiveHandler obj in ObjectivesManager.ActiveObjectives)
            {
                if (obj.ObjectiveData.ObjectiveName == objectiveData.ObjectiveName)
                {
                    Debug.Log(obj.ObjectiveData.ObjectiveName + " / " + obj.GetType());
                    return obj as T;
                }
            }

            Debug.LogError($"No active Quest of type {handler.GetType()} found.");
            return null;
        }
    }
}