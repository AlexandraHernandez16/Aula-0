using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Aula0.Audio;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Sintetiza efectos de sonido y ambiente provisionales, SIN música de ningún tipo: pasos, puertas, clics, papel,
    /// torniquete, captura, zumbido de fluorescentes, ruido eléctrico, tono de sala, ventilador y crujidos del edificio.
    /// Son marcadores de posición no musicales hasta que existan los recursos definitivos.
    /// </summary>
    public static class AudioClipGenerator
    {
        const int Rate = 44100;
        const string Sfx = EdUtil.Root + "/Audio/SFX";
        const string Steps = EdUtil.Root + "/Audio/Footsteps";
        const string Ambient = EdUtil.Root + "/Audio/Ambient";
        public const string LibraryPath = EdUtil.Root + "/Audio/AudioLibrary.asset";

        public static AudioLibrary Run(bool force)
        {
            EdUtil.EnsureFolder(Sfx); EdUtil.EnsureFolder(Steps); EdUtil.EnsureFolder(Ambient);
            var lib = EdUtil.LoadOrCreate<AudioLibrary>(LibraryPath);
            if (!force && lib.fluorescentHum != null && lib.vhsHiss != null && lib.cameraOn != null && lib.cameraOn.Length > 0 && lib.footstepsMarble != null && lib.footstepsMarble.Length > 0) return lib;

            // Pasos del jugador por superficie
            lib.footstepsMarble = Variants(Steps, "step_marble", 4, i => Footstep(100 + i, 0.5f, 34f, 78f, 1f));
            lib.footstepsCarpet = Variants(Steps, "step_carpet", 4, i => Footstep(200 + i, 0.1f, 22f, 60f, 0.5f));
            lib.footstepsTile = Variants(Steps, "step_tile", 4, i => Footstep(300 + i, 0.38f, 42f, 84f, 1.3f));
            lib.teacherSteps = Variants(Steps, "step_teacher", 3, i => TeacherStep(400 + i));

            // Interacción
            lib.doorOpen = Variants(Sfx, "door_open", 2, i => DoorOpen(500 + i));
            lib.doorClose = Variants(Sfx, "door_close", 2, i => DoorClose(520 + i));
            lib.interact = Variants(Sfx, "interact", 2, i => Click(540 + i, 900f + i * 120f, 0.12f, 0.6f));
            lib.pickup = Variants(Sfx, "pickup_paper", 2, i => PaperRustle(560 + i));
            lib.flashlightOn = Variants(Sfx, "flashlight_on", 1, i => Click(580, 1900f, 0.07f, 0.9f));
            lib.flashlightOff = Variants(Sfx, "flashlight_off", 1, i => Click(590, 1300f, 0.07f, 0.8f));
            lib.turnstile = Variants(Sfx, "turnstile", 1, i => Turnstile());
            lib.hideEnter = Variants(Sfx, "hide_cloth", 2, i => Cloth(600 + i));
            lib.capture = Variants(Sfx, "capture", 1, i => Capture());
            lib.cameraOn = Variants(Sfx, "camera_on", 1, i => TapeClick(910, true));
            lib.cameraOff = Variants(Sfx, "camera_off", 1, i => TapeClick(920, false));

            // Ambiente
            lib.flickerBuzz = Variants(Ambient, "flicker_buzz", 3, i => FlickerBuzz(700 + i));
            lib.buildingCreaks = Variants(Ambient, "building_creak", 3, i => Creak(800 + i));
            lib.fluorescentHum = Single(Ambient, "fluorescent_hum", FluorescentHum());
            lib.electricNoise = Single(Ambient, "electric_noise", MakeLoop(ElectricNoise(), Rate / 4));
            lib.roomTone = Single(Ambient, "room_tone", MakeLoop(RoomTone(), Rate / 3));
            lib.fanHum = Single(Ambient, "fan_hum", FanHum());
            lib.vhsHiss = Single(Ambient, "vhs_hiss", MakeLoop(VhsHiss(), Rate / 4));

            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return lib;
        }

        // ---------- Archivos ----------
        static AudioClip[] Variants(string folder, string baseName, int count, Func<int, float[]> make)
        {
            var clips = new AudioClip[count];
            for (int i = 0; i < count; i++) clips[i] = Single(folder, count > 1 ? $"{baseName}_{i + 1}" : baseName, make(i));
            return clips;
        }

        static AudioClip Single(string folder, string name, float[] samples)
        {
            string path = folder + "/" + name + ".wav";
            WriteWav(path, samples);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        static void WriteWav(string path, float[] samples)
        {
            using (var fs = new FileStream(path, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                int dataBytes = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + dataBytes);
                w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' }); w.Write(16);
                w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(dataBytes);
                foreach (var s in samples) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32767f));
            }
        }

        // ---------- Síntesis ----------
        static float[] Normalize(float[] s, float peak)
        {
            float max = 0.0001f;
            foreach (var v in s) max = Mathf.Max(max, Mathf.Abs(v));
            float g = peak / max;
            for (int i = 0; i < s.Length; i++) s[i] *= g;
            return s;
        }

        static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

        static float[] Footstep(int seed, float lowpass, float decay, float thumpHz, float thump)
        {
            var r = new System.Random(seed);
            var s = new float[(int)(Rate * 0.2f)];
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise(r) - lp) * lowpass;
                float env = Mathf.Exp(-t * decay);
                float body = Mathf.Sin(2f * Mathf.PI * thumpHz * t) * Mathf.Exp(-t * 38f) * thump;
                float click = i < 60 ? Noise(r) * 0.6f * (lowpass > 0.3f ? 1f : 0.2f) : 0f;
                s[i] = lp * env * 1.6f + body * 0.5f + click;
            }
            return Normalize(s, 0.8f);
        }

        static float[] TeacherStep(int seed)
        {
            var r = new System.Random(seed);
            var s = new float[(int)(Rate * 0.34f)];
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise(r) - lp) * 0.08f;
                float body = Mathf.Sin(2f * Mathf.PI * 52f * t) * Mathf.Exp(-t * 11f);
                float drag = lp * Mathf.Exp(-t * 7f) * 0.8f;
                s[i] = (float)Math.Tanh((body + drag) * 2.2f);
            }
            return Normalize(s, 0.9f);
        }

        static float[] Click(int seed, float ringHz, float length, float amp)
        {
            var r = new System.Random(seed);
            var s = new float[(int)(Rate * length)];
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float burst = i < 140 ? Noise(r) * (1f - i / 140f) : 0f;
                s[i] = burst + Mathf.Sin(2f * Mathf.PI * ringHz * t) * Mathf.Exp(-t * 90f) * 0.5f;
            }
            return Normalize(s, amp);
        }

        static float[] PaperRustle(int seed)
        {
            var r = new System.Random(seed);
            var s = new float[(int)(Rate * 0.5f)];
            float hp = 0f, prev = 0f, gate = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float n = Noise(r);
                hp = 0.92f * (hp + n - prev); prev = n;
                if (i % 900 == 0) gate = (float)r.NextDouble();
                s[i] = hp * gate * Mathf.Exp(-t * 4f) * Mathf.Clamp01(t * 60f);
            }
            return Normalize(s, 0.55f);
        }

        static float[] Cloth(int seed)
        {
            var r = new System.Random(seed);
            var s = new float[(int)(Rate * 0.4f)];
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise(r) - lp) * 0.18f;
                s[i] = lp * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.4f)) * (0.7f + 0.3f * Mathf.Sin(t * 50f));
            }
            return Normalize(s, 0.5f);
        }

        /// <summary>Filtro de estado variable pasa-banda con frecuencia central variable.</summary>
        static float[] Creak(int seed)
        {
            var r = new System.Random(seed);
            float length = 2.4f + (seed % 3) * 0.5f;
            var s = new float[(int)(Rate * length)];
            float lp = 0f, bp = 0f;
            float baseHz = 90f + (seed % 3) * 35f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float fc = baseHz + 70f * Mathf.Sin(t * 1.7f) + 30f * Mathf.Sin(t * 7f);
                float f = 2f * Mathf.Sin(Mathf.PI * fc / Rate);
                float input = Noise(r) * 0.4f;
                float hp = input - lp - 0.04f * bp;
                bp += f * hp; lp += f * bp;
                float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / length)), 2f);
                float tick = (i % 14000 == 0) ? 0.5f : 0f;
                s[i] = bp * env * 0.9f + tick * Mathf.Exp(-(i % 14000) / 250f);
            }
            return Normalize(s, 0.6f);
        }

        static float[] DoorOpen(int seed)
        {
            var r = new System.Random(seed);
            var s = new float[(int)(Rate * 1.1f)];
            float lp = 0f, bp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float fc = 320f + 360f * (t / 1.1f) + 40f * Mathf.Sin(t * 30f);
                float f = 2f * Mathf.Sin(Mathf.PI * fc / Rate);
                float hp = Noise(r) - lp - 0.07f * bp;
                bp += f * hp; lp += f * bp;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.1f));
                float latch = i < 700 ? Noise(r) * (1f - i / 700f) * 1.2f : 0f;
                s[i] = bp * env * 0.9f + latch;
            }
            return Normalize(s, 0.7f);
        }

        static float[] DoorClose(int seed)
        {
            var r = new System.Random(seed);
            var s = new float[(int)(Rate * 0.45f)];
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise(r) - lp) * 0.12f;
                float thud = Mathf.Sin(2f * Mathf.PI * 62f * t) * Mathf.Exp(-t * 15f);
                float latch = (i > 5000 && i < 5500) ? Noise(r) * (1f - (i - 5000) / 500f) * 0.5f : 0f;
                s[i] = thud + lp * Mathf.Exp(-t * 20f) * 0.8f + latch;
            }
            return Normalize(s, 0.85f);
        }

        static float[] Turnstile()
        {
            var r = new System.Random(77);
            var s = new float[(int)(Rate * 1.1f)];
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise(r) - lp) * 0.2f;
                float whirr = lp * 0.25f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.8f));
                float phase = (t * 16f) % 1f;
                float ratchet = t < 0.8f ? Mathf.Exp(-phase * 40f) * Noise(r) * 0.8f : 0f;
                float clunk = t > 0.8f ? Mathf.Sin(2f * Mathf.PI * 88f * (t - 0.8f)) * Mathf.Exp(-(t - 0.8f) * 18f) : 0f;
                s[i] = whirr + ratchet + clunk;
            }
            return Normalize(s, 0.85f);
        }

        static float[] Capture()
        {
            var r = new System.Random(5);
            var s = new float[(int)(Rate * 1.8f)];
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise(r) - lp) * Mathf.Lerp(0.5f, 0.05f, t / 1.8f);
                float impact = Mathf.Sin(2f * Mathf.PI * 46f * t) * Mathf.Exp(-t * 4.5f);
                float rumble = lp * Mathf.Exp(-t * 1.6f);
                float hit = i < 2200 ? Noise(r) * (1f - i / 2200f) : 0f;
                s[i] = (float)Math.Tanh((impact * 1.6f + rumble * 1.4f + hit) * 1.4f);
            }
            return Normalize(s, 0.95f);
        }

        static float[] FlickerBuzz(int seed)
        {
            var r = new System.Random(seed);
            var s = new float[(int)(Rate * 0.4f)];
            float gate = 1f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                if (i % 1100 == 0) gate = r.NextDouble() > 0.35 ? 1f : 0.1f;
                float tone = Mathf.Sin(2f * Mathf.PI * 120f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 240f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 360f * t);
                s[i] = (tone * 0.4f + Noise(r) * 0.25f) * gate * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.4f));
            }
            return Normalize(s, 0.6f);
        }

        /// <summary>Clic mecánico de grabadora con un breve zumbido de motor (no es música).</summary>
        static float[] TapeClick(int seed, bool on)
        {
            var r = new System.Random(seed);
            var s = new float[(int)(Rate * 0.55f)];
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float click1 = i < 180 ? Noise(r) * (1f - i / 180f) : 0f;
                int j = i - (int)(Rate * 0.11f);
                float click2 = j >= 0 && j < 140 ? Noise(r) * (1f - j / 140f) * 0.8f : 0f;
                lp += (Noise(r) - lp) * 0.12f;
                float whirrEnv = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 0.1f) / 0.4f));
                float f = on ? Mathf.Lerp(90f, 170f, t / 0.5f) : Mathf.Lerp(170f, 80f, t / 0.5f);
                float motor = Mathf.Sin(2f * Mathf.PI * f * t) * 0.18f * whirrEnv + lp * 0.35f * whirrEnv;
                s[i] = click1 + click2 + motor;
            }
            return Normalize(s, 0.8f);
        }

        /// <summary>Siseo de cinta VHS: ruido filtrado con un leve aleteo de 50 Hz.</summary>
        static float[] VhsHiss()
        {
            var r = new System.Random(444);
            var s = new float[Rate * 4];
            float hp = 0f, prev = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float n = Noise(r);
                hp = 0.85f * (hp + n - prev); prev = n;
                float flutter = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.5f * t) * Mathf.Sin(2f * Mathf.PI * 1f * t);
                s[i] = hp * 0.5f * flutter + Mathf.Sin(2f * Mathf.PI * 50f * t) * 0.05f;
            }
            return Normalize(s, 0.5f);
        }

        static float[] FluorescentHum()
        {
            var s = new float[Rate * 2];
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float v = 0.5f * Mathf.Sin(2f * Mathf.PI * 120f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * 240f * t)
                        + 0.12f * Mathf.Sin(2f * Mathf.PI * 360f * t) + 0.1f * Mathf.Sin(2f * Mathf.PI * 60f * t);
                s[i] = v * (1f + 0.06f * Mathf.Sin(2f * Mathf.PI * 0.5f * t));
            }
            return Normalize(s, 0.5f);
        }

        static float[] FanHum()
        {
            var s = new float[Rate * 2];
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float v = 0.6f * Mathf.Sin(2f * Mathf.PI * 85f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * 170f * t);
                s[i] = v * (0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 3f * t));
            }
            return Normalize(s, 0.45f);
        }

        static float[] ElectricNoise()
        {
            var r = new System.Random(321);
            var s = new float[Rate * 6];
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                lp += (Noise(r) - lp) * 0.3f;
                float crackle = r.NextDouble() < 0.00045 ? Noise(r) * 1.5f : 0f;
                s[i] = lp * 0.06f + crackle;
                if (i > 0 && Mathf.Abs(s[i - 1]) > 0.3f) s[i] += s[i - 1] * 0.6f;
            }
            return Normalize(s, 0.5f);
        }

        static float[] RoomTone()
        {
            var r = new System.Random(654);
            var s = new float[Rate * 8];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise(r) - lp) * 0.025f;
                lp2 += (lp - lp2) * 0.2f;
                s[i] = lp2 * (0.8f + 0.2f * Mathf.Sin(t * 0.9f));
            }
            return Normalize(s, 0.4f);
        }

        /// <summary>Convierte un ruido en bucle sin costura mezclando el final con el principio.</summary>
        static float[] MakeLoop(float[] a, int fade)
        {
            int n = a.Length - fade;
            var o = new float[n];
            Array.Copy(a, o, n);
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                o[i] = a[i] * k + a[n + i] * (1f - k);
            }
            return o;
        }
    }
}
