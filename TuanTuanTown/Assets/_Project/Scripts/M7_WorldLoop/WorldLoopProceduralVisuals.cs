using UnityEngine;
using UnityEngine.Rendering;

namespace TuanTuanTown.WorldLoop
{
    /// <summary>
    /// Procedural URP-safe visual helpers for M7_WorldLoop (lotus leaf rain umbrella, double rainbow arch,
    /// rain &amp; wind particle emitters, lost-caravan stall prop, and mysterious visitor sparkle halo).
    /// All generated meshes and materials are cached once with HideFlags.DontSave so GPU instancing and
    /// asset cleanliness stay intact (zero scene/prefab asset pollution).
    /// </summary>
    public static class WorldLoopProceduralVisuals
    {
        private static Mesh _lotusCapMesh;
        private static Mesh _lotusStemMesh;
        private static Mesh _rainbowArchMesh;
        private static Material _lotusLeafMat;
        private static Material _lotusStemMat;
        private static Material _rainParticleMat;
        private static Material _windParticleMat;
        private static Material _haloMat;
        private static Material _caravanWoodMat;
        private static Material _caravanAwningMat;
        private static Material _caravanCarrotMat;
        private static Material[] _rainbowBandMats;

        private static readonly Color[] RainbowColors =
        {
            new Color(1.00f, 0.36f, 0.40f, 0.56f), // Coral Red
            new Color(1.00f, 0.64f, 0.28f, 0.54f), // Peach Orange
            new Color(1.00f, 0.90f, 0.36f, 0.52f), // Lemon Yellow
            new Color(0.45f, 0.88f, 0.52f, 0.52f), // Mint Green
            new Color(0.40f, 0.80f, 0.98f, 0.52f), // Sky Blue
            new Color(0.56f, 0.58f, 0.98f, 0.50f), // Periwinkle
            new Color(0.84f, 0.56f, 0.96f, 0.48f)  // Lavender
        };

        private static Shader ResolveToonShader()
        {
            Shader s = Shader.Find("TuanTuanTown/SoftToonLit");
            if (s != null) return s;
            s = Shader.Find("Universal Render Pipeline/Lit");
            if (s != null) return s;
            return Shader.Find("Sprites/Default");
        }

        private static Shader ResolveUnlitShader()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s != null) return s;
            s = Shader.Find("Sprites/Default");
            if (s != null) return s;
            return Shader.Find("Unlit/Color");
        }

        private static Material CreateCachedToonMat(string name, Color color)
        {
            var mat = new Material(ResolveToonShader())
            {
                name = name,
                hideFlags = HideFlags.DontSave,
                enableInstancing = true
            };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            return mat;
        }

        private static Material CreateCachedTransparentUnlitMat(string name, Color color)
        {
            var mat = new Material(ResolveUnlitShader())
            {
                name = name,
                hideFlags = HideFlags.DontSave,
                enableInstancing = true
            };
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);     // Alpha
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            return mat;
        }

        // -------------------------------------------------------------------
        // 1. SunShower Lotus Leaf Umbrella (荷叶雨伞)
        // -------------------------------------------------------------------

        public static GameObject CreateLotusUmbrella(Transform parent)
        {
            EnsureLotusAssets();

            var root = new GameObject("_S8_LotusUmbrella");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            var stemGo = new GameObject("Stem");
            stemGo.transform.SetParent(root.transform, false);
            var stemMf = stemGo.AddComponent<MeshFilter>();
            stemMf.sharedMesh = _lotusStemMesh;
            var stemMr = stemGo.AddComponent<MeshRenderer>();
            stemMr.sharedMaterial = _lotusStemMat;
            stemMr.shadowCastingMode = ShadowCastingMode.Off;
            stemMr.receiveShadows = false;

            var capGo = new GameObject("LeafCanopy");
            capGo.transform.SetParent(root.transform, false);
            capGo.transform.localPosition = new Vector3(0f, 0.34f, 0f);
            var capMf = capGo.AddComponent<MeshFilter>();
            capMf.sharedMesh = _lotusCapMesh;
            var capMr = capGo.AddComponent<MeshRenderer>();
            capMr.sharedMaterial = _lotusLeafMat;
            capMr.shadowCastingMode = ShadowCastingMode.On;
            capMr.receiveShadows = true;

            return root;
        }

        private static void EnsureLotusAssets()
        {
            if (_lotusLeafMat == null) _lotusLeafMat = CreateCachedToonMat("S8_LotusLeafMat", new Color(0.30f, 0.74f, 0.36f, 1f));
            if (_lotusStemMat == null) _lotusStemMat = CreateCachedToonMat("S8_LotusStemMat", new Color(0.22f, 0.56f, 0.28f, 1f));
            if (_lotusCapMesh == null) _lotusCapMesh = BuildLotusCanopyMesh();
            if (_lotusStemMesh == null) _lotusStemMesh = BuildLotusStemMesh();
        }

        private static Mesh BuildLotusCanopyMesh()
        {
            // Cute scalloped dome umbrella with gentle radial veins and a playful V-notch like a real lotus leaf.
            const int segs = 20;
            const int rings = 3;
            float outerRadius = 0.56f;
            // Duplicate vertices for top and bottom faces so RecalculateNormals produces clean outward normals on both sides.
            int singleVertCount = 1 + rings * segs;
            var verts = new Vector3[singleVertCount * 2];
            var uvs = new Vector2[verts.Length];
            verts[0] = new Vector3(0f, 0.09f, 0f);
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int r = 1; r <= rings; r++)
            {
                float rf = r / (float)rings;
                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float scallop = 1f + Mathf.Sin(a * 8f) * 0.06f * rf;
                    float notchAngle = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 90f));
                    float notch = notchAngle < 14f ? Mathf.Lerp(0.76f, 1f, notchAngle / 14f) : 1f;
                    float rad = outerRadius * rf * scallop * notch;
                    float domeY = Mathf.Lerp(0.09f, -0.07f, rf * rf) + Mathf.Sin(a * 8f) * 0.015f * rf;
                    int idx = 1 + (r - 1) * segs + s;
                    verts[idx] = new Vector3(Mathf.Cos(a) * rad, domeY, Mathf.Sin(a) * rad);
                    uvs[idx] = new Vector2(0.5f + Mathf.Cos(a) * 0.45f * rf, 0.5f + Mathf.Sin(a) * 0.45f * rf);
                }
            }

            for (int i = 0; i < singleVertCount; i++)
            {
                verts[singleVertCount + i] = verts[i] + Vector3.down * 0.004f;
                uvs[singleVertCount + i] = uvs[i];
            }

            int triCountSingle = segs + (rings - 1) * segs * 2;
            var tris = new int[triCountSingle * 6];
            int t = 0;
            int bo = singleVertCount;

            for (int s = 0; s < segs; s++)
            {
                int next = (s + 1) % segs;
                int a = 0;
                int b = 1 + next;
                int c = 1 + s;
                tris[t++] = a; tris[t++] = b; tris[t++] = c;
                tris[t++] = bo + a; tris[t++] = bo + c; tris[t++] = bo + b;
            }

            for (int r = 1; r < rings; r++)
            {
                int row0 = 1 + (r - 1) * segs;
                int row1 = 1 + r * segs;
                for (int s = 0; s < segs; s++)
                {
                    int next = (s + 1) % segs;
                    int a = row0 + s;
                    int b = row0 + next;
                    int c = row1 + s;
                    int d = row1 + next;
                    tris[t++] = a; tris[t++] = b; tris[t++] = d;
                    tris[t++] = a; tris[t++] = d; tris[t++] = c;
                    tris[t++] = bo + a; tris[t++] = bo + d; tris[t++] = bo + b;
                    tris[t++] = bo + a; tris[t++] = bo + c; tris[t++] = bo + d;
                }
            }

            var mesh = new Mesh { name = "S8_LotusCanopyMesh", hideFlags = HideFlags.DontSave };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildLotusStemMesh()
        {
            const int sides = 6;
            const int steps = 5;
            float height = 0.37f;
            float radius = 0.026f;
            var verts = new Vector3[(steps + 1) * sides];
            var tris = new int[steps * sides * 6];

            for (int y = 0; y <= steps; y++)
            {
                float f = y / (float)steps;
                float curveX = Mathf.Sin(f * Mathf.PI) * 0.035f;
                for (int s = 0; s < sides; s++)
                {
                    float a = (s / (float)sides) * Mathf.PI * 2f;
                    verts[y * sides + s] = new Vector3(curveX + Mathf.Cos(a) * radius, f * height, Mathf.Sin(a) * radius);
                }
            }

            int t = 0;
            for (int y = 0; y < steps; y++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int next = (s + 1) % sides;
                    int a = y * sides + s;
                    int b = y * sides + next;
                    int c = (y + 1) * sides + s;
                    int d = (y + 1) * sides + next;
                    tris[t++] = a; tris[t++] = c; tris[t++] = d;
                    tris[t++] = a; tris[t++] = d; tris[t++] = b;
                }
            }

            var mesh = new Mesh { name = "S8_LotusStemMesh", hideFlags = HideFlags.DontSave };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // -------------------------------------------------------------------
        // 2. Rainbow Harvest Festival Double Rainbow (双彩虹)
        // -------------------------------------------------------------------

        public static GameObject CreateDoubleRainbow(Transform parent)
        {
            EnsureRainbowAssets();

            var root = new GameObject("S8_DoubleRainbow");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(0f, -0.5f, 15.5f);
            root.transform.rotation = Quaternion.Euler(0f, -8f, 0f);

            // Primary bright rainbow (7 bands) framed cleanly across the town horizon
            CreateRainbowArc(root.transform, "PrimaryRainbow", baseRadius: 15.0f, bandWidth: 0.68f, alphaScale: 1.0f, reverseColors: false);
            // Secondary softer outer rainbow (inverted color order, classic double rainbow!)
            CreateRainbowArc(root.transform, "SecondaryRainbow", baseRadius: 21.8f, bandWidth: 0.56f, alphaScale: 0.62f, reverseColors: true);

            return root;
        }

        private static void CreateRainbowArc(Transform parent, string name, float baseRadius, float bandWidth, float alphaScale, bool reverseColors)
        {
            var arcRoot = new GameObject(name);
            arcRoot.transform.SetParent(parent, false);

            for (int i = 0; i < RainbowColors.Length; i++)
            {
                int colorIdx = reverseColors ? (RainbowColors.Length - 1 - i) : i;
                float r = baseRadius + i * (bandWidth * 0.92f);
                var band = new GameObject($"Band_{i}");
                band.transform.SetParent(arcRoot.transform, false);
                band.transform.localScale = new Vector3(r, r * 0.72f, bandWidth);
                var mf = band.AddComponent<MeshFilter>();
                mf.sharedMesh = _rainbowArchMesh;
                var mr = band.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _rainbowBandMats[colorIdx];
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                if (alphaScale < 0.99f)
                {
                    var mpb = new MaterialPropertyBlock();
                    Color c = RainbowColors[colorIdx];
                    c.a *= alphaScale;
                    mpb.SetColor("_BaseColor", c);
                    mpb.SetColor("_Color", c);
                    mr.SetPropertyBlock(mpb);
                }
            }
        }

        private static void EnsureRainbowAssets()
        {
            if (_rainbowBandMats == null || _rainbowBandMats.Length != RainbowColors.Length)
            {
                _rainbowBandMats = new Material[RainbowColors.Length];
                for (int i = 0; i < RainbowColors.Length; i++)
                {
                    _rainbowBandMats[i] = CreateCachedTransparentUnlitMat($"S8_RainbowBand_{i}", RainbowColors[i]);
                }
            }

            if (_rainbowArchMesh == null)
            {
                // Unit semicircle ribbon in XY plane (inner radius 0.965, outer radius 1.0)
                const int segs = 36;
                var verts = new Vector3[(segs + 1) * 2];
                var uvs = new Vector2[verts.Length];
                var tris = new int[segs * 12];
                const float inner = 0.955f;
                const float outer = 1.000f;

                for (int i = 0; i <= segs; i++)
                {
                    float f = i / (float)segs;
                    float angle = Mathf.Lerp(0.06f * Mathf.PI, 0.94f * Mathf.PI, f);
                    float cs = Mathf.Cos(angle);
                    float sn = Mathf.Sin(angle);
                    verts[i * 2] = new Vector3(cs * inner, sn * inner, 0f);
                    verts[i * 2 + 1] = new Vector3(cs * outer, sn * outer, 0f);
                    uvs[i * 2] = new Vector2(f, 0f);
                    uvs[i * 2 + 1] = new Vector2(f, 1f);
                }

                int t = 0;
                for (int i = 0; i < segs; i++)
                {
                    int a = i * 2;
                    int b = a + 1;
                    int c = a + 2;
                    int d = a + 3;
                    tris[t++] = a; tris[t++] = b; tris[t++] = d;
                    tris[t++] = a; tris[t++] = d; tris[t++] = c;
                    tris[t++] = a; tris[t++] = d; tris[t++] = b;
                    tris[t++] = a; tris[t++] = c; tris[t++] = d;
                }

                _rainbowArchMesh = new Mesh { name = "S8_RainbowArchMesh", hideFlags = HideFlags.DontSave };
                _rainbowArchMesh.vertices = verts;
                _rainbowArchMesh.uv = uvs;
                _rainbowArchMesh.triangles = tris;
                _rainbowArchMesh.RecalculateNormals();
                _rainbowArchMesh.RecalculateBounds();
            }
        }

        // -------------------------------------------------------------------
        // 3. Weather Particle Systems (SunShower Rain & PlayfulWind Gusts)
        // -------------------------------------------------------------------

        public static ParticleSystem CreateRainSystem(Transform parent)
        {
            if (_rainParticleMat == null)
            {
                _rainParticleMat = CreateCachedTransparentUnlitMat("S8_RainStreakMat", new Color(0.84f, 0.95f, 1.0f, 0.62f));
            }

            var go = new GameObject("S8_SunShowerRain");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 16f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = 1.45f;
            main.startSpeed = 14.5f;
            main.startSize = 0.08f;
            main.maxParticles = 420;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.88f, 0.96f, 1.0f, 0.72f);

            var emission = ps.emission;
            emission.rateOverTime = 240f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(68f, 1f, 56f);
            shape.rotation = new Vector3(95f, 12f, 0f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 6.5f;
            renderer.velocityScale = 0.05f;
            renderer.sharedMaterial = _rainParticleMat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        public static ParticleSystem CreateWindSystem(Transform parent)
        {
            if (_windParticleMat == null)
            {
                _windParticleMat = CreateCachedTransparentUnlitMat("S8_WindSwirlMat", new Color(0.98f, 1f, 0.94f, 0.36f));
            }

            var go = new GameObject("S8_PlayfulWindSwirl");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-20f, 3.2f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = 3.2f;
            main.startSpeed = 12.5f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.105f);
            main.maxParticles = 220;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.95f, 1.00f, 0.92f, 0.75f),
                new Color(1.00f, 0.85f, 0.90f, 0.75f));

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0, 0), new Keyframe(.22f, 1), new Keyframe(.68f, .85f), new Keyframe(1, 0)));

            var emission = ps.emission;
            emission.rateOverTime = 28f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2f, 5.5f, 56f);
            shape.rotation = new Vector3(0f, 90f, 0f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.orbitalY = 0.25f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 3.4f;
            renderer.velocityScale = 0.045f;
            renderer.sharedMaterial = _windParticleMat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        // -------------------------------------------------------------------
        // 4. Event Props (Lost Caravan Stall + Mysterious Visitor Halo)
        // -------------------------------------------------------------------

        public static GameObject CreateCaravanMarker(Transform parent, Vector3 worldPos)
        {
            if (_caravanWoodMat == null) _caravanWoodMat = CreateCachedToonMat("S8_CaravanWood", new Color(0.76f, 0.56f, 0.36f, 1f));
            if (_caravanAwningMat == null) _caravanAwningMat = CreateCachedToonMat("S8_CaravanAwning", new Color(0.96f, 0.44f, 0.38f, 1f));
            if (_caravanCarrotMat == null) _caravanCarrotMat = CreateCachedToonMat("S8_CaravanCarrot", new Color(0.98f, 0.62f, 0.20f, 1f));

            var root = new GameObject("S8_LostCaravanCart");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            MakePart(root.transform, PrimitiveType.Cube, "CartBody", new Vector3(0f, 0.55f, 0f), new Vector3(2.1f, 0.7f, 1.3f), _caravanWoodMat);
            MakePart(root.transform, PrimitiveType.Cube, "Awning", new Vector3(0f, 1.75f, 0f), new Vector3(2.35f, 0.22f, 1.55f), _caravanAwningMat, Quaternion.Euler(0f, 0f, 6f));
            MakePart(root.transform, PrimitiveType.Cylinder, "PostL", new Vector3(-0.95f, 1.15f, 0.55f), new Vector3(0.08f, 0.62f, 0.08f), _caravanWoodMat);
            MakePart(root.transform, PrimitiveType.Cylinder, "PostR", new Vector3(0.95f, 1.15f, 0.55f), new Vector3(0.08f, 0.62f, 0.08f), _caravanWoodMat);
            MakePart(root.transform, PrimitiveType.Cylinder, "PostBL", new Vector3(-0.95f, 1.15f, -0.55f), new Vector3(0.08f, 0.62f, 0.08f), _caravanWoodMat);
            MakePart(root.transform, PrimitiveType.Cylinder, "PostBR", new Vector3(0.95f, 1.15f, -0.55f), new Vector3(0.08f, 0.62f, 0.08f), _caravanWoodMat);
            MakePart(root.transform, PrimitiveType.Sphere, "GoodsA", new Vector3(-0.42f, 1.02f, 0.12f), new Vector3(0.45f, 0.36f, 0.45f), _caravanCarrotMat);
            MakePart(root.transform, PrimitiveType.Sphere, "GoodsB", new Vector3(0.36f, 1.04f, -0.10f), new Vector3(0.42f, 0.38f, 0.42f), _caravanCarrotMat);

            return root;
        }

        public static GameObject CreateVisitorSparkleHalo(Transform parent)
        {
            if (_haloMat == null)
            {
                _haloMat = CreateCachedTransparentUnlitMat("S8_VisitorHaloMat", new Color(1.00f, 0.88f, 0.34f, 0.85f));
            }

            var root = new GameObject("_S8_VisitorHalo");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0f, 1.42f, 0f);

            var star = GameObject.CreatePrimitive(PrimitiveType.Cube);
            star.name = "SparkleDiamond";
            Object.DestroyImmediate(star.GetComponent<Collider>());
            star.transform.SetParent(root.transform, false);
            star.transform.localRotation = Quaternion.Euler(45f, 45f, 45f);
            star.transform.localScale = new Vector3(0.22f, 0.22f, 0.22f);
            var mr = star.GetComponent<Renderer>();
            mr.sharedMaterial = _haloMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            return root;
        }

        private static void MakePart(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            var mr = go.GetComponent<Renderer>();
            mr.sharedMaterial = mat;
        }
    }
}
