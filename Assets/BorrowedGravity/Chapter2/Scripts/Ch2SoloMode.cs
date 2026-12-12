using UnityEngine;

namespace BorrowGravity.Chapter2
{
    /// <summary>
    /// Starts the solo station campaign and configures its input bindings.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class Ch2SoloMode : MonoBehaviour
    {
        public GameObject cinematicRocket;

        void Awake()
        {
            GameFlow.PlayerCount = 1;
            var stage = GetComponent<StageManager>();
            if (stage != null)
            {
                stage.showMissionBanner = false;
                stage.checkpointResetKey = UnityEngine.InputSystem.Key.Backspace;
            }
            gameObject.AddComponent<Ch2Station>().cinematicRocketPrefab = cinematicRocket;
        }
    }
}
