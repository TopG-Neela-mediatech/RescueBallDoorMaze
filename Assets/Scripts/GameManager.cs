using System;
using UnityEngine;

namespace tmkoc.balldoormaze
{
    [DefaultExecutionOrder(-100)]   // Instance is ready before anything else wakes up
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private SoundManager soundManager;
        [SerializeField] private MazeMissionController missionController;
        private static GameManager instance;

        public static GameManager Instance { get { return instance; } }
        public LevelManager LevelManager { get { return levelManager; } }
        public SoundManager SoundManager { get { return soundManager; } }
        public MazeMissionController MissionController { get { return missionController; } }

        private void Awake()
        {
            if (instance == null) instance = this;
            else Destroy(gameObject);
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        #region Events
        public event Action OnLevelWin;
        public event Action OnLevelLose;
        public event Action OnLevelStart;
        public event Action OnLevelReset;
        public void InvokeLevelStart() => OnLevelStart?.Invoke();
        public void InvokeLevelWin() => OnLevelWin?.Invoke();
        public void InvokeLevelLose() => OnLevelLose?.Invoke();
        public void InvokeLevelReset() => OnLevelReset?.Invoke();
        #endregion
    }
}
