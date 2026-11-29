using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace NKT.Title.EditorTools
{
    //타이틀 씬(KU/Title_Scene)을 꾸며주는 빌더. Tools/NKT/Build Title Scene 을 누르면
    //1. KidRoom 데모 방을 복사해 메인 씬처럼 12배로 키워 배경으로 깔고 (장난감 시점)
    //2. 창가 앞 바닥에 캐릭터와 소품을 배치하고
    //3. 햇살 / 따뜻한 조명 / 포스트프로세싱 / 먼지 파티클을 넣고
    //4. 로고 + 메뉴 UI를 만든다.
    //생성물은 전부 "TitleSet (Generated)" 밑에 들어가므로 다시 누르면 지우고 새로 만든다.
    //위치가 마음에 안 들면 아래 상수만 고치고 다시 실행하면 된다.
    public static class TitleSceneBuilder
    {
        private const string TitleScenePath = "Assets/Members/KU/01.Scene/Title_Scene.unity";
        private const string GameScenePath = "Assets/Members/KU/01.Scene/Main___Scene.unity";
        private const string RoomScenePath = "Assets/Members/CHG/05_Graphic/Asset/KidRoom/ROOM_BOY/Pirate_Kid'sRoom.unity";
        private const string FontSourcePath = "Assets/Members/CWH/EFFECT ASSETS/EffectCore/WebDemos/font/LUCKIESTGUY_0.TTF";
        private const string OutputFolder = "Assets/Members/NKT/03_GameModules/05_Title";
        private const string ParticleMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";
        private const string GeneratedRootName = "TitleSet (Generated)";

        private const string GameTitle = "DARAMGE"; //게임 이름이 정해지면 여기만 바꾼다.

        //메인 씬의 House가 12배라서 캐릭터가 장난감 크기로 보인다. 타이틀도 같은 비율.
        private const float RoomScale = 12f;

        //카메라
        private const float WindowDistance = 16f; //창문 벽에서 캐릭터들이 서 있는 곳까지 거리
        private const float CameraDistance = 7.5f; //캐릭터 기준점에서 카메라까지 거리
        private const float CameraHeight = 1.4f;
        private const float LookHeight = 1.0f;
        private const float LookShiftLeft = 2.4f; //시선을 왼쪽으로 옮겨 캐릭터가 화면 오른쪽에 오게 한다(왼쪽은 메뉴 자리).
        private const float FieldOfView = 42f;

        //씬에 이미 있는 캐릭터들(KU가 넣어둔 것). 기준점에서 (오른쪽, 앞쪽=창문쪽) 거리, 카메라를 보는 방향에서 더 돌릴 각도.
        private static readonly (string name, float right, float forward, float yaw, float scale)[] Characters =
        {
            ("Floor Player", 0.2f, 0.0f, -10f, 1f),
            ("Top Player", 1.9f, 1.1f, -25f, 1f),
            ("Flog (1)", -1.2f, -0.5f, 20f, 1f),
        };

        //방 안에 있는 소품을 복사해서 캐릭터 주변에 놓는다. 이름 앞부분으로 찾고, 없으면 건너뛴다.
        private static readonly (string prefix, float right, float forward, float yaw)[] Props =
        {
            ("SM_Room_Locomotive", 4.5f, 5.5f, 60f),
            ("SM_Room_Wagon", 8.5f, 6.5f, 60f),
            ("SM_Room_Pony", -6.0f, 7.0f, 25f),
            ("SM_Room_Shark", 6.5f, 1.5f, -40f),
            ("SM_Room_Wood_Piece", -3.4f, -1.6f, 20f),
            ("SM_Room_Wood_Piece", -2.5f, -2.8f, 75f),
            ("SM_Room_Wood_Piece", -4.1f, -3.0f, 140f),
            ("SM_Room_Plastic_Cube", 4.8f, -1.2f, 30f),
        };

        //KU가 만들어둔 것 중 새 구성과 겹치는 것은 지우지 않고 끄기만 한다.
        private static readonly string[] LegacyObjectsToHide = { "Canvas", "Cube", "Shelf (3)" };

        private struct Anchors
        {
            public Vector3 Focus; //캐릭터들이 서는 바닥 지점
            public Vector3 ToWindow; //창문 쪽(카메라가 바라보는 방향), 수평
            public Vector3 Right;
            public float FloorY;
            public Bounds Window;
        }

        [MenuItem("Tools/NKT/Build Title Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (!AssetDatabase.IsValidFolder(OutputFolder))
                AssetDatabase.CreateFolder("Assets/Members/NKT/03_GameModules", "05_Title");

            Scene scene = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == GeneratedRootName) Object.DestroyImmediate(root);
                else if (LegacyObjectsToHide.Contains(root.name)) root.SetActive(false);
            }

            Transform set = new GameObject(GeneratedRootName).transform;
            SceneManager.MoveGameObjectToScene(set.gameObject, scene);

            Transform room = BuildRoom(set);
            Anchors anchors = FindAnchors(room);

            PlaceCharacters(scene, anchors);
            PlaceProps(room, set, anchors);
            Camera camera = SetupCamera(scene, anchors);
            SetupLighting(scene, set, room, anchors);
            SetupPostProcess(set, camera);
            SetupDust(set, anchors);
            SetupUI(set);
            EnsureEventSystem();
            EnsureBuildScenes();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[TitleSceneBuilder] 타이틀 씬을 만들었습니다. 수치는 TitleSceneBuilder 상단 상수에서 조절하고 다시 실행하세요.");
        }

        //이미 만들어서 손본 타이틀 씬에서 SETTINGS 버튼과 오른쪽 아래 ENTER SELECT 안내만 지운다.
        //다시 Build 하면 손본 내용이 날아가므로, 다른 수정은 그대로 두고 이 둘만 정리하는 용도.
        [MenuItem("Tools/NKT/Remove Title Settings And Hint")]
        public static void RemoveSettingsAndHint()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene scene = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
            TitleMenu menu = Object.FindFirstObjectByType<TitleMenu>(FindObjectsInactive.Include);
            if (menu == null)
            {
                Debug.LogWarning("[TitleSceneBuilder] 씬에서 TitleMenu를 찾지 못했습니다.");
                return;
            }

            SerializedObject menuSo = new SerializedObject(menu);
            SerializedProperty itemsProperty = menuSo.FindProperty("items");
            List<TitleMenuItem> original = new List<TitleMenuItem>();
            for (int i = 0; i < itemsProperty.arraySize; i++)
            {
                if (itemsProperty.GetArrayElementAtIndex(i).objectReferenceValue is TitleMenuItem item)
                    original.Add(item);
            }

            //지우기 전 간격과 가운데 위치를 기억해 뒀다가 남은 항목을 다시 가운데로 모은다(직접 바꾼 간격 유지).
            float spacing = original.Count > 1
                ? Mathf.Abs(original[0].Rect.anchoredPosition.y - original[1].Rect.anchoredPosition.y)
                : ItemSpacing;
            float center = original.Count > 0 ? original.Average(item => item.Rect.anchoredPosition.y) : 0f;
            RectTransform panel = original.Count > 0 ? original[0].Rect.parent.parent as RectTransform : null;

            List<TitleMenuItem> kept = new List<TitleMenuItem>();
            int removed = 0;
            foreach (TitleMenuItem item in original)
            {
                if (item.Action == TitleMenuAction.Settings)
                {
                    Object.DestroyImmediate(item.gameObject);
                    removed++;
                }
                else kept.Add(item);
            }

            for (int i = 0; i < kept.Count; i++)
            {
                Vector2 position = kept[i].Rect.anchoredPosition;
                position.y = center + spacing * ((kept.Count - 1) * 0.5f - i);
                kept[i].Rect.anchoredPosition = position;
            }
            if (removed > 0 && panel != null)
                panel.sizeDelta -= new Vector2(0f, spacing * removed);

            itemsProperty.arraySize = kept.Count;
            for (int i = 0; i < kept.Count; i++)
                itemsProperty.GetArrayElementAtIndex(i).objectReferenceValue = kept[i];
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            Transform hint = menu.transform.Find("Content/Hint");
            bool hintRemoved = hint != null;
            if (hintRemoved) Object.DestroyImmediate(hint.gameObject);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[TitleSceneBuilder] SETTINGS {removed}개, 안내 {(hintRemoved ? 1 : 0)}개를 지웠습니다.");
        }

        #region Room

        private static Transform BuildRoom(Transform parent)
        {
            Transform room = new GameObject("Room").transform;
            room.SetParent(parent, false);

            Scene source = EditorSceneManager.OpenScene(RoomScenePath, OpenSceneMode.Additive);
            foreach (GameObject root in source.GetRootGameObjects())
            {
                if (root.GetComponentsInChildren<Renderer>(true).Length == 0) continue; //카메라, 볼륨, 라이트만 있는 오브젝트

                GameObject copy = Object.Instantiate(root, room);
                copy.name = root.name;
            }
            EditorSceneManager.CloseScene(source, true);

            CleanRoom(room);
            room.localScale = Vector3.one * RoomScale;

            //벽/바닥/천장처럼 큰 메시는 그림자를 만들지 않게 해서 햇빛이 방 안까지 들어오게 한다.
            float bigSize = 5f * RoomScale;
            foreach (Renderer rend in room.GetComponentsInChildren<Renderer>(true))
            {
                Vector3 size = rend.bounds.size;
                int bigAxes = (size.x > bigSize ? 1 : 0) + (size.y > bigSize * 0.5f ? 1 : 0) + (size.z > bigSize ? 1 : 0);
                if (bigAxes >= 2) rend.shadowCastingMode = ShadowCastingMode.Off;
            }

            return room;
        }

        //데모 씬 전용 컴포넌트(옛 포스트프로세싱, 구운 라이트 등)를 걷어낸다. 메시와 애니메이터만 남긴다.
        private static void CleanRoom(Transform room)
        {
            foreach (Transform t in room.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);

            //RequireComponent로 서로 묶인 스크립트는 나중에 붙은 것부터 지워야 하므로 거꾸로, 몇 번 반복한다.
            for (int pass = 0; pass < 3; pass++)
            {
                MonoBehaviour[] behaviours = room.GetComponentsInChildren<MonoBehaviour>(true);
                if (behaviours.Length == 0) break;
                for (int i = behaviours.Length - 1; i >= 0; i--)
                    Object.DestroyImmediate(behaviours[i]);
            }

            DestroyAll<Light>(room);
            DestroyAll<AudioListener>(room);
            DestroyAll<Camera>(room);
            DestroyAll<ReflectionProbe>(room);
            DestroyAll<LightProbeGroup>(room);

            foreach (Transform t in room.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("SM_Fog_Window")) //URP에서 분홍색으로 나오는 옛 셰이더 안개판
                    t.gameObject.SetActive(false);
            }
        }

        private static void DestroyAll<T>(Transform root) where T : Component
        {
            foreach (T component in root.GetComponentsInChildren<T>(true))
                Object.DestroyImmediate(component);
        }

        private static Anchors FindAnchors(Transform room)
        {
            Renderer[] renderers = room.GetComponentsInChildren<Renderer>(false);

            Bounds shell = default;
            bool hasShell = false;
            foreach (Renderer rend in renderers)
            {
                if (!IsRoomShell(rend.name)) continue;
                if (!hasShell) { shell = rend.bounds; hasShell = true; }
                else shell.Encapsulate(rend.bounds);
            }
            if (!hasShell)
            {
                Debug.LogWarning("[TitleSceneBuilder] 방 벽(SM_Room_Wall)을 찾지 못해 전체 범위를 씁니다.");
                shell = renderers[0].bounds;
                foreach (Renderer rend in renderers) shell.Encapsulate(rend.bounds);
            }

            Renderer carpet = FindRenderer(renderers, "SM_Room_Carpet", "SM_Room_Tapis");
            float floorY = carpet != null ? carpet.bounds.min.y : shell.min.y;

            Renderer window = FindRenderer(renderers, "SM_Room_Curtain", "SM_Room_Radiator", "SM_Room_Porthole");
            Bounds windowBounds = window != null ? window.bounds : new Bounds(new Vector3(shell.max.x, floorY, shell.center.z), Vector3.one);

            //창문이 붙어 있는 벽(가장 가까운 면)의 바깥 방향이 카메라가 볼 방향이다.
            Vector3 c = windowBounds.center;
            (float distance, Vector3 normal)[] sides =
            {
                (Mathf.Abs(shell.max.x - c.x), Vector3.right),
                (Mathf.Abs(c.x - shell.min.x), Vector3.left),
                (Mathf.Abs(shell.max.z - c.z), Vector3.forward),
                (Mathf.Abs(c.z - shell.min.z), Vector3.back),
            };
            Vector3 toWindow = sides.OrderBy(s => s.distance).First().normal;

            Vector3 windowOnFloor = new Vector3(c.x, floorY, c.z);
            return new Anchors
            {
                Focus = windowOnFloor - toWindow * WindowDistance,
                ToWindow = toWindow,
                Right = Vector3.Cross(Vector3.up, toWindow),
                FloorY = floorY,
                Window = windowBounds,
            };
        }

        private static bool IsRoomShell(string name)
        {
            if (!name.StartsWith("SM_Room_Wall")) return false;
            string rest = name.Substring("SM_Room_Wall".Length);
            return rest.Length == 0 || rest[0] == ' ' || rest[0] == '('; //WallShelf, Wall_Lamp 제외
        }

        private static Renderer FindRenderer(IEnumerable<Renderer> renderers, params string[] prefixes)
        {
            foreach (string prefix in prefixes)
            {
                Renderer found = renderers.FirstOrDefault(r => r.name.StartsWith(prefix));
                if (found != null) return found;
            }
            return null;
        }

        private static Vector3 AtAnchor(Anchors a, float right, float forward)
            => a.Focus + a.Right * right + a.ToWindow * forward;

        #endregion

        #region Characters & Props

        private static void PlaceCharacters(Scene scene, Anchors anchors)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            Vector3 cameraPosition = CameraPosition(anchors);

            foreach ((string name, float right, float forward, float yaw, float scale) in Characters)
            {
                GameObject character = roots.FirstOrDefault(r => r.name == name);
                if (character == null)
                {
                    Debug.LogWarning($"[TitleSceneBuilder] 씬에서 '{name}'을 찾지 못해 건너뜁니다.");
                    continue;
                }

                Vector3 position = AtAnchor(anchors, right, forward);
                position.y = anchors.FloorY;
                Vector3 look = cameraPosition - position;
                look.y = 0f;

                character.SetActive(true);
                character.transform.SetPositionAndRotation(position,
                    Quaternion.LookRotation(look) * Quaternion.Euler(0f, yaw, 0f));
                character.transform.localScale = Vector3.one * scale;
                AddIdle(character);
            }
        }

        private static bool AddIdle(GameObject character)
        {
            if (character.GetComponent<TitleCharacterIdle>() != null) return false;
            character.AddComponent<TitleCharacterIdle>();
            return true;
        }

        //이미 손본 타이틀 씬의 캐릭터들에 IDLE 재생 컴포넌트만 붙인다(위치 등 다른 건 건드리지 않음).
        [MenuItem("Tools/NKT/Add Title Character Idle")]
        public static void AddIdleToCharacters()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene scene = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
            GameObject[] roots = scene.GetRootGameObjects();
            int added = 0;
            foreach (var entry in Characters)
            {
                string name = entry.name;
                GameObject character = roots.FirstOrDefault(r => r.name == name);
                if (character == null)
                {
                    Debug.LogWarning($"[TitleSceneBuilder] 씬에서 '{name}'을 찾지 못했습니다.");
                    continue;
                }
                if (AddIdle(character)) added++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[TitleSceneBuilder] 캐릭터 {added}명에게 TitleCharacterIdle을 붙였습니다.");
        }

        private static void PlaceProps(Transform room, Transform parent, Anchors anchors)
        {
            Transform props = new GameObject("Props").transform;
            props.SetParent(parent, false);

            Transform[] roomObjects = room.GetComponentsInChildren<Transform>(false);
            foreach ((string prefix, float right, float forward, float yaw) in Props)
            {
                Transform source = roomObjects.FirstOrDefault(t => t.name.StartsWith(prefix) && t.GetComponentInChildren<Renderer>() != null);
                if (source == null)
                {
                    Debug.Log($"[TitleSceneBuilder] 방에 '{prefix}'가 없어 소품을 건너뜁니다.");
                    continue;
                }

                GameObject copy = Object.Instantiate(source.gameObject, props, true); //월드 크기 유지
                copy.name = source.name;
                Vector3 position = AtAnchor(anchors, right, forward);
                //모델마다 눕혀서 들어온 보정 회전이 있을 수 있어서, 원래 회전에 Y축으로만 더 돌린다.
                copy.transform.SetPositionAndRotation(position, Quaternion.AngleAxis(yaw, Vector3.up) * source.rotation);

                //피벗이 바닥이 아닐 수 있으니 메시 아래면을 바닥에 맞춘다.
                Bounds bounds = CombinedBounds(copy);
                copy.transform.position += Vector3.up * (anchors.FloorY - bounds.min.y);
            }
        }

        private static Bounds CombinedBounds(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer rend in renderers) bounds.Encapsulate(rend.bounds);
            return bounds;
        }

        #endregion

        #region Camera & Lighting

        private static Vector3 CameraPosition(Anchors a)
            => a.Focus - a.ToWindow * CameraDistance + Vector3.up * CameraHeight;

        private static Camera SetupCamera(Scene scene, Anchors anchors)
        {
            Camera camera = scene.GetRootGameObjects()
                .Select(r => r.GetComponentInChildren<Camera>(true))
                .FirstOrDefault(c => c != null);
            if (camera == null)
            {
                camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
                camera.tag = "MainCamera";
                SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
            }

            Vector3 position = CameraPosition(anchors);
            Vector3 lookAt = anchors.Focus + Vector3.up * LookHeight - anchors.Right * LookShiftLeft + anchors.ToWindow * 2f;
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position));
            camera.fieldOfView = FieldOfView;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 600f;

            if (camera.GetComponent<TitleCameraDrift>() == null)
                camera.gameObject.AddComponent<TitleCameraDrift>();

            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            return camera;
        }

        private static void SetupLighting(Scene scene, Transform parent, Transform room, Anchors anchors)
        {
            //햇살: 창문 쪽에서 방 안(카메라 쪽)으로 비스듬히 들어온다. 씬의 기존 Directional Light를 재사용.
            Light sun = scene.GetRootGameObjects()
                .Select(r => r.GetComponent<Light>())
                .FirstOrDefault(l => l != null && l.type == LightType.Directional);
            if (sun == null)
            {
                sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
                sun.transform.SetParent(parent, false);
            }
            sun.gameObject.SetActive(true);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.87f, 0.7f);
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.7f;
            sun.transform.rotation = Quaternion.LookRotation(-anchors.ToWindow + Vector3.down * 0.6f + anchors.Right * 0.35f);

            //카메라 쪽에서 들어오는 약한 채움광. 역광이라 얼굴이 너무 어두워지지 않게.
            Light fill = CreateLight("Fill Light", parent, LightType.Directional, new Color(1f, 0.95f, 0.88f), 0.45f);
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.LookRotation(anchors.ToWindow + Vector3.down * 0.9f - anchors.Right * 0.3f);

            //창가가 은은하게 빛나도록.
            Light windowGlow = CreateLight("Window Glow", parent, LightType.Point, new Color(1f, 0.86f, 0.66f), 2.5f);
            windowGlow.range = 45f;
            windowGlow.transform.position = anchors.Window.center - anchors.ToWindow * 3f;

            //방 안 스탠드/벽등에 따뜻한 불빛.
            int lampCount = 0;
            foreach (Renderer rend in room.GetComponentsInChildren<Renderer>(false))
            {
                if (lampCount >= 4) break;
                if (!(rend.name.StartsWith("SM_Room_Lamp") || rend.name.StartsWith("SM_Room_Octopus_Lamp")
                      || rend.name.StartsWith("SM_Room_Boat_Lamp") || rend.name.StartsWith("SM_Room_Wall_Lamp")))
                    continue;

                Light lamp = CreateLight($"Lamp Light {lampCount + 1}", parent, LightType.Point, new Color(1f, 0.72f, 0.45f), 1.5f);
                lamp.range = 30f;
                lamp.transform.position = rend.bounds.center;
                lampCount++;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.84f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.86f, 0.78f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.45f, 0.36f, 0.3f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.006f;
            RenderSettings.fogColor = new Color(0.93f, 0.86f, 0.76f);
        }

        private static Light CreateLight(string name, Transform parent, LightType type, Color color, float intensity)
        {
            Light light = new GameObject(name, typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(parent, false);
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return light;
        }

        private static void SetupPostProcess(Transform parent, Camera camera)
        {
            string path = OutputFolder + "/Title Volume Profile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            else
            {
                foreach (VolumeComponent component in profile.components.ToList())
                {
                    profile.components.Remove(component);
                    Object.DestroyImmediate(component, true);
                }
            }

            Bloom bloom = AddOverride<Bloom>(profile);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.75f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.82f));

            Tonemapping tonemapping = AddOverride<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.Neutral);

            ColorAdjustments color = AddOverride<ColorAdjustments>(profile);
            color.postExposure.Override(0.25f);
            color.contrast.Override(8f);
            color.saturation.Override(12f);
            color.colorFilter.Override(new Color(1f, 0.97f, 0.92f));

            WhiteBalance whiteBalance = AddOverride<WhiteBalance>(profile);
            whiteBalance.temperature.Override(10f);

            Vignette vignette = AddOverride<Vignette>(profile);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.25f, 0.15f, 0.1f));

            //캐릭터 뒤 배경만 흐리게 해서 메뉴가 잘 읽히게 한다.
            DepthOfField dof = AddOverride<DepthOfField>(profile);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(CameraDistance + 4f);
            dof.gaussianEnd.Override(CameraDistance + 45f);
            dof.gaussianMaxRadius.Override(1.2f);
            dof.highQualitySampling.Override(true);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            GameObject volumeObject = new GameObject("Title Volume");
            volumeObject.transform.SetParent(parent, false);
            Volume volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
        }

        private static T AddOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>();
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static void SetupDust(Transform parent, Anchors anchors)
        {
            GameObject dust = new GameObject("Dust Motes");
            dust.transform.SetParent(parent, false);
            dust.transform.SetPositionAndRotation(anchors.Focus + anchors.ToWindow * 3f + Vector3.up * 3f,
                Quaternion.LookRotation(anchors.ToWindow));

            ParticleSystem ps = dust.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            main.startColor = new Color(1f, 0.95f, 0.82f, 0.6f);
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 10f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 7f, 18f);

            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.15f;
            noise.frequency = 0.2f;
            noise.scrollSpeed = 0.1f;

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = fade;

            ParticleSystemRenderer renderer = dust.GetComponent<ParticleSystemRenderer>();
            renderer.material = AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterialPath);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        #endregion

        #region UI

        private static readonly Color Cream = new Color(1f, 0.95f, 0.87f);
        private static readonly Color DashColor = new Color(0.89f, 0.78f, 0.64f);
        private static readonly Color Ink = new Color(0.2f, 0.31f, 0.36f);
        private static readonly Color Sage = new Color(0.62f, 0.76f, 0.56f);
        private const float ItemSpacing = 78f;

        //설정 화면이 생기면 ("SETTINGS", TitleMenuAction.Settings)를 가운데에 다시 넣으면 된다.
        private static readonly (string label, TitleMenuAction action)[] MenuEntries =
        {
            ("PLAY", TitleMenuAction.StartGame),
            ("EXIT", TitleMenuAction.Quit),
        };

        private static void SetupUI(Transform parent)
        {
            TMP_FontAsset font = GetOrCreateFont();

            GameObject canvasObject = new GameObject("Title Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(parent, false);
            SetLayerRecursively(canvasObject, LayerMask.NameToLayer("UI"));

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform content = CreateRect("Content", canvasObject.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            CanvasGroup contentGroup = content.gameObject.AddComponent<CanvasGroup>();

            //로고
            RectTransform logo = CreateRect("Logo", content, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -90f), new Vector2(1000f, 260f));
            logo.gameObject.AddComponent<TitleFloat>();
            TextMeshProUGUI logoShadow = CreateText("Logo Shadow", logo, font, GameTitle, 170f, new Color(0.3f, 0.2f, 0.12f, 0.35f), TextAlignmentOptions.MidlineLeft);
            logoShadow.rectTransform.anchoredPosition = new Vector2(6f, -9f);
            CreateText("Logo Text", logo, font, GameTitle, 170f, new Color(1f, 0.97f, 0.9f), TextAlignmentOptions.MidlineLeft);

            //메뉴 패널 (크림색 + 점선 테두리 + 그림자)
            float panelHeight = 56f + ItemSpacing * MenuEntries.Length; //항목 수에 맞춰 높이 조절
            RectTransform panel = CreateRect("Menu Panel", content, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(170f, -150f), new Vector2(440f, panelHeight));
            RoundedRectGraphic panelShadow = CreateRounded("Shadow", panel, new Color(0.2f, 0.12f, 0.06f, 0.22f), 40f);
            Stretch(panelShadow.rectTransform, new Vector2(0f, -10f));
            RoundedRectGraphic panelFill = CreateRounded("Fill", panel, Cream, 40f);
            Stretch(panelFill.rectTransform, Vector2.zero);
            panelFill.SetOutline(DashColor, 3f, 14f, 14f, 9f);

            RectTransform itemsRoot = CreateRect("Items", panel, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            RoundedRectGraphic highlight = CreateRounded("Highlight", itemsRoot, Sage, 32f);
            SetCentered(highlight.rectTransform, Vector2.zero, new Vector2(330f, 64f));

            (string label, TitleMenuAction action)[] entries = MenuEntries;
            List<TitleMenuItem> items = new List<TitleMenuItem>();
            for (int i = 0; i < entries.Length; i++)
            {
                float y = ItemSpacing * ((entries.Length - 1) * 0.5f - i); //패널 가운데를 기준으로 위에서부터
                RectTransform itemRect = CreateRect(entries[i].label, itemsRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, y), new Vector2(360f, 64f));
                Image hitArea = itemRect.gameObject.AddComponent<Image>();
                hitArea.color = new Color(1f, 1f, 1f, 0f); //보이지 않는 마우스 판정 영역

                TextMeshProUGUI text = CreateText("Label", itemRect, font, entries[i].label, 44f, Ink, TextAlignmentOptions.Center);
                TitleMenuItem item = itemRect.gameObject.AddComponent<TitleMenuItem>();
                SerializedObject so = new SerializedObject(item);
                so.FindProperty("action").enumValueIndex = (int)entries[i].action;
                so.FindProperty("label").objectReferenceValue = text;
                so.ApplyModifiedPropertiesWithoutUndo();
                items.Add(item);
            }

            //화면 전체 페이드 (맨 위)
            RectTransform fadeRect = CreateRect("Fade", canvasObject.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Image fade = fadeRect.gameObject.AddComponent<Image>();
            fade.color = new Color(0.08f, 0.06f, 0.05f, 1f);
            fade.raycastTarget = false;

            TitleMenu menu = canvasObject.AddComponent<TitleMenu>();
            SerializedObject menuSo = new SerializedObject(menu);
            SerializedProperty itemsProperty = menuSo.FindProperty("items");
            itemsProperty.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
                itemsProperty.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            menuSo.FindProperty("highlight").objectReferenceValue = highlight.rectTransform;
            menuSo.FindProperty("content").objectReferenceValue = contentGroup;
            menuSo.FindProperty("fadeImage").objectReferenceValue = fade;
            menuSo.FindProperty("gameSceneName").stringValue = System.IO.Path.GetFileNameWithoutExtension(GameScenePath);
            menuSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            return rect;
        }

        private static RoundedRectGraphic CreateRounded(string name, Transform parent, Color color, float radius)
        {
            RectTransform rect = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
            RoundedRectGraphic graphic = rect.gameObject.AddComponent<RoundedRectGraphic>();
            graphic.color = color;
            graphic.Radius = radius;
            graphic.raycastTarget = false;
            return graphic;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, TMP_FontAsset font, string text, float size, Color color, TextAlignmentOptions alignment)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void Stretch(RectTransform rect, Vector2 offset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = offset;
        }

        private static void SetCentered(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            if (layer < 0) return;
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = layer;
        }

        //Luckiest Guy 폰트로 TMP 폰트 에셋을 만든다(한 번만). 한글은 없어서 메뉴는 영어로 쓴다.
        private static TMP_FontAsset GetOrCreateFont()
        {
            string path = OutputFolder + "/LuckiestGuy SDF.asset";
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing;

            Font source = AssetDatabase.LoadAssetAtPath<Font>(FontSourcePath);
            if (source == null)
            {
                Debug.LogWarning($"[TitleSceneBuilder] {FontSourcePath} 폰트가 없어 기본 폰트를 씁니다.");
                return TMP_Settings.defaultFontAsset;
            }

            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, false);
            font.name = "LuckiestGuy SDF";
            AssetDatabase.CreateAsset(font, path);

            if (font.material != null)
            {
                font.material.name = font.name + " Material";
                AssetDatabase.AddObjectToAsset(font.material, font);
            }
            foreach (Texture2D atlas in font.atlasTextures)
            {
                if (atlas == null) continue;
                atlas.name = font.name + " Atlas";
                AssetDatabase.AddObjectToAsset(atlas, font);
            }

            font.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !?'.,:-");
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        #endregion

        #region Project setup

        private static void EnsureEventSystem()
        {
            EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
            if (eventSystem == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                return;
            }

            //새 Input System만 켜져 있어서 옛 StandaloneInputModule은 에러가 난다.
            StandaloneInputModule legacy = eventSystem.GetComponent<StandaloneInputModule>();
            if (legacy != null) Object.DestroyImmediate(legacy);
            if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            eventSystem.gameObject.SetActive(true);
        }

        //타이틀에서 메인 씬으로 넘어가려면 두 씬이 빌드 목록에 있어야 한다.
        private static void EnsureBuildScenes()
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            bool changed = false;

            if (scenes.All(s => s.path != TitleScenePath))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(TitleScenePath, true));
                changed = true;
            }
            if (scenes.All(s => s.path != GameScenePath))
            {
                scenes.Insert(Mathf.Min(1, scenes.Count), new EditorBuildSettingsScene(GameScenePath, true));
                changed = true;
            }

            if (!changed) return;
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[TitleSceneBuilder] Build Settings 씬 목록에 Title_Scene / Main___Scene을 추가했습니다.");
        }

        #endregion
    }
}
