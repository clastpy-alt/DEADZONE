using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Switches for the AI toolchain (see AI_TOOLCHAIN.md). Unity MCP only listens on 127.0.0.1 while the Editor is open; auto-start is opt-in and
    /// can be turned off again here at any time.
    /// </summary>
    public static class AiToolchainTools
    {
        private const string AutoStartKey = "MCPForUnity.AutoStartOnLoad";

        [MenuItem("Tools/DEADZONE/AI/Enable Unity MCP Auto-Start", priority = 80)]
        public static void EnableUnityMcpAutoStart()
        {
            EditorPrefs.SetBool(AutoStartKey, true);
            Debug.Log("[DEADZONE] Unity MCP will start its local server when the Editor opens.");
        }

        [MenuItem("Tools/DEADZONE/AI/Disable Unity MCP Auto-Start", priority = 81)]
        public static void DisableUnityMcpAutoStart()
        {
            EditorPrefs.SetBool(AutoStartKey, false);
            Debug.Log("[DEADZONE] Unity MCP auto-start is off.");
        }
    }
}
