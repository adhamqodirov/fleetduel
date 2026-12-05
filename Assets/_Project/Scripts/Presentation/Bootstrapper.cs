using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace FleetDuel.Presentation
{
    /// <summary>
    /// Composition root (ARCHITECTURE.md §6): the only object placed in the Boot scene. Configures the player,
    /// creates the services and the UI, then hands over to <see cref="App"/>.
    /// </summary>
    public sealed class Bootstrapper : MonoBehaviour
    {
        private void Awake()
        {
            UnityEngine.Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            EnsureCamera();
            EnsureEventSystem();

            var services = new AppServices(gameObject);
            gameObject.AddComponent<App>().Init(services);
        }

        private static void EnsureCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                camera = go.AddComponent<Camera>();
            }

            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = UI.Palette.BackgroundBottom;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var go = new GameObject("EventSystem", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }
    }
}
