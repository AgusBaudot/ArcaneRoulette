using Core;
using Foundation;
using Meta;
using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class Bootstrapper : MonoBehaviour
{
    private void Awake()
    {
        InitializeGameManager();
        InitializeTelemetry();
        InitializeUpdateManager();
        InitializeProjFactory();
    }

    private void OnEnable()
    {
        InitializeCheats();
        InitializeCraftingSystem();
        InitializeAudioManager();
    }

    private static void InitializeGameManager()
    {
        GameStateManager.ResolveStartingHp = () => Helpers.PlayerStats.BaseHp;
        
        var managerGo = new GameObject("GameStateManager");
        managerGo.AddComponent<GameStateManager>();
    }

    private static void InitializeTelemetry()
    {
        if (FindObjectOfType<TelemetryHost>() != null)
            return;
        
        var telemetryGo = new GameObject("TelemetryHost");
        telemetryGo.AddComponent<TelemetryHost>();
    }

    private void InitializeUpdateManager()
    {
        if (UpdateManager.Instance != null)
            return;

        gameObject.AddComponent<UpdateManager>();
    }

    private void InitializeCheats()
    {
        if (FindObjectOfType<Cheats>() != null)
            return;

        gameObject.AddComponent<Cheats>();
    }

    private void InitializeProjFactory()
    {
        if (ProjectilePrefabFactory.Instance != null)
            return;

        var factoryComponent = gameObject.AddComponent<ProjectilePrefabFactory>();
        var projParent = new GameObject("Projectile Factory");
        factoryComponent.SetContainer(projParent.transform);
    }

    private void InitializeCraftingSystem()
    {
        if (FindObjectOfType<SpellCrafter>() != null)
            return;

        gameObject.AddComponent<AttunementSystem>();
        gameObject.AddComponent<SpellCrafter>();
    }

    private void InitializeAudioManager()
    {
        if (AudioManager.Instance != null)
            return;

        var audioPrefab = Resources.Load<GameObject>(nameof(AudioManager));
        if (audioPrefab != null)
        {
            Instantiate(audioPrefab).name = "AudioManager";
        }
        else
        {
            Debug.LogWarning(
                "[Bootstrapper] AudioManager prefab not found at Resources/AudioManager. Audio will be silent in this scene. Create the prefab and wire mixer groups in its inspector.");
        }
    }
}