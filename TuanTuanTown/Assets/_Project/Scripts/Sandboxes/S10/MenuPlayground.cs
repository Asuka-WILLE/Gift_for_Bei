using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using UnityEngine;
using Face = TuanTuanTown.TuanziVisual.TuanziExpressionController.TuanziExpression;

namespace TuanTuanTown.Sandbox.S10
{
    /// <summary>Menu-only choreography in plaza coordinates. Ball, poses and camera share one clock.</summary>
    internal sealed class MenuPlayground
    {
        private const float Pass = 1f;
        private const float Jump = .34f;
        private const float BallRadius = .24f;
        private static readonly int[] Rally = { 0, 2, 1, 0, 2, 0, 1, 2 };
        private readonly Vector3 _plaza;
        private readonly Transform[] _actors;
        private readonly TuanziExpressionController[] _faces;
        private readonly TuanziWorkMotionDriver[] _poses;
        private readonly Transform _ball;
        private readonly Texture2D _stripes;
        private readonly Material _rubber;
        private readonly Transform[] _shadows;
        private readonly Material _shade;
        private readonly Texture2D _falloff;

        public MenuPlayground(Transform parent, Vector3 pivot, Transform[] actors)
        {
            _plaza = new Vector3(pivot.x, .117f, pivot.z - 5.7f);
            _actors = actors ?? System.Array.Empty<Transform>();
            _faces = new TuanziExpressionController[_actors.Length];
            _poses = new TuanziWorkMotionDriver[_actors.Length];
            for (int i = 0; i < _actors.Length; ++i)
            {
                var actor = _actors[i];
                if (!actor || !actor.TryGetComponent(out TuanziVisualFacade facade)) continue;
                facade.AutoBindComponents();
                _faces[i] = facade.ExpressionController;
                _faces[i].SetCandyTintPreset(TuanziExpressionController.CandyTintPreset.MilkyWhite);
                if (actor.TryGetComponent(out TuanziWardrobe wardrobe))
                    wardrobe.EquipPlant(TuanziPlantId.Default);
                bool runs = i == 3 || i == 4;
                actor.localScale = Vector3.one * (i < 3 ? 1.23f : 1.08f);
                if (runs)
                {
                    facade.PlayAnimation(TuanziVisualFacade.TuanziAnimState.Run, .3f * (i-3), 0f);
                    if (facade.Animator) facade.Animator.speed = 1.42f;
                }
                else
                {
                    _poses[i] = facade.EnsureWorkMotionDriver(true);
                    _poses[i].SetWorkMotion(true, Style(i), .74f + .055f * i);
                }
            }

            // One shared soft contact shadow grounds the jumping feet on the unlit plaza tiles.
            _falloff = new Texture2D(64, 64, TextureFormat.RGBA32, true);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float r2 = new Vector2(x - 31.5f, y - 31.5f).sqrMagnitude / 992.25f;
                float a = Mathf.Clamp01(1 - r2);
                _falloff.SetPixel(x, y, new Color(.34f, .20f, .25f, .34f * a * a));
            }
            _falloff.Apply(true, true);
            _shade = new Material(Shader.Find("Sprites/Default")) { mainTexture = _falloff };
            _shadows = new Transform[_actors.Length];
            for (int i = 0; i < _actors.Length; i++)
            {
                if (!_actors[i]) continue;
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "Plaza shadow";
                quad.GetComponent<Collider>().enabled = false;
                quad.GetComponent<MeshRenderer>().sharedMaterial = _shade;
                quad.transform.SetParent(parent, false);
                quad.transform.rotation = Quaternion.Euler(90, 0, 0);
                _shadows[i] = quad.transform;
            }

            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Strawberry Beach Ball";
            ball.transform.SetParent(parent, false);
            ball.GetComponent<Collider>().enabled = false;
            _ball = ball.transform;
            _ball.localScale = Vector3.one * (BallRadius * 2);
            _stripes = new Texture2D(96, 32, TextureFormat.RGBA32, true);
            var pixels = new Color32[96 * 32];
            for (int i = 0; i < pixels.Length; ++i)
            {
                int row = i / 96;
                pixels[i] = row < 3 || row > 28 ? new Color32(255, 196, 66, 255) :
                    (i / 16) % 2 == 0 ? new Color32(255, 91, 101, 255) : new Color32(255, 250, 224, 255);
            }
            _stripes.SetPixels32(pixels);
            _stripes.Apply(true, true);
            _rubber = new Material(Shader.Find("TuanTuanTown/SoftToonLit")) { mainTexture = _stripes };
            ball.GetComponent<MeshRenderer>().sharedMaterial = _rubber;
        }

        private static TuanziWorkMotionStyle Style(int i) =>
            i == 5 ? TuanziWorkMotionStyle.ClerkWave : TuanziWorkMotionStyle.CheerPlay;

        public void Release()
        {
            Free(_falloff);
            Free(_shade);
            Free(_stripes);
            Free(_rubber);
        }

        private static void Free(Object resource)
        {
            if (Application.isPlaying) Object.Destroy(resource);
            else Object.DestroyImmediate(resource);
        }

        private static Vector3 Player(int i) => new Vector3((i - 1) * 1.33f, 0f, i == 1 ? .81f : 0f);

        private static Vector3 Contact(int i)
        {
            // Meet the ball on the side of the forehead, clear of the leaves.
            return Player(i) + new Vector3((1 - i) * .47f, 1.32f + Jump, i == 1 ? -.46f : -.15f);
        }

        private static Vector3 Runner(float phase) =>
            new Vector3(2.18f * Mathf.Sin(phase), 0, 3.23f - .94f * Mathf.Cos(phase));

        public void Play(float time, float greeting)
        {
            float chase = Chase(time);
            float beat = Mathf.Repeat(time / Pass, Rally.Length);
            int k = Mathf.FloorToInt(beat);
            int from = Rally[k], to = Rally[(k + 1) % Rally.Length];
            float u = beat - k;
            Vector3 ball = Vector3.Lerp(Contact(from), Contact(to), u);
            ball.y += 4f * .91f * u * (1f-u);
            _ball.SetPositionAndRotation(_plaza + ball, Quaternion.Euler(24f, time * 135f, time * 90f));

            for (int i = 0; i < _actors.Length; ++i)
            {
                Transform actor = _actors[i];
                if (!actor) continue;
                float age = i == from ? u : i == to ? u - 1 : 1;
                float jump = Mathf.Max(0, 1f - age * age / (.275f * .275f));
                float squash = Mathf.Clamp01(1 - Mathf.Abs(Mathf.Abs(age) - .305f) / .10f);
                float cheer = Mathf.Max(0, Mathf.Sin((greeting - i * .07f) * Mathf.PI * 1.45f));
                Vector3 position;
                float yaw;
                if (i < 3)
                {
                    position = Player(i);
                    position.y += Jump * Mathf.Max(jump, cheer);
                    yaw = 180 + 14 * (i - 1) - 7 * (ball.x - position.x);
                }
                else if (i == 3 || i == 4)
                {
                    float phase = (time - 1f) * (Mathf.PI / 4) - (i - 3) * 1.2f;
                    position = Runner(phase);
                    yaw = Mathf.Atan2(2.18f * Mathf.Cos(phase), .94f * Mathf.Sin(phase)) * Mathf.Rad2Deg;
                    yaw = Mathf.LerpAngle(yaw, 119f, .28f * chase);
                }
                else
                {
                    position = new Vector3(0, .14f * Mathf.Max(0, Mathf.Sin(time * 3.5f)), 3.23f);
                    yaw = 180 + 15 * Mathf.Sin(time * 2.2f) - 57f * chase;
                }
                _shadows[i].position = _plaza + new Vector3(position.x, .009f, position.z);
                _shadows[i].localScale = new Vector3(.89f, .66f, 1f) * (1 - .85f * position.y);
                float tilt = i >= 3 ? -13f * chase : -jump * 6f;
                actor.SetPositionAndRotation(_plaza + position, Quaternion.Euler(tilt, yaw, 0));
                if (_faces[i])
                {
                    var expression = i == 1 || i >= 3 || jump > 0 || greeting > 0 || i == from
                        ? Face.Happy : Face.Default;
                    if (_faces[i].CurrentExpression != expression) _faces[i].SetExpression(expression);
                    if (i < 3) _faces[i].SetDeform(55f * squash, 20f * jump);
                }
                if (!Application.isPlaying && _poses[i])
                    _poses[i].SampleWorkPoseImmediate(Style(i), time * (.74f + .055f * i) + i);
            }
        }

        // A 32-second refrain. Track the chase, then come back to the players before lifting out.
        public float Frame(UnityEngine.Camera camera, float time, float canvasHeight)
        {
            float t = Mathf.Repeat(time, 32f);
            float push = Ease(4.5f, 10.5f, t) - Ease(24.5f, 31.5f, t);
            float chase = Chase(t);
            float swing = Mathf.Sin((t - 8) * Mathf.PI / 8);
            var wide = _plaza + new Vector3(-.55f, 5.2f, 5.4f);
            var near = _plaza + new Vector3(.12f + .08f*swing, 1.22f, .18f);
            var follow = _plaza + new Vector3(Runner((t - 1f) * Mathf.PI / 4 - .6f).x * .64f, .62f, 3.16f);
            var focus = Vector3.Lerp(wide, Vector3.Lerp(near, follow, chase), 1f - (1f - push) * (1f - push));
            float distance = Mathf.Exp(Mathf.Lerp(Mathf.Log(35f), Mathf.Log(6.48f + .16f*swing - 1.25f*chase), push));
            float pitch = Mathf.Lerp(24, 11f + 16f*chase, push) + 15f*4f*push*(1f-push);
            float yaw = Mathf.Lerp(6f, 14f*swing - 62f*chase, push);
            var boom = Quaternion.Euler(pitch, yaw, 0);
            // Aim at the middle of the visible stage, accounting for the 500-unit menu cloth.
            float shift = Mathf.Atan(500f / canvasHeight * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f));
            camera.transform.SetPositionAndRotation(focus - boom * Vector3.forward * distance,
                boom * Quaternion.Euler(0, -shift * Mathf.Rad2Deg, 0));
            return push;
        }

        private static float Chase(float t) => Ease(12.1f, 16.3f, t) - Ease(19f, 22.5f, t);

        private static float Ease(float start, float end, float t) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, t));
    }
}
