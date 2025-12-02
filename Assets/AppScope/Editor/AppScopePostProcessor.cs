using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public class AppScopePostProcessor
{
    static AppScopePostProcessor()
    {
        // Auto-resolve dependencies when package is imported
        EditorApplication.delayCall += AutoResolveDependencies;
    }

    private static void AutoResolveDependencies()
    {
        try
        {
            // Try to auto-resolve if External Dependency Manager is available
            var resolverType = System.Type.GetType("GooglePlayServices.PlayServicesResolver,GooglePlayServices.PlayServicesResolver");
            if (resolverType != null)
            {
                var resolveMethod = resolverType.GetMethod("Resolve", 
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
                resolveMethod?.Invoke(null, new object[] { true, true });
                Debug.Log("AppScope: Dependencies auto-resolved");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"AppScope: Could not auto-resolve dependencies: {e.Message}");
        }
    }
}