using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// The rescue beside the board: a friend who is stuck, and the machine the green pocket works. Play() runs it, then the freed friend
    /// jumps and grows where it stands, drawn in front of everything. Pieces are placed in the pixels of the GDD pictures they were cut
    /// from (y down, from the scene's centre); "stage" scales them into the play area.
    /// </summary>
    public class RescueView : MonoBehaviour
    {
        [SerializeField] private RectTransform root;     // centre of the rescue column
        [SerializeField] private Image helper;           // the place of the robot beside the board, once he has been rescued
        [SerializeField] private ArtLibrary art;
        [SerializeField] private AnimalStage animals;    // the animated friends (dog, duck, cat, rabbit, otter, bear)

        private RectTransform stage, friend, group;
        private Image friendImg;      // null when the friend is an animated animal
        private bool Animated => friendImg == null;
        private readonly Dictionary<string, RectTransform> part = new Dictionary<string, RectTransform>();
        private LevelData level;

        /// <summary>Where the intro camera looks: the stuck friend, in play area units.</summary>
        public Vector2 FriendFocus
        {
            get
            {
                Vector2 p = root.parent.InverseTransformPoint(friend.TransformPoint(friend.rect.center));
                return new Vector2(640f + p.x, 360f - p.y);
            }
        }

        private RectTransform Add(string key, string sprite, Vector2 pos, float height = 0f, Transform parent = null)
        {
            RectTransform r = UiKit.Picture(key, parent != null ? parent : stage, art.Get(sprite), pos, height).rectTransform;
            part[key] = r;
            return r;
        }
        private void Friend(string sprite, Vector2 pos, float height, Transform parent = null)
        {
            if (animals.Has(sprite))
            {
                friendImg = null;
                friend = animals.Show(0, sprite, parent != null ? parent : stage, new Vector2(pos.x, pos.y + height * .5f), height).rectTransform;
                animals.Stuck(0);
                return;
            }
            friend = Add("Friend", sprite, pos, height, parent);
            friendImg = friend.GetComponent<Image>();
            UiKit.Pivot(friend, new Vector2(.5f, 0f));   // stands on its feet: breathing, hops and growing go up from the ground
        }
        private void Stage(Vector2 centre, float scale)
        {
            stage = UiKit.Node("Stage", root, centre);
            stage.localScale = Vector3.one * scale;
        }

        public void Build(LevelData data)
        {
            level = data;
            StopAllCoroutines();
            foreach (Transform t in root) { foreach (Transform c in t.GetComponentsInChildren<Transform>(true)) c.DOKill(); Destroy(t.gameObject); }
            part.Clear(); group = null;
            animals.Clear();

            bool robotHere = level.friend == "robot";
            helper.gameObject.SetActive(!robotHere);
            helper.enabled = false;      // the picture only shows his place in the editor
            foreach (Transform t in helper.transform) Destroy(t.gameObject);
            if (!robotHere)
            {
                RectTransform hr = helper.rectTransform;
                animals.Show(AnimalStage.HelperPlace, "robot", hr, new Vector2(0, hr.rect.height * .5f), hr.rect.height);
                animals.Smile(AnimalStage.HelperPlace);
            }

            switch (level.rescue)
            {
                case RescueKind.Door:    // 450 x 447
                    Stage(new Vector2(0, 62), .72f);
                    Add("Frame", "door_frame", Vector2.zero);
                    Friend(level.friend, new Vector2(92, 92), 262);
                    Add("Leaf", "door_leaf", new Vector2(-91.5f, 22));
                    UiKit.Pivot(part["Leaf"], new Vector2(0, .5f));
                    Add("Latch", "latch", new Vector2(-56, 87));
                    break;
                case RescueKind.Pen:     // 420 x 300
                    Stage(new Vector2(0, 95), .82f);
                    Add("Back", "pen_back", Vector2.zero);
                    float tall = level.friend == "Rabbit" ? 310f : 235f;     // long ears: taller, so the face shows over the gate
                    Friend(level.friend, new Vector2(0, 85f - tall * .5f), tall);
                    Add("Front", "pen_front", Vector2.zero);
                    Add("Gate", "pen_gate", new Vector2(1, 64));
                    UiKit.Pivot(part["Gate"], new Vector2(0, .5f));
                    break;
                case RescueKind.Lift:    // 360 x 376
                    Stage(new Vector2(0, -28), .86f);
                    Add("Card", "card_lift", Vector2.zero);
                    Add("Base", "lift_base", new Vector2(4, 98));
                    Add("Scissor", "lift_scissor", new Vector2(3, 38));
                    UiKit.Pivot(part["Scissor"], new Vector2(.5f, 0));
                    Add("Cushion", "cushion", new Vector2(2, 141));
                    group = UiKit.Node("LiftTop", stage, Vector2.zero);
                    Friend(level.friend, new Vector2(2, -98), 146, group);
                    Add("Platform", "lift_platform", new Vector2(2, -17), 0, group);
                    friend.SetAsLastSibling();
                    break;
                case RescueKind.Boat:    // 434 x 310
                    Stage(new Vector2(0, -30), .75f);
                    Add("Card", "card_boat", Vector2.zero);
                    group = UiKit.Node("Boat", stage, new Vector2(-68, -10));
                    Friend(level.friend, new Vector2(2, -52), 130, group);
                    Add("Hull", "boat", Vector2.zero, 0, group);
                    break;
                case RescueKind.Exit:    // 421 x 371
                    Stage(new Vector2(0, -22), .78f);
                    Add("Card", "card_exit", Vector2.zero);
                    Add("Left", "exit_left", new Vector2(-109, 39));
                    Add("Right", "exit_right", new Vector2(-6, 39));
                    UiKit.Pivot(part["Left"], new Vector2(0, .5f)); UiKit.Pivot(part["Right"], new Vector2(1, .5f));
                    Add("Lock", "padlock", new Vector2(-57, 36));
                    Friend(level.friend, new Vector2(128, 62), 205);
                    Add("Toolbox", "toolbox", new Vector2(44, 142), 58);   // on the floor beside him, his hands are free to dance
                    break;
                case RescueKind.Cage:
                    Stage(new Vector2(0, 80), 1f);
                    Add("Tray", "cage bottom", new Vector2(0, 100), 66);
                    Friend(level.friend, new Vector2(0, 20), 165);
                    Add("Lid", "cage top", new Vector2(0, -36), 262);
                    break;
            }
            // breathing (the animals breathe in their own animation)
            if (!Animated) friend.DOScale(new Vector3(1.02f, .97f, 1f), .9f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(friend.gameObject);
        }

        /// <summary>The intro camera looks at the friend: it barks / meows for help, then waits sadly again.</summary>
        public void CallForHelp(bool on)
        {
            if (!Animated) return;
            if (on) animals.Call(0); else animals.Stuck(0);
        }

        /// <summary>The ball fell: the robot beside the board is sorry for a moment, then smiles again.</summary>
        public void HelperSad() { if (helper.gameObject.activeSelf) StartCoroutine(SadThenSmile()); }
        private IEnumerator SadThenSmile()
        {
            animals.Call(AnimalStage.HelperPlace);
            yield return new WaitForSeconds(1.6f);
            animals.Smile(AnimalStage.HelperPlace);
        }

        /// <summary>The whole rescue, about 3.5 s.</summary>
        public IEnumerator Play()
        {
            SoundManager snd = GameManager.Instance.SoundManager;
            friend.DOKill();
            friend.localScale = Vector3.one;
            switch (level.rescue)
            {
                case RescueKind.Door:
                    snd.PlaySFX(SoundManager.SfxType.Latch);
                    part["Latch"].DOAnchorPosX(part["Latch"].anchoredPosition.x - 60f, .45f).SetEase(Ease.InOutBack);
                    yield return new WaitForSeconds(.5f);
                    part["Latch"].GetComponent<Image>().DOFade(0f, .3f);
                    snd.PlaySFX(SoundManager.SfxType.Mechanism);
                    part["Leaf"].DOScaleX(.14f, .7f).SetEase(Ease.InOutSine);
                    yield return new WaitForSeconds(.6f);
                    break;
                case RescueKind.Pen:
                    snd.PlaySFX(SoundManager.SfxType.Latch);
                    part["Gate"].DOScaleX(.12f, .7f).SetEase(Ease.InOutSine);
                    yield return new WaitForSeconds(.75f);
                    break;
                case RescueKind.Lift:
                    snd.PlaySFX(SoundManager.SfxType.Mechanism);
                    part["Scissor"].DOScaleY(.2f, 1.1f).SetEase(Ease.InOutSine);
                    group.DOAnchorPosY(-64f, 1.1f).SetEase(Ease.InOutSine);
                    yield return new WaitForSeconds(1.15f);
                    break;
                case RescueKind.Boat:
                    snd.PlaySFX(SoundManager.SfxType.Mechanism);
                    group.DOAnchorPos(new Vector2(95f, -72f), 1.1f).SetEase(Ease.InSine);
                    group.DOLocalRotate(new Vector3(0, 0, -8f), .5f);
                    yield return new WaitForSeconds(1.1f);
                    group.DOLocalRotate(Vector3.zero, .4f).SetEase(Ease.OutBack);
                    group.DOAnchorPosY(-60f, .5f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(group.gameObject);
                    yield return new WaitForSeconds(.4f);
                    break;
                case RescueKind.Exit:
                    snd.PlaySFX(SoundManager.SfxType.Latch);
                    part["Lock"].DOAnchorPosY(part["Lock"].anchoredPosition.y - 90f, .45f).SetEase(Ease.InBack);
                    part["Lock"].GetComponent<Image>().DOFade(0f, .2f).SetDelay(.35f);
                    yield return new WaitForSeconds(.5f);
                    snd.PlaySFX(SoundManager.SfxType.Mechanism);
                    part["Left"].DOScaleX(.12f, .8f).SetEase(Ease.InOutSine);
                    part["Right"].DOScaleX(.12f, .8f).SetEase(Ease.InOutSine);
                    yield return new WaitForSeconds(.8f);
                    break;
                case RescueKind.Cage:
                    snd.PlaySFX(SoundManager.SfxType.Latch);
                    part["Lid"].DOAnchorPosY(part["Lid"].anchoredPosition.y + 230f, .9f).SetEase(Ease.InBack);
                    part["Lid"].GetComponent<Image>().DOFade(0f, .3f).SetDelay(.6f);
                    yield return new WaitForSeconds(.85f);
                    break;
            }
            Celebrate(snd);
            yield return new WaitForSeconds(2.4f);
        }

        private void Celebrate(SoundManager snd)
        {
            snd.PlaySFX(SoundManager.SfxType.Cheer);
            RectTransform star = level.rescue == RescueKind.Boat ? group : friend;   // the boat floats away with its sailor
            if (Animated) StartCoroutine(HopThenHappy());
            star.DOKill();
            star.SetParent(root, true);
            star.SetAsLastSibling();
            float s = star.localScale.x, grow = level.rescue == RescueKind.Exit || level.rescue == RescueKind.Boat ? 1.35f : 1.45f;
            star.DOScale(s * grow, .5f).SetEase(Ease.OutBack).SetLink(star.gameObject);
            // into the middle of the column, so the bigger friend stays on the screen
            star.DOAnchorPosX(0f, .5f).SetEase(Ease.OutSine).SetLink(star.gameObject);
            float y = star.anchoredPosition.y - (level.rescue == RescueKind.Lift ? 40f : 0f);
            if (level.rescue == RescueKind.Door || level.rescue == RescueKind.Exit) y -= 10f;
            // the freed animals jump in their own animation; the teddy and the boat are moved from here
            if (star == friend && Animated) star.DOAnchorPosY(y, .5f).SetEase(Ease.OutSine).SetLink(star.gameObject);
            else DOTween.Sequence().SetLink(star.gameObject)
                .Append(star.DOAnchorPosY(y + 45f, .28f).SetEase(Ease.OutQuad)).Append(star.DOAnchorPosY(y, .26f).SetEase(Ease.InQuad))
                .Append(star.DOAnchorPosY(y + 30f, .24f).SetEase(Ease.OutQuad)).Append(star.DOAnchorPosY(y, .22f).SetEase(Ease.InQuad))
                .Append(star.DOAnchorPosY(y + 18f, .22f).SetEase(Ease.OutQuad)).Append(star.DOAnchorPosY(y, .2f).SetEase(Ease.InQuad));

            if (helper.gameObject.activeSelf) animals.Happy(AnimalStage.HelperPlace);
            if (level.rescue == RescueKind.Exit) StartCoroutine(Gather());
        }

        private IEnumerator HopThenHappy()
        {
            animals.Freed(0);
            yield return new WaitForSeconds(1.6f);
            animals.Happy(0);
        }

        // The rescued friends come to the open door.
        private static readonly string[] EarlyFriends = { "Dog", "teddy", "Duck" };
        private static readonly string[] AllFriends = { "Dog", "teddy", "Duck", "Cat", "Rabbit", "Otter", "Bear" };
        private IEnumerator Gather()
        {
            string[] who = GameManager.Instance.LevelManager.IsLastLevel ? AllFriends : EarlyFriends;
            for (int i = 0; i < who.Length; i++)
            {
                bool two = who.Length > 4;
                int row = two && i >= 4 ? 1 : 0, col = row == 1 ? i - 4 : i, n = row == 1 ? who.Length - 4 : Mathf.Min(4, who.Length);
                Vector2 p = new Vector2((col - (n - 1) * .5f) * (two ? 82f : 100f), (two ? 118f : 160f) + row * 72f);
                float h = two ? 74f : 90f;
                RectTransform r;
                if (animals.Has(who[i])) { r = animals.Show(i + 1, who[i], root, p + new Vector2(0, h * .5f), h).rectTransform; animals.Happy(i + 1); }
                else { r = UiKit.Picture("Friend " + who[i], root, art.Get(who[i]), p, h).rectTransform; UiKit.Pivot(r, new Vector2(.5f, 0f)); }
                r.localScale = Vector3.zero;
                r.DOScale(1f, .35f).SetEase(Ease.OutBack).SetLink(r.gameObject);
                if (!animals.Has(who[i])) r.DOAnchorPosY(r.anchoredPosition.y + 14f, .3f).SetDelay(.35f).SetLoops(6, LoopType.Yoyo).SetEase(Ease.OutQuad).SetLink(r.gameObject);
                yield return new WaitForSeconds(.12f);
            }
        }
    }
}
