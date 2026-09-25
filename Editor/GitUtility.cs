using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace MikesMagicToolbox
{
    public static class GitUtility
    {
        public static void BlameSelectedAsset()
        {
            // Get the selected asset in Unity
            Object asset = Selection.activeObject;
            string filePath = AssetDatabase.GetAssetPath(asset);

            // If no asset is selected or the path is empty, return early
            if (string.IsNullOrEmpty(filePath))
            {
                return;
            }

            // Create a new process to run the git command
            var process = new Process();
            process.StartInfo.FileName = "git";

            // Update the Arguments string to include author, date, and commit title
            process.StartInfo.Arguments = $"log -1 --pretty=format:\"%an committed on %ad: %s\" -- \"{filePath}\"";
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.CreateNoWindow = true;

            // Start the process and read the output
            process.Start();
            StreamReader reader = process.StandardOutput;
            string result = reader.ReadToEnd();
            process.WaitForExit();

            // Log the result in Unity's console
            Debug.Log("Commit Info: " + result);
        }
        
        public static async Task<string> GetLatestCommitInfo()
        {
            // Create a new process to run the git command
            var process = new Process();
            process.StartInfo.FileName = "git";

            // Update the Arguments string to format the commit info
            process.StartInfo.Arguments = $"log -1 --pretty=format:\"%h -%s\"";
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.CreateNoWindow = true;

            // Start the process and read the output
            process.Start();
            StreamReader reader = process.StandardOutput;
            string result = await reader.ReadToEndAsync();
            
            while (!process.HasExited)
            {
                await Task.Delay(100);
            }
            
            return result;
        }
    }
}