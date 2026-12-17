using System;
using CushionChallenge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    // Region-only Spine 4.3 tracks exported by tools/drink_spine/unity.cjs.
    // All slots share one atlas. Draw in slot order with one canvas mesh.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DrinkPreparationGraphic : MaskableGraphic
    {
#pragma warning disable CS0649 // Populated by JsonUtility.
        [Serializable] struct Motion { public float time, x, y, angle; }
        [Serializable] struct Bone { public int parent; public float x, y; public Motion[] keys; }
        [Serializable] struct Region { public float time, x, y, w, h, u, v, du, dv; }
        [Serializable] struct Slot { public string name; public int bone; public Region[] keys; }
        [Serializable] struct Cue { public string name; public float time; }
        [Serializable] class Clip
        {
            public float width, height;
            public Bone[] bones;
            public Slot[] slots;
            public Cue[] events;
        }
#pragma warning restore CS0649

        Texture2D _atlas;
        Clip _clip;
        Matrix4x4[] _world;
        Region[] _active;
        int _nextEvent;
        bool _shaking;
        public override Texture mainTexture => _atlas;
        public bool IsBlinking { get; private set; }
        public float Duration => _clip.events[_clip.events.Length - 1].time;

        public static DrinkPreparationGraphic Create(Transform parent, string drink)
        {
            string path = "GameArt/DrinkPreparation/" + drink;
            var json = Resources.Load<TextAsset>(path);
            var atlas = Resources.Load<Texture2D>(path);
            if (json == null || atlas == null)
            {
                Debug.LogWarning("Missing drink preparation art for " + drink);
                return null;
            }
            var clip = JsonUtility.FromJson<Clip>(json.text);
            // The canvas expands on wider and taller displays. Keep off-camera
            // wrists and bottles inside the same 16:9 area as the order fade.
            if (!parent.TryGetComponent<RectMask2D>(out _))
                parent.gameObject.AddComponent<RectMask2D>();
            var go = new GameObject("Prepare" + drink, typeof(RectTransform));
            go.SetActive(false);
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var graphic = go.AddComponent<DrinkPreparationGraphic>();
            graphic.raycastTarget = false;
            graphic._clip = clip;
            graphic._atlas = atlas;
            graphic._world = new Matrix4x4[clip.bones.Length];
            graphic._active = new Region[clip.slots.Length];
            return graphic;
        }

        public void PlayAt(float time)
        {
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
                if (_atlas.name == "Whisky") PortAudio.PlaySfx("snd_ice", .42f);
            }

            // Consume events once, including any crossed on a slow frame.
            while (_nextEvent < _clip.events.Length && _clip.events[_nextEvent].time <= time)
            {
                switch (_clip.events[_nextEvent++].name)
                {
                    case "shake" when !_shaking:
                        _shaking = true; // The recording covers the whole series of shakes.
                        PortAudio.PlaySfx("snd_shaker", .49f, 1.36f);
                        break;
                    case "pour_start":
                        if (_atlas.name == "Beer") PortAudio.PlaySfx("snd_beer_pour", .38f);
                        else PortAudio.PlaySfx("snd_spirit_pour", .38f, _atlas.name switch
                        {
                            "Whisky" => .67f, "Vodka" => .65f, "Gin" => 1.08f, _ => 1f
                        });
                        break;
                    case "stir":
                        PortAudio.PlaySfx("snd_ice", .2f);
                        break;
                }
            }

            for (int i = 0; i < _world.Length; i++)
            {
                var bone = _clip.bones[i];
                var motion = Sample(bone.keys, time);
                var local = Matrix4x4.TRS(new Vector3(bone.x + motion.x, bone.y + motion.y),
                    Quaternion.Euler(0, 0, motion.angle), Vector3.one);
                _world[i] = bone.parent < 0 ? local : _world[bone.parent] * local;
            }
            for (int i = 0; i < _active.Length; i++)
            {
                var slot = _clip.slots[i];
                int k = slot.keys.Length - 1;
                while (k >= 0 && slot.keys[k].time > time) k--;
                _active[i] = k < 0 ? default : slot.keys[k];
                if (slot.name == "blink") IsBlinking = _active[i].w > 0;
            }

            // Tint to black, keeping each layer opaque so hidden surfaces stay hidden.
            float light = Mathf.SmoothStep(0, 1, Mathf.Min(time, Duration - time) / .14f);
            color = new Color(light, light, light, 1);
            SetVerticesDirty();
        }

        static Motion Sample(Motion[] keys, float time)
        {
            if (keys.Length == 0 || time < keys[0].time) return default;
            int i = 0;
            while (i + 1 < keys.Length && time >= keys[i + 1].time) i++;
            var a = keys[i];
            if (i + 1 == keys.Length) return a;
            var b = keys[i + 1];
            float t = (time - a.time) / (b.time - a.time);
            return new Motion
            {
                x = Mathf.Lerp(a.x, b.x, t), y = Mathf.Lerp(a.y, b.y, t),
                angle = Mathf.Lerp(a.angle, b.angle, t)
            };
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_clip == null) return;
            var rect = rectTransform.rect;
            var scale = Matrix4x4.Scale(new Vector3(rect.width / _clip.width, rect.height / _clip.height, 1));
            for (int i = 0; i < _active.Length; i++)
            {
                var a = _active[i];
                if (a.w <= 0) continue;
                var m = scale * _world[_clip.slots[i].bone];
                int start = vh.currentVertCount;
                for (int j = 0; j < 4; j++)
                {
                    int x = j >= 2 ? 1 : 0, y = j == 1 || j == 2 ? 1 : 0;
                    var p = new Vector3(a.x + (x - .5f) * a.w, a.y + (y - .5f) * a.h);
                    vh.AddVert(m.MultiplyPoint3x4(p), color, new Vector2(a.u + x * a.du, a.v + y * a.dv));
                }
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
}
