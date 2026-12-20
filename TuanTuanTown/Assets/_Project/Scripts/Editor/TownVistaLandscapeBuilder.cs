using System;
using System.Collections.Generic;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S10;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// Builds the expansive 360-degree countryside valley vista for Town_Release and MainMenu:
    /// - Seamless surrounding valley & layered mountain range (CozyLandscape shader)
    /// - Hero NW two-tier mountain waterfall + eastern brook cascade (CozyWaterfall + mist particles)
    /// - Continuous winding 3D river & distant valley lake with arched wooden bridges (CozyWater)
    /// - Clearable earthen mounds (小土坡) & scenic forested hills (小山)
    /// - Distant pastoral hamlets, rotating windmills, country roads, and drifting clouds
    /// </summary>
    public static partial class TownVistaLandscapeBuilder
    {
        public const string EnvFolder = "Assets/_Project/Art/Environment";
        public const string MeshFolder = EnvFolder + "/Meshes";
        public const string SkyDomeMatPath = EnvFolder + "/M_CozySkyDome.mat";
        public const string LandscapeMatPath = EnvFolder + "/M_CozyLandscape.mat";
        public const string WaterMatPath = EnvFolder + "/M_CozyWater.mat";
        public const string WaterfallMatPath = EnvFolder + "/M_CozyWaterfall.mat";
        public const string VistaGlowMatPath = EnvFolder + "/M_VistaWindowGlow.mat";
        public const string VistaSoftLitMatPath = EnvFolder + "/M_VistaSoftLit.mat";
        public const string CloudMatPath = EnvFolder + "/M_ScenicCloud.mat";

        private static readonly Vector2[] RiverCtrl =
        {
            new Vector2(-56.2f, 124.0f),
            new Vector2(-20.7f,  80.6f),
            new Vector2( 65.1f,  65.7f),
            new Vector2( 93.2f,   5.0f),
            new Vector2(105.1f, -53.3f),
            new Vector2(146.0f, -89.3f),
            new Vector2(188.0f, -112.0f),
            new Vector2(236.0f, -138.0f),
        };

        public static Material EnsureSkyDomeMaterial()
        {
            return LoadOrCreateMat(SkyDomeMatPath, "TuanTuanTown/CozySkyDome");
        }

        public static void BuildTownValleyVista(
            Transform envRoot,
            float planeHalfW,
            float planeHalfD,
            float playableHalfW,
            float playableHalfD,
            GridBuildingCatalogSO catalog)
        {
            var landscapeMat = EnsureLandscapeMaterial();
            var waterMat = EnsureWaterMaterial();
            var waterfallMat = EnsureWaterfallMaterial();
            var softLitMat = EnsureSoftLitMaterial();
            var glowMat = EnsureWindowGlowMaterial();

            // 1. 360-degree seamless valley floor & distant mountain ranges
            var valleyMesh = PersistMesh($"{MeshFolder}/CozyValley_Terrain.asset",
                BuildValleyTerrainMesh(planeHalfW, planeHalfD, outerRadius: 780f));
            CreateVisualObj("CozyValley_Terrain", valleyMesh, landscapeMat, envRoot, castShadows: false, receiveShadows: true);

            // 2. Winding 3D river + NW plunge pool + distant lake
            var riverMesh = PersistMesh($"{MeshFolder}/Scenic_RiverAndLake.asset",
                BuildRiverAndLakeMesh(new Vector2(-56.2f, 126.5f), new Vector2(242f, -142f)));
            CreateVisualObj("Scenic_RiverAndLake", riverMesh, waterMat, envRoot, castShadows: false, receiveShadows: true);

            // 3. Hero NW 2-tier waterfall mountain + East brook cascade
            var mists = new List<ParticleSystem>(4);
            BuildWaterfallMountain(envRoot, landscapeMat, waterfallMat, waterMat, catalog, mists);
            BuildEastBrookCascade(envRoot, landscapeMat, waterfallMat, waterMat, mists);

            // 4. Scenic forested hills (小山) & clearable earthen mounds (小土坡)
            var mounds = new List<GameObject>();
            var moundCenters = new List<Vector2>();
            var moundRadii = new List<float>();
            BuildHillsAndMounds(envRoot, landscapeMat, catalog, mounds, moundCenters, moundRadii);

            // 5. River bridges, weeping willows & reed clusters along the riverbanks
            BuildRiverProps(envRoot, catalog);

            // 6. Distant countryside town context: real-prefab villages, rotating windmills, lakeside harbor & prefab forests
            var blades = new List<Transform>();
            BuildCountrysideVista(envRoot, planeHalfW, planeHalfD, softLitMat, glowMat, landscapeMat, catalog, blades, isMainMenu: false);

            // 7. Wire animated/clearable vista elements onto TownScenicVista
            var vista = envRoot.gameObject.AddComponent<TownScenicVista>();
            vista.Configure(blades.ToArray(), Array.Empty<Transform>(), mounds.ToArray(), moundCenters.ToArray(), moundRadii.ToArray(), mists.ToArray());
            AttachCountryside(vista, blades, catalog);
        }

        public static void BuildMainMenuVista(
            Transform envRoot,
            float planeHalfW,
            float planeHalfD,
            GridBuildingCatalogSO catalog)
        {
            var landscapeMat = EnsureLandscapeMaterial();
            var waterMat = EnsureWaterMaterial();
            var softLitMat = EnsureSoftLitMaterial();
            var glowMat = EnsureWindowGlowMaterial();

            var valleyMesh = PersistMesh($"{MeshFolder}/MainMenu_ValleyTerrain.asset",
                BuildMainMenuValleyMesh(planeHalfW, planeHalfD, outerRadius: 360f));
            CreateVisualObj("MainMenu_ValleyTerrain", valleyMesh, landscapeMat, envRoot, castShadows: false, receiveShadows: true);

            // Distant shimmering lake behind the northern grove
            var lakeMesh = PersistMesh($"{MeshFolder}/MainMenu_DistantLake.asset",
                BuildDiscLakeMesh(new Vector2(-48f, 92f), 26f, 14f, 0.05f));
            CreateVisualObj("MainMenu_DistantLake", lakeMesh, waterMat, envRoot, castShadows: false, receiveShadows: true);

            var blades = new List<Transform>();
            BuildCountrysideVista(envRoot, planeHalfW, planeHalfD, softLitMat, glowMat, landscapeMat, catalog, blades, isMainMenu: true);

            var vista = envRoot.gameObject.AddComponent<TownScenicVista>();
            vista.Configure(blades.ToArray(), Array.Empty<Transform>(), Array.Empty<GameObject>(), Array.Empty<Vector2>(), Array.Empty<float>(), Array.Empty<ParticleSystem>());
        }

        // -------------------------------------------------------------------
        // Materials
        // -------------------------------------------------------------------

        private static Material EnsureLandscapeMaterial()
        {
            var mat = LoadOrCreateMat(LandscapeMatPath, "TuanTuanTown/CozyLandscape");
            mat.SetColor("_CliffColor", Hex("#C8BEB0"));
            mat.SetColor("_CliffDark", Hex("#8E867B"));
            mat.SetColor("_ShadowColor", Hex("#5C8575"));
            mat.SetFloat("_ShadowStrength", 0.55f);
            mat.SetFloat("_RimIntensity", 0.08f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureWaterMaterial()
        {
            var mat = LoadOrCreateMat(WaterMatPath, "TuanTuanTown/CozyWater");
            mat.SetColor("_ShallowColor", new Color(0.28f, 0.88f, 0.84f, 1f));
            mat.SetColor("_DeepColor", new Color(0.06f, 0.54f, 0.80f, 1f));
            mat.SetColor("_FoamColor", new Color(0.96f, 0.99f, 1.00f, 1f));
            mat.SetFloat("_FlowSpeed", 0.92f);
            mat.SetFloat("_Alpha", 0.86f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureWaterfallMaterial()
        {
            var mat = LoadOrCreateMat(WaterfallMatPath, "TuanTuanTown/CozyWaterfall");
            mat.SetColor("_WaterColor", new Color(0.36f, 0.90f, 0.96f, 1f));
            mat.SetColor("_FoamColor", new Color(0.98f, 0.995f, 1.00f, 1f));
            mat.SetFloat("_FallSpeed", 2.2f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureSoftLitMaterial()
        {
            var mat = LoadOrCreateMat(VistaSoftLitMatPath, "TuanTuanTown/CozyVistaLit");
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_ShadowColor", new Color(0.74f, 0.80f, 0.90f, 1f));
            mat.SetFloat("_RimIntensity", 0.14f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureCloudMaterial()
        {
            var mat = LoadOrCreateMat(CloudMatPath, "TuanTuanTown/CozyVistaLit");
            mat.SetColor("_BaseColor", new Color(1f, 0.995f, 0.98f, 1f));
            mat.SetColor("_ShadowColor", new Color(0.84f, 0.92f, 1.0f, 1f));
            mat.SetFloat("_RimIntensity", 0.30f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureWindowGlowMaterial()
        {
            var mat = LoadOrCreateMat(VistaGlowMatPath, "TuanTuanTown/SoftToonGlow");
            mat.SetColor("_BaseColor", new Color(0.96f, 0.88f, 0.62f, 1f));
            mat.SetColor("_EmissionColor", new Color(1.00f, 0.82f, 0.36f, 1f));
            mat.SetFloat("_EmissionStrength", 1.75f);
            mat.SetFloat("_RimIntensity", 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material LoadOrCreateMat(string path, string shaderName)
        {
            EnsureFolder(path);
            var shader = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader && shader != null)
            {
                mat.shader = shader;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // -------------------------------------------------------------------
        // 1. 360-degree Valley & Mountain Range
        // -------------------------------------------------------------------

        private static float SmoothStep01(float edge0, float edge1, float x)
        {
            if (Mathf.Approximately(edge0, edge1)) return x < edge0 ? 0f : 1f;
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float EvaluateValleyHeight(float x, float z, float distFromRect, bool isMainMenu)
        {
            float r = Mathf.Max(0f, distFromRect);
            if (r < 3.0f) return 0f;

            float blendInner = SmoothStep01(3.0f, 38f, r);
            float nLow = Mathf.PerlinNoise(x * 0.011f + 31.2f, z * 0.011f + 17.8f);
            float nMid = Mathf.PerlinNoise(x * 0.026f + 71.4f, z * 0.026f + 43.1f);
            float nRidge = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Clamp01(Mathf.PerlinNoise(x * 0.0072f + 12.1f, z * 0.0072f + 88.3f)) * 2f - 1f));

            if (!isMainMenu) return BasinHeight(x, z, r, nLow, nMid);

            // The compact title stage has its own low skyline behind the menu.
            float northFactor = SmoothStep01(-60f, 190f, z);
            float southClear = 1f - SmoothStep01(-45f, -190f, z) * 0.78f;
            float mountainFactor = SmoothStep01(135f, 470f, r) * (0.30f + 0.70f * northFactor) * southClear;
            float h = (nLow * 7.2f + nMid * 3.2f) * blendInner +
                      (Mathf.Pow(nRidge, 1.48f) * 24f + nLow * 11f) * mountainFactor;
            float dxLake = (x + 48f) / 34f;
            float dzLake = (z - 92f) / 22f;
            float lakeMask = 1f - SmoothStep01(0.6f, 1.2f, Mathf.Sqrt(dxLake * dxLake + dzLake * dzLake));
            h *= (1f - lakeMask * 0.9f);
            h = FlattenHamletPad(x, z, h, -68f, 76f, 18f, 3.6f);
            h = FlattenHamletPad(x, z, h,  64f, 80f, 18f, 3.8f);

            return Mathf.Max(0f, h);
        }

        private static float FlattenHamletPad(float x, float z, float curH, float cx, float cz, float radius, float targetH)
        {
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(cx, cz));
            float w = 1f - SmoothStep01(radius * 0.55f, radius * 1.45f, d);
            return Mathf.Lerp(curH, targetH, w);
        }

        private static Color EvaluateValleyVertexColor(float x, float z, float h)
        {
            float n = Mathf.PerlinNoise(x * 0.025f + 4.1f, z * 0.025f + 9.2f);
            Color valleyGrass = Color.Lerp(Hex("#57A844"), Hex("#82C047"), n);
            Color pasture = Color.Lerp(Hex("#6AB44B"), Hex("#A8BF55"), n);
            Color upland = Hex("#579047");
            Color alpine = Hex("#7E907C");
            Color snow = Hex("#F5FAFF");

            Color c = Color.Lerp(valleyGrass, pasture, SmoothStep01(1.5f, 8f, h));
            c = Color.Lerp(c, upland, SmoothStep01(8f, 16f, h));
            c = Color.Lerp(c, alpine, SmoothStep01(16f, 24f, h));
            c = Color.Lerp(c, snow, SmoothStep01(29f, 38f, h));
            c.a = 1f - SmoothStep01(2.2f, 16.0f, h);
            return c;
        }

        private static Mesh BuildValleyTerrainMesh(float halfW, float halfD, float outerRadius)
        {
            return BuildPolarRingValleyMesh(halfW, halfD, outerRadius, isMainMenu: false);
        }

        private static Mesh BuildMainMenuValleyMesh(float halfW, float halfD, float outerRadius)
        {
            return BuildPolarRingValleyMesh(halfW, halfD, outerRadius, isMainMenu: true);
        }

        private static Mesh BuildPolarRingValleyMesh(float halfW, float halfD, float outerRadius, bool isMainMenu)
        {
            int segs = isMainMenu ? 160 : 512;
            int rings = isMainMenu ? 42 : 120;

            var verts = new List<Vector3>((rings + 1) * segs);
            var cols = new List<Color>((rings + 1) * segs);
            var tris = new List<int>(rings * segs * 6);

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float expand = r == 0 ? -0.35f : Mathf.Pow(t, 1.55f) * outerRadius;
                if (!isMainMenu && r > 0)
                {
                    // Keep two-metre resolution at paths and shores. Spend the coarser rings on the skyline.
                    float u = Mathf.Max(0f, (r - 60) / 60f);
                    expand = r * 2f + (outerRadius - 240f) * u * u;
                }
                float roundness = r == 0 ? 0f : SmoothStep01(0.05f, 1.0f, t);

                for (int s = 0; s < segs; s++)
                {
                    float ang = (s / (float)segs) * Mathf.PI * 2f;
                    float cs = Mathf.Cos(ang);
                    float sn = Mathf.Sin(ang);

                    // Box perimeter point
                    float scaleBox = Mathf.Min(
                        Mathf.Abs(cs) > 1e-4f ? (halfW + expand) / Mathf.Abs(cs) : 1e6f,
                        Mathf.Abs(sn) > 1e-4f ? (halfD + expand) / Mathf.Abs(sn) : 1e6f);
                    Vector2 boxPt = new Vector2(cs, sn) * scaleBox;

                    // Elliptical outer boundary point
                    float ellipR = Mathf.Max(halfW, halfD) + expand;
                    Vector2 circPt = new Vector2(cs * ellipR * 1.1f, sn * ellipR);

                    if (!isMainMenu)
                    {
                        // Parameterise each side separately so there is always a vertex at the corners.
                        float along = (s % (segs / 4)) * 8f / segs - 1f;
                        int side = s * 4 / segs;
                        Vector2 edge = side == 0 ? new Vector2(1, along) : side == 1 ? new Vector2(-along, 1) :
                                       side == 2 ? new Vector2(-1, -along) : new Vector2(along, -1);
                        boxPt = Vector2.Scale(edge, new Vector2(halfW + expand, halfD + expand));
                        circPt = edge.normalized * ellipR;
                        roundness = SmoothStep01(120, 490, expand);
                    }
                    Vector2 pt = Vector2.Lerp(boxPt, circPt, roundness);
                    float edgeDist = Mathf.Max(0f, Mathf.Max(Mathf.Abs(pt.x) - halfW, Mathf.Abs(pt.y) - halfD));
                    float y = r == 0 ? -0.025f : (r == 1 ? 0f : EvaluateValleyHeight(pt.x, pt.y, edgeDist, isMainMenu));

                    verts.Add(new Vector3(pt.x, y, pt.y));
                    cols.Add(isMainMenu ? EvaluateValleyVertexColor(pt.x, pt.y, y) : BasinPalette(pt, y));
                }
            }

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int next = (s + 1) % segs;
                    int a = r * segs + s;
                    int b = r * segs + next;
                    int c = (r + 1) * segs + s;
                    int d = (r + 1) * segs + next;

                    // Outward winding so top surface normal points +Y
                    Vector3 nCheck = Vector3.Cross(verts[c] - verts[a], verts[b] - verts[a]);
                    if (nCheck.y >= 0f)
                    {
                        tris.Add(a); tris.Add(c); tris.Add(b);
                        tris.Add(b); tris.Add(c); tris.Add(d);
                    }
                    else
                    {
                        tris.Add(a); tris.Add(b); tris.Add(c);
                        tris.Add(b); tris.Add(d); tris.Add(c);
                    }
                }
            }

            var mesh = new Mesh { name = isMainMenu ? "MainMenu_ValleyTerrain" : "CozyValley_Terrain" };
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // -------------------------------------------------------------------
        // 2. Winding River & Distant Valley Lake
        // -------------------------------------------------------------------

        private static Mesh BuildRiverAndLakeMesh(Vector2 plungeCenter, Vector2 distantLakeCenter)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var cols = new List<Color>();
            var tris = new List<int>();

            // Build spline points
            var pts = new List<Vector2>(112);
            for (int seg = 0; seg < RiverCtrl.Length - 1; seg++)
            {
                Vector2 p0 = RiverCtrl[Mathf.Max(0, seg - 1)];
                Vector2 p1 = RiverCtrl[seg];
                Vector2 p2 = RiverCtrl[seg + 1];
                Vector2 p3 = RiverCtrl[Mathf.Min(RiverCtrl.Length - 1, seg + 2)];
                for (int s = 0; s < 14; s++)
                {
                    pts.Add(CatmullRom(p0, p1, p2, p3, s / 14f));
                }
            }
            pts.Add(RiverCtrl[RiverCtrl.Length - 1]);

            float arcLen = 0f;
            int baseV = verts.Count;
            for (int i = 0; i < pts.Count; i++)
            {
                if (i > 0) arcLen += Vector2.Distance(pts[i - 1], pts[i]);
                Vector2 tangent = i == 0
                    ? (pts[1] - pts[0]).normalized
                    : (i == pts.Count - 1 ? (pts[i] - pts[i - 1]).normalized : (pts[i + 1] - pts[i - 1]).normalized);
                Vector2 normal = new Vector2(-tangent.y, tangent.x);

                float t = i / (float)(pts.Count - 1);
                float halfWidth = Mathf.Lerp(3.6f, 6.0f, t);
                float foam = i < 10 ? (1f - i / 10f) * 0.85f : 0.1f;

                Vector2 left = pts[i] - normal * halfWidth;
                Vector2 right = pts[i] + normal * halfWidth;
                verts.Add(new Vector3(left.x, 0.036f, left.y));
                verts.Add(new Vector3(right.x, 0.036f, right.y));
                uvs.Add(new Vector2(0f, arcLen * 0.14f));
                uvs.Add(new Vector2(1f, arcLen * 0.14f));
                cols.Add(new Color(foam, 0f, 0f, 1f));
                cols.Add(new Color(foam, 0f, 0f, 1f));
            }
            for (int i = 0; i < pts.Count - 1; i++)
            {
                int a = baseV + i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }

            // Plunge pool disc below NW waterfall
            AppendWaterDisc(verts, uvs, cols, tris, plungeCenter, 12.5f, 9.5f, 0.042f, centerFoam: 0.92f);
            // Distant valley lake
            AppendWaterDisc(verts, uvs, cols, tris, distantLakeCenter, 54f, 36f, 0.055f, centerFoam: 0.08f);
            foreach (var lake in Lakes)
                AppendWaterDisc(verts, uvs, cols, tris, lake.center, lake.rx, lake.rz, 0.056f, 0.04f);
            // East cascade plunge pool
            AppendWaterDisc(verts, uvs, cols, tris, new Vector2(156f, 44f), 7.2f, 6.0f, 0.042f, centerFoam: 0.85f);

            var mesh = new Mesh { name = "Scenic_RiverAndLake" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildDiscLakeMesh(Vector2 center, float rx, float rz, float y)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var cols = new List<Color>();
            var tris = new List<int>();
            AppendWaterDisc(verts, uvs, cols, tris, center, rx, rz, y, 0.06f);
            var mesh = new Mesh { name = "MainMenu_DistantLake" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AppendWaterDisc(
            List<Vector3> verts, List<Vector2> uvs, List<Color> cols, List<int> tris,
            Vector2 center, float rx, float rz, float y, float centerFoam)
        {
            int segs = Mathf.Max(rx, rz) > 30 ? 96 : 28;
            int cIdx = verts.Count;
            verts.Add(new Vector3(center.x, y, center.y));
            uvs.Add(new Vector2(0.5f, 0.5f));
            cols.Add(new Color(centerFoam, 0f, 0f, 1f));

            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float wob = 1f + 0.08f * Mathf.Sin(a * 4f + 1.1f);
                verts.Add(new Vector3(center.x + Mathf.Cos(a) * rx * wob, y, center.y + Mathf.Sin(a) * rz * wob));
                uvs.Add(new Vector2(0f, i / (float)segs));
                cols.Add(new Color(0.55f, 0f, 0f, 1f));
            }

            for (int i = 0; i < segs; i++)
            {
                int a = cIdx + 1 + i;
                int b = cIdx + 1 + (i + 1) % segs;
                tris.Add(cIdx); tris.Add(b); tris.Add(a);
            }
        }

        // -------------------------------------------------------------------
        // 3. Hero NW Two-Tier Waterfall Mountain & East Cascade
        // -------------------------------------------------------------------

        private static void BuildWaterfallMountain(
            Transform envRoot, Material landscapeMat, Material waterfallMat, Material waterMat,
            GridBuildingCatalogSO catalog, List<ParticleSystem> mists)
        {
            var root = new GameObject("Scenic_WaterfallMountain").transform;
            root.SetParent(envRoot, false);

            var cliffMesh = PersistMesh($"{MeshFolder}/Scenic_WaterfallMountain_Rock.asset",
                BuildTerracedMountainMesh(new Vector3(-56f, 0f, 152f), 32f, 25f, 30.5f, seed: 401));
            CreateVisualObj("WaterfallMountain_Rock", cliffMesh, landscapeMat, root, true, true);

            // Flanking rock shoulder crags for a multi-peak sculpted massif silhouette
            var westCragMesh = PersistMesh($"{MeshFolder}/Scenic_WaterfallShoulderW.asset",
                BuildTerracedMountainMesh(new Vector3(-77f, 0f, 150f), 18f, 15f, 17.5f, seed: 417));
            CreateVisualObj("WaterfallShoulder_West", westCragMesh, landscapeMat, root, true, true);

            var eastCragMesh = PersistMesh($"{MeshFolder}/Scenic_WaterfallShoulderE.asset",
                BuildTerracedMountainMesh(new Vector3(-35f, 0f, 149f), 18f, 16f, 19.0f, seed: 433));
            CreateVisualObj("WaterfallShoulder_East", eastCragMesh, landscapeMat, root, true, true);

            // Visible mid-tier turquoise terrace plunge basin feeding the lower falls
            var midPoolMesh = PersistMesh($"{MeshFolder}/Scenic_WaterfallMidPool.asset",
                BuildDiscLakeMesh(new Vector2(-56f, 133.4f), 6.8f, 3.9f, 12.2f));
            CreateVisualObj("Waterfall_MidPool", midPoolMesh, waterMat, root, false, true);

            // Upper tier waterfall sheet (crest into mid-tier plunge basin)
            var upperFall = PersistMesh($"{MeshFolder}/Scenic_WaterfallUpper.asset",
                BuildWaterfallCurtainMesh(new Vector3(-56f, 24.2f, 139.0f), new Vector3(-56f, 12.1f, 133.6f), 6.8f));
            CreateVisualObj("Waterfall_UpperTier", upperFall, waterfallMat, root, false, false);

            // Lower tier wider waterfall sheet (mid basin to river plunge pool)
            var lowerFall = PersistMesh($"{MeshFolder}/Scenic_WaterfallLower.asset",
                BuildWaterfallCurtainMesh(new Vector3(-56f, 12.5f, 132.4f), new Vector3(-56f, -0.15f, 126.8f), 10.8f));
            CreateVisualObj("Waterfall_LowerTier", lowerFall, waterfallMat, root, false, false);

            // Waterfall splash mist particle systems
            mists.Add(CreateWaterfallMist(root, new Vector3(-56f, 0.7f, 126.5f), 6.4f));
            mists.Add(CreateWaterfallMist(root, new Vector3(-56f, 12.3f, 133.2f), 4.0f));

            // Dress massif ledges, flanks, shoulders & plunge pool banks with dense grounded boulders, shrubs & trees
            var massifProps = new (string id, Vector3 pos, float yaw, float scale)[]
            {
                // Lower plunge pool boulder framing
                ("E_Terrain_BoulderCluster", new Vector3(-67.5f, -0.1f, 131.5f), 24f, 2.35f),
                ("E_Terrain_BoulderCluster", new Vector3(-44.0f, -0.1f, 130.5f), -42f, 2.15f),
                ("E_Terrain_MossyRock",      new Vector3(-64.0f, -0.1f, 124.2f), 12f, 1.75f),
                ("E_Terrain_MossyRock",      new Vector3(-47.2f, -0.1f, 122.8f), 115f, 1.65f),
                ("E_Terrain_StoneCairn",     new Vector3(-49.5f, -0.05f, 127.5f), 20f, 1.35f),
                ("E_Terrain_ReedGrass",      new Vector3(-62.5f, 0.0f, 124.5f), 35f, 1.45f),
                ("E_Terrain_ReedGrass",      new Vector3(-49.0f, 0.0f, 123.5f), 140f, 1.40f),

                // Mid-terrace ledges flanking the upper waterfall (tucked cleanly into rock shelves)
                ("E_Terrain_BoulderCluster", new Vector3(-62.5f, 11.2f, 136.2f), 45f, 1.85f),
                ("E_Terrain_BoulderCluster", new Vector3(-49.5f, 11.2f, 136.0f), -30f, 1.80f),
                ("E_Terrain_MossyRock",      new Vector3(-61.2f, 11.6f, 133.6f), 85f, 1.40f),
                ("E_Terrain_MossyRock",      new Vector3(-50.5f, 11.6f, 133.4f), 190f, 1.35f),
                ("E_Bush_BerryShrub",        new Vector3(-64.8f, 11.8f, 137.6f), 15f, 1.40f),
                ("E_Bush_FernClover",        new Vector3(-47.5f, 11.8f, 137.2f), 70f, 1.40f),

                // Base & shoulder foothills (seated slightly below local y so zero gap/float)
                ("E_Terrain_BoulderCluster", new Vector3(-78.5f, 0.0f, 139.0f), 60f, 2.15f),
                ("E_Terrain_BoulderCluster", new Vector3(-33.5f, 0.0f, 138.5f), -50f, 2.15f),
                ("E_Tree_PineTall",          new Vector3(-72.0f, 0.0f, 137.5f), 15f, 1.55f),
                ("E_Tree_PineTall",          new Vector3(-39.0f, 0.0f, 137.0f), 85f, 1.58f),
                ("E_Tree_SakuraBloom",       new Vector3(-41.5f, 0.0f, 131.0f), 40f, 1.35f),
                ("E_Tree_AutumnMaple",       new Vector3(-71.0f, 0.0f, 131.5f), 140f, 1.35f),
                ("E_Tree_PineTall",          new Vector3(-82.5f, 5.6f, 147.5f), 120f, 1.48f),
                ("E_Tree_RoundOak",          new Vector3(-77.0f, 11.6f, 149.5f), 32f, 1.32f),
                ("E_Tree_PineTall",          new Vector3(-30.0f, 5.8f, 147.0f), 210f, 1.50f),
                ("E_Tree_AutumnMaple",       new Vector3(-35.5f, 11.6f, 149.0f), 75f, 1.32f),
                ("E_Tree_PineTall",          new Vector3(-62.0f, 23.2f, 156.5f), 50f, 1.38f),
                ("E_Tree_PineTall",          new Vector3(-50.0f, 22.8f, 157.0f), 165f, 1.34f),
                ("E_Tree_CypressSlim",       new Vector3(-67.0f, 20.0f, 153.0f), 10f, 1.36f),
                ("E_Tree_CypressSlim",       new Vector3(-45.0f, 19.8f, 153.5f), 90f, 1.32f),
                ("E_Bush_BerryShrub",        new Vector3(-74.0f, 0.0f, 133.5f), 55f, 1.30f),
                ("E_Bush_FernClover",        new Vector3(-37.5f, 0.0f, 133.0f), 125f, 1.30f),
            };
            foreach (var mp in massifProps)
            {
                PlaceVistaDecor(catalog, mp.id, mp.pos, mp.yaw, mp.scale, root, castShadows: false);
            }
        }

        private static void BuildEastBrookCascade(
            Transform envRoot, Material landscapeMat, Material waterfallMat, Material waterMat, List<ParticleSystem> mists)
        {
            var root = new GameObject("Scenic_EastCascade").transform;
            root.SetParent(envRoot, false);

            var hillMesh = PersistMesh($"{MeshFolder}/Scenic_EastCascade_Hill.asset",
                BuildTerracedMountainMesh(new Vector3(172f, 0f, 44f), 19f, 18f, 16.5f, seed: 709));
            CreateVisualObj("EastCascade_Rock", hillMesh, landscapeMat, root, true, true);

            var fallMesh = PersistMesh($"{MeshFolder}/Scenic_EastCascade_Fall.asset",
                BuildWaterfallCurtainMesh(new Vector3(162f, 11.4f, 44f), new Vector3(156f, -0.1f, 44f), 5.2f));
            CreateVisualObj("EastCascade_Fall", fallMesh, waterfallMat, root, false, false);

            // Small brook connecting east pool (156, 44) to river near (94, 10)
            var brookMesh = PersistMesh($"{MeshFolder}/Scenic_EastBrook.asset",
                BuildSimpleRibbonMesh(new[]
                {
                    new Vector2(156f, 44f), new Vector2(134f, 34f), new Vector2(114f, 22f), new Vector2(94f, 10f)
                }, 2.4f));
            CreateVisualObj("EastBrook_Water", brookMesh, waterMat, root, false, true);

            mists.Add(CreateWaterfallMist(root, new Vector3(156f, 0.5f, 44f), 3.4f));
        }

        private static Mesh BuildTerracedMountainMesh(Vector3 center, float rx, float rz, float height, int seed)
        {
            const int rings = 16;
            const int segs = 40;
            var verts = new List<Vector3>(rings * segs + 1);
            var cols = new List<Color>(rings * segs + 1);
            var tris = new List<int>();

            Color mossCol = Hex("#4B8B43");
            Color rockCol = Hex("#9F9689");
            Color peakGrass = Hex("#62A84B");

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float radScale = 1f - t * 0.88f;
                // Stepped terraced profile
                float yBase = Mathf.Pow(t, 0.82f) * height;
                if (t > 0.35f && t < 0.52f) yBase = Mathf.Lerp(yBase, height * 0.41f, 0.65f);

                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float crag = 0.84f + 0.30f * Mathf.PerlinNoise(Mathf.Cos(a) * 2.1f + seed, Mathf.Sin(a) * 2.1f + t * 3f);
                    // Carve a concave grotto on the -Z waterfall side so the water sheets never intersect rock
                    float frontGorge = Mathf.Clamp01(-Mathf.Sin(a));
                    crag *= 1f - frontGorge * frontGorge * 0.24f;
                    float px = center.x + Mathf.Cos(a) * rx * radScale * crag;
                    float pz = center.z + Mathf.Sin(a) * rz * radScale * crag;
                    float py = r == 0 ? -0.15f : yBase + (Mathf.PerlinNoise(px * 0.14f, pz * 0.14f) - 0.5f) * 1.6f;

                    verts.Add(new Vector3(px, py, pz));
                    Color c = t > 0.72f ? Color.Lerp(rockCol, peakGrass, 0.55f) : Color.Lerp(mossCol, rockCol, SmoothStep01(0.15f, 0.65f, t));
                    c.a = t < 0.15f ? 0.5f : 0.12f; // allow rocky limestone cliffs on mountain sides
                    cols.Add(c);
                }
            }

            // Cap top
            int topIdx = verts.Count;
            verts.Add(new Vector3(center.x, height * 1.03f, center.z));
            cols.Add(new Color(peakGrass.r, peakGrass.g, peakGrass.b, 0.25f));

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int next = (s + 1) % segs;
                    int a = r * segs + s;
                    int b = r * segs + next;
                    int c = (r + 1) * segs + s;
                    int d = (r + 1) * segs + next;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            int lastRing = rings * segs;
            for (int s = 0; s < segs; s++)
            {
                int next = (s + 1) % segs;
                tris.Add(lastRing + s); tris.Add(topIdx); tris.Add(lastRing + next);
            }

            var mesh = new Mesh { name = "TerracedMountain_" + seed };
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildWaterfallCurtainMesh(Vector3 topCenter, Vector3 bottomCenter, float width)
        {
            const int colsX = 12;
            const int rowsY = 14;
            Vector3 span = bottomCenter - topCenter;
            Vector3 flatFwd = new Vector3(span.x, 0f, span.z).normalized;
            if (flatFwd.sqrMagnitude < 0.01f) flatFwd = Vector3.back;
            Vector3 right = Vector3.Cross(Vector3.up, flatFwd).normalized;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int j = 0; j <= rowsY; j++)
            {
                float v = 1f - j / (float)rowsY; // 1 at top crest, 0 at bottom plunge
                float fallT = j / (float)rowsY;
                // Natural parabolic water arc forward then steeply down
                float horizArc = Mathf.Pow(fallT, 0.55f);
                float vertArc = Mathf.Pow(fallT, 1.55f);
                Vector3 rowPos = new Vector3(
                    Mathf.Lerp(topCenter.x, bottomCenter.x, horizArc),
                    Mathf.Lerp(topCenter.y, bottomCenter.y, vertArc),
                    Mathf.Lerp(topCenter.z, bottomCenter.z, horizArc));

                float curWidth = width * Mathf.Lerp(0.84f, 1.12f, fallT);
                for (int i = 0; i <= colsX; i++)
                {
                    float u = i / (float)colsX;
                    float lateral = (u - 0.5f) * curWidth;
                    float archBow = Mathf.Cos((u - 0.5f) * Mathf.PI) * 0.55f;
                    verts.Add(rowPos + right * lateral + flatFwd * archBow);
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = colsX + 1;
            for (int j = 0; j < rowsY; j++)
            {
                for (int i = 0; i < colsX; i++)
                {
                    int a = j * stride + i;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }

            var mesh = new Mesh { name = "WaterfallCurtain" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildSimpleRibbonMesh(Vector2[] pts, float halfWidth)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var cols = new List<Color>();
            var tris = new List<int>();
            float arc = 0f;
            for (int i = 0; i < pts.Length; i++)
            {
                if (i > 0) arc += Vector2.Distance(pts[i - 1], pts[i]);
                Vector2 t = i == 0 ? (pts[1] - pts[0]).normalized : (pts[i] - pts[i - 1]).normalized;
                Vector2 n = new Vector2(-t.y, t.x);
                verts.Add(new Vector3(pts[i].x - n.x * halfWidth, 0.038f, pts[i].y - n.y * halfWidth));
                verts.Add(new Vector3(pts[i].x + n.x * halfWidth, 0.038f, pts[i].y + n.y * halfWidth));
                uvs.Add(new Vector2(0f, arc * 0.2f));
                uvs.Add(new Vector2(1f, arc * 0.2f));
                cols.Add(new Color(i == 0 ? 0.8f : 0.25f, 0f, 0f, 1f));
                cols.Add(new Color(i == 0 ? 0.8f : 0.25f, 0f, 0f, 1f));
            }
            for (int i = 0; i < pts.Length - 1; i++)
            {
                int a = i * 2;
                tris.Add(a); tris.Add(a + 2); tris.Add(a + 1);
                tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3);
            }
            var m = new Mesh { name = "SimpleWaterRibbon" };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetColors(cols); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static ParticleSystem CreateWaterfallMist(Transform parent, Vector3 worldPos, float radius)
        {
            var go = new GameObject("WaterfallMist");
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.9f);
            main.startColor = new Color(0.96f, 0.99f, 1.00f, 0.42f);
            main.maxParticles = 48;

            var emission = ps.emission;
            emission.rateOverTime = 14f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var mr = go.GetComponent<ParticleSystemRenderer>();
            mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(S10BuildPipeline.AnchorUnlitAlphaMatPath);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return ps;
        }

        // -------------------------------------------------------------------
        // 4. Clearable Earthen Mounds (小土坡) & Scenic Hills (小山)
        // -------------------------------------------------------------------

        private static void BuildHillsAndMounds(
            Transform envRoot,
            Material landscapeMat,
            GridBuildingCatalogSO catalog,
            List<GameObject> mounds,
            List<Vector2> moundCenters,
            List<float> moundRadii)
        {
            var root = new GameObject("Scenic_HillsAndMounds").transform;
            root.SetParent(envRoot, false);

            // 12 gentle clearable earthen mounds (小土坡) in outer Tier 1 corners & Tier 2-4 zones
            // Strictly clear of starter village [-48..48]x[-40..40], river corridor, and southern ReviewSurfaces fixture [-34..34]x[-68..-10]!
            var moundSpecs = new (float x, float z, float rx, float rz, float h, bool earthy, string propId)[]
            {
                ( -56f,  46f, 5.6f, 4.8f, 1.60f, false, "E_Tree_SakuraBloom"),
                ( -56f, -44f, 6.0f, 5.0f, 1.70f, true,  "E_Bush_BerryShrub"),
                (  56f, -44f, 5.8f, 4.8f, 1.60f, false, "E_Flower_RoseBush"),
                ( -78f,  66f, 7.2f, 5.8f, 2.15f, false, "E_Tree_RoundOak"),
                ( -84f, -64f, 7.6f, 6.0f, 2.35f, true,  "E_Tree_AutumnMaple"),
                ( -86f,  10f, 6.6f, 5.6f, 1.95f, false, "E_Flower_DaisyPatch"),
                (  18f,  70f, 6.2f, 5.2f, 1.80f, false, "E_Tree_SakuraBloom"),
                (  70f, -82f, 6.8f, 5.6f, 2.05f, true,  "E_Bush_FernClover"),
                ( 108f,  86f, 7.2f, 6.0f, 2.25f, false, "E_Tree_PineTall"),
                (-118f,  44f, 7.4f, 6.2f, 2.45f, false, "E_Tree_RoundOak"),
                (-116f, -32f, 7.0f, 5.8f, 2.20f, true,  "E_Tree_AutumnMaple"),
                (  44f, -96f, 6.6f, 5.4f, 1.95f, false, "E_Tree_SakuraBloom"),
            };

            for (int i = 0; i < moundSpecs.Length; i++)
            {
                var m = moundSpecs[i];
                var mesh = PersistMesh($"{MeshFolder}/Scenic_Mound_{i}.asset",
                    BuildSmoothHillMesh(m.rx, m.rz, m.h, m.earthy, seed: 100 + i));
                var go = CreateVisualObj($"EarthenMound_{i}", mesh, landscapeMat, root, true, true);
                go.transform.position = new Vector3(m.x, 0f, m.z);

                if (!string.IsNullOrEmpty(m.propId))
                {
                    PlacePrefabIfFound(catalog, m.propId, new Vector3(m.x + 0.4f, m.h * 0.88f, m.z - 0.3f), i * 47f, 1f, go.transform);
                }

                mounds.Add(go);
                moundCenters.Add(new Vector2(m.x, m.z));
                moundRadii.Add(Mathf.Max(m.rx, m.rz) * 0.82f);
            }

            // 6 sculpted scenic twin-knoll hills (小山) framing outer Tier 3/4 corners & valley rim
            var hillSpecs = new (float x, float z, float rx, float rz, float h, string treeA, string treeB)[]
            {
                (-126f,  98f, 18f, 15f, 11.8f, "E_Tree_PineTall", "E_Tree_RoundOak"),
                ( 128f, 102f, 17f, 14f,  9.8f, "E_Tree_SakuraBloom", "E_Tree_RoundOak"),
                (-130f, -94f, 17f, 14f,  8.6f, "E_Tree_AutumnMaple", "E_Tree_RoundOak"),
                (-138f,  -6f, 15f, 20f, 10.2f, "E_Tree_PineTall", "E_Tree_SakuraBloom"),
                ( 132f, 118f, 20f, 16f, 12.6f, "E_Tree_PineTall", "E_Tree_AutumnMaple"),
                ( -98f, 112f, 16f, 14f,  9.4f, "E_Tree_PineTall", "E_Tree_RoundOak"),
            };

            for (int i = 0; i < hillSpecs.Length; i++)
            {
                var h = hillSpecs[i];
                var mesh = PersistMesh($"{MeshFolder}/Scenic_Hill_{i}.asset",
                    BuildSmoothHillMesh(h.rx, h.rz, h.h, earthy: false, seed: 300 + i, rocky: true));
                var go = CreateVisualObj($"ScenicHill_{i}", mesh, landscapeMat, root, false, true);
                go.transform.position = new Vector3(h.x, 0f, h.z);

                // Paired secondary shoulder knoll for rich organic hill silhouettes
                float shX = (i % 2 == 0 ? 1f : -1f) * h.rx * 0.56f;
                float shZ = -h.rz * 0.34f;
                float shH = h.h * 0.60f;
                var shMesh = PersistMesh($"{MeshFolder}/Scenic_HillShoulder_{i}.asset",
                    BuildSmoothHillMesh(h.rx * 0.68f, h.rz * 0.68f, shH, earthy: false, seed: 500 + i, rocky: true));
                var shGo = CreateVisualObj($"ScenicHillShoulder_{i}", shMesh, landscapeMat, go.transform, false, true);
                shGo.transform.position = new Vector3(h.x + shX, 0f, h.z + shZ);

                PlaceVistaDecor(catalog, h.treeA, new Vector3(h.x - 2.0f, h.h * 0.78f, h.z + 1.0f), i * 53f, 1.38f, go.transform, false);
                PlaceVistaDecor(catalog, h.treeB, new Vector3(h.x + 2.6f, h.h * 0.64f, h.z - 1.5f), i * 87f, 1.28f, go.transform, false);
                PlaceVistaDecor(catalog, "E_Tree_CypressSlim", new Vector3(h.x + shX * 0.9f, shH * 0.68f, h.z + shZ), i * 112f, 1.25f, go.transform, false);
                PlaceVistaDecor(catalog, "E_Terrain_BoulderCluster", new Vector3(h.x + 3.2f, h.h * 0.16f, h.z - h.rz * 0.55f), i * 31f, 1.45f, go.transform, false);
                PlaceVistaDecor(catalog, "E_Terrain_MossyRock", new Vector3(h.x - h.rx * 0.48f, h.h * 0.18f, h.z - h.rz * 0.35f), i * 67f, 1.3f, go.transform, false);
                PlaceVistaDecor(catalog, "E_Bush_BerryShrub", new Vector3(h.x - 1.2f, h.h * 0.84f, h.z - 0.8f), i * 41f, 1.15f, go.transform, false);
                if (i == 0)
                {
                    PlaceVistaDecor(catalog, "E_Prop_GardenGazebo", new Vector3(h.x + 1.0f, h.h * 0.88f, h.z - 0.8f), -25f, 1f, go.transform, false);
                    PlaceVistaDecor(catalog, "E_Flower_LavenderRow", new Vector3(h.x + 3.4f, h.h * 0.74f, h.z - 1.8f), 15f, 1.1f, go.transform, false);
                }
            }
        }

        private static Mesh BuildSmoothHillMesh(float rx, float rz, float height, bool earthy, int seed, bool rocky = false)
        {
            const int rings = 12;
            const int segs = 32;
            var verts = new List<Vector3>((rings + 1) * segs + 1);
            var cols = new List<Color>((rings + 1) * segs + 1);
            var tris = new List<int>();

            Color skirtCol = Hex("#62AF45");
            Color topCol = earthy ? Hex("#C48A52") : (rocky ? Hex("#4C9345") : Hex("#76C14D"));

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings; // 0 = outer base, 1 = summit
                float rad = 1f - t * 0.88f;
                float profile = Mathf.Sin(t * Mathf.PI * 0.5f);
                float y = r == 0 ? -0.04f : profile * profile * height;

                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float wob = 0.88f + 0.24f * Mathf.PerlinNoise(Mathf.Cos(a) * 1.6f + seed, Mathf.Sin(a) * 1.6f + t);
                    float px = Mathf.Cos(a) * rx * rad * wob;
                    float pz = Mathf.Sin(a) * rz * rad * wob;
                    verts.Add(new Vector3(px, y, pz));

                    Color c = Color.Lerp(skirtCol, topCol, SmoothStep01(0.1f, 0.8f, t));
                    c.a = rocky ? (1f - SmoothStep01(0.15f, 0.55f, t)) : (earthy ? 0.22f : Mathf.Lerp(1f, 0.45f, t));
                    cols.Add(c);
                }
            }

            int topIdx = verts.Count;
            verts.Add(new Vector3(0f, height, 0f));
            cols.Add(new Color(topCol.r, topCol.g, topCol.b, rocky ? 0.2f : (earthy ? 0.2f : 0.45f)));

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int next = (s + 1) % segs;
                    int a = r * segs + s;
                    int b = r * segs + next;
                    int c = (r + 1) * segs + s;
                    int d = (r + 1) * segs + next;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            int lastRing = rings * segs;
            for (int s = 0; s < segs; s++)
            {
                int next = (s + 1) % segs;
                tris.Add(lastRing + s); tris.Add(topIdx); tris.Add(lastRing + next);
            }

            var mesh = new Mesh { name = "SmoothHill_" + seed };
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // -------------------------------------------------------------------
        // 5. Bridges, Weeping Willows & Riverbank Props
        // -------------------------------------------------------------------

        private static void BuildRiverProps(Transform envRoot, GridBuildingCatalogSO catalog)
        {
            if (catalog == null) return;
            var root = new GameObject("Scenic_RiverProps").transform;
            root.SetParent(envRoot, false);

            // 3 charming wooden bridges spanning key river crossings
            PlacePrefabIfFound(catalog, "E_Terrain_BrookBridge", new Vector3(-20f, 0.04f, 80f), 60f, 2.5f, root);
            PlacePrefabIfFound(catalog, "E_Terrain_BrookBridge", new Vector3(91f, 0.04f, 12f), 108f, 2.5f, root);
            PlacePrefabIfFound(catalog, "E_Terrain_BrookBridge", new Vector3(106f, 0.04f, -52f), 116f, 2.5f, root);

            // Willows, reeds & rocks along the riverbanks
            var bankDecor = new (string id, float x, float z, float yaw, float scale)[]
            {
                ("E_Tree_WeepingWillow", -32f,  92f, 20f, 1.32f),
                ("E_Tree_WeepingWillow",  36f,  72f, 110f, 1.35f),
                ("E_Tree_WeepingWillow",  98f, -18f, 210f, 1.32f),
                ("E_Tree_WeepingWillow", 132f, -74f, 45f, 1.35f),
                ("E_Terrain_ReedGrass",  -38f,  98f, 10f, 1.40f),
                ("E_Terrain_ReedGrass",   14f,  76f, 55f, 1.40f),
                ("E_Terrain_ReedGrass",   76f,  46f, 130f, 1.45f),
                ("E_Terrain_ReedGrass",   96f, -26f, 80f, 1.40f),
                ("E_Terrain_ReedGrass",  118f, -66f, 175f, 1.45f),
                ("E_Prop_FarmWaterwheel", 78f,  42f, 40f, 1.40f),
            };

            foreach (var p in bankDecor)
            {
                PlacePrefabIfFound(catalog, p.id, new Vector3(p.x, 0f, p.z), p.yaw, p.scale, root);
            }

            // Pack4 scenic river-bridge overlook landmarks (strictly outside Tier 1 & ReviewSurfaces!)
            PlaceVistaPack4Landmark("VillageClockArchway", new Vector3(-24f, 0f, 70f), 12f, 1.05f, root);
            PlaceVistaPack4Landmark("VillageMillstonePlaza", new Vector3(73f, 0f, 44f), -25f, 1.05f, root);
            PlaceVistaPack4Landmark("VillagePicnicPergola", new Vector3(82f, 0f, 18f), 18f, 1.05f, root);
        }

        // -------------------------------------------------------------------
        // 6. Distant Countryside Town Context (Real Prefab Villages, Groves, Windmills & Harbor)
        // -------------------------------------------------------------------

        private static void BuildCountrysideVista(
            Transform envRoot,
            float planeHalfW,
            float planeHalfD,
            Material softLitMat,
            Material glowMat,
            Material landscapeMat,
            GridBuildingCatalogSO catalog,
            List<Transform> blades,
            bool isMainMenu)
        {
            var vistaRoot = new GameObject("Distant_TownVista").transform;
            vistaRoot.SetParent(envRoot, false);

            var solidBuilder = new ColoredMeshBuilder();
            var glowBuilder = new ColoredMeshBuilder();

            // 1. Real stylized Pack1/Pack2/Pack3 villages, harbor boardwalks & country trails
            BuildRealCountrysideVillages(vistaRoot, catalog, solidBuilder, glowBuilder, planeHalfW, planeHalfD, isMainMenu);

            // 2. Layered natural forest groves using real stylized trees (clustered, grounded, never paper cones)
            BuildRealPrefabForests(vistaRoot, catalog, planeHalfW, planeHalfD, isMainMenu);
            if (!isMainMenu)
                BuildFestivalLandscape(vistaRoot, catalog, softLitMat, glowMat, blades);

            if (solidBuilder.VertexCount > 0)
            {
                var solidMesh = PersistMesh($"{MeshFolder}/{(isMainMenu ? "MainMenu" : "Town")}_DistantVistaSolid.asset",
                    solidBuilder.ToMesh("DistantVistaSolid"));
                CreateVisualObj("DistantVista_Geometry", solidMesh, softLitMat, vistaRoot, castShadows: false, receiveShadows: true);
            }

            if (glowBuilder.VertexCount > 0)
            {
                var glowMesh = PersistMesh($"{MeshFolder}/{(isMainMenu ? "MainMenu" : "Town")}_DistantVistaGlow.asset",
                    glowBuilder.ToMesh("DistantVistaGlow"));
                CreateVisualObj("DistantVista_NightWindows", glowMesh, glowMat, vistaRoot, castShadows: false, receiveShadows: false);
            }

            // 3. Rotating architectural countryside windmills
            Vector3[] windmillPositions = isMainMenu
                ? new[] { new Vector3(-54f, 0f, 68f), new Vector3(54f, 0f, 70f) }
                : new[] { new Vector3(-98f, 0f, 160f), new Vector3(54f, 0f, 164f), new Vector3(166f, 0f, 88f) };

            for (int i = 0; i < windmillPositions.Length; i++)
            {
                Vector3 wp = windmillPositions[i];
                wp.y = SampleTerrainY(wp.x, wp.z, planeHalfW, planeHalfD, isMainMenu) - 0.12f;
                var rotor = CreateWindmill(vistaRoot, wp, yaw: i == 2 ? -55f : 14f * (i == 0 ? 1f : -1f), softLitMat, glowMat, i);
                blades.Add(rotor);
            }

            // 4. Low shrubs at the near edge of the southern country paths.
            PlacePerimeterTreesAndShrubs(vistaRoot, planeHalfW, planeHalfD, catalog, isMainMenu);
        }

        private static float SampleTerrainY(float x, float z, float halfW, float halfD, bool isMainMenu)
        {
            float edgeDist = Mathf.Max(0f, Mathf.Max(Mathf.Abs(x) - halfW, Mathf.Abs(z) - halfD));
            return EvaluateValleyHeight(x, z, edgeDist, isMainMenu);
        }

        private static void BuildRealCountrysideVillages(
            Transform vistaRoot,
            GridBuildingCatalogSO catalog,
            ColoredMeshBuilder solidBuilder,
            ColoredMeshBuilder glowBuilder,
            float halfW,
            float halfD,
            bool isMainMenu)
        {
            if (catalog == null) return;
            var root = new GameObject("Real_CountrysideVillages").transform;
            root.SetParent(vistaRoot, false);

            if (!isMainMenu)
            {
                // --- 1. NW Hillside Pastoral Village (-112, 168) ---
                var nwRoot = new GameObject("NW_HillsideVillage").transform;
                nwRoot.SetParent(root, false);
                var nwHouses = new (string id, int lv, int v, float dx, float dz, float yaw, float scale)[]
                {
                    ("B_MushroomCottage", 2, 0, -4f,   4f,   18f, 1.08f),
                    ("B_CozyBakery",      1, 1,  6f,   2f,  -22f, 1.05f),
                    ("B_CreamApartment",  1, 0,  2f,  10f,    5f, 1.05f),
                    ("B_MushroomCottage", 1, 2, -11f, -1f,   36f, 1.02f),
                    ("B_WheatFarm",       1, 0, -13f, -10f,  12f, 1.05f),
                    ("B_DairyRanch",      1, 0,  12f, -7f,  -30f, 1.04f),
                };
                foreach (var b in nwHouses)
                {
                    float x = -112f + b.dx, z = 168f + b.dz;
                    float y = SampleTerrainY(x, z, halfW, halfD, false) - 0.16f;
                    PlaceVistaBuilding(catalog, b.id, b.lv, b.v, new Vector3(x, y, z), b.yaw, b.scale, nwRoot);
                }
                var nwProps = new (string id, float dx, float dz, float yaw, float scale)[]
                {
                    ("E_Prop_WishingWell",       1.2f,  0.5f,  15f, 1.05f),
                    ("E_Prop_MarketCart",        4.5f, -3.5f,  42f, 1.05f),
                    ("E_Prop_RanchFence",       11.5f, -12.5f,-25f, 1.05f),
                    ("E_Prop_RanchFence",       15.0f, -11.0f,-25f, 1.05f),
                    ("E_Lamp_WoodLantern",      -0.5f, -3.5f,   0f, 1.08f),
                    ("E_Lamp_WoodLantern",       7.5f, -2.5f,  20f, 1.08f),
                    ("E_Flower_SunflowerCluster",-6.5f,-5.5f,  30f, 1.15f),
                    ("E_Flower_TulipBed",        3.2f,  5.5f,   0f, 1.10f),
                    ("E_Tree_SakuraBloom",     -16.5f,  8.5f,  25f, 1.28f),
                    ("E_Tree_RoundOak",         14.5f,  9.0f, 110f, 1.32f),
                    ("E_Tree_AppleFruit",       -8.5f, 14.0f,  60f, 1.24f),
                    ("E_Tree_CypressSlim",      17.0f,  2.5f,  15f, 1.30f),
                };
                foreach (var p in nwProps)
                {
                    float x = -112f + p.dx, z = 168f + p.dz;
                    float y = SampleTerrainY(x, z, halfW, halfD, false) - 0.16f;
                    PlaceVistaDecor(catalog, p.id, new Vector3(x, y, z), p.yaw, p.scale, nwRoot, false);
                }
                PlaceVistaAnimal("N_Farm_FluffySheep", new Vector3(-101f, SampleTerrainY(-101f, 157f, halfW, halfD, false) - 0.08f, 157f), 25f, 1.2f, nwRoot);
                PlaceVistaAnimal("N_Farm_DairyCow",    new Vector3(-104f, SampleTerrainY(-104f, 158f, halfW, halfD, false) - 0.08f, 158f), -40f, 1.2f, nwRoot);

                // --- 2. NE Riverside & Windmill Village (78, 170) ---
                var neRoot = new GameObject("NE_WindmillVillage").transform;
                neRoot.SetParent(root, false);
                var neHouses = new (string id, int lv, int v, float dx, float dz, float yaw, float scale)[]
                {
                    ("B_GardenVilla",       2, 0, -5f,   5f,  -15f, 1.08f),
                    ("B_CornerCafe",        1, 0,  6f,   3f,   18f, 1.05f),
                    ("B_MushroomCottage",   3, 1,  1f,  11f,    4f, 1.06f),
                    ("B_StrawberryOrchard", 1, 0,-13f,  -4f,   10f, 1.05f),
                    ("B_WarmCanteen",       1, 0, 13f,  -4f,  -28f, 1.05f),
                    ("B_CozyBakery",        2, 2, -2f,  -6f,  165f, 1.02f),
                };
                foreach (var b in neHouses)
                {
                    float x = 78f + b.dx, z = 170f + b.dz;
                    float y = SampleTerrainY(x, z, halfW, halfD, false) - 0.16f;
                    PlaceVistaBuilding(catalog, b.id, b.lv, b.v, new Vector3(x, y, z), b.yaw, b.scale, neRoot);
                }
                var neProps = new (string id, float dx, float dz, float yaw, float scale)[]
                {
                    ("E_Prop_GardenGazebo",   0.5f,  0.5f, -15f, 1.08f),
                    ("E_Prop_CafeUmbrellaSet",8.5f, -1.5f,  25f, 1.05f),
                    ("E_Prop_WhiteFence",    -9.0f, -9.0f,  10f, 1.05f),
                    ("E_Prop_WhiteFence",    -5.5f, -9.5f,  10f, 1.05f),
                    ("E_Lamp_BellVintage",    2.0f, -2.5f,   0f, 1.08f),
                    ("E_Lamp_BellVintage",   -7.0f,  1.5f,  35f, 1.08f),
                    ("E_Flower_LavenderRow", -9.5f,  6.5f,  25f, 1.15f),
                    ("E_Flower_RoseBush",     9.0f,  7.5f,  45f, 1.15f),
                    ("E_Tree_RoundOak",     -17.0f,  9.5f,  40f, 1.32f),
                    ("E_Tree_PineTall",      16.0f, 11.0f, 120f, 1.36f),
                    ("E_Tree_AutumnMaple",   -8.0f, 16.0f,  85f, 1.28f),
                    ("E_Tree_SakuraBloom",   18.0f,  1.5f, 200f, 1.26f),
                };
                foreach (var p in neProps)
                {
                    float x = 78f + p.dx, z = 170f + p.dz;
                    float y = SampleTerrainY(x, z, halfW, halfD, false) - 0.16f;
                    PlaceVistaDecor(catalog, p.id, new Vector3(x, y, z), p.yaw, p.scale, neRoot, false);
                }

                // --- 3. East Valley Onsen Village & Lakeside Harbor (184, -14) ---
                var eRoot = new GameObject("East_ValleyHamlet").transform;
                eRoot.SetParent(root, false);
                var eHouses = new (string id, int lv, int v, float dx, float dz, float yaw, float scale)[]
                {
                    ("B_OnsenBathhouse", 2, 0,  0f,   4f, -85f, 1.08f),
                    ("B_CreamApartment", 2, 1,  4f,  12f, -72f, 1.05f),
                    ("B_TuanziWarehouse",1, 0,  6f,  -6f, -98f, 1.05f),
                    ("B_WheatFarm",      2, 1, -6f,  -9f, -60f, 1.05f),
                    ("B_CornerCafe",     2, 2, -6f,   8f, -90f, 1.04f),
                };
                foreach (var b in eHouses)
                {
                    float x = 184f + b.dx, z = -14f + b.dz;
                    float y = SampleTerrainY(x, z, halfW, halfD, false) - 0.16f;
                    PlaceVistaBuilding(catalog, b.id, b.lv, b.v, new Vector3(x, y, z), b.yaw, b.scale, eRoot);
                }
                var eProps = new (string id, float dx, float dz, float yaw, float scale)[]
                {
                    ("E_Lamp_WoodLantern",  -3.5f,  1.5f,   0f, 1.08f),
                    ("E_Lamp_WoodLantern",  -3.0f, -4.5f,  25f, 1.08f),
                    ("E_Prop_ParkBench",    -2.5f,  4.5f, -90f, 1.08f),
                    ("E_Tree_SakuraBloom",   11.5f,  8.5f,  15f, 1.32f),
                    ("E_Tree_AutumnMaple",   10.5f,-12.0f,  95f, 1.28f),
                    ("E_Tree_PineTall",     -12.0f, 12.5f, 160f, 1.35f),
                };
                foreach (var p in eProps)
                {
                    float x = 184f + p.dx, z = -14f + p.dz;
                    float y = SampleTerrainY(x, z, halfW, halfD, false) - 0.16f;
                    PlaceVistaDecor(catalog, p.id, new Vector3(x, y, z), p.yaw, p.scale, eRoot, false);
                }

                // Lakeside harbor boardwalk & sailboat at (216, 0.05, -122)
                BuildHarborAndSailboat(root, catalog, solidBuilder, new Vector3(216f, 0.05f, -122f));
                BuildCountryEntryRoads(root, catalog, halfW, halfD);

                // Pack4 village centerpieces in neighboring countryside hamlets
                PlaceVistaPack4Landmark("VillageStoneWellArch", new Vector3(-111f, SampleTerrainY(-111f, 169f, halfW, halfD, false) - 0.14f, 169f), 15f, 1.08f, nwRoot);
                PlaceVistaPack4Landmark("VillageNoticeGazebo",  new Vector3(  79f, SampleTerrainY(  79f, 164f, halfW, halfD, false) - 0.14f, 164f), -12f, 1.08f, neRoot);
                PlaceVistaPack4Landmark("VillageFlowerCart",    new Vector3( 181f, SampleTerrainY( 181f, -10f, halfW, halfD, false) - 0.14f, -10f), -75f, 1.08f, eRoot);
            }
            else
            {
                // MainMenu real-prefab countryside villages behind the Ferris Wheel grove
                var mmRoot = new GameObject("MainMenu_Villages").transform;
                mmRoot.SetParent(root, false);
                var mmItems = new (string id, int lv, int v, float x, float z, float yaw, float scale)[]
                {
                    ("B_MushroomCottage", 2, 0, -70f, 75f,  22f, 1.02f),
                    ("B_CozyBakery",      1, 0, -61f, 78f, -18f, 1.00f),
                    ("B_WheatFarm",       1, 0, -78f, 70f,  12f, 1.00f),
                    ("B_GardenVilla",     1, 1,  63f, 80f, -15f, 1.02f),
                    ("B_CornerCafe",      1, 0,  71f, 77f,  20f, 1.00f),
                    ("B_CozyBakery",      2, 1,  56f, 85f,  -8f, 0.98f),
                };
                foreach (var b in mmItems)
                {
                    float y = SampleTerrainY(b.x, b.z, halfW, halfD, true) - 0.16f;
                    PlaceVistaBuilding(catalog, b.id, b.lv, b.v, new Vector3(b.x, y, b.z), b.yaw, b.scale, mmRoot);
                }
                PlaceVistaDecor(catalog, "E_Prop_GardenGazebo", new Vector3(64f, SampleTerrainY(64f, 73f, halfW, halfD, true) - 0.15f, 73f), 15f, 1.0f, mmRoot, false);
                PlaceVistaDecor(catalog, "E_Prop_WhiteFence", new Vector3(-66f, SampleTerrainY(-66f, 70f, halfW, halfD, true) - 0.15f, 70f), 15f, 1.0f, mmRoot, false);
            }
        }

        private static void BuildHarborAndSailboat(
            Transform parent, GridBuildingCatalogSO catalog, ColoredMeshBuilder solid, Vector3 pos)
        {
            // Real boardwalk tiles extending over the shimmering SE lake
            Vector3 fwd = Quaternion.Euler(0f, -35f, 0f) * Vector3.forward;
            for (int k = 0; k < 4; k++)
            {
                Vector3 tilePos = pos + fwd * (k * 2.0f) + Vector3.up * 0.12f;
                PlaceVistaDecor(catalog, "E_Road_Boardwalk_Straight", tilePos, -35f, 1.15f, parent, false);
            }
            PlaceVistaDecor(catalog, "E_Lamp_WoodLantern", pos + fwd * 5.8f + Vector3.up * 0.18f, -35f, 1.1f, parent, false);
            PlaceVistaDecor(catalog, "E_Prop_ParkBench", pos + fwd * 1.6f + new Vector3(1.1f, 0.18f, 0f), 55f, 1.05f, parent, false);
            PlaceVistaDecor(catalog, "E_Tree_WeepingWillow", pos + new Vector3(-4.5f, 0f, 3.5f), 40f, 1.25f, parent, false);
            PlaceVistaAnimal("N_Farm_Duck", pos + fwd * 7.2f + new Vector3(-2.5f, 0.02f, -1.5f), 115f, 1.3f, parent);

            // Sculpted multi-part wooden sailboat floating on the lake
            Vector3 boat = pos + new Vector3(14f, 0.12f, -12f);
            Quaternion q = Quaternion.Euler(0f, 28f, 0f);
            Color hullRed = Hex("#D86C58");
            Color deckOak = Hex("#B88252");
            Color mastWood = Hex("#7A4E2D");
            Color cream = Hex("#FFF4E2");
            Color sailCol = Hex("#FFF9F0");
            solid.AddBox(boat + Vector3.up * 0.25f, new Vector3(1.9f, 0.65f, 4.0f), q, hullRed);
            solid.AddBox(boat + q * new Vector3(0f, 0.28f, 2.2f), new Vector3(1.1f, 0.58f, 1.2f), q * Quaternion.Euler(0f, 45f, 0f), hullRed);
            solid.AddBox(boat + Vector3.up * 0.62f, new Vector3(1.65f, 0.12f, 3.6f), q, deckOak);
            solid.AddBox(boat + q * new Vector3(0f, 1.05f, -0.7f), new Vector3(1.15f, 0.85f, 1.5f), q, cream);
            solid.AddBox(boat + Vector3.up * 2.65f, new Vector3(0.16f, 4.4f, 0.16f), q, mastWood);
            solid.AddBox(boat + q * new Vector3(0f, 1.65f, -0.95f), new Vector3(0.12f, 0.12f, 2.4f), q, mastWood);
            solid.AddBox(boat + q * new Vector3(0.14f, 3.0f, -0.75f), new Vector3(0.08f, 2.55f, 1.95f), q, sailCol);
        }

        private static void BuildCountryEntryRoads(Transform parent, GridBuildingCatalogSO catalog, float halfW, float halfD)
        {
            // The paths themselves are shaded directly on the rolling terrain in CozyLandscape.
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 8; i++)
            {
                float d = 3f + i * 12f;
                float x = TrailX(d, side) + side * 3.1f;
                float z = -halfD - d;
                float y = SampleTerrainY(x, z, halfW, halfD, false);
                PlaceVistaDecor(catalog, "E_Lamp_WoodLantern", new Vector3(x, y - 0.2f, z), 0, 1.05f, parent, false);
            }
        }

        private static void BuildRealPrefabForests(
            Transform vistaRoot, GridBuildingCatalogSO catalog, float halfW, float halfD, bool isMainMenu)
        {
            if (catalog == null) return;
            var forestRoot = new GameObject("Real_PrefabForestGroves").transform;
            forestRoot.SetParent(vistaRoot, false);

            var rng = new System.Random(202612);
            string[] species =
            {
                "E_Tree_RoundOak", "E_Tree_PineTall", "E_Tree_SakuraBloom",
                "E_Tree_AutumnMaple", "E_Tree_CypressSlim", "E_Tree_AppleFruit"
            };

            int groveCount = isMainMenu ? 18 : 68;
            float minDist = isMainMenu ? 16f : 28f;
            float maxDist = isMainMenu ? 118f : 225f;

            for (int g = 0; g < groveCount; g++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                // The southern hills have dedicated woodland batches and lake planting.
                if (Mathf.Sin(ang) < -0.52f && rng.NextDouble() < 0.78) ang = -ang;

                float dist = Mathf.Lerp(minDist, maxDist, (float)rng.NextDouble());
                float gx = Mathf.Cos(ang) * (halfW + dist);
                float gz = Mathf.Sin(ang) * (halfD + dist);

                // Keep off river exit, lake, waterfall massif & all 3 villages
                if (!isMainMenu && gz < -72f && gx > 120f) continue;
                if (!isMainMenu && Vector2.Distance(new Vector2(gx, gz), new Vector2(-56f, 146f)) < 38f) continue;
                if (!isMainMenu && Vector2.Distance(new Vector2(gx, gz), new Vector2(-112f, 168f)) < 30f) continue;
                if (!isMainMenu && Vector2.Distance(new Vector2(gx, gz), new Vector2(78f, 170f)) < 30f) continue;
                if (!isMainMenu && Vector2.Distance(new Vector2(gx, gz), new Vector2(184f, -14f)) < 30f) continue;
                if (isMainMenu && Vector2.Distance(new Vector2(gx, gz), new Vector2(-68f, 76f)) < 19f) continue;
                if (isMainMenu && Vector2.Distance(new Vector2(gx, gz), new Vector2(64f, 80f)) < 19f) continue;

                int treesInGrove = isMainMenu ? (2 + (g % 2)) : (3 + (g % 3));
                for (int t = 0; t < treesInGrove; t++)
                {
                    float ta = (t / (float)treesInGrove) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.7f;
                    float tr = t == 0 ? 0f : 3.2f + (float)rng.NextDouble() * 4.8f;
                    float x = gx + Mathf.Cos(ta) * tr;
                    float z = gz + Mathf.Sin(ta) * tr;
                    float y = SampleTerrainY(x, z, halfW, halfD, isMainMenu);
                    if (y > 21f || (!isMainMenu && (Reserved(x, z) || (Mathf.Abs(x) < 152 && Mathf.Abs(z) < 128)))) continue;

                    string id = species[(g + t * 2) % species.Length];
                    if (t == treesInGrove - 1 && rng.NextDouble() < 0.28) id = "E_Bush_BerryShrub";
                    float scale = (dist > 110f ? 1.32f : 1.12f) + (float)rng.NextDouble() * 0.52f;
                    float yaw = (float)rng.NextDouble() * 360f;
                    PlaceVistaDecor(catalog, id, new Vector3(x, y - 0.35f, z), yaw, scale, forestRoot, castShadows: false);
                }
            }
        }

        private static Transform CreateWindmill(Transform parent, Vector3 pos, float yaw, Material softLit, Material glowMat, int idx)
        {
            var root = new GameObject($"Scenic_Windmill_{idx + 1}").transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);

            var bodyBuilder = new ColoredMeshBuilder();
            Color stone = Hex("#9E988F");
            Color stoneDark = Hex("#7B766E");
            Color cream = Hex("#FFF5E2");
            Color wood = Hex("#8C5A35");
            Color woodDark = Hex("#633D22");
            Color roof = Hex("#D85E49");
            Color roofTrim = Hex("#A94433");
            Color gold = Hex("#F2C258");

            // Octagonal stone base plinth + steps
            bodyBuilder.AddTaperedCylinder(new Vector3(0f, 1.3f, 0f), 3.35f, 2.85f, 2.6f, stone);
            bodyBuilder.AddBox(new Vector3(0f, 0.28f, -3.35f), new Vector3(2.2f, 0.56f, 1.35f), Quaternion.identity, stoneDark);
            bodyBuilder.AddBox(new Vector3(0f, 0.65f, -2.90f), new Vector3(1.8f, 0.52f, 0.90f), Quaternion.identity, stone);

            // Arched timber door & stone lintel
            bodyBuilder.AddBox(new Vector3(0f, 1.85f, -2.62f), new Vector3(1.38f, 2.15f, 0.36f), Quaternion.identity, stoneDark);
            bodyBuilder.AddBox(new Vector3(0f, 1.75f, -2.68f), new Vector3(1.06f, 1.90f, 0.38f), Quaternion.identity, woodDark);

            // Tapered cream-plaster tower + timber structural belt rings
            bodyBuilder.AddTaperedCylinder(new Vector3(0f, 6.9f, 0f), 2.75f, 1.85f, 8.8f, cream);
            bodyBuilder.AddTaperedCylinder(new Vector3(0f, 2.65f, 0f), 2.90f, 2.85f, 0.34f, wood);
            bodyBuilder.AddTaperedCylinder(new Vector3(0f, 6.20f, 0f), 2.52f, 2.44f, 0.30f, wood);

            // Overhanging wrap-around timber balcony deck & railing posts
            bodyBuilder.AddTaperedCylinder(new Vector3(0f, 7.65f, 0f), 2.95f, 3.05f, 0.36f, wood);
            for (int p = 0; p < 12; p++)
            {
                float a = (p / 12f) * Mathf.PI * 2f;
                float rx = Mathf.Cos(a) * 2.82f;
                float rz = Mathf.Sin(a) * 2.82f;
                bodyBuilder.AddBox(new Vector3(rx, 8.22f, rz), new Vector3(0.16f, 0.92f, 0.16f), Quaternion.identity, woodDark);
                float nextA = ((p + 1) / 12f) * Mathf.PI * 2f;
                Vector3 mid = new Vector3((rx + Mathf.Cos(nextA) * 2.82f) * 0.5f, 8.62f, (rz + Mathf.Sin(nextA) * 2.82f) * 0.5f);
                bodyBuilder.AddBox(mid, new Vector3(1.52f, 0.13f, 0.16f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg - 75f, 0f), wood);
            }

            // Terracotta roof eave collar + conical tiled roof + axle dormer + golden finial
            bodyBuilder.AddTaperedCylinder(new Vector3(0f, 11.2f, 0f), 2.58f, 2.30f, 0.42f, roofTrim);
            bodyBuilder.AddOctaCone(new Vector3(0f, 11.35f, 0f), 2.52f, 3.65f, roof);
            bodyBuilder.AddTaperedCylinder(new Vector3(0f, 15.1f, 0f), 0.24f, 0.08f, 0.72f, gold);
            bodyBuilder.AddBox(new Vector3(0f, 10.15f, -2.05f), new Vector3(1.02f, 1.02f, 1.45f), Quaternion.identity, wood);
            bodyBuilder.AddPitchedRoof(new Vector3(0f, 10.66f, -2.05f), 1.24f, 1.62f, 0.62f, Quaternion.identity, roof);

            // Recessed window timber frames front & sides
            bodyBuilder.AddBox(new Vector3(0f, 4.9f, -2.38f), new Vector3(1.22f, 1.42f, 0.28f), Quaternion.identity, wood);
            bodyBuilder.AddBox(new Vector3(2.34f, 4.9f, 0f), new Vector3(0.28f, 1.32f, 1.15f), Quaternion.identity, wood);
            bodyBuilder.AddBox(new Vector3(-2.34f, 4.9f, 0f), new Vector3(0.28f, 1.32f, 1.15f), Quaternion.identity, wood);

            var bodyMesh = PersistMesh($"{MeshFolder}/Scenic_WindmillBody_{idx}.asset", bodyBuilder.ToMesh("WindmillBody"));
            CreateVisualObj("Tower", bodyMesh, softLit, root, false, true);

            // Framed glowing cottage windows on front & sides
            var winBuilder = new ColoredMeshBuilder();
            winBuilder.AddBox(new Vector3(0f, 4.9f, -2.44f), new Vector3(0.88f, 1.08f, 0.22f), Quaternion.identity, Color.white);
            winBuilder.AddBox(new Vector3(2.40f, 4.9f, 0f), new Vector3(0.22f, 0.98f, 0.82f), Quaternion.identity, Color.white);
            winBuilder.AddBox(new Vector3(-2.40f, 4.9f, 0f), new Vector3(0.22f, 0.98f, 0.82f), Quaternion.identity, Color.white);
            var winMesh = PersistMesh($"{MeshFolder}/Scenic_WindmillWindow_{idx}.asset", winBuilder.ToMesh("WindmillWindow"));
            CreateVisualObj("WindowGlow", winMesh, glowMat, root, false, false);

            // Detailed 4-blade timber lattice sail rotor
            var rotorGo = new GameObject("WindmillBlades");
            rotorGo.transform.SetParent(root, false);
            rotorGo.transform.localPosition = new Vector3(0f, 10.15f, -2.75f);

            var sailBuilder = new ColoredMeshBuilder();
            Color sailCol = Hex("#FFF9EE");
            sailBuilder.AddTaperedCylinder(Vector3.zero, 0.42f, 0.28f, 0.65f, gold);
            for (int b = 0; b < 4; b++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, b * 90f);
                Quaternion cant = q * Quaternion.Euler(0f, 10f, 0f);
                // Main spar + outer frame
                sailBuilder.AddBox(q * new Vector3(0f, 3.65f, 0f), new Vector3(0.24f, 7.3f, 0.18f), q, woodDark);
                sailBuilder.AddBox(cant * new Vector3(0.75f, 4.25f, 0.04f), new Vector3(1.25f, 5.1f, 0.06f), cant, sailCol);
                // Cross-lattice ribs
                for (int r = 0; r < 5; r++)
                {
                    float ry = 1.95f + r * 1.15f;
                    sailBuilder.AddBox(cant * new Vector3(0.75f, ry, 0.08f), new Vector3(1.38f, 0.10f, 0.10f), cant, wood);
                }
                sailBuilder.AddBox(cant * new Vector3(1.40f, 4.25f, 0.08f), new Vector3(0.10f, 5.15f, 0.10f), cant, wood);
            }
            var sailMesh = PersistMesh($"{MeshFolder}/Scenic_WindmillBlades_{idx}.asset", sailBuilder.ToMesh("WindmillBlades"));
            CreateVisualObj("BladesMesh", sailMesh, softLit, rotorGo.transform, false, true);

            return rotorGo.transform;
        }

        private static void PlacePerimeterTreesAndShrubs(
            Transform parent, float planeHalfW, float planeHalfD, GridBuildingCatalogSO catalog, bool isMainMenu)
        {
            if (catalog == null) return;
            var root = new GameObject("Perimeter_NaturalBorder").transform;
            root.SetParent(parent, false);

            var rng = new System.Random(202699);
            string[] tallTrees = { "E_Tree_RoundOak", "E_Tree_PineTall", "E_Tree_SakuraBloom", "E_Tree_AutumnMaple", "E_Tree_AppleFruit" };
            string[] lowShrubs = { "E_Bush_BerryShrub", "E_Bush_FernClover", "E_Flower_RoseBush", "E_Terrain_MossyRock" };

            int target = isMainMenu ? 22 : 56;
            float innerZ = planeHalfD - 8f;
            for (int i = 0; i < target; i++)
            {
                float ang = (i / (float)target) * Mathf.PI * 2f + (float)(rng.NextDouble() - 0.5) * 0.1f;
                float cs = Mathf.Cos(ang);
                float sn = Mathf.Sin(ang);
                float sBox = Mathf.Min(
                    Mathf.Abs(cs) > 1e-4f ? (planeHalfW - 2.5f) / Mathf.Abs(cs) : 1e6f,
                    Mathf.Abs(sn) > 1e-4f ? (planeHalfD - 2.5f) / Mathf.Abs(sn) : 1e6f);
                float x = cs * sBox;
                float z = sn * sBox;

                // Skip NW waterfall pool & SE river exit
                if (!isMainMenu && Vector2.Distance(new Vector2(x, z), new Vector2(-56f, 124f)) < 20f) continue;
                if (!isMainMenu && z < -68f && x > 118f) continue;

                if (!isMainMenu && Reserved(x,z)) continue;
                bool southSide = z < -innerZ * 0.72f;
                string id = southSide
                    ? lowShrubs[i % lowShrubs.Length]
                    : (i % 3 == 0 ? lowShrubs[i % lowShrubs.Length] : tallTrees[i % tallTrees.Length]);

                PlaceVistaDecor(catalog, id, new Vector3(x, -0.04f, z), (float)rng.NextDouble() * 360f,
                    southSide ? 1.0f : 1.05f + (float)rng.NextDouble() * 0.35f, root, castShadows: false);
            }
        }

        // -------------------------------------------------------------------
        // Helpers & Procedural Low-Poly Mesh Builder
        // -------------------------------------------------------------------

        private static GameObject CreateVisualObj(
            string name, Mesh mesh, Material mat, Transform parent, bool castShadows, bool receiveShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = receiveShadows;
            go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            return go;
        }

        private static void PlacePrefabIfFound(
            GridBuildingCatalogSO catalog, string decorId, Vector3 pos, float yaw, float scale, Transform parent)
        {
            if (catalog == null) return;
            var def = catalog.FindDecoration(decorId);
            if (def == null || def.prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(def.prefab, parent);
            PrepareVistaInstance(go, pos, yaw, scale, castShadows: true);
        }

        private static void PlaceVistaDecor(
            GridBuildingCatalogSO catalog, string decorId, Vector3 pos, float yaw, float scale, Transform parent, bool castShadows)
        {
            if (catalog == null) return;
            var def = catalog.FindDecoration(decorId);
            if (def == null || def.prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(def.prefab, parent);
            PrepareVistaInstance(go, pos, yaw, scale, castShadows);
        }

        private static void PlaceVistaBuilding(
            GridBuildingCatalogSO catalog, string buildingId, int level, int variant, Vector3 pos, float yaw, float scale, Transform parent)
        {
            if (catalog == null) return;
            var def = catalog.FindBuilding(buildingId);
            if (def == null) return;
            GameObject prefab = def.GetPrefab(level, variant) ?? def.GetPrefab(level, 0) ?? def.GetPrefab(1, 0);
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            PrepareVistaInstance(go, pos, yaw, scale, castShadows: false);
        }

        private static void PlaceVistaAnimal(
            string animalId, Vector3 pos, float yaw, float scale, Transform parent)
        {
            string path = $"Assets/_Project/Prefabs/Animals/{animalId}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            PrepareVistaInstance(go, pos, yaw, scale, castShadows: false);
        }

        private static void PlaceVistaPack4Landmark(
            string landmarkId, Vector3 pos, float yaw, float scale, Transform parent)
        {
            string path = $"{Pack4InteriorAssetBuilder.LandmarksDir}/P4_{landmarkId}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            PrepareVistaInstance(go, pos, yaw, scale, castShadows: true);
        }

        private static void PrepareVistaInstance(GameObject go, Vector3 pos, float yaw, float scale, bool castShadows)
        {
            if (go == null) return;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            if (!go.name.StartsWith("Vista_", StringComparison.Ordinal))
                go.name = "Vista_" + go.name;

            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                if (col != null) Object.DestroyImmediate(col);
            foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true))
                if (rb != null) Object.DestroyImmediate(rb);
            foreach (var obs in go.GetComponentsInChildren<NavMeshObstacle>(true))
                if (obs != null) Object.DestroyImmediate(obs);
            foreach (var vol in go.GetComponentsInChildren<NavMeshModifierVolume>(true))
                if (vol != null) Object.DestroyImmediate(vol);

            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            foreach (var tr in go.GetComponentsInChildren<Transform>(true))
            {
                if (tr != null && tr.name.StartsWith("E_Lamp_", StringComparison.Ordinal))
                    tr.name = "Vista_" + tr.name;
            }

            var mod = go.GetComponent<NavMeshModifier>() ?? go.AddComponent<NavMeshModifier>();
            mod.ignoreFromBuild = true;
            mod.applyToChildren = true;

            if (Mathf.Abs(pos.x) <= 148f && Mathf.Abs(pos.z) <= 124f)
            {
                AddPlayableVistaNavigationAndColliders(go, Mathf.Max(0.1f, scale));
            }
        }

        private static void AddPlayableVistaNavigationAndColliders(GameObject go, float scale)
        {
            string goName = go.name ?? string.Empty;
            bool isGroundFlowerPatch = goName.Contains("Flower") && !goName.Contains("Cart") && !goName.Contains("Arch") && !goName.Contains("Pot");
            if (goName.Contains("Pond") || goName.Contains("Stream") || goName.Contains("Water") ||
                goName.Contains("Grass") || isGroundFlowerPatch || goName.Contains("Road"))
            {
                return;
            }

            if (!TryComputeVistaLocalBounds(go.transform, out Bounds localBounds))
                return;

            float invScale = 1f / Mathf.Max(0.1f, scale);
            float minY = -0.60f * invScale;

            if (goName.Contains("BrookBridge") || goName.Contains("Bridge"))
            {
                var parentMod = go.GetComponent<NavMeshModifier>();
                if (parentMod != null)
                {
                    parentMod.applyToChildren = false;
                }

                bool spanAlongZ = localBounds.size.z >= localBounds.size.x;
                float deckW = spanAlongZ ? localBounds.size.x : localBounds.size.z;
                float deckL = spanAlongZ ? localBounds.size.z : localBounds.size.x;
                float halfOffset = Mathf.Max(0.55f * invScale, deckW * 0.5f - 0.14f * invScale);
                float railW = 0.28f * invScale;
                float topH = Mathf.Max(2.2f * invScale, localBounds.max.y);
                float totalH = topH - minY;

                for (int s = -1; s <= 1; s += 2)
                {
                    var rail = new GameObject(s < 0 ? "NavPier_L" : "NavPier_R");
                    rail.transform.SetParent(go.transform, false);
                    rail.transform.localPosition = spanAlongZ
                        ? new Vector3(localBounds.center.x + s * halfOffset, 0f, localBounds.center.z)
                        : new Vector3(localBounds.center.x, 0f, localBounds.center.z + s * halfOffset);

                    var vol = rail.AddComponent<NavMeshModifierVolume>();
                    vol.area = GridConstants.NotWalkableAreaIndex;
                    vol.center = new Vector3(0f, minY + totalH * 0.5f, 0f);
                    vol.size = spanAlongZ ? new Vector3(railW, totalH, deckL) : new Vector3(deckL, totalH, railW);

                    var box = rail.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, topH * 0.5f, 0f);
                    box.size = spanAlongZ ? new Vector3(railW, topH, deckL) : new Vector3(deckL, topH, railW);
                }

                // Walkable bridge deck surface so agents cross rivers instead of hitting a solid block (P0-08)
                var deck = new GameObject("BridgeWalkDeck");
                deck.transform.SetParent(go.transform, false);
                deck.transform.localPosition = new Vector3(localBounds.center.x, 0f, localBounds.center.z);
                var deckBox = deck.AddComponent<BoxCollider>();
                deckBox.center = new Vector3(0f, Mathf.Max(0.06f * invScale, localBounds.min.y + 0.08f * invScale), 0f);
                deckBox.size = spanAlongZ
                    ? new Vector3(Mathf.Max(0.8f * invScale, deckW - railW * 2.2f), 0.16f * invScale, deckL + 0.5f * invScale)
                    : new Vector3(deckL + 0.5f * invScale, 0.16f * invScale, Mathf.Max(0.8f * invScale, deckW - railW * 2.2f));
                var deckMod = deck.AddComponent<NavMeshModifier>();
                deckMod.ignoreFromBuild = false;
                deckMod.overrideArea = true;
                deckMod.area = 0; // Walkable
                return;
            }

            if (goName.Contains("VillageClockArchway"))
            {
                float halfPierOffset = Mathf.Max(1.45f, localBounds.extents.x - 0.55f);
                float pierW = 1.15f;
                float pierD = Mathf.Max(1.0f, localBounds.size.z + 0.16f);
                float topH = Mathf.Max(3.0f * invScale, localBounds.max.y);
                float totalH = topH - minY;

                for (int s = -1; s <= 1; s += 2)
                {
                    var pier = new GameObject(s < 0 ? "NavPier_L" : "NavPier_R");
                    pier.transform.SetParent(go.transform, false);
                    pier.transform.localPosition = new Vector3(s * halfPierOffset, 0f, localBounds.center.z);

                    var vol = pier.AddComponent<NavMeshModifierVolume>();
                    vol.area = GridConstants.NotWalkableAreaIndex;
                    vol.center = new Vector3(0f, minY + totalH * 0.5f, 0f);
                    vol.size = new Vector3(pierW, totalH, pierD);

                    var box = pier.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, topH * 0.5f, 0f);
                    box.size = new Vector3(pierW, topH, pierD);
                }
                return;
            }

            if (localBounds.size.x < 0.35f || localBounds.size.z < 0.35f || localBounds.size.y < 0.35f)
                return;

            bool isTree = goName.Contains("Tree") || goName.Contains("Pine") ||
                          goName.Contains("Oak") || goName.Contains("Sakura");
            float xzFactor = isTree ? 0.42f : 0.88f;
            float sizeX = Mathf.Max(0.45f * invScale, localBounds.size.x * xzFactor + (isTree ? 0f : 0.10f * invScale));
            float sizeZ = Mathf.Max(0.45f * invScale, localBounds.size.z * xzFactor + (isTree ? 0f : 0.10f * invScale));
            float topY = Mathf.Max(1.80f * invScale, localBounds.max.y);
            float navH = topY - minY;

            var navVol = go.AddComponent<NavMeshModifierVolume>();
            navVol.area = GridConstants.NotWalkableAreaIndex;
            navVol.center = new Vector3(localBounds.center.x, minY + navH * 0.5f, localBounds.center.z);
            navVol.size = new Vector3(sizeX, navH, sizeZ);

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(localBounds.center.x, topY * 0.5f, localBounds.center.z);
            col.size = new Vector3(sizeX, topY, sizeZ);
        }

        private static bool TryComputeVistaLocalBounds(Transform root, out Bounds localBounds)
        {
            localBounds = default;
            bool any = false;
            Matrix4x4 rootInv = root.worldToLocalMatrix;
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                var mf = filters[i];
                if (mf == null || mf.sharedMesh == null) continue;
                var r = mf.GetComponent<Renderer>();
                if (r != null && !r.enabled) continue;
                Bounds b = mf.sharedMesh.bounds;
                Matrix4x4 toRoot = rootInv * mf.transform.localToWorldMatrix;
                for (int cx = -1; cx <= 1; cx += 2)
                for (int cy = -1; cy <= 1; cy += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                {
                    Vector3 pt = toRoot.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(cx, cy, cz)));
                    if (!any)
                    {
                        localBounds = new Bounds(pt, Vector3.zero);
                        any = true;
                    }
                    else
                    {
                        localBounds.Encapsulate(pt);
                    }
                }
            }
            return any;
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static Color Hex(string html) => ColorUtility.TryParseHtmlString(html, out var c) ? c : Color.white;

        private static void EnsureFolder(string assetPath)
        {
            string dir = System.IO.Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(dir) || AssetDatabase.IsValidFolder(dir)) return;
            string[] parts = dir.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Mesh PersistMesh(string assetPath, Mesh generated)
        {
            EnsureFolder(assetPath);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(generated, assetPath);
                return generated;
            }
            existing.Clear();
            existing.indexFormat = generated.indexFormat;
            existing.SetVertices(generated.vertices);
            existing.SetNormals(generated.normals);
            existing.SetUVs(0, generated.uv);
            existing.SetColors(generated.colors);
            existing.SetTriangles(generated.triangles, 0);
            existing.RecalculateBounds();
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(generated);
            return existing;
        }

        private sealed partial class ColoredMeshBuilder
        {
            private readonly List<Vector3> _verts = new List<Vector3>(2048);
            private readonly List<Vector3> _norms = new List<Vector3>(2048);
            private readonly List<Vector2> _uvs = new List<Vector2>(2048);
            private readonly List<Color> _cols = new List<Color>(2048);
            private readonly List<int> _tris = new List<int>(4096);

            public int VertexCount => _verts.Count;

            public void AddBox(Vector3 center, Vector3 size, Quaternion rot, Color col)
            {
                Vector3 h = size * 0.5f;
                Vector3[] corners =
                {
                    new Vector3(-h.x, -h.y, -h.z), new Vector3( h.x, -h.y, -h.z),
                    new Vector3( h.x,  h.y, -h.z), new Vector3(-h.x,  h.y, -h.z),
                    new Vector3(-h.x, -h.y,  h.z), new Vector3( h.x, -h.y,  h.z),
                    new Vector3( h.x,  h.y,  h.z), new Vector3(-h.x,  h.y,  h.z),
                };
                for (int i = 0; i < 8; i++) corners[i] = center + rot * corners[i];

                AddQuad(corners[0], corners[3], corners[2], corners[1], col); // -Z
                AddQuad(corners[5], corners[6], corners[7], corners[4], col); // +Z
                AddQuad(corners[4], corners[7], corners[3], corners[0], col); // -X
                AddQuad(corners[1], corners[2], corners[6], corners[5], col); // +X
                AddQuad(corners[3], corners[7], corners[6], corners[2], col); // +Y
                AddQuad(corners[4], corners[0], corners[1], corners[5], col); // -Y
            }

            public void AddPitchedRoof(Vector3 baseCenter, float w, float d, float h, Quaternion rot, Color col)
            {
                float hw = w * 0.5f, hd = d * 0.5f;
                Vector3 fl = baseCenter + rot * new Vector3(-hw, 0f, -hd);
                Vector3 fr = baseCenter + rot * new Vector3(hw, 0f, -hd);
                Vector3 bl = baseCenter + rot * new Vector3(-hw, 0f, hd);
                Vector3 br = baseCenter + rot * new Vector3(hw, 0f, hd);
                Vector3 rL = baseCenter + rot * new Vector3(-hw, h, 0f);
                Vector3 rR = baseCenter + rot * new Vector3(hw, h, 0f);

                AddQuad(fl, rL, rR, fr, col);
                AddQuad(br, rR, rL, bl, col);
                AddTri(fl, bl, rL, col);
                AddTri(fr, rR, br, col);
            }

            public void AddOctaCone(Vector3 baseCenter, float radius, float height, Color col)
            {
                const int sides = 8;
                Vector3 tip = baseCenter + Vector3.up * height;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = (i / (float)sides) * Mathf.PI * 2f;
                    float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                    Vector3 p0 = baseCenter + new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                    Vector3 p1 = baseCenter + new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                    AddTri(p0, tip, p1, col);
                }
            }

            public void AddTaperedCylinder(Vector3 center, float bottomRadius, float topRadius, float height, Color col)
            {
                const int sides = 10;
                float hy = height * 0.5f;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = (i / (float)sides) * Mathf.PI * 2f;
                    float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                    Vector3 b0 = center + new Vector3(Mathf.Cos(a0) * bottomRadius, -hy, Mathf.Sin(a0) * bottomRadius);
                    Vector3 b1 = center + new Vector3(Mathf.Cos(a1) * bottomRadius, -hy, Mathf.Sin(a1) * bottomRadius);
                    Vector3 t0 = center + new Vector3(Mathf.Cos(a0) * topRadius, hy, Mathf.Sin(a0) * topRadius);
                    Vector3 t1 = center + new Vector3(Mathf.Cos(a1) * topRadius, hy, Mathf.Sin(a1) * topRadius);
                    AddQuad(b0, t0, t1, b1, col);
                }
            }

            public void AddIcoSphere(Vector3 center, float radius, Color col)
            {
                const float t = 1.61803399f;
                Vector3[] v =
                {
                    new Vector3(-1, t, 0).normalized, new Vector3(1, t, 0).normalized,
                    new Vector3(-1,-t, 0).normalized, new Vector3(1,-t, 0).normalized,
                    new Vector3(0,-1, t).normalized, new Vector3(0, 1, t).normalized,
                    new Vector3(0,-1,-t).normalized, new Vector3(0, 1,-t).normalized,
                    new Vector3( t, 0,-1).normalized, new Vector3( t, 0, 1).normalized,
                    new Vector3(-t, 0,-1).normalized, new Vector3(-t, 0, 1).normalized,
                };
                int[] f =
                {
                    0,11,5,  0,5,1,   0,1,7,   0,7,10,  0,10,11,
                    1,5,9,   5,11,4,  11,10,2, 10,7,6,  7,1,8,
                    3,9,4,   3,4,2,   3,2,6,   3,6,8,   3,8,9,
                    4,9,5,   2,4,11,  6,2,10,  8,6,7,   9,8,1
                };
                for (int i = 0; i < f.Length; i += 3)
                {
                    AddTri(center + v[f[i]] * radius, center + v[f[i + 1]] * radius, center + v[f[i + 2]] * radius, col);
                }
            }

            private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
            {
                AddTri(a, b, c, col);
                AddTri(a, c, d, col);
            }

            private void AddTri(Vector3 a, Vector3 b, Vector3 c, Color col)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-8f) return;
                n.Normalize();
                int idx = _verts.Count;
                _verts.Add(a); _verts.Add(b); _verts.Add(c);
                _norms.Add(n); _norms.Add(n); _norms.Add(n);
                _uvs.Add(new Vector2(0.5f, 0.5f)); _uvs.Add(new Vector2(0.5f, 0.5f)); _uvs.Add(new Vector2(0.5f, 0.5f));
                _cols.Add(col); _cols.Add(col); _cols.Add(col);
                _tris.Add(idx); _tris.Add(idx + 1); _tris.Add(idx + 2);
            }

            public Mesh ToMesh(string meshName)
            {
                var m = new Mesh { name = meshName };
                if (_verts.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(_verts);
                m.SetNormals(_norms);
                m.SetUVs(0, _uvs);
                m.SetColors(_cols);
                m.SetTriangles(_tris, 0);
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
