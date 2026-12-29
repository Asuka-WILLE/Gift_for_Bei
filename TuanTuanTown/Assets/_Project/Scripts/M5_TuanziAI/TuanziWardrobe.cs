using System;
using System.Collections.Generic;
using TuanTuanTown.TuanziVisual;
using UnityEngine;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>
    /// Manages profession hats/props (Head, Hand_R, Back) and replaceable head plants (Sprout)
    /// on a Tuanzi character with bindpose-exact rest-pose alignment and EditMode/PlayMode safety.
    /// </summary>
    [DisallowMultipleComponent]
    public class TuanziWardrobe : MonoBehaviour
    {
        private const string SocketHead = "Head";
        private const string SocketHandR = "Hand_R";
        private const string SocketBack = "Back";
        private const string SocketSprout = "Sprout";

        [Header("Catalog & Current Equipment")]
        [SerializeField] private TuanziProfessionCatalogSO professionCatalog;
        [SerializeField] private TuanziProfessionId currentProfession = TuanziProfessionId.Citizen;
        [SerializeField] private TuanziPlantId currentPlant = TuanziPlantId.Default;

        private TuanziVisualFacade _facade;
        private TuanziSocketRig _socketRig;
        private TuanziExpressionController _expressionController;

        private GameObject _headInstance;
        private GameObject _handRInstance;
        private GameObject _backInstance;
        private GameObject _sproutInstance;

        private readonly HashSet<GameObject> _pendingDestroy = new HashSet<GameObject>();

        public TuanziProfessionId CurrentProfession => currentProfession;
        public TuanziPlantId CurrentPlant => currentPlant;
        public TuanziProfessionCatalogSO Catalog => professionCatalog;
        /// <summary>When true, keeps Socket_Head bare so the player's customized head plant stays visible across reloads/job changes.</summary>
        public bool PreferCustomPlant { get; set; }

        private void Awake()
        {
            EnsureVisualBindings();
        }

        private void OnValidate()
        {
            EnsureVisualBindings();
        }

        /// <summary>Binds the visual facade and optional profession catalog cleanly.</summary>
        public void EnsureInitialized(TuanziVisualFacade facade, TuanziProfessionCatalogSO catalog = null)
        {
            if (facade != null)
            {
                _facade = facade;
                _socketRig = null;
                _expressionController = null;
            }

            if (catalog != null)
            {
                professionCatalog = catalog;
            }

            EnsureVisualBindings();
            UpdateDefaultSproutVisibility();
        }

        /// <summary>Assigns the profession catalog used to resolve hats, props, and head plants.</summary>
        public void SetCatalog(TuanziProfessionCatalogSO catalog)
        {
            professionCatalog = catalog;
        }

        /// <summary>Equips the profession's default head, hand and back accessories.</summary>
        public void EquipProfession(TuanziProfessionId professionId, bool forceRefresh = false)
        {
            EquipProfession(professionId, null, forceRefresh);
        }

        /// <summary>Equips profession accessories with optional prop replacements for the workplace.</summary>
        public void EquipProfession(TuanziProfessionId professionId, string buildingId, bool forceRefresh = false)
        {
            EnsureVisualBindings();

            if (professionCatalog == null)
            {
                ClearProfessionSockets();
                currentProfession = professionId;
                UpdateDefaultSproutVisibility();
                Debug.LogWarning($"[TuanziWardrobe] Missing TuanziProfessionCatalogSO on '{name}' while equipping '{professionId}'.");
                return;
            }

            TuanziProfessionSpec spec = professionCatalog.GetSpec(professionId);
            BuildingPropOverride props = string.IsNullOrEmpty(buildingId)
                ? null
                : spec?.buildingPropOverrides?.Find(entry => entry != null && entry.buildingId == buildingId);
            GameObject head = PreferCustomPlant ? null : spec?.headPrefab;
            GameObject overrideHand = props?.handRPrefab;
            GameObject overrideBack = props?.backPrefab;
            GameObject hand = overrideHand != null ? overrideHand : spec?.handRPrefab;
            GameObject back = overrideBack != null ? overrideBack : spec?.backPrefab;

            if (!forceRefresh && currentProfession == professionId && spec != null &&
                HasExpectedPrefabOnSocket(SocketHead, head) &&
                HasExpectedPrefabOnSocket(SocketHandR, hand) &&
                HasExpectedPrefabOnSocket(SocketBack, back))
            {
                UpdateDefaultSproutVisibility();
                return;
            }

            ClearProfessionSockets();
            currentProfession = professionId;

            if (spec != null)
            {
                EquipPrefabOnSocket(head, SocketHead);
                EquipPrefabOnSocket(hand, SocketHandR);
                EquipPrefabOnSocket(back, SocketBack);
            }
            else
            {
                Debug.LogWarning($"[TuanziWardrobe] No profession spec found for '{professionId}' in catalog '{professionCatalog.name}'.");
            }

            UpdateDefaultSproutVisibility();
        }

        /// <summary>Swaps the Socket_Sprout head plant accessory and toggles default sprout visibility.</summary>
        public void EquipPlant(TuanziPlantId plantId, bool forceRefresh = false)
        {
            EnsureVisualBindings();

            if (plantId == TuanziPlantId.Default)
            {
                if (!forceRefresh && currentPlant == TuanziPlantId.Default && !HasEquippedAccessoryOnSocket(SocketSprout))
                {
                    UpdateDefaultSproutVisibility();
                    return;
                }

                ClearSocket(SocketSprout);
                currentPlant = TuanziPlantId.Default;
                UpdateDefaultSproutVisibility();
                return;
            }

            if (professionCatalog == null)
            {
                ClearSocket(SocketSprout);
                currentPlant = plantId;
                UpdateDefaultSproutVisibility();
                Debug.LogWarning($"[TuanziWardrobe] Missing TuanziProfessionCatalogSO on '{name}' while equipping plant '{plantId}'.");
                return;
            }

            GameObject plantPrefab = professionCatalog.GetPlantPrefab(plantId);
            if (!forceRefresh && currentPlant == plantId && HasExpectedPrefabOnSocket(SocketSprout, plantPrefab))
            {
                UpdateDefaultSproutVisibility();
                return;
            }

            ClearSocket(SocketSprout);
            currentPlant = plantId;

            if (plantPrefab != null)
            {
                EquipPrefabOnSocket(plantPrefab, SocketSprout);
            }
            else
            {
                Debug.LogWarning($"[TuanziWardrobe] No plant prefab found for '{plantId}' in catalog '{professionCatalog.name}'.");
            }

            UpdateDefaultSproutVisibility();
        }

        /// <summary>Removes only the Socket_Head hat so a customized head plant on Socket_Sprout is clearly visible.</summary>
        public void ClearHeadHat()
        {
            EnsureVisualBindings();
            PreferCustomPlant = true;
            ClearSocket(SocketHead);
            UpdateDefaultSproutVisibility();
        }

        /// <summary>Removes all equipped accessories across every socket.</summary>
        public void UnequipAll(bool restoreDefaultSprout = true)
        {
            EnsureVisualBindings();

            ClearProfessionSockets();
            ClearSocket(SocketSprout);

            currentPlant = TuanziPlantId.Default;

            if (_socketRig != null)
            {
                _socketRig.SetDefaultSproutVisible(restoreDefaultSprout);
            }
        }

        /// <summary>Returns true if an accessory is currently equipped on the named socket.</summary>
        public bool HasEquippedAccessoryOnSocket(string socketType)
        {
            EnsureVisualBindings();

            string key = NormalizeSocketType(socketType);
            if (key == null) return false;

            PrunePendingDestroy();

            Transform socket = GetSocketTransform(key);
            GameObject tracked = GetTrackedInstance(key);
            if (tracked != null && !_pendingDestroy.Contains(tracked))
            {
                if (socket == null || tracked.transform.parent == socket)
                {
                    return true;
                }
            }

            if (socket != null)
            {
                for (int i = 0; i < socket.childCount; i++)
                {
                    Transform child = socket.GetChild(i);
                    if (child == null) continue;
                    GameObject childGo = child.gameObject;
                    if (_pendingDestroy.Contains(childGo)) continue;
                    if (IsAccessoryObjectName(childGo.name))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void EnsureVisualBindings()
        {
            if (_facade == null)
            {
                _facade = GetComponent<TuanziVisualFacade>();
            }

            if (_facade != null)
            {
                _facade.AutoBindComponents();
                if (_socketRig == null) _socketRig = _facade.SocketRig;
                if (_expressionController == null) _expressionController = _facade.ExpressionController;
            }

            if (_socketRig == null)
            {
                _socketRig = GetComponent<TuanziSocketRig>();
            }

            if (_socketRig != null)
            {
                _socketRig.AutoBindSockets();
            }

            if (_expressionController == null)
            {
                _expressionController = GetComponent<TuanziExpressionController>();
            }

            if (_expressionController != null)
            {
                _expressionController.AutoBindRenderers();
            }
        }

        public void StowTools(bool stowed)
        {
            if (!_holdingSnack && _handRInstance!=null) _handRInstance.SetActive(!stowed);
            if (_backInstance!=null) _backInstance.SetActive(!stowed);
        }

        private bool _holdingSnack;

        public void SetSnackInHand(bool eating, string buildingId)
        {
            if (_holdingSnack == eating || professionCatalog == null) return;
            _holdingSnack = eating;
            var spec = professionCatalog.GetSpec(currentProfession);
            var props = spec?.buildingPropOverrides?.Find(entry => entry != null && entry.buildingId == buildingId);
            ClearSocket(SocketHandR);
            if (!eating)
            {
                EquipPrefabOnSocket(props?.handRPrefab != null ? props.handRPrefab : spec?.handRPrefab, SocketHandR);
                return;
            }
            var socket = GetSocketTransform(SocketHandR);
            if (socket == null) return;
            _handRInstance = new GameObject("HoneyRoll");
            var roll = _handRInstance.transform;
            roll.SetParent(socket, false);
            if (buildingId=="B_MilkTeaShop")
            {
                TuanTuanTown.Core.LeisureSeat.Shape(roll,Vector3.zero,new Vector3(.16f,.115f,.16f),"E9A36B",0,PrimitiveType.Cylinder);
                TuanTuanTown.Core.LeisureSeat.Shape(roll,Vector3.up*.114f,new Vector3(.19f,.018f,.19f),"FFEDCB",0,PrimitiveType.Cylinder);
                TuanTuanTown.Core.LeisureSeat.Shape(roll,Vector3.up*.18f,new Vector3(.025f,.064f,.025f),"EF698A",12,PrimitiveType.Cylinder);
                return;
            }
            if (buildingId=="B_WarmCanteen")
            {
                TuanTuanTown.Core.LeisureSeat.Shape(roll,Vector3.zero,new Vector3(.27f,.1f,.2f),"BA5343");
                TuanTuanTown.Core.LeisureSeat.Shape(roll,Vector3.up*.046f,new Vector3(.25f,.12f,.18f),"FFF3D8",0,PrimitiveType.Sphere);
                TuanTuanTown.Core.LeisureSeat.Shape(roll,Vector3.up*.098f,new Vector3(.066f,.04f,.066f),"F7714F",0,PrimitiveType.Sphere);
                return;
            }
            for (int i=-1; i<=1; i++)
                TuanTuanTown.Core.LeisureSeat.Shape(roll, Vector3.right*i*.085f, new Vector3(.148f,.17f,.185f)*(i==0?1:.86f),
                    i==0?"FFC054":"ED8029", 0, PrimitiveType.Sphere);
        }

        public void PassSnack(Vector3 from, Vector3 door, float time)
        {
            if (!_holdingSnack || _handRInstance == null) return;
            var snack = _handRInstance.transform;
            Vector3 hand = snack.parent.position;
            float t = Mathf.SmoothStep(0,1,time);
            snack.position = (t < .52f ? Vector3.Lerp(from,door,t/.52f) :
                Vector3.Lerp(door,hand,(t-.52f)/.48f)) + Vector3.up * (.13f*Mathf.Sin(Mathf.PI*t));
        }

        public void ReceiveSnack()
        {
            if (_holdingSnack && _handRInstance != null) _handRInstance.transform.localPosition = Vector3.zero;
        }

        public void SetBiteProgress(float seconds)
        {
            if (!_holdingSnack || _handRInstance == null) return;
            float bites = Mathf.Floor((seconds + .72f) / 1.2f);
            _handRInstance.transform.localScale = Vector3.one * Mathf.Max(.18f, 1f - bites * .27f);
        }

        private void ClearProfessionSockets()
        {
            _holdingSnack = false;
            ClearSocket(SocketHead);
            ClearSocket(SocketHandR);
            ClearSocket(SocketBack);
        }

        private void ClearSocket(string socketType)
        {
            string key = NormalizeSocketType(socketType);
            if (key == null) return;

            GameObject tracked = GetTrackedInstance(key);
            SetTrackedInstance(key, null);

            Transform socket = GetSocketTransform(key);
            if (socket != null)
            {
                for (int i = socket.childCount - 1; i >= 0; i--)
                {
                    Transform child = socket.GetChild(i);
                    if (child == null) continue;
                    GameObject childGo = child.gameObject;
                    if (childGo == tracked || IsAccessoryObjectName(childGo.name))
                    {
                        if (childGo == tracked) tracked = null;
                        DestroySafe(childGo);
                    }
                }
            }

            if (tracked != null)
            {
                DestroySafe(tracked);
            }
        }

        private void EquipPrefabOnSocket(GameObject prefab, string socketType)
        {
            if (prefab == null) return;

            string key = NormalizeSocketType(socketType);
            Transform socket = GetSocketTransform(key);
            if (socket == null)
            {
                Debug.LogWarning($"[TuanziWardrobe] Missing socket '{socketType}' on '{name}'.");
                return;
            }

            ClearSocket(key);

            Quaternion equipLocalRot = ComputeEquipLocalRotation(socket);

            GameObject inst = Instantiate(prefab);
            inst.name = prefab.name;
            inst.transform.SetParent(socket, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = equipLocalRot;
            inst.transform.localScale = Vector3.one;

            TuanziAIInternalUtil.DisableCollidersInHierarchy(inst, destroy: false);
            SetTrackedInstance(key, inst);
        }

        private Quaternion ComputeEquipLocalRotation(Transform socket)
        {
            if (TryComputeBindPoseEquipLocalRotation(socket, out Quaternion bindRot))
            {
                return bindRot;
            }

            return ComputeFallbackEquipLocalRotation(socket);
        }

        private bool TryComputeBindPoseEquipLocalRotation(Transform socket, out Quaternion equipLocalRot)
        {
            equipLocalRot = Quaternion.identity;
            if (socket == null || socket.parent == null) return false;

            SkinnedMeshRenderer bodySmr = ResolveBodySkinnedMeshRenderer();
            if (TryComputeBindPoseOnRenderer(bodySmr, socket, out equipLocalRot))
            {
                return true;
            }

            var renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SkinnedMeshRenderer smr = renderers[i];
                if (smr != null && smr != bodySmr &&
                    TryComputeBindPoseOnRenderer(smr, socket, out equipLocalRot))
                {
                    return true;
                }
            }

            return false;
        }

        private SkinnedMeshRenderer ResolveBodySkinnedMeshRenderer()
        {
            if (_expressionController != null)
            {
                if (_expressionController.BodyRenderer == null)
                {
                    _expressionController.AutoBindRenderers();
                }

                if (_expressionController.BodyRenderer != null)
                {
                    return _expressionController.BodyRenderer;
                }
            }

            var renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SkinnedMeshRenderer smr = renderers[i];
                if (smr != null && (string.Equals(smr.name, "Tuanzi_Body", StringComparison.Ordinal) || smr.name.Contains("Body")))
                {
                    return smr;
                }
            }

            return null;
        }

        private bool TryComputeBindPoseOnRenderer(SkinnedMeshRenderer smr, Transform socket, out Quaternion equipLocalRot)
        {
            equipLocalRot = Quaternion.identity;
            if (smr == null || smr.sharedMesh == null || socket == null || socket.parent == null)
            {
                return false;
            }

            Transform[] bones = smr.bones;
            Matrix4x4[] bindposes = smr.sharedMesh.bindposes;
            if (bones == null || bindposes == null || bones.Length == 0 || bindposes.Length == 0)
            {
                return false;
            }

            Transform parentBone = socket.parent;
            int searchLimit = Mathf.Min(bones.Length, bindposes.Length);
            int boneIdx = -1;
            for (int i = 0; i < searchLimit; i++)
            {
                if (bones[i] == parentBone)
                {
                    boneIdx = i;
                    break;
                }
            }

            if (boneIdx < 0)
            {
                return false;
            }

            Matrix4x4 bindpose = bindposes[boneIdx];
            if (Mathf.Abs(bindpose.determinant) < 1e-8f)
            {
                return false;
            }

            Matrix4x4 rootToSmr = transform.worldToLocalMatrix * smr.transform.localToWorldMatrix;
            Matrix4x4 boneBindInRoot = rootToSmr * bindpose.inverse;
            if (!boneBindInRoot.ValidTRS())
            {
                return false;
            }

            Quaternion socketBindRotInRoot = NormalizeSafe(boneBindInRoot.rotation * socket.localRotation);
            equipLocalRot = NormalizeSafe(Quaternion.Inverse(socketBindRotInRoot));
            return true;
        }

        private Quaternion ComputeFallbackEquipLocalRotation(Transform socket)
        {
            if (socket == null) return Quaternion.identity;

            Animator anim = _facade != null && _facade.Animator != null
                ? _facade.Animator
                : GetComponentInChildren<Animator>(true);

            if (anim != null &&
                anim.runtimeAnimatorController != null &&
                anim.enabled &&
                anim.gameObject.activeInHierarchy)
            {
                AnimatorCullingMode prevCullingMode = anim.cullingMode;
                bool wasInitialized = anim.isInitialized;
                AnimatorStateInfo prevState = wasInitialized ? anim.GetCurrentAnimatorStateInfo(0) : default;

                try
                {
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    if (!wasInitialized)
                    {
                        anim.Rebind();
                    }

                    int idleHash = Animator.StringToHash("Idle");
                    if (anim.HasState(0, idleHash))
                    {
                        anim.Play(idleHash, 0, 0f);
                    }
                    anim.Update(0f);

                    Quaternion equipRot = NormalizeSafe(Quaternion.Inverse(socket.rotation) * transform.rotation);

                    if (wasInitialized && prevState.fullPathHash != 0)
                    {
                        anim.Play(prevState.fullPathHash, 0, prevState.normalizedTime);
                        anim.Update(0f);
                    }

                    return equipRot;
                }
                finally
                {
                    anim.cullingMode = prevCullingMode;
                }
            }

            return NormalizeSafe(Quaternion.Inverse(socket.rotation) * transform.rotation);
        }

        private void UpdateDefaultSproutVisibility()
        {
            if (_socketRig == null) return;
            bool hasHeadOrSprout = HasEquippedAccessoryOnSocket(SocketHead) ||
                                   HasEquippedAccessoryOnSocket(SocketSprout);
            _socketRig.SetDefaultSproutVisible(!hasHeadOrSprout);
        }

        private bool HasExpectedPrefabOnSocket(string socketType, GameObject expectedPrefab)
        {
            if (expectedPrefab == null)
            {
                return !HasEquippedAccessoryOnSocket(socketType);
            }

            PrunePendingDestroy();

            Transform socket = GetSocketTransform(socketType);
            if (socket == null) return false;

            GameObject tracked = GetTrackedInstance(socketType);
            int accessoryCount = 0;
            GameObject singleMatch = null;

            for (int i = 0; i < socket.childCount; i++)
            {
                Transform child = socket.GetChild(i);
                if (child == null) continue;
                GameObject childGo = child.gameObject;
                if (_pendingDestroy.Contains(childGo)) continue;

                if (childGo == tracked || IsAccessoryObjectName(childGo.name))
                {
                    accessoryCount++;
                    singleMatch = childGo;
                }
            }

            if (accessoryCount != 1 || singleMatch == null)
            {
                return false;
            }

            if (!string.Equals(singleMatch.name, expectedPrefab.name, StringComparison.Ordinal))
            {
                return false;
            }

            if (tracked == null)
            {
                SetTrackedInstance(socketType, singleMatch);
            }

            return true;
        }

        private Transform GetSocketTransform(string socketType)
        {
            if (_socketRig == null || string.IsNullOrEmpty(socketType)) return null;

            switch (socketType)
            {
                case SocketHead:   return _socketRig.SocketHead;
                case SocketHandR:  return _socketRig.SocketHandR;
                case SocketBack:   return _socketRig.SocketBack;
                case SocketSprout: return _socketRig.SocketSprout;
                default:           return null;
            }
        }

        private GameObject GetTrackedInstance(string socketType)
        {
            switch (socketType)
            {
                case SocketHead:   return _headInstance;
                case SocketHandR:  return _handRInstance;
                case SocketBack:   return _backInstance;
                case SocketSprout: return _sproutInstance;
                default:           return null;
            }
        }

        private void SetTrackedInstance(string socketType, GameObject instance)
        {
            switch (socketType)
            {
                case SocketHead:   _headInstance = instance; break;
                case SocketHandR:  _handRInstance = instance; break;
                case SocketBack:   _backInstance = instance; break;
                case SocketSprout: _sproutInstance = instance; break;
            }
        }

        private void DestroySafe(GameObject go)
        {
            if (go == null) return;

            if (Application.isPlaying)
            {
                _pendingDestroy.Add(go);
                go.SetActive(false);
                if (go.transform.parent != null && gameObject.activeInHierarchy)
                {
                    go.transform.SetParent(null, false);
                }
                Destroy(go);
            }
            else
            {
                DestroyImmediate(go);
            }
        }

        private void PrunePendingDestroy()
        {
            if (_pendingDestroy.Count == 0) return;
            _pendingDestroy.RemoveWhere(go => go == null);
        }

        private static string NormalizeSocketType(string socketType)
        {
            if (string.IsNullOrEmpty(socketType)) return null;
            if (string.Equals(socketType, SocketHead, StringComparison.OrdinalIgnoreCase)) return SocketHead;
            if (string.Equals(socketType, SocketHandR, StringComparison.OrdinalIgnoreCase)) return SocketHandR;
            if (string.Equals(socketType, SocketBack, StringComparison.OrdinalIgnoreCase)) return SocketBack;
            if (string.Equals(socketType, SocketSprout, StringComparison.OrdinalIgnoreCase)) return SocketSprout;
            return null;
        }

        private static bool IsAccessoryObjectName(string objectName)
        {
            if (string.IsNullOrEmpty(objectName)) return false;
            return objectName.StartsWith("A_Hat_", StringComparison.Ordinal) ||
                   objectName.StartsWith("A_Prop_", StringComparison.Ordinal) ||
                   objectName.StartsWith("A_Plant_", StringComparison.Ordinal);
        }

        private static Quaternion NormalizeSafe(Quaternion q)
        {
            float sqrMag = q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w;
            if (sqrMag < 1e-12f || float.IsNaN(sqrMag))
            {
                return Quaternion.identity;
            }

            return Quaternion.Normalize(q);
        }
    }
}
