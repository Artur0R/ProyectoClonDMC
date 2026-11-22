using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Herramienta de editor para aplicar la mecánica de oscuridad con un clic (menú Tools > Darkness)
public static class DarknessSetup
{
    private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    private static readonly Color DarkAmbient = new Color(0.04f, 0.04f, 0.06f);
    private const float DirectionalIntensity = 0.08f;

    [MenuItem("Tools/Darkness/1. Add Light To Player Prefab")]
    public static void SetupPlayerPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            // luz hija del player
            Transform lightTransform = root.transform.Find("PlayerLight");
            if (lightTransform == null)
            {
                GameObject lightObject = new GameObject("PlayerLight");
                lightTransform = lightObject.transform;
                lightTransform.SetParent(root.transform, false);
                lightTransform.localPosition = new Vector3(0f, 1.5f, 0f);
            }

            Light pointLight = lightTransform.GetComponent<Light>();
            if (pointLight == null) pointLight = lightTransform.gameObject.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.range = 10f;
            pointLight.intensity = 3f;
            pointLight.color = new Color(1f, 0.8f, 0.55f); // luz cálida
            pointLight.shadows = LightShadows.None;
            pointLight.enabled = false; // parte apagada

            // script de la mecánica
            PlayerLight playerLight = root.GetComponent<PlayerLight>();
            if (playerLight == null) playerLight = root.AddComponent<PlayerLight>();

            SerializedObject serializedLight = new SerializedObject(playerLight);
            serializedLight.FindProperty("playerLight").objectReferenceValue = pointLight;
            PlayerStats stats = root.GetComponent<PlayerStats>();
            if (stats != null) serializedLight.FindProperty("playerStats").objectReferenceValue = stats;
            serializedLight.ApplyModifiedPropertiesWithoutUndo();

            // conecta la tecla E (acción Interact) con PlayerLight.OnLight
            PlayerInput playerInput = root.GetComponent<PlayerInput>();
            bool connected = false;
            if (playerInput != null)
            {
                foreach (PlayerInput.ActionEvent actionEvent in playerInput.actionEvents)
                {
                    if (!actionEvent.actionName.StartsWith("Player/Interact")) continue;

                    bool alreadyConnected = false;
                    for (int i = 0; i < actionEvent.GetPersistentEventCount(); i++)
                    {
                        if (actionEvent.GetPersistentTarget(i) == playerLight &&
                            actionEvent.GetPersistentMethodName(i) == nameof(PlayerLight.OnLight))
                        {
                            alreadyConnected = true;
                        }
                    }

                    if (!alreadyConnected)
                    {
                        UnityEventTools.AddPersistentListener<InputAction.CallbackContext>(actionEvent, playerLight.OnLight);
                    }
                    connected = true;
                }
                EditorUtility.SetDirty(playerInput);
            }

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);

            if (connected)
                Debug.Log("[Darkness] Player prefab listo: luz, PlayerLight y tecla E conectados.");
            else
                Debug.LogWarning("[Darkness] Se agregó la luz, pero no se encontró la acción Interact en Player Input. Conéctala a mano.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    [MenuItem("Tools/Darkness/2. Darken Open Scene")]
    public static void DarkenOpenScene()
    {
        // ambiente casi negro, sin skybox
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = DarkAmbient;
        RenderSettings.reflectionIntensity = 0.1f;

        // luz direccional muy baja para que no quede todo negro
        foreach (Light sceneLight in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (sceneLight.type == LightType.Directional)
            {
                Undo.RecordObject(sceneLight, "Darken light");
                sceneLight.intensity = DirectionalIntensity;
            }
        }

        // cámaras con fondo negro
        foreach (Camera sceneCamera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(sceneCamera, "Darken camera");
            sceneCamera.clearFlags = CameraClearFlags.SolidColor;
            sceneCamera.backgroundColor = Color.black;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Darkness] Escena oscurecida. Agrega antorchas con Tools > Darkness > 3 y guarda la escena (Ctrl+S).");
    }

    [MenuItem("Tools/Darkness/3. Add Torch At Scene View")]
    public static void AddTorch()
    {
        // crea una antorcha (Point Light naranja) donde está mirando la vista de escena
        Vector3 position = Vector3.zero;
        if (SceneView.lastActiveSceneView != null) position = SceneView.lastActiveSceneView.pivot + Vector3.up * 2f;

        GameObject torch = new GameObject("Torch");
        torch.transform.position = position;
        Light torchLight = torch.AddComponent<Light>();
        torchLight.type = LightType.Point;
        torchLight.range = 8f;
        torchLight.intensity = 2.5f;
        torchLight.color = new Color(1f, 0.55f, 0.2f);

        Undo.RegisterCreatedObjectUndo(torch, "Add Torch");
        Selection.activeGameObject = torch;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }
}
