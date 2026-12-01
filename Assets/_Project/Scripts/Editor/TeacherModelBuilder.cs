using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Aula0.AI;

namespace Aula0.EditorTools
{
    public enum TeacherVariant { Hostile, Harmless }

    /// <summary>
    /// Criatura alta y flaca de la imagen de referencia del equipo (profesor hostil) y su versión calmada (inofensivo).
    ///
    /// <b>La pose está horneada en el prefab</b> (no depende de que corra la animación): pelvis a ~1.3 m, columna inclinada 40°
    /// hacia adelante, cuello de 0.45 m inclinado 35° más, cabeza ladeada 25° en Z y girada 10° en Y, hombros caídos 15°, brazos de
    /// 1.6 m (0.8 + 0.8) con el codo flexionado 20°, manos a ~0.15 m del suelo, piernas de 0.8 + 0.8 m con las rodillas hacia
    /// adelante y abiertas 15°. <see cref="TeacherVisual"/> anima a partir de esa misma pose.
    ///
    /// Formas sin cubos para el cuerpo: torso de 8 lados estrecho (0.35 × 0.20 m, más delgado en la cintura), extremidades de
    /// conos de 6 lados (grosor 0.10 m en el hombro y 0.07 m en la muñeca) con esferas de 6 lados en las articulaciones, cabeza
    /// ovalada de 8 lados (0.22 × 0.30 × 0.24 m) con cuencas hundidas, mandíbula caída y dientes de cono irregulares, manos de
    /// palma de 0.12 m y 4 dedos de 0.28 m con 3 falanges que se curvan como garras, 26 mechones finos de pelo, lentes de dos aros
    /// torcidos con puente, corbata de 0.08 × 0.7 m pegada al pecho y camisa separada (torso y mangas largas rotas).
    ///
    /// Estilo PS1/Backrooms: caras planas sin suavizado, textura de 256×256 con filtro Point y sin mipmaps, material Lit sin
    /// brillo, ojos blancos emisivos y un Point Light tenue (rango 3, intensidad 0.4) pegado al monstruo.
    ///
    /// Jerarquía: Visual &gt; Hips &gt; { LegL &gt; LowerLegL &gt; FootL, LegR…, Torso (columna) &gt; Chest &gt; { Neck &gt; Head, ShoulderL &gt; ArmL &gt;
    /// ForearmL &gt; HandL &gt; FingerL0..4, ShoulderR…, Tie } }.
    ///
    /// <b>Inofensivo:</b> mismo cuerpo y familia de formas, más erguido y bajo, manos normales, ojos apagados con pupila, boca
    /// cerrada, pelo peinado, camisa más limpia y chaleco azul (diferencia sutil, GDD §12).
    ///
    /// El menú <c>Aula 0 &gt; Aplicar aspecto a los profesores</c> (o <c>Library/aula0_monster.request</c>) actualiza
    /// <c>Teacher_Hostile.prefab</c> y <c>Teacher_Harmless.prefab</c> en su sitio (conserva IA, NavMeshAgent y referencias de las
    /// escenas) y deja la copia solo visual <c>Monster_Tall.prefab</c>. <c>KitBuilder.Teacher()</c> usa el mismo código. El
    /// prefab del inofensivo lo genera <c>Level05Builder</c> con su modelo antiguo: tras reconstruir el Nivel 5 hay que volver
    /// a ejecutar el menú.
    /// </summary>
    public static class TeacherModelBuilder
    {
        const string ModelFolder = EdUtil.Root + "/Art/Models/Teacher";
        const string TexFolder = EdUtil.Root + "/Art/Textures/Characters";
        const string MatFolder = EdUtil.Root + "/Art/Materials/Characters";
        public const string HostilePrefab = EdUtil.Root + "/Prefabs/Enemies/Teacher_Hostile.prefab";
        public const string HarmlessPrefab = EdUtil.Root + "/Prefabs/Enemies/Teacher_Harmless.prefab";
        public const string MonsterPrefab = EdUtil.Root + "/Prefabs/Enemies/Monster_Tall.prefab";

        // Colores de la referencia (claros para verse con poca luz).
        static readonly Color SkinColor = new Color(0.604f, 0.584f, 0.518f);   // #9A9584
        static readonly Color ShirtColor = new Color(0.710f, 0.682f, 0.612f);  // #B5AE9C
        static readonly Color DarkColor = new Color(0.071f, 0.063f, 0.063f);   // #121010
        static readonly Color StainColor = new Color(0.290f, 0.169f, 0.133f);  // #4A2B22

        public struct Rig
        {
            public Transform hips, legL, legR, kneeL, kneeR, torso, chest, armL, armR, foreL, foreR, neck, head;
        }

        /// <summary>Vestuario alternativo del mismo cuerpo (guardias del Nivel 7: uniforme, sin corbata ni pelo porque llevan gorra).</summary>
        public sealed class BodyOptions
        {
            public Material shirt, pants, shoe, badge;   // badge: placa del uniforme en el pecho (opcional)
            public bool tie = true, hair = true, glow = true, vest = true;
        }

        /// <summary>Medidas y postura de cada variante (todo en un sitio para ajustarlo fácil). Metros y grados.</summary>
        struct Spec
        {
            public float spine;                 // pelvis -> hombros
            public float neckLen;
            public float thigh;                 // muslo = pantorrilla
            public float thighForward, thighOut; // rodilla hacia adelante y hacia afuera
            public float upperArm, foreArm, elbowFlex, shoulderDrop;
            public float palm, fingers;         // largo de la palma y de los dedos
            public float torsoLean, neckTilt, armRest, armSwing, legSwing;
            public float headRoll, headYaw, headPitch;   // horneados en el pivote Head
            public float armSplay;              // apertura de los brazos hacia afuera (negativo = hacia adentro)
            public float limp, bodyRoll, headLoll, ticAmount, ticThreshold, kneeSwing, stepRate;
            public Vector3 eyes;
            public float agentHeight;
        }

        static Spec SpecOf(TeacherVariant v)
        {
            if (v == TeacherVariant.Hostile)
                return new Spec
                {
                    spine = 0.95f, neckLen = 0.45f, thigh = 0.8f, thighForward = 33f, thighOut = 15f,
                    upperArm = 0.8f, foreArm = 0.8f, elbowFlex = 20f, shoulderDrop = 15f, palm = 0.12f, fingers = 0.28f,
                    torsoLean = 40f, neckTilt = 20f, armRest = -34f, armSwing = 8f, legSwing = 22f,
                    headRoll = 25f, headYaw = 10f, headPitch = -45f, armSplay = -4f,
                    limp = 0.35f, bodyRoll = 6f, headLoll = 6f, ticAmount = 1.2f, ticThreshold = 0.74f, kneeSwing = 20f, stepRate = 0.6f,
                    eyes = new Vector3(0f, 2.0f, 0.9f), agentHeight = 2.9f
                };
            return new Spec
            {
                spine = 0.85f, neckLen = 0.36f, thigh = 0.68f, thighForward = 24f, thighOut = 6f,
                upperArm = 0.68f, foreArm = 0.62f, elbowFlex = 12f, shoulderDrop = 6f, palm = 0.10f, fingers = 0.13f,
                torsoLean = 2f, neckTilt = 3f, armRest = 0f, armSwing = 14f, legSwing = 20f,   // = los valores que ya fijan Level03Builder y Level04Builder en sus instancias
                headRoll = 6f, headYaw = 3f, headPitch = 0f, armSplay = 3f,
                limp = 0.1f, bodyRoll = 3f, headLoll = 3f, ticAmount = 0f, ticThreshold = 1f, kneeSwing = 16f, stepRate = 0.8f,
                eyes = new Vector3(0f, 1.95f, 0.4f), agentHeight = 2.5f
            };
        }

        /// <summary>Rodilla (relativa a la cadera) y tobillo (relativo a la rodilla) de la pierna del lado <paramref name="s"/>.</summary>
        static void LegPose(Spec sp, float s, out Vector3 knee, out Vector3 ankleFromKnee)
        {
            float t = sp.thigh;
            float dx = t * Mathf.Sin(sp.thighOut * Mathf.Deg2Rad);
            float dz = t * Mathf.Sin(sp.thighForward * Mathf.Deg2Rad);
            float dy = Mathf.Sqrt(Mathf.Max(0.01f, t * t - dx * dx - dz * dz));
            knee = new Vector3(s * dx, -dy, dz);
            ankleFromKnee = new Vector3(-s * dx, -dy, -dz);
        }

        /// <summary>Altura de la cadera: la que deja las suelas de los pies en el suelo.</summary>
        static float HipHeight(Spec sp)
        {
            LegPose(sp, 1f, out var knee, out var ankle);
            return -(knee.y + ankle.y) + 0.045f;
        }

        // ---------------------------------------------------------------- menú

        [MenuItem("Aula 0/Aplicar aspecto a los profesores")]
        public static void ApplyToPrefabs()
        {
            ApplyToPrefab(HostilePrefab, TeacherVariant.Hostile);
            ApplyToPrefab(HarmlessPrefab, TeacherVariant.Harmless);
            CreateMonsterPreview();
            AssetDatabase.SaveAssets();
        }

        static void ApplyToPrefab(string path, TeacherVariant variant)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                Debug.LogWarning("[TeacherModelBuilder] No existe " + path + "; se omite (hay que construir el kit / el Nivel 5 antes).");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var visual = root.transform.Find("Visual");
                var tv = visual != null ? visual.GetComponent<TeacherVisual>() : null;
                if (visual == null || tv == null)
                {
                    Debug.LogError("[TeacherModelBuilder] " + path + " no tiene 'Visual' con TeacherVisual; no se modifica.");
                    return;
                }

                var rig = Build(visual, variant);
                Configure(root.transform, tv, rig, variant);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[TeacherModelBuilder] Aspecto " + variant + " aplicado a " + path + ".");
        }

        /// <summary>Copia solo visual (sin IA) del monstruo, para verla y probarla suelta en una escena.</summary>
        static void CreateMonsterPreview()
        {
            var go = new GameObject("Monster_Tall");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            var tv = visual.AddComponent<TeacherVisual>();
            var rig = Build(visual.transform, TeacherVariant.Hostile);
            Configure(go.transform, tv, rig, TeacherVariant.Hostile);
            PrefabUtility.SaveAsPrefabAsset(go, MonsterPrefab);
            Object.DestroyImmediate(go);
            Debug.Log("[TeacherModelBuilder] Copia visual guardada en " + MonsterPrefab + ".");
        }

        /// <summary>
        /// Asigna huesos y parámetros de animación, <b>hornea la pose</b> (la misma que calcula TeacherVisual en reposo), coloca los
        /// ojos de la IA y ajusta la altura del volumen.
        /// </summary>
        public static void Configure(Transform root, TeacherVisual tv, Rig rig, TeacherVariant variant)
        {
            var sp = SpecOf(variant);
            EdUtil.Set(tv, "leftArm", rig.armL);
            EdUtil.Set(tv, "rightArm", rig.armR);
            EdUtil.Set(tv, "leftLeg", rig.legL);
            EdUtil.Set(tv, "rightLeg", rig.legR);
            EdUtil.Set(tv, "leftKnee", rig.kneeL);
            EdUtil.Set(tv, "rightKnee", rig.kneeR);
            EdUtil.Set(tv, "neck", rig.neck);
            EdUtil.Set(tv, "torso", rig.torso);
            EdUtil.Set(tv, "torsoLean", sp.torsoLean);
            EdUtil.Set(tv, "neckTilt", sp.neckTilt);
            EdUtil.Set(tv, "armRestAngle", sp.armRest);
            EdUtil.Set(tv, "armSplay", sp.armSplay);
            EdUtil.Set(tv, "armSwingDegrees", sp.armSwing);
            EdUtil.Set(tv, "legSwingDegrees", sp.legSwing);
            EdUtil.Set(tv, "limp", sp.limp);
            EdUtil.Set(tv, "bodyRoll", sp.bodyRoll);
            EdUtil.Set(tv, "headRoll", 0f);        // la cabeza ya va ladeada de fábrica (pivote Head)
            EdUtil.Set(tv, "headLoll", sp.headLoll);
            EdUtil.Set(tv, "ticAmount", sp.ticAmount);
            EdUtil.Set(tv, "ticThreshold", sp.ticThreshold);
            EdUtil.Set(tv, "kneeBase", 0f);
            EdUtil.Set(tv, "kneeSwing", sp.kneeSwing);
            EdUtil.Set(tv, "stepRate", sp.stepRate);

            BakePose(rig, variant);

            // Con el torso encorvado la cabeza queda por delante: los ojos de la IA la siguen (altura sin cambio para no alterar el sigilo).
            var eyes = root.Find("Eyes");
            if (eyes != null) eyes.localPosition = sp.eyes;

            // Volumen a la nueva altura.
            var agent = root.GetComponent<NavMeshAgent>();
            if (agent != null) agent.height = sp.agentHeight;
            var cc = root.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.height = 2.7f;
                cc.center = new Vector3(0f, 1.35f, 0f);
            }
        }

        /// <summary>Hornea la pose en reposo (la misma que calculan TeacherVisual y GuardVisual con el personaje quieto).</summary>
        public static void BakePose(Rig rig, TeacherVariant variant)
        {
            var sp = SpecOf(variant);
            rig.torso.localRotation = Quaternion.Euler(sp.torsoLean, 0f, 3f);
            rig.neck.localRotation = Quaternion.Euler(sp.neckTilt, 0f, 0f);
            rig.armL.localRotation = Quaternion.Euler(sp.armRest, 0f, sp.armSplay);
            rig.armR.localRotation = Quaternion.Euler(sp.armRest, 0f, -sp.armSplay);
        }

        // ---------------------------------------------------------------- modelo

        /// <summary>
        /// Construye el modelo bajo <paramref name="visual"/>. Borra lo que hubiera dentro de Visual (el componente
        /// <see cref="TeacherVisual"/> y la IA del prefab no se tocan) y crea la jerarquía completa de huesos.
        /// </summary>
        public static Rig Build(Transform visual, TeacherVariant variant)
        {
            return BuildBody(visual, variant, null);
        }

        /// <summary>Igual que <see cref="Build"/> pero con vestuario alternativo (<paramref name="o"/>).</summary>
        public static Rig BuildBody(Transform visual, TeacherVariant variant, BodyOptions o)
        {
            EdUtil.EnsureFolder(ModelFolder);
            EdUtil.EnsureFolder(TexFolder);
            EdUtil.EnsureFolder(MatFolder);

            bool hostile = variant == TeacherVariant.Hostile;
            var sp = SpecOf(variant);
            string pre = hostile ? "TM_" : "TH_";

            // El modelo antiguo (cajas) se retira por completo.
            for (int i = visual.childCount - 1; i >= 0; i--) Object.DestroyImmediate(visual.GetChild(i).gameObject);
            var oldMr = visual.GetComponent<MeshRenderer>();
            if (oldMr != null) Object.DestroyImmediate(oldMr);
            var oldMf = visual.GetComponent<MeshFilter>();
            if (oldMf != null) Object.DestroyImmediate(oldMf);

            // ---- materiales (Lit sin brillo)
            Material skin, shirt;
            if (hostile)
            {
                skin = Lit("M_TM_Skin", Color.white, SurfaceTexture("TM_Skin", SkinColor, SkinColor * 0.62f, StainColor, 11, 0.8f, true), 0f);
                shirt = Lit("M_TM_Shirt", Color.white, SurfaceTexture("TM_Shirt", ShirtColor, ShirtColor * 0.62f, StainColor, 23, 0.60f, false), 0f);
            }
            else
            {
                skin = Lit("M_TH_Skin", Color.white, SurfaceTexture("TH_Skin", SkinColor * 1.05f, SkinColor * 0.8f, StainColor, 31, 0.92f, false), 0f);
                shirt = Lit("M_TH_Shirt", Color.white, SurfaceTexture("TH_Shirt", ShirtColor * 1.04f, ShirtColor * 0.85f, StainColor, 37, 0.92f, false), 0f);
            }
            var dark = Lit("M_TM_Dark", DarkColor, null, 0f);                                       // pantalón, corbata, zapatos, pelo
            var vest = Lit("M_TH_Vest", new Color(0.16f, 0.24f, 0.34f), null, 0f);
            var glasses = Lit("M_TM_Glasses", new Color(0.02f, 0.02f, 0.02f), null, 0f);
            var socket = Lit("M_TM_Socket", new Color(0.015f, 0.015f, 0.015f), null, 0f);
            var gums = Lit("M_TM_Gums", new Color(0.09f, 0.02f, 0.02f), null, 0f);
            var teethMat = Lit("M_TM_Teeth", new Color(0.62f, 0.57f, 0.42f), null, 0f);
            Material eyeMat;
            if (hostile)
            {
                eyeMat = Lit("M_TM_Eye", Color.white, null, 0f);
                eyeMat.EnableKeyword("_EMISSION");
                eyeMat.SetColor("_EmissionColor", new Color(3.2f, 3.2f, 3.0f));
                eyeMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                EditorUtility.SetDirty(eyeMat);
            }
            else
            {
                eyeMat = Lit("M_TH_Eye", new Color(0.78f, 0.76f, 0.70f), null, 0f);
            }

            if (o != null && o.shirt != null) shirt = o.shirt;
            var pantsMat = o != null && o.pants != null ? o.pants : dark;
            var shoeMat = o != null && o.shoe != null ? o.shoe : dark;
            bool withTie = o == null || o.tie, withHair = o == null || o.hair, withGlow = o == null || o.glow, withVest = o == null || o.vest;

            // ---- huesos
            float hipY = HipHeight(sp);
            var rig = new Rig();
            rig.hips = Pivot(visual, "Hips", new Vector3(0f, hipY, 0f));
            rig.torso = Pivot(rig.hips, "Torso", Vector3.zero);                       // columna: TeacherVisual la inclina
            rig.chest = Pivot(rig.torso, "Chest", new Vector3(0f, 0.48f, -0.03f));
            float chestTop = sp.spine - 0.48f;
            rig.neck = Pivot(rig.chest, "Neck", new Vector3(0f, chestTop, 0.03f));
            rig.head = Pivot(rig.neck, "Head", new Vector3(0f, sp.neckLen, 0.04f));
            rig.head.localRotation = Quaternion.Euler(sp.headPitch, sp.headYaw, sp.headRoll);   // cabeza ladeada, girada y levantada de fábrica

            // ---- cadera, columna y pecho (la camisa es una malla separada)
            Part(rig.hips, "Pelvis", Save(pre + "Pelvis", PelvisMesh(pre + "Pelvis")), pantsMat, Vector3.zero);
            Part(rig.torso, "ShirtSpine", Save(pre + "ShirtSpine", ShirtSpineMesh(pre + "ShirtSpine")), shirt, Vector3.zero);
            Part(rig.chest, "ShirtChest", Save(pre + "ShirtChest", ShirtChestMesh(chestTop, pre + "ShirtChest")), shirt, Vector3.zero);
            if (o != null && o.badge != null) Part(rig.chest, "Badge", Save(pre + "Badge", BadgeMesh(chestTop, pre + "Badge")), o.badge, Vector3.zero);
            if (!hostile && withVest) Part(rig.chest, "Vest", Save(pre + "Vest", VestMesh(chestTop, pre + "Vest")), vest, Vector3.zero);

            // Corbata: tira de 0.08 × 0.7 m pegada al pecho; con el torso inclinado cuelga hacia adelante.
            var tiePivot = Pivot(rig.chest, "Tie", new Vector3(0f, chestTop - 0.02f, 0.095f));
            tiePivot.localRotation = Quaternion.Euler(-6f, 0f, 2f);
            if (withTie) Part(tiePivot, "TieMesh", Save(pre + "Tie", TieMesh(pre + "Tie")), hostile ? dark : Lit("M_TH_Tie", new Color(0.10f, 0.12f, 0.22f), null, 0f), Vector3.zero);

            // ---- piernas: muslo hacia adelante y abierto, pantorrilla de vuelta, pie largo
            foreach (float s in new[] { -1f, 1f })
            {
                string sfx = s < 0f ? "L" : "R";
                LegPose(sp, s, out var kneePos, out var anklePos);
                var leg = Pivot(rig.hips, "Leg" + sfx, new Vector3(s * 0.09f, 0f, 0f));
                var knee = Pivot(leg, "LowerLeg" + sfx, kneePos);
                var foot = Pivot(knee, "Foot" + sfx, anklePos);
                Part(leg, "UpperLeg", Save(pre + "UpperLeg" + sfx, UpperLegMesh(kneePos, pre + "UpperLeg" + sfx)), pantsMat, Vector3.zero);
                Part(knee, "LowerLegMesh", Save(pre + "LowerLeg" + sfx, LowerLegMesh(anklePos, pre + "LowerLeg" + sfx)), pantsMat, Vector3.zero);
                Part(foot, "FootMesh", Save(pre + "Foot" + sfx, FootMesh(pre + "Foot" + sfx)), shoeMat, Vector3.zero);
                if (s < 0f) { rig.legL = leg; rig.kneeL = knee; } else { rig.legR = leg; rig.kneeR = knee; }
            }

            // ---- brazos: hombro (caído) > brazo > antebrazo (codo flexionado) > mano > dedos
            foreach (float s in new[] { -1f, 1f })
            {
                string sfx = s < 0f ? "L" : "R";
                var shoulder = Pivot(rig.chest, "Shoulder" + sfx, new Vector3(0f, chestTop - 0.05f, 0f));
                float dropY = -0.17f * Mathf.Tan(sp.shoulderDrop * Mathf.Deg2Rad);          // hombros caídos (la clavícula baja hacia afuera)
                Part(shoulder, "Clavicle", Save(pre + "Clavicle" + sfx, ClavicleMesh(s, dropY, pre + "Clavicle" + sfx)), shirt, Vector3.zero);

                var arm = Pivot(shoulder, "Arm" + sfx, new Vector3(s * 0.17f, dropY, 0.01f));
                var elbowPos = new Vector3(s * 0.025f, -sp.upperArm, 0.03f);
                var fore = Pivot(arm, "Forearm" + sfx, elbowPos);
                fore.localRotation = Quaternion.Euler(-sp.elbowFlex, 0f, 0f);               // codo flexionado hacia adelante
                var wristPos = new Vector3(s * 0.012f, -sp.foreArm, 0f);
                var hand = Pivot(fore, "Hand" + sfx, wristPos);

                Part(arm, "UpperArm", Save(pre + "UpperArm" + sfx, UpperArmMesh(elbowPos, pre + "UpperArm" + sfx)), skin, Vector3.zero);
                Part(arm, "ShirtUpperSleeve", Save(pre + "UpperSleeve" + sfx, UpperSleeveMesh(elbowPos, hostile, pre + "UpperSleeve" + sfx)), shirt, Vector3.zero);
                Part(fore, "ForearmMesh", Save(pre + "Forearm" + sfx, ForearmMesh(wristPos, pre + "Forearm" + sfx)), skin, Vector3.zero);
                if (hostile) Part(fore, "ShirtForeSleeve", Save(pre + "ForeSleeve" + sfx, ForeSleeveMesh(wristPos, pre + "ForeSleeve" + sfx)), shirt, Vector3.zero);
                Part(hand, "Palm", Save(pre + "Palm" + sfx, PalmMesh(sp.palm, pre + "Palm" + sfx)), skin, Vector3.zero);

                // Cuatro dedos con 3 falanges que se curvan hacia adentro como garras (y un pulgar corto); cada uno con su pivote.
                float[] fx = { -0.032f, -0.011f, 0.011f, 0.032f };
                float[] fl = { 0.85f, 1.0f, 0.95f, 0.8f };
                for (int f = 0; f < 4; f++)
                {
                    var fp = Pivot(hand, "Finger" + sfx + f, new Vector3(fx[f], -sp.palm, 0f));
                    Part(fp, "FingerMesh", Save(pre + "Finger" + sfx + f, FingerMesh(fx[f] * s, sp.fingers * fl[f], hostile, pre + "Finger" + sfx + f)), skin, Vector3.zero);
                }
                var thumb = Pivot(hand, "Finger" + sfx + "4", new Vector3(-s * 0.034f, -sp.palm * 0.45f, 0f));
                Part(thumb, "FingerMesh", Save(pre + "Thumb" + sfx, ThumbMesh(-s, sp.fingers * 0.36f, hostile, pre + "Thumb" + sfx)), skin, Vector3.zero);

                if (s < 0f) { rig.armL = arm; rig.foreL = fore; } else { rig.armR = arm; rig.foreR = fore; }
            }

            // ---- cuello largo y delgado, cabeza ovalada con cuencas hundidas, mandíbula caída y dientes
            Part(rig.neck, "NeckMesh", Save(pre + "Neck", NeckMesh(sp.neckLen, pre + "Neck")), skin, Vector3.zero);
            Part(rig.head, "Skull", Save(pre + "Head", HeadMesh(pre + "Head")), skin, Vector3.zero);
            if (withHair) Part(rig.head, "Hair", Save(pre + "Hair", HairMesh(hostile, pre + "Hair")), dark, Vector3.zero);
            Part(rig.head, "Sockets", Save(pre + "Sockets", SocketsMesh(pre + "Sockets")), socket, Vector3.zero);
            Part(rig.head, "MouthCavity", Save(pre + "Mouth", MouthMesh(hostile, pre + "Mouth")), gums, Vector3.zero);
            if (hostile) Part(rig.head, "Teeth", Save(pre + "Teeth", TeethMesh(pre + "Teeth")), teethMat, Vector3.zero);

            // Lentes torcidos sobre la cara (el pivote va en el centro de los lentes).
            var glassesGo = Part(rig.head, "Glasses", Save(pre + "Glasses", GlassesMesh(pre + "Glasses")), glasses, new Vector3(0f, 0.19f, 0.172f));
            glassesGo.transform.localRotation = Quaternion.Euler(0f, 0f, hostile ? 9f : 2f);

            // Ojos: blancos y brillantes sin pupila (hostil) / apagados con pupila (inofensivo).
            float es = hostile ? 1.25f : 0.9f;
            Eye(rig.head, "EyeL", new Vector3(-0.04f, 0.19f, 0.148f), eyeMat, es);
            Eye(rig.head, "EyeR", new Vector3(0.04f, 0.19f, 0.148f), eyeMat, es);
            if (!hostile)
            {
                var pupil = Lit("M_TH_Pupil", new Color(0.02f, 0.02f, 0.02f), null, 0f);
                Eye(rig.head, "PupilL", new Vector3(-0.04f, 0.19f, 0.158f), pupil, 0.4f);
                Eye(rig.head, "PupilR", new Vector3(0.04f, 0.19f, 0.158f), pupil, 0.4f);
            }

            // Luz tenue pegada al monstruo para que se distinga en la oscuridad.
            if (hostile && withGlow)
            {
                var glow = new GameObject("GlowLight");
                glow.transform.SetParent(rig.chest, false);
                glow.transform.localPosition = new Vector3(0f, 0.2f, 0.35f);
                var l = glow.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 3f;
                l.intensity = 0.4f;
                l.color = new Color(0.9f, 0.92f, 0.85f);
                l.shadows = LightShadows.None;
                l.lightmapBakeType = LightmapBakeType.Realtime;
            }

            return rig;
        }

        // ---------------------------------------------------------------- mallas del cuerpo

        static Mesh PelvisMesh(string name)
        {
            var mb = new MB { jitter = 0.004f };
            mb.Prism(new Vector3(0f, -0.08f, 0f), new Vector3(0f, 0.10f, 0f), 0.15f, 0.09f, 0.125f, 0.08f, 8);
            mb.Ball(new Vector3(-0.09f, -0.02f, 0f), 0.065f);   // articulaciones de la cadera
            mb.Ball(new Vector3(0.09f, -0.02f, 0f), 0.065f);
            return mb.ToMesh(name);
        }

        /// <summary>Camisa, parte baja: cintura estrecha (0.24 m) que se ensancha hacia el pecho, con faldones rotos colgando.</summary>
        static Mesh ShirtSpineMesh(string name)
        {
            var mb = new MB { jitter = 0.005f };
            mb.Prism(new Vector3(0f, 0f, 0f), new Vector3(0f, 0.48f, -0.03f), 0.125f, 0.082f, 0.16f, 0.095f, 8);
            // Faldones rotos (tiras planas) colgando de la cintura.
            mb.Prism(new Vector3(-0.09f, -0.01f, 0.07f), new Vector3(-0.10f, -0.17f, 0.085f), 0.03f, 0.004f, 0.012f, 0.004f, 4);
            mb.Prism(new Vector3(0.03f, -0.01f, 0.085f), new Vector3(0.04f, -0.22f, 0.10f), 0.035f, 0.004f, 0.01f, 0.004f, 4);
            mb.Prism(new Vector3(0.11f, -0.01f, 0.04f), new Vector3(0.13f, -0.14f, 0.05f), 0.025f, 0.004f, 0.01f, 0.004f, 4);
            mb.Prism(new Vector3(-0.02f, -0.01f, -0.085f), new Vector3(-0.03f, -0.18f, -0.095f), 0.04f, 0.004f, 0.012f, 0.004f, 4);
            return mb.ToMesh(name);
        }

        /// <summary>Camisa, parte alta: pecho de 0.35 m de ancho y 0.2 m de fondo, con la joroba y el cuello de la camisa.</summary>
        static Mesh ShirtChestMesh(float top, string name)
        {
            var mb = new MB { jitter = 0.005f };
            mb.Prism(new Vector3(0f, 0f, 0f), new Vector3(0f, top * 0.55f, 0.03f), 0.16f, 0.095f, 0.175f, 0.10f, 8);
            mb.Prism(new Vector3(0f, top * 0.55f, 0.03f), new Vector3(0f, top, 0.03f), 0.175f, 0.10f, 0.16f, 0.085f, 8);
            mb.Prism(new Vector3(0f, top, 0.03f), new Vector3(0f, top + 0.07f, 0.05f), 0.16f, 0.085f, 0.055f, 0.045f, 8);   // trapecios: hombros caídos
            mb.Ellipsoid(new Vector3(0f, top * 0.42f, -0.07f), 0.09f, 0.10f, 0.05f, 8, 4);                // joroba discreta
            mb.Prism(new Vector3(-0.05f, top + 0.005f, 0.07f), new Vector3(-0.015f, top + 0.05f, 0.075f), 0.035f, 0.006f, 0.02f, 0.006f, 4);  // cuello
            mb.Prism(new Vector3(0.05f, top + 0.005f, 0.07f), new Vector3(0.015f, top + 0.05f, 0.075f), 0.035f, 0.006f, 0.02f, 0.006f, 4);
            return mb.ToMesh(name);
        }

        /// <summary>Placa del uniforme sobre el pecho izquierdo (coordenadas del pivote Chest).</summary>
        static Mesh BadgeMesh(float top, string name)
        {
            var mb = new MB();
            mb.Block(new Vector3(-0.1f, top * 0.62f, 0.128f), new Vector3(0.07f, 0.08f, 0.012f), Vector3.zero);
            return mb.ToMesh(name);
        }

        /// <summary>Chaleco del inofensivo: un poco más grande que la camisa.</summary>
        static Mesh VestMesh(float top, string name)
        {
            var mb = new MB { jitter = 0.003f };
            mb.Prism(new Vector3(0f, 0.02f, 0.012f), new Vector3(0f, top * 0.55f, 0.04f), 0.168f, 0.105f, 0.184f, 0.11f, 8);
            mb.Prism(new Vector3(0f, top * 0.55f, 0.04f), new Vector3(0f, top * 0.9f, 0.04f), 0.184f, 0.11f, 0.17f, 0.095f, 8);
            return mb.ToMesh(name);
        }

        /// <summary>Corbata en su propio pivote: origen en el nudo, tira de 0.08 m de ancho y 0.7 m de largo hacia -Y.</summary>
        static Mesh TieMesh(string name)
        {
            var mb = new MB();
            mb.Block(new Vector3(0f, 0f, 0f), new Vector3(0.05f, 0.055f, 0.022f), Vector3.zero);                                    // nudo
            mb.Block(new Vector3(0f, -0.33f, 0.004f), new Vector3(0.05f, 0.6f, 0.008f), new Vector3(0f, 0f, 1.5f));                // tira
            mb.Block(new Vector3(0f, -0.65f, 0.006f), new Vector3(0.08f, 0.1f, 0.008f), new Vector3(0f, 0f, 1.5f));                // punta ancha
            return mb.ToMesh(name);
        }

        /// <summary>Clavícula corta que baja hacia el hombro (hombros caídos).</summary>
        static Mesh ClavicleMesh(float s, float dropY, string name)
        {
            var mb = new MB { jitter = 0.003f };
            var end = new Vector3(s * 0.17f, dropY, 0.01f);
            mb.Prism(Vector3.zero, end, 0.04f, 0.04f, 0.052f, 0.052f, 6);
            mb.Ball(end, 0.056f);   // articulación del hombro
            return mb.ToMesh(name);
        }

        // ---------------------------------------------------------------- piernas

        static Mesh UpperLegMesh(Vector3 knee, string name)
        {
            var mb = new MB { jitter = 0.004f };
            mb.Prism(Vector3.zero, knee, 0.06f, 0.06f, 0.047f, 0.047f, 6);
            mb.Ball(Vector3.zero, 0.062f);
            mb.Ball(knee, 0.052f);                                  // rodilla
            return mb.ToMesh(name);
        }

        static Mesh LowerLegMesh(Vector3 ankle, string name)
        {
            var mb = new MB { jitter = 0.004f };
            mb.Prism(Vector3.zero, ankle, 0.045f, 0.045f, 0.032f, 0.032f, 6);
            mb.Ball(ankle, 0.036f);                                 // tobillo
            return mb.ToMesh(name);
        }

        static Mesh FootMesh(string name)
        {
            var mb = new MB { jitter = 0.003f };
            mb.Prism(new Vector3(0f, -0.01f, -0.04f), new Vector3(0f, -0.025f, 0.27f), 0.045f, 0.035f, 0.03f, 0.022f, 5);
            return mb.ToMesh(name);
        }

        // ---------------------------------------------------------------- brazos y manos

        /// <summary>Brazo de piel (origen en el hombro): cono de 6 lados, 0.10 m de grosor arriba y 0.084 en el codo, con esfera en el codo.</summary>
        static Mesh UpperArmMesh(Vector3 elbow, string name)
        {
            var mb = new MB { jitter = 0.003f };
            mb.Prism(Vector3.zero, elbow, 0.05f, 0.05f, 0.042f, 0.042f, 6);
            mb.Ball(elbow, 0.046f);
            return mb.ToMesh(name);
        }

        /// <summary>Manga larga de la camisa sobre el brazo (hostil: arrugada).</summary>
        static Mesh UpperSleeveMesh(Vector3 elbow, bool hostile, string name)
        {
            var mb = new MB { jitter = hostile ? 0.006f : 0.002f };
            mb.Prism(new Vector3(0f, 0.04f, 0f), elbow * 0.98f, 0.066f, 0.066f, 0.056f, 0.056f, 6);
            return mb.ToMesh(name);
        }

        /// <summary>Antebrazo de piel (origen en el codo): cono de 6 lados que llega a 0.07 m de grosor en la muñeca, con esfera.</summary>
        static Mesh ForearmMesh(Vector3 wrist, string name)
        {
            var mb = new MB { jitter = 0.003f };
            mb.Prism(Vector3.zero, wrist, 0.042f, 0.042f, 0.035f, 0.035f, 6);
            mb.Ball(wrist, 0.038f);
            return mb.ToMesh(name);
        }

        /// <summary>Manga rota del antebrazo: cubre casi todo el antebrazo y termina en jirones colgando.</summary>
        static Mesh ForeSleeveMesh(Vector3 wrist, string name)
        {
            var mb = new MB { jitter = 0.006f };
            var end = wrist * 0.8f;
            mb.Prism(new Vector3(0f, 0.03f, 0f), end, 0.054f, 0.054f, 0.046f, 0.046f, 6);
            // Jirones de tela colgando del borde roto.
            mb.Prism(end + new Vector3(-0.03f, 0f, 0.0f), end + new Vector3(-0.035f, -0.12f, 0.01f), 0.018f, 0.004f, 0.006f, 0.004f, 4);
            mb.Prism(end + new Vector3(0.025f, 0f, 0.03f), end + new Vector3(0.03f, -0.18f, 0.045f), 0.02f, 0.004f, 0.006f, 0.004f, 4);
            mb.Prism(end + new Vector3(0.0f, 0f, -0.035f), end + new Vector3(0.0f, -0.09f, -0.04f), 0.016f, 0.004f, 0.006f, 0.004f, 4);
            return mb.ToMesh(name);
        }

        /// <summary>Palma de 0.12 m (origen en la muñeca).</summary>
        static Mesh PalmMesh(float palm, string name)
        {
            var mb = new MB { jitter = 0.002f };
            mb.Prism(Vector3.zero, new Vector3(0f, -palm, 0f), 0.036f, 0.013f, 0.046f, 0.016f, 6);
            return mb.ToMesh(name);
        }

        /// <summary>
        /// Dedo de 3 falanges (origen en el nudillo) que se curva hacia adentro como garra: la punta termina casi horizontal.
        /// Nudillos con esferas de 6 lados. <paramref name="x"/> separa los dedos hacia afuera; <paramref name="length"/> es el largo total.
        /// </summary>
        static Mesh FingerMesh(float x, float length, bool hostile, string name)
        {
            var mb = new MB();
            float curl = hostile ? 1f : 0.25f;
            float[] seg = { 0.39f, 0.32f, 0.29f };                  // reparto del largo (suma 1)
            float[] ang = { 18f * curl, 55f * curl, 95f * curl };    // curvatura acumulada hacia adelante
            float spread = x * 0.5f;
            float[] r0 = { 0.0085f, 0.0075f, 0.006f };
            float[] r1 = { 0.0075f, 0.006f, hostile ? 0.0012f : 0.0045f };
            var p = Vector3.zero;
            for (int i = 0; i < 3; i++)
            {
                float a = ang[i] * Mathf.Deg2Rad;
                float l = length * seg[i];
                var next = p + new Vector3(spread * seg[i], -Mathf.Cos(a) * l, Mathf.Sin(a) * l);
                mb.Prism(p, next, r0[i], r0[i] * 0.9f, r1[i], r1[i] * 0.9f, 4);
                mb.Ball(p, 0.0095f - i * 0.0012f);                   // nudillo
                p = next;
            }
            return mb.ToMesh(name);
        }

        static Mesh ThumbMesh(float dirX, float length, bool hostile, string name)
        {
            var mb = new MB();
            float curl = hostile ? 1f : 0.3f;
            var p0 = Vector3.zero;
            var p1 = new Vector3(dirX * 0.012f, -length * 0.55f, 0.03f * curl);
            var p2 = new Vector3(dirX * 0.018f, -length * 0.95f, 0.09f * curl);
            mb.Prism(p0, p1, 0.011f, 0.01f, 0.008f, 0.0075f, 4);
            mb.Prism(p1, p2, 0.008f, 0.0075f, hostile ? 0.002f : 0.005f, hostile ? 0.002f : 0.0045f, 4);
            mb.Ball(p1, 0.009f);
            return mb.ToMesh(name);
        }

        // ---------------------------------------------------------------- cuello y cabeza (coordenadas del pivote Head: origen en la base del cráneo)

        static Mesh NeckMesh(float length, string name)
        {
            var mb = new MB { jitter = 0.002f };
            mb.Prism(Vector3.zero, new Vector3(0f, length, 0.04f), 0.050f, 0.046f, 0.040f, 0.038f, 6);
            mb.Ball(Vector3.zero, 0.05f);
            mb.Ball(new Vector3(0f, length, 0.04f), 0.038f);
            return mb.ToMesh(name);
        }

        /// <summary>Cabeza ovalada de 8 lados (0.22 × 0.30 × 0.24 m) con mandíbula caída, ceja, nariz de cono y orejas.</summary>
        static Mesh HeadMesh(string name)
        {
            var mb = new MB { jitter = 0.003f };
            // Los pivotes Head y Neck están desplazados: el neck termina en y = -0.04 (se solapa con la base del cráneo).
            mb.Ellipsoid(new Vector3(0f, 0.12f, 0.04f), 0.11f, 0.15f, 0.12f, 8, 6);                    // cráneo
            mb.Ellipsoid(new Vector3(0f, -0.035f, 0.075f), 0.062f, 0.055f, 0.07f, 8, 4);                // mandíbula caída
            mb.Ellipsoid(new Vector3(0f, 0.235f, 0.125f), 0.095f, 0.013f, 0.02f, 8, 3);                 // ceja pesada
            mb.Prism(new Vector3(0f, 0.15f, 0.150f), new Vector3(0f, 0.105f, 0.182f), 0.017f, 0.017f, 0.004f, 0.004f, 4);   // nariz de cono
            mb.Ellipsoid(new Vector3(-0.108f, 0.14f, 0.03f), 0.012f, 0.032f, 0.02f, 6, 3);              // orejas
            mb.Ellipsoid(new Vector3(0.108f, 0.14f, 0.03f), 0.012f, 0.032f, 0.02f, 6, 3);
            return mb.ToMesh(name);
        }

        /// <summary>26 mechones finos (conos de 0.01 m de grosor y 0.12 m de largo) en distintas direcciones; el inofensivo, un casquete peinado.</summary>
        static Mesh HairMesh(bool hostile, string name)
        {
            var mb = new MB();
            var c = new Vector3(0f, 0.12f, 0.04f);
            if (!hostile)
            {
                mb.Ellipsoid(c + new Vector3(0f, 0.012f, -0.005f), 0.113f, 0.155f, 0.122f, 8, 6);
                return mb.ToMesh(name);
            }
            var rng = new System.Random(7);
            for (int i = 0; i < 26; i++)
            {
                float az = (float)(rng.NextDouble() * Mathf.PI * 2f);
                float el = (35f + (float)rng.NextDouble() * 50f) * Mathf.Deg2Rad;
                var n = new Vector3(Mathf.Cos(el) * Mathf.Cos(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(az));
                var b = c + new Vector3(n.x * 0.11f, n.y * 0.15f, n.z * 0.12f);
                var dir = (n + new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() * 0.6f - 0.2f, (float)rng.NextDouble() - 0.5f) * 0.8f).normalized;
                var mid = b + dir * 0.07f;
                var dir2 = (dir + new Vector3(((float)rng.NextDouble() - 0.5f) * 0.9f, -0.25f - (float)rng.NextDouble() * 0.5f, ((float)rng.NextDouble() - 0.5f) * 0.9f)).normalized;
                mb.Prism(b, mid, 0.004f, 0.004f, 0.003f, 0.003f, 3);
                mb.Prism(mid, mid + dir2 * 0.06f, 0.003f, 0.003f, 0.0006f, 0.0006f, 3);
            }
            return mb.ToMesh(name);
        }

        /// <summary>Lentes de dos aros finos y un puente (origen en el centro; el pivote los inclina). Aros de 8 segmentos.</summary>
        static Mesh GlassesMesh(string name)
        {
            var mb = new MB();
            const float radius = 0.03f, tube = 0.0028f;
            foreach (float cx in new[] { -0.04f, 0.04f })
            {
                for (int i = 0; i < 8; i++)
                {
                    float a0 = i / 8f * Mathf.PI * 2f, a1 = (i + 1) / 8f * Mathf.PI * 2f;
                    var p0 = new Vector3(cx + Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius, 0f);
                    var p1 = new Vector3(cx + Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius, 0f);
                    mb.Prism(p0, p1, tube, tube, tube, tube, 4);
                }
            }
            mb.Prism(new Vector3(-0.012f, 0.008f, 0f), new Vector3(0.012f, 0.008f, 0f), tube, tube, tube, tube, 4);   // puente
            foreach (float sx in new[] { -1f, 1f })
                mb.Prism(new Vector3(sx * 0.07f, 0.005f, -0.002f), new Vector3(sx * 0.105f, 0.005f, -0.12f), tube, tube, tube, tube, 4);
            return mb.ToMesh(name);
        }

        /// <summary>Cuencas hundidas y oscuras: de ahí salen los ojos brillantes.</summary>
        static Mesh SocketsMesh(string name)
        {
            var mb = new MB();
            mb.Ellipsoid(new Vector3(-0.04f, 0.19f, 0.135f), 0.034f, 0.03f, 0.016f, 8, 4);
            mb.Ellipsoid(new Vector3(0.04f, 0.19f, 0.135f), 0.034f, 0.03f, 0.016f, 8, 4);
            return mb.ToMesh(name);
        }

        /// <summary>Interior de la boca: hostil = muy abierta (encías oscuras); inofensivo = línea cerrada.</summary>
        static Mesh MouthMesh(bool hostile, string name)
        {
            var mb = new MB();
            if (hostile)
                mb.Ellipsoid(new Vector3(0f, 0.035f, 0.128f), 0.052f, 0.042f, 0.024f, 8, 4);
            else
                mb.Ellipsoid(new Vector3(0f, 0.045f, 0.138f), 0.03f, 0.005f, 0.01f, 6, 3);
            return mb.ToMesh(name);
        }

        /// <summary>Dientes irregulares como conos pequeños: alturas e inclinaciones distintas y varios huecos.</summary>
        static Mesh TeethMesh(string name)
        {
            var mb = new MB();
            var rng = new System.Random(3);
            for (int i = 0; i < 9; i++)
            {
                float x = -0.042f + i * (0.084f / 8f);
                float z = 0.152f - x * x * 3.5f;
                if (i != 3)   // falta un diente arriba
                {
                    float len = 0.015f + (float)rng.NextDouble() * 0.02f;
                    float lean = ((float)rng.NextDouble() - 0.5f) * 0.012f;
                    mb.Prism(new Vector3(x, 0.07f, z), new Vector3(x + lean, 0.07f - len, z + 0.004f), 0.0055f, 0.0045f, 0.0008f, 0.0008f, 4);
                }
                if (i != 6)   // y otro abajo
                {
                    float len = 0.013f + (float)rng.NextDouble() * 0.018f;
                    float lean = ((float)rng.NextDouble() - 0.5f) * 0.012f;
                    mb.Prism(new Vector3(x, 0.0f, z), new Vector3(x + lean, len, z + 0.004f), 0.0055f, 0.0045f, 0.0008f, 0.0008f, 4);
                }
            }
            return mb.ToMesh(name);
        }

        // ---------------------------------------------------------------- utilidades de escena y assets

        static Transform Pivot(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            return t;
        }

        static GameObject Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }

        static void Eye(Transform parent, string name, Vector3 localPos, Material mat, float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(0.030f, 0.024f, 0.016f) * size;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Guarda la malla como asset conservando su GUID si ya existía (los prefabs no pierden la referencia).</summary>
        static Mesh Save(string name, Mesh built)
        {
            string path = ModelFolder + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(built, path);
                return built;
            }
            existing.Clear();
            EditorUtility.CopySerialized(built, existing);
            existing.name = name;
            Object.DestroyImmediate(built);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// <summary>Material URP/Lit sin brillo: smoothness 0, sin reflejos ni especular (aspecto mate PS1).</summary>
        static Material Lit(string name, Color color, Texture2D albedo, float smoothness)
        {
            string path = MatFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", albedo);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_SpecularHighlights", 0f);
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Textura de 256×256 con filtro Point y sin mipmaps: ruido, suciedad, manchas de sangre seca (#4A2B22) y, en la piel,
        /// venas apenas visibles. <paramref name="stainThreshold"/>: cuanto más bajo, más manchas (0.6 muy manchado, 0.9 casi limpio).
        /// </summary>
        static Texture2D SurfaceTexture(string name, Color baseColor, Color dirt, Color stain, int seed, float stainThreshold, bool veins)
        {
            const int size = 256;
            string assetPath = TexFolder + "/" + name + ".png";
            var pixels = new Color[size * size];
            var rng = new System.Random(seed);
            float ox = seed * 13.7f, oy = seed * 7.3f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n1 = Mathf.PerlinNoise(ox + x * 0.025f, oy + y * 0.025f);
                    float n2 = Mathf.PerlinNoise(ox + 50f + x * 0.07f, oy + 50f + y * 0.07f);
                    float n3 = Mathf.PerlinNoise(ox + 90f + x * 0.2f, oy + 90f + y * 0.2f);
                    Color c = baseColor * (0.92f + 0.14f * n3);
                    float k = Mathf.Clamp01((n1 - 0.45f) / 0.3f);
                    k = k * k * (3f - 2f * k);
                    c = Color.Lerp(c, dirt, k * 0.8f);
                    if (n2 > stainThreshold - 0.1f && n1 > 0.4f) c = Color.Lerp(c, stain, 0.8f);
                    if (rng.NextDouble() < 0.008) c *= 0.8f;
                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            }
            if (veins)
            {
                // Venas apenas visibles: caminatas aleatorias de 1 píxel, gris azulado muy tenue.
                var vein = new Color(0.40f, 0.44f, 0.46f, 1f);
                for (int v = 0; v < 18; v++)
                {
                    int px = rng.Next(size), py = rng.Next(size);
                    for (int step = 0; step < 80; step++)
                    {
                        int i = ((py + size) % size) * size + ((px + size) % size);
                        pixels[i] = Color.Lerp(pixels[i], vein, 0.45f);
                        px += rng.Next(-1, 2);
                        py += rng.Next(0, 2);
                    }
                }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(assetPath), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        // ---------------------------------------------------------------- constructor de mallas

        /// <summary>
        /// Constructor mínimo de mallas low-poly con caras planas (cada cara con sus propios vértices, sin suavizado).
        /// <see cref="jitter"/> mueve los vértices unos milímetros de forma determinista (el mismo punto se mueve igual en todas
        /// sus caras, así no se abren grietas) para que las extremidades no parezcan perfectas.
        /// </summary>
        sealed class MB
        {
            const float Tile = 0.35f;   // metros que cubre una repetición de la textura
            public float jitter;

            readonly List<Vector3> verts = new List<Vector3>();
            readonly List<Vector2> uvs = new List<Vector2>();
            readonly List<int> tris = new List<int>();

            /// <summary>Cuadrilátero con la normal hacia fuera del punto <paramref name="inside"/>.</summary>
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside, float u0, float v0, float u1, float v1)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                Vector3 center = (a + b + c + d) * 0.25f;
                if (Vector3.Dot(n, center - inside) < 0f)
                {
                    Vector3 tmp = b; b = d; d = tmp;
                }
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new Vector2(u0, v0)); uvs.Add(new Vector2(u1, v0)); uvs.Add(new Vector2(u1, v1)); uvs.Add(new Vector2(u0, v1));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, Vector2 ua, Vector2 ub, Vector2 uc)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                Vector3 center = (a + b + c) / 3f;
                if (Vector3.Dot(n, center - inside) < 0f)
                {
                    Vector3 tmp = b; b = c; c = tmp;
                    Vector2 t2 = ub; ub = uc; uc = t2;
                }
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                uvs.Add(ua); uvs.Add(ub); uvs.Add(uc);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            }

            /// <summary>Prisma cónico de sección elíptica entre dos puntos (extremidades, dedos, conos de dientes y pelo).</summary>
            public void Prism(Vector3 p0, Vector3 p1, float rx0, float rz0, float rx1, float rz1, int sides)
            {
                Vector3 dir = (p1 - p0).normalized;
                Vector3 side = Vector3.right - dir * Vector3.Dot(Vector3.right, dir);
                if (side.sqrMagnitude < 1e-4f) side = Vector3.forward - dir * Vector3.Dot(Vector3.forward, dir);
                side.Normalize();
                Vector3 fwd = Vector3.Cross(side, dir).normalized;
                Vector3 mid = (p0 + p1) * 0.5f;

                var r0 = new Vector3[sides];
                var r1 = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float a = (i + 0.5f) / sides * Mathf.PI * 2f;
                    float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                    r0[i] = p0 + side * (cs * rx0) + fwd * (sn * rz0);
                    r1[i] = p1 + side * (cs * rx1) + fwd * (sn * rz1);
                }
                float circ = Mathf.PI * (rx0 + rz0 + rx1 + rz1) * 0.5f;
                float uT = Mathf.Max(0.25f, circ / Tile), vT = Mathf.Max(0.25f, (p1 - p0).magnitude / Tile);
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    Quad(r0[i], r0[j], r1[j], r1[i], mid, i / (float)sides * uT, 0f, (i + 1) / (float)sides * uT, vT);
                    Tri(p0, r0[j], r0[i], p1, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1f, 0f));
                    Tri(p1, r1[i], r1[j], p0, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1f, 0f));
                }
            }

            /// <summary>Elipsoide de pocos lados (cráneo, joroba, mandíbula, cuencas, esferas de las articulaciones).</summary>
            public void Ellipsoid(Vector3 c, float rx, float ry, float rz, int sides, int rings)
            {
                float uT = Mathf.Max(0.25f, Mathf.PI * (rx + rz) / Tile), vT = Mathf.Max(0.25f, Mathf.PI * ry / Tile);
                var pts = new Vector3[rings + 1][];
                for (int j = 0; j <= rings; j++)
                {
                    float th = Mathf.PI * j / rings;
                    float y = Mathf.Cos(th), r = Mathf.Sin(th);
                    pts[j] = new Vector3[sides];
                    for (int i = 0; i < sides; i++)
                    {
                        float a = (i + 0.5f) / sides * Mathf.PI * 2f;
                        pts[j][i] = c + new Vector3(Mathf.Cos(a) * rx * r, y * ry, Mathf.Sin(a) * rz * r);
                    }
                }
                for (int j = 0; j < rings; j++)
                {
                    for (int i = 0; i < sides; i++)
                    {
                        int k = (i + 1) % sides;
                        float u0 = i / (float)sides * uT, u1 = (i + 1) / (float)sides * uT;
                        float v0 = j / (float)rings * vT, v1 = (j + 1) / (float)rings * vT;
                        if (j == 0)
                            Tri(pts[0][0], pts[1][k], pts[1][i], c, new Vector2((u0 + u1) * 0.5f, v0), new Vector2(u1, v1), new Vector2(u0, v1));
                        else if (j == rings - 1)
                            Tri(pts[rings][0], pts[j][i], pts[j][k], c, new Vector2((u0 + u1) * 0.5f, v1), new Vector2(u0, v0), new Vector2(u1, v0));
                        else
                            Quad(pts[j][i], pts[j][k], pts[j + 1][k], pts[j + 1][i], c, u0, v0, u1, v1);
                    }
                }
            }

            /// <summary>Esfera de 6 lados para las articulaciones.</summary>
            public void Ball(Vector3 c, float radius)
            {
                Ellipsoid(c, radius, radius, radius, 6, 4);
            }

            /// <summary>Caja de centro, tamaño y rotación (en grados) dados (solo para la corbata).</summary>
            public void Block(Vector3 center, Vector3 size, Vector3 euler)
            {
                var rot = Quaternion.Euler(euler);
                Vector3 h = size * 0.5f;
                var p = new Vector3[8];
                for (int i = 0; i < 8; i++)
                {
                    p[i] = center + rot * new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
                }
                Face(p, 0, 1, 3, 2, center);
                Face(p, 4, 5, 7, 6, center);
                Face(p, 0, 2, 6, 4, center);
                Face(p, 1, 3, 7, 5, center);
                Face(p, 0, 1, 5, 4, center);
                Face(p, 2, 3, 7, 6, center);
            }

            void Face(Vector3[] p, int a, int b, int c, int d, Vector3 inside)
            {
                float w = (p[b] - p[a]).magnitude / Tile, h = (p[d] - p[a]).magnitude / Tile;
                Quad(p[a], p[b], p[c], p[d], inside, 0f, 0f, Mathf.Max(0.25f, w), Mathf.Max(0.25f, h));
            }

            static float Hash(Vector3 p, float salt)
            {
                float h = Mathf.Sin(Vector3.Dot(p * 1000f, new Vector3(127.1f, 311.7f, 74.7f)) + salt) * 43758.5453f;
                return h - Mathf.Floor(h);
            }

            public Mesh ToMesh(string name)
            {
                if (jitter > 0f)
                {
                    for (int i = 0; i < verts.Count; i++)
                    {
                        Vector3 p = verts[i];
                        verts[i] = p + new Vector3(Hash(p, 1f) - 0.5f, Hash(p, 2f) - 0.5f, Hash(p, 3f) - 0.5f) * (2f * jitter);
                    }
                }
                var m = new Mesh { name = name };
                m.SetVertices(verts);
                m.SetUVs(0, uvs);
                m.SetTriangles(tris, 0);
                m.RecalculateNormals();   // caras planas: cada cara tiene sus vértices
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
