using GSM.Analytics;
using System.Collections;
using UnityEditor;
using UnityEngine;

public class GSMDurationSample : MonoBehaviour
{
    string currentLevel = "1";
    int taskIndex = 0;
    string[] taskNames = new string[] { "quest_1", "quest_2", "quest_3" };
    private void Awake()
    {
        Debug.Log(Application.persistentDataPath);
#if UNITY_EDITOR
        EditorApplication.playModeStateChanged += LogPlayModeState;

        static void LogPlayModeState(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                GSM.Core.GSMCore.Instance.SendMessage("OnApplicationPause", true);
            }
        }
#endif
    }
    IEnumerator Start()
    {
        while (!GSM.Core.GSMCore.Instance.IsLoggedIn)
        {
            yield return null;
        }
    }
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.S))
        {
            string task = taskNames[0];
            GSMAnalytics.TaskQuestLog(currentLevel, task, 1, TaskQuestStatus.start);
            Debug.Log($"Start Quest: {task}");
            taskIndex++;
        }
        else if (Input.GetKeyDown(KeyCode.C))
        {
            string task = taskNames[0];
            GSMAnalytics.TaskQuestLog(currentLevel, task, 1, TaskQuestStatus.candone);
            var duration = GSMTaskQuestDuration.GetTaskDuration(task);
            Debug.Log($"Done Quest: {task} - {duration}s");
            taskIndex++;
        }
        else if (Input.GetKeyDown(KeyCode.E))
        {
            string task = taskNames[0];
            GSMAnalytics.TaskQuestLog(currentLevel, task, 1, TaskQuestStatus.done);
            var duration = GSMTaskQuestDuration.GetTaskDuration(task);
            Debug.Log($"Done Quest: {task} - {duration}s");
            taskIndex++;
        }
    }
    private void FixedUpdate()
    {
    }
    private void OnApplicationPause(bool pause)
    {
        Debug.Log($"OnApplicationPause: {pause}");
    }
}
