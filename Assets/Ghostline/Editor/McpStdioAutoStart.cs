using MCPForUnity.Editor.Services.Transport.Transports;
using UnityEditor;

// Dev convenience only: keeps the MCP-for-Unity stdio bridge open for this project so the AI
// assistant can drive the editor, without changing any global preference. Safe to delete.
[InitializeOnLoad]
static class McpStdioAutoStart
{
    static double next;

    static McpStdioAutoStart()
    {
        if (UnityEngine.Application.isBatchMode) return;
        EditorApplication.update += () =>
        {
            if (EditorApplication.timeSinceStartup < next || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            next = EditorApplication.timeSinceStartup + 1.5;
            if (!StdioBridgeHost.IsRunning) StdioBridgeHost.Start();
        };
    }
}
