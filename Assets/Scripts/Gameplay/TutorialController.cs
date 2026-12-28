using System.Collections;
using DG.Tweening;
using UnityEngine;

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// Level 1 tutorial and the idle tutorial: the hand presses a blue button and ONE faint copy of the board turns out from behind the
    /// real one to that side, then the other button and the other side, then the ghost fades and it repeats. The first side is always the
    /// one that rolls the ball the right way from where it is now. Hides on the first touch, shows again after idleSeconds.
    /// </summary>
    public class TutorialController : MonoBehaviour
    {
        [SerializeField] private MazeMissionController mission;
        [SerializeField] private MazeView maze;
        [SerializeField] private RectTransform hand;
        [SerializeField] private RotateButton leftButton, rightButton;
        [SerializeField] private float idleSeconds = 10f;
        [SerializeField] private float ghostDegrees = 40f;
        [SerializeField, Range(0f, 1f)] private float ghostAlpha = 0.5f;

        [SerializeField] private float handTilt = 68f;

        private Vector3 face = Vector3.one;
        private CanvasGroup handGroup;
        private Coroutine loop;
        private bool watching, showing;
        private float lastTouch;
        public bool Showing => showing;

        private void Awake()
        {
            handGroup = hand.GetComponent<CanvasGroup>();
            if (handGroup == null) handGroup = hand.gameObject.AddComponent<CanvasGroup>();
            handGroup.blocksRaycasts = handGroup.interactable = false;
            hand.gameObject.SetActive(false);
        }

        public void Begin(bool showNow)
        {
            watching = true;
            lastTouch = Time.time;
            if (showNow) Show(false);
        }
        public void StopAll() { watching = false; Hide(); }
        public void NotifyTouch() { lastTouch = Time.time; if (showing) Hide(); }

        private void Update()
        {
            if (!watching || showing) return;
            if (!mission.CanPlay) { lastTouch = Time.time; return; }
            if (Time.time - lastTouch >= idleSeconds) Show(true);
        }

        private void Show(bool voice)
        {
            showing = true;
            hand.gameObject.SetActive(true);
            handGroup.alpha = 0f;
            loop = StartCoroutine(Loop());
            if (voice) GameManager.Instance.SoundManager.PlayIdle();   // the level's own line has just said it at the start
        }

        private void Hide()
        {
            showing = false;
            if (loop != null) { StopCoroutine(loop); loop = null; }
            hand.DOKill();
            if (handGroup != null) handGroup.DOKill();
            hand.localScale = Vector3.one;
            hand.gameObject.SetActive(false);
            leftButton.DemoPressed = rightButton.DemoPressed = false;
            maze.HideGhost();
        }

        private IEnumerator Loop()
        {
            while (true)
            {
                int first = mission.Sim.HelpfulTurn(mission.State);
                yield return Side(first);
                yield return Side(-first);
                handGroup.DOFade(0f, .3f);
                yield return new WaitForSeconds(1.2f);
            }
        }

        private IEnumerator Side(int dir)
        {
            RotateButton b = dir > 0 ? rightButton : leftButton;
            var rt = (RectTransform)b.transform;
            // The hand comes in from the middle of the screen, so all of it shows beside the button in the corner.
            hand.position = rt.TransformPoint(rt.rect.center);
            hand.localRotation = Quaternion.Euler(0, 0, -dir * handTilt);
            face = new Vector3(-dir, 1f, 1f);
            hand.localScale = face * 1.15f;
            handGroup.DOFade(1f, .25f);
            yield return new WaitForSeconds(.35f);
            hand.DOScale(face * .9f, .15f);
            b.DemoPressed = true;
            // out to the side ...
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f)
            {
                maze.SetGhost(mission.State, dir * ghostDegrees * Mathf.SmoothStep(0f, 1f, t), ghostAlpha * Mathf.Clamp01(t * 5f));
                yield return null;
            }
            yield return new WaitForSeconds(.35f);
            b.DemoPressed = false;
            hand.DOScale(face * 1.15f, .15f);
            // ... and fades there
            for (float t = 0f; t < 1f; t += Time.deltaTime / .4f)
            {
                maze.SetGhost(mission.State, dir * ghostDegrees, ghostAlpha * (1f - t));
                yield return null;
            }
            maze.HideGhost();
        }
    }
}
