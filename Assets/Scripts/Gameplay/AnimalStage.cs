using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.balldoormaze
{
    /// <summary>
    /// The animated animals of the Asset Library (sprite rigs with an Animator) inside the UI: each one plays far away from the scene in front
    /// of its own small camera spot, and the UI shows that spot as a picture. One big place for the stuck friend, eight small ones for the
    /// friends who gather at the last doors. The camera only runs while somebody is on stage.
    /// </summary>
    public class AnimalStage : MonoBehaviour
    {
        [System.Serializable]
        public class Animal
        {
            public string name;
            public GameObject prefab;
            [Tooltip("Rest pose of the rig, measured by the scene builder: feet point and size, relative to the prefab's root.")]
            public Vector2 feet, size;
            [Header("Animator states")]
            public string stuck;
            [Tooltip("Calls for help while the intro camera looks at it (empty = keeps the stuck state).")]
            public string call;
            [Tooltip("Just freed.")]
            public string freed;
            [Tooltip("Afterwards, and when the friends gather.")]
            public string happy;
            [Tooltip("Only the robot: the two faces of his screen (renderer \"Face\" in the rig).")]
            public Sprite sadFace, happyFace;
        }

        [SerializeField] private Animal[] animals;
        [SerializeField] private Camera stageCamera;
        [SerializeField] private Material pictureMaterial;

        // Texture 2048 x 1024 = 40 x 20 units: place 0 is the left square, places 1-8 are 5-unit squares on the right.
        /// <summary>The robot beside the board. Shares its spot with the gathering friends: he is never there when they are.</summary>
        public const int HelperPlace = 9;
        private const float H = 20f, FeetAt = .12f, Body = .58f;
        private readonly Animator[] onStage = new Animator[10];
        private readonly Animal[] who = new Animal[10];
        private RenderTexture texture;

        public bool Has(string name) => Find(name) != null;
        private Animal Find(string name)
        {
            foreach (Animal a in animals) if (a.name == name) return a;
            return null;
        }

        private static Rect Place(int i) => i == 0 ? new Rect(0, 0, .5f, 1f) : i == HelperPlace ? new Rect(.5f, 0, .5f, 1f)
            : new Rect(.5f + (i - 1) % 4 * .125f, (i - 1) / 4 * .25f, .125f, .25f);

        /// <summary>Puts an animal on a place (0 = big) and returns its picture, standing on "feet" (y down), about "height" tall.</summary>
        public RawImage Show(int place, string name, Transform parent, Vector2 feet, float height)
        {
            Animal a = Find(name);
            if (texture == null)
            {
                texture = new RenderTexture(2048, 1024, 16, RenderTextureFormat.ARGB32) { name = "AnimalStage" };
                stageCamera.targetTexture = texture;
            }
            stageCamera.orthographicSize = H / 2f;
            stageCamera.gameObject.SetActive(true);
            Remove(place);

            Rect r = Place(place);
            float cell = r.height * H, k = Body * cell / Mathf.Max(a.size.y, a.size.x * .8f);
            var spot = new Vector3((r.center.x - .5f) * H * 2f, (r.yMin + FeetAt * r.height - .5f) * H, 0f);
            var holder = new GameObject("Place " + place + " " + name).transform;
            holder.SetParent(transform, false);
            holder.localPosition = spot;
            holder.localScale = Vector3.one * k;
            GameObject rig = Instantiate(a.prefab, holder);
            rig.transform.localPosition = -(Vector3)a.feet;
            onStage[place] = rig.GetComponentInChildren<Animator>();
            onStage[place].cullingMode = AnimatorCullingMode.AlwaysAnimate;
            who[place] = a;

            RectTransform rt = UiKit.Node("Friend " + name, parent, Vector2.zero);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = texture; img.uvRect = r; img.raycastTarget = false;
            if (pictureMaterial != null) img.material = pictureMaterial;
            rt.sizeDelta = Vector2.one * (height / Body);
            rt.pivot = new Vector2(.5f, FeetAt);
            UiKit.Place(rt, feet);
            return img;
        }

        public void Stuck(int place) { Play(place, who[place]?.stuck); Face(place, false); }
        public void Call(int place) { if (!string.IsNullOrEmpty(who[place]?.call)) Play(place, who[place].call); Face(place, false); }
        public void Freed(int place) { Play(place, who[place]?.freed); Face(place, true); }
        public void Happy(int place) { Play(place, who[place]?.happy); Face(place, true); }
        /// <summary>The waiting pose with a smile (the helper).</summary>
        public void Smile(int place) { Play(place, who[place]?.stuck); Face(place, true); }
        public void Play(int place, string state)
        {
            if (onStage[place] != null && !string.IsNullOrEmpty(state)) onStage[place].CrossFadeInFixedTime(state, .15f);
        }

        private void Face(int place, bool happy)
        {
            Sprite s = happy ? who[place]?.happyFace : who[place]?.sadFace;
            if (s == null || onStage[place] == null) return;
            foreach (SpriteRenderer r in onStage[place].GetComponentsInChildren<SpriteRenderer>()) if (r.name == "Face") r.sprite = s;
        }

        private void Remove(int place)
        {
            if (onStage[place] == null) return;
            GameObject holder = HolderOf(onStage[place].transform).gameObject;
            holder.SetActive(false);
            Destroy(holder);
            onStage[place] = null; who[place] = null;
        }
        private Transform HolderOf(Transform t) { while (t.parent != transform) t = t.parent; return t; }

        public void Clear()
        {
            for (int i = 0; i < onStage.Length; i++) Remove(i);
            if (stageCamera != null) stageCamera.gameObject.SetActive(false);
        }
        private void OnDestroy() { if (texture != null) { texture.Release(); Destroy(texture); } }
    }
}
