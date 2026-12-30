using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// The rescue beside the board: one animated animal, sad inside the blue cage of Bounce To The Rescue. Play() lifts the barred lid away,
    /// then the freed animal jumps and grows where it stands, drawn in front of everything. The robot (the rescuer) beside the board grows with it.
    /// </summary>
    public class RescueView : MonoBehaviour
    {
        [SerializeField] private RectTransform root;     // centre of the rescue column
        [SerializeField] private Image helper;           // the place of the robot beside the board: he helps to rescue the animals
        [SerializeField] private ArtLibrary art;
        [SerializeField] private AnimalStage animals;    // the animated animals and the robot

        [Header("Cage (y down from the centre of the column; same proportions as in Bounce To The Rescue)")]
        [SerializeField] private float trayBottom = 218f;
        [SerializeField] private float trayWidth = 290f;
        [SerializeField] private float animalHeight = 178f;
        [SerializeField] private float liftBy = 300f;

        private const float GrowTo = 1.35f;   // the freed animal and the robot grow by the same amount
        private RectTransform friend, robot, lid;
        private int helperOrder = -1;
        private Image lidImage;
        private Vector2 lidAt;

        /// <summary>Where the intro camera looks: the middle of the cage, in play area units.</summary>
        public Vector2 FriendFocus
        {
            get
            {
                Vector2 p = root.parent.InverseTransformPoint(lid.TransformPoint(lid.rect.center));
                return new Vector2(640f + p.x, 360f - p.y);
            }
        }

        // Steps aside so the face looks out through a gap between two bars.
        private static float Aside(string animal)
        {
            switch (animal)
            {
                case "Monkey": return -24f;
                case "Dog": return -20f;
                case "Tiger": return 28f;
                case "Owl": return 0f;
                case "Deer": return -38f;
                case "Cat": return -18f;
                case "Rabbit": return -40f;
                case "Otter": return -22f;
                case "Bear": return -30f;
                case "Elephant": return -10f;
                default: return 0f;
            }
        }

        public void Build(LevelData level)
        {
            StopAllCoroutines();
            foreach (Transform t in root) { t.DOKill(); Destroy(t.gameObject); }
            animals.Clear();

            helper.enabled = false;      // the picture only shows his place in the editor
            foreach (Transform t in helper.transform) Destroy(t.gameObject);
            RectTransform hr = helper.rectTransform;
            if (helperOrder < 0) helperOrder = hr.GetSiblingIndex(); else hr.SetSiblingIndex(helperOrder);
            robot = animals.Show(AnimalStage.HelperPlace, "robot", hr, new Vector2(0, hr.rect.height * .5f), hr.rect.height).rectTransform;
            animals.Smile(AnimalStage.HelperPlace);

            Sprite bottom = art.Get("cage bottom"), top = art.Get("cage top");
            float trayHeight = trayWidth * bottom.rect.height / bottom.rect.width, lidHeight = trayWidth * .9f * top.rect.height / top.rect.width;
            UiKit.Picture("Tray", root, bottom, new Vector2(0, trayBottom - trayHeight * .5f), trayHeight);
            friend = animals.Show(0, level.friend, root, new Vector2(Aside(level.friend), trayBottom - trayHeight * .6f), animalHeight).rectTransform;   // feet on the tray, behind the bars
            animals.Stuck(0);
            lidImage = UiKit.Picture("Lid", root, top, new Vector2(0, trayBottom - trayHeight * .55f - lidHeight * .5f), lidHeight);
            lid = lidImage.rectTransform;
            lidAt = lid.anchoredPosition;
        }

        /// <summary>The intro camera looks at the friend: it calls for help and the bars rattle, then it waits sadly again.</summary>
        public void CallForHelp(bool on)
        {
            if (!on) { animals.Stuck(0); return; }
            animals.Call(0);
            lid.DOKill(); lid.anchoredPosition = lidAt;
            lid.DOShakeAnchorPos(.7f, new Vector2(5f, 1.5f), 14, 60f).SetDelay(1.3f).SetLink(lid.gameObject);
        }

        /// <summary>The ball fell or the time is up: the robot is sorry for a moment, then smiles again.</summary>
        public void HelperSad() { StartCoroutine(SadThenSmile()); }
        private IEnumerator SadThenSmile()
        {
            animals.Call(AnimalStage.HelperPlace);
            yield return new WaitForSeconds(1.6f);
            animals.Smile(AnimalStage.HelperPlace);
        }

        /// <summary>The whole rescue, about 3.6 s.</summary>
        public IEnumerator Play()
        {
            SoundManager snd = GameManager.Instance.SoundManager;
            lid.DOKill(); lid.anchoredPosition = lidAt;
            // the lock clicks, the bars rattle loose ...
            snd.PlaySFX(SoundManager.SfxType.Latch);
            lid.DOShakeAnchorPos(.35f, new Vector2(6f, 2f), 18, 60f).SetLink(lid.gameObject);
            yield return new WaitForSeconds(.35f);
            // ... and the lid lifts away; the tray stays
            snd.PlaySFX(SoundManager.SfxType.Mechanism);
            lid.DOAnchorPosY(lidAt.y + liftBy, .95f).SetEase(Ease.InOutSine).SetLink(lid.gameObject);
            lid.DOLocalRotate(new Vector3(0, 0, -5f), .95f).SetEase(Ease.InOutSine).SetLink(lid.gameObject);
            lidImage.DOFade(0f, .4f).SetDelay(.55f).SetLink(lid.gameObject);
            yield return new WaitForSeconds(.85f);
            Celebrate(snd);
            yield return new WaitForSeconds(2.4f);
        }

        private void Celebrate(SoundManager snd)
        {
            snd.PlaySFX(SoundManager.SfxType.Cheer);
            StartCoroutine(HopThenHappy());
            friend.SetAsLastSibling();
            friend.DOAnchorPosX(0f, .55f).SetEase(Ease.OutSine).SetLink(friend.gameObject);
            friend.DOScale(GrowTo, .55f).SetEase(Ease.OutBack).SetLink(friend.gameObject);
            // the robot grows with it, in front of the board, a step away from the screen edge
            helper.transform.SetAsLastSibling();
            robot.DOScale(GrowTo, .55f).SetEase(Ease.OutBack).SetLink(robot.gameObject);
            robot.DOAnchorPosX(robot.anchoredPosition.x + 22f, .55f).SetEase(Ease.OutSine).SetLink(robot.gameObject);
            animals.Happy(AnimalStage.HelperPlace);
        }

        private IEnumerator HopThenHappy()
        {
            animals.Freed(0);
            yield return new WaitForSeconds(1.6f);
            animals.Happy(0);
        }
    }
}
