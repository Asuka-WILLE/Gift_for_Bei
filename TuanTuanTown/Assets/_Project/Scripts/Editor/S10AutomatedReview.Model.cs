using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        public static void ReviewModel()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../ReviewCaptures/Round"));
            Directory.CreateDirectory(folder);
            var cam = new GameObject("Lookdev").AddComponent<UnityEngine.Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.83f, .933f, .895f);
            var sun = new GameObject("Key").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(36, -29, 0);
            sun.intensity = 1.19f;
            RenderSettings.sun = sun;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/PF_Tuanzi_Base.prefab");
            var roots = new GameObject[4];
            var faces = new TuanziExpressionController[4];
            for (int i = 0; i < 4; i++)
            {
                var root = roots[i] = Object.Instantiate(prefab);
                var expr = faces[i] = root.GetComponentInChildren<TuanziExpressionController>();
                expr.AutoBindRenderers();
                expr.ApplyAll();
                expr.SetExpression(TuanziExpressionController.TuanziExpression.Default);
                expr.SetDeform(0, 0, 0);
                foreach (var sk in new[] { expr.BodyRenderer, expr.FaceDecalRenderer })
                {
                    Require(sk && sk.sharedMesh && sk.bones.All(b => b) && sk.sharedMaterial, "Missing skinned mesh, bone or material");
                    foreach(var key in new[] { "Squash", "Stretch", "CheekPuff" })
                        Require(sk.sharedMesh.GetBlendShapeIndex(key) >= 0, "Missing "+key);
                }
            }
            var face = faces[0].FaceDecalRenderer;
            var mesh = new Mesh();
            face.BakeMesh(mesh);
            float front = face.transform.TransformPoint(mesh.bounds.center).z > 0 ? 180 : 0;
            Object.DestroyImmediate(mesh);
            void Shot(string name, float pitch, params float[] angles)
            {
                cam.transform.rotation = Quaternion.Euler(pitch, 0, 0);
                cam.transform.position = Vector3.up*.565f - cam.transform.forward*5;
                for (int i = 0; i < 4; i++)
                {
                    roots[i].transform.position = Vector3.right*((i-1.5f)*.977f);
                    roots[i].transform.rotation = Quaternion.Euler(0, front+angles[i], 0);
                }
                cam.orthographicSize = 1.122f;
                Capture(cam, Path.Combine(folder, name+".png"));
            }
            Shot("Views", 0, 0, 34, 90, 180);
            Shot("Town", 31, 0, 17, 42, 73);
            for (int j = 0; j < 2; j++)
            {
                for (int i = 0; i < 4; i++)
                    faces[i].SetExpression((TuanziExpressionController.TuanziExpression)(4*j+i));
                Shot("Faces"+j, 9, 0, 0, 0, 0);
            }
            var catalog = AssetDatabase.LoadAssetAtPath<TuanziProfessionCatalogSO>(
                "Assets/_Project/ScriptableObjects/TuanziProfessionCatalog_S9.asset");
            Require(catalog, "Missing profession catalog");
            var jobs = new[] { TuanziProfessionId.Farmer, TuanziProfessionId.Chef,
                TuanziProfessionId.Mayor, TuanziProfessionId.Postman };
            foreach (var root in roots)
            {
                var wear = root.GetComponent<TuanziWardrobe>() ?? root.AddComponent<TuanziWardrobe>();
                wear.EnsureInitialized(root.GetComponentInChildren<TuanziVisualFacade>(), catalog);
            }
            for (int i = 0; i < roots.Length; i++)
            {
                faces[i].SetExpression((TuanziExpressionController.TuanziExpression)(i % 2));
                roots[i].GetComponent<TuanziWardrobe>().EquipProfession(jobs[i], true);
            }
            Shot("Jobs", 15, 12, -17, 0, 25);
            for (int i = 0; i < roots.Length; i++)
            {
                roots[i].GetComponent<TuanziWardrobe>().EquipProfession(TuanziProfessionId.Citizen, true);
                faces[i].SetExpression((TuanziExpressionController.TuanziExpression)(4 + i));
            }
            faces[0].SetDeform(100, 0, 0);
            faces[1].SetDeform(0, 100, 0);
            faces[2].SetDeform(0, 0, 100);
            // Bake once so the editor camera sees the updated pose in this same frame.
            var meshes = new System.Collections.Generic.List<Mesh>();
            for (int i = 0; i < roots.Length; i++)
            {
                var sprout = roots[i].GetComponentInChildren<TuanziSocketRig>().DefaultSproutRenderer as SkinnedMeshRenderer;
                Require(sprout && sprout.sharedMesh, "Missing sprout");
                foreach (var sk in new[] { faces[i].BodyRenderer, faces[i].FaceDecalRenderer, sprout })
                {
                    if (i < 2)
                    {
                        var key = sk.sharedMesh.GetBlendShapeIndex(i == 0 ? "Squash" : "Stretch");
                        Require(key >= 0 && sk.GetBlendShapeWeight(key) > 99, "Pose mismatch on " + sk.name);
                    }
                    var posed = new Mesh();
                    sk.BakeMesh(posed);
                    meshes.Add(posed);
                    var proxy = new GameObject("Baked");
                    proxy.transform.SetParent(sk.transform, false);
                    proxy.AddComponent<MeshFilter>().sharedMesh = posed;
                    var draw = proxy.AddComponent<MeshRenderer>();
                    draw.sharedMaterials = sk.sharedMaterials;
                    var props = new MaterialPropertyBlock();
                    sk.GetPropertyBlock(props);
                    draw.SetPropertyBlock(props);
                    sk.enabled = false;
                }
            }
            Shot("Shapes", 12, 0, 0, 27, -30);
            foreach (var root in roots) Object.DestroyImmediate(root);
            foreach (var posed in meshes) Object.DestroyImmediate(posed);
            Object.DestroyImmediate(cam.gameObject);
            Object.DestroyImmediate(sun.gameObject);
            Debug.Log("[Round] PASS");
        }
    }
}
