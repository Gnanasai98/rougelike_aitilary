using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>Runs the automated tests and writes a readable summary to Logs/TowlineTests.txt.</summary>
    [InitializeOnLoad]
    public static class TestMenu
    {
        private const string ResultPath = "Logs/TowlineTests.txt";

        static TestMenu()
        {
            // Registered on every load because Play Mode tests reload scripts part-way through a run.
            ScriptableObject.CreateInstance<TestRunnerApi>().RegisterCallbacks(new Summary());
        }

        [MenuItem("Towline/Run Rule Tests")]
        private static void RunEditMode()
        {
            Run(TestMode.EditMode);
        }

        [MenuItem("Towline/Run Play Tests")]
        private static void RunPlayMode()
        {
            Run(TestMode.PlayMode);
        }

        private static void Run(TestMode mode)
        {
            ScriptableObject.CreateInstance<TestRunnerApi>().Execute(new ExecutionSettings(new Filter { testMode = mode }));
        }

        private sealed class Summary : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun)
            {
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                StringBuilder text = new StringBuilder();
                text.AppendLine($"Passed {result.PassCount}, failed {result.FailCount}, skipped {result.SkipCount}");
                Describe(result, text);
                Directory.CreateDirectory("Logs");
                File.WriteAllText(ResultPath, text.ToString());
                Debug.Log("Towline tests: " + text);
            }

            private static void Describe(ITestResultAdaptor result, StringBuilder text)
            {
                if (!result.HasChildren)
                {
                    text.AppendLine($"{result.TestStatus} {result.Name} {result.Message} {result.StackTrace}");
                    return;
                }

                foreach (ITestResultAdaptor child in result.Children)
                {
                    Describe(child, text);
                }
            }
        }
    }
}
