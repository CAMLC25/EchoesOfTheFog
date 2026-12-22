using System;
using System.IO;
using System.Text;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Interaction;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EchoesOfTheFog.Editor
{
    public static class ScoutCarAudioSetup
    {
        private const string Audio = "Assets/Game/Audio";
        private const string Folder = Audio + "/Vehicles/ScoutCar";
        private const string Original = Audio + "/Dodge-WC52-Sound-Effects--Dodge-WC52-1943-Military-Truck--SONNISS.mp3";
        private const string Recording = Folder + "/DodgeWC52Source.mp3";
        private const string Loop = Folder + "/EngineLoop.wav";

        public static void Apply()
        {
            if (!AssetDatabase.IsValidFolder(Audio + "/Vehicles")) AssetDatabase.CreateFolder(Audio, "Vehicles");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Audio + "/Vehicles", "ScoutCar");
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(Recording) == null)
            {
                string error = AssetDatabase.MoveAsset(Original, Recording);
                if (error.Length > 0) throw new InvalidOperationException(error);
            }
            CreateLoop(AssetDatabase.LoadAssetAtPath<AudioClip>(Recording));
            AssetDatabase.ImportAsset(Loop, ImportAssetOptions.ForceSynchronousImport);

            ProjectBackups.PreserveAsset(GameScenes.Village, "BeforeScoutCarAudio");
            var scene = EditorSceneManager.OpenScene(GameScenes.Village);
            var sign = GameObject.Find("NGUỒN ĐIỆN CẦU") ?? GameObject.Find("MÁY PHÁT ĐIỆN");
            sign.name = "MÁY PHÁT ĐIỆN";
            sign.GetComponent<TextMeshPro>().text = sign.name;
            var departure = UnityEngine.Object.FindFirstObjectByType<VillageDeparture>();
            var speaker = departure.vehicle.Find("Engine audio");
            if (!speaker)
            {
                speaker = new GameObject("Engine audio").transform;
                speaker.SetParent(departure.vehicle, false);
            }
            var source = speaker.TryGetComponent(out AudioSource existing) ? existing : speaker.gameObject.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Loop);
            if (!source.clip) throw new InvalidOperationException("The Scout Car engine loop failed to import.");
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = .75f;
            source.volume = .19f;
            source.pitch = .87f;
            source.minDistance = 6f;
            source.maxDistance = 22f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.dopplerLevel = 0f;
            var data = new SerializedObject(departure);
            data.FindProperty("engineAudio").objectReferenceValue = source;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);
        }

        private static void CreateLoop(AudioClip clip)
        {
            if (!clip || clip.length < 4f) throw new InvalidOperationException("A Scout Car recording of at least four seconds is required.");
            var data = new float[clip.samples * clip.channels];
            if (!clip.GetData(data, 0)) throw new InvalidOperationException("Could not read Scout Car audio samples.");
            int rate = clip.frequency;
            var mono = new float[clip.samples];
            for (int frame = 0; frame < mono.Length; frame++)
            {
                for (int channel = 0; channel < clip.channels; channel++) mono[frame] += data[frame * clip.channels + channel];
                mono[frame] /= clip.channels;
            }
            int block = rate / 4;
            const int window = 12;
            var energy = new float[mono.Length / block];
            for (int i = 0; i < energy.Length; i++)
            {
                float sum = 0;
                for (int frame = i * block; frame < (i + 1) * block; frame++) sum += mono[frame] * mono[frame];
                energy[i] = Mathf.Sqrt(sum / block);
            }
            int start = 0;
            float best = float.PositiveInfinity;
            for (int i = 2; i + window + 2 < energy.Length; i++)
            {
                float min = float.PositiveInfinity, max = 0, sum = 0;
                for (int j = i; j < i + window; j++)
                {
                    min = Mathf.Min(min, energy[j]);
                    max = Mathf.Max(max, energy[j]);
                    sum += energy[j];
                }
                float average = sum / window;
                if (min < .018f) continue;
                float score = (max - min) / average;
                if (score >= best) continue;
                best = score;
                start = i * block;
            }
            if (float.IsInfinity(best)) throw new InvalidOperationException("Could not find a continuous engine segment.");
            int fade = rate / 5;
            int frames = block * window - fade;
            using var writer = new BinaryWriter(File.Create(Loop));
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + frames * 2);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(rate);
            writer.Write(rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(frames * 2);
            for (int i = 0; i < frames; i++)
            {
                float sample = mono[start + i + fade];
                if (i >= frames - fade)
                {
                    int overlap = i - (frames - fade);
                    sample = Mathf.Lerp(sample, mono[start + overlap], overlap / (float)(fade - 1));
                }
                writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(sample, -1f, 1f) * 32767f));
            }
            Debug.Log($"Scout Car: {clip.length:F2}s source, loop from {start / (float)rate:F2}s ({frames / (float)rate:F2}s).");
        }
    }
}
