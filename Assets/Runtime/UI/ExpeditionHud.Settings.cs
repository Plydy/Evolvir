using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static Evolvir.ExpeditionText;

namespace Evolvir
{
    public sealed partial class ExpeditionHud
    {
        const string Prefix = "Evolvir.Settings.";
        const string ScreenSize = Prefix + "Size";
        const string Full = Prefix + "Full";
        const string Quality = Prefix + "Quality";
        const string Sync = Prefix + "Sync";

        static Vector2Int[] Sizes()
        {
            var display = Screen.currentResolution;
            return Screen.resolutions.Select(r => new Vector2Int(r.width,r.height))
                .Append(new Vector2Int(display.width,display.height))
                .Where(r => r.x >= 800 && r.y >= 540).Distinct()
                .OrderBy(r => r.x).ThenBy(r => r.y).ToArray();
        }

        static string SizeName(Vector2Int size) => $"{size.x} × {size.y}";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RestorePreferences()
        {
            AudioListener.volume = ExpeditionAudio.Master;
            int preset = Array.IndexOf(QualitySettings.names, PlayerPrefs.GetString(Quality));
            if (preset >= 0) QualitySettings.SetQualityLevel(preset);
            if (!Application.isMobilePlatform && PlayerPrefs.HasKey(Sync))
                QualitySettings.vSyncCount = PlayerPrefs.GetInt(Sync);
            if (Application.isEditor || Application.isMobilePlatform || !PlayerPrefs.HasKey(ScreenSize)) return;
            var size = Sizes().FirstOrDefault(s => SizeName(s) == PlayerPrefs.GetString(ScreenSize));
            if (size.x > 0) SetDisplay(size, PlayerPrefs.GetInt(Full) == 1);
        }

        static void SetDisplay(Vector2Int size, bool full)
        {
            Screen.SetResolution(size.x, size.y, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        const string FpsKey = Prefix + "FPS";
        RectTransform fpsPanel;
        Text fpsText;
        bool showFps, sampling;
        int frames, totalFrames;
        double seconds, totalSeconds;

        void BuildFps()
        {
            fpsPanel = Box(gameplay, "Frame rate", Background);
            Place(fpsPanel, 0, 1, 157, -129, 282, 29);
            fpsPanel.GetComponent<Image>().raycastTarget = false;
            fpsText = Type(fpsPanel, "", 16, Teal, TextAnchor.MiddleCenter);
            fpsText.raycastTarget = false;
            Stretch(fpsText.rectTransform);
            SetFps(PlayerPrefs.GetInt(FpsKey) == 1);
        }

        void SetFps(bool enabled)
        {
            showFps = enabled;
            fpsPanel.gameObject.SetActive(enabled);
            noticePlate.anchoredPosition = new Vector2(157, enabled ? -202 : -169);
            sampling = false;
            frames = totalFrames = 0;
            seconds = totalSeconds = 0;
            fpsText.text = "FPS ...";
        }

        void OnApplicationPause(bool paused) => sampling = false;
        void OnApplicationFocus(bool focused) => sampling = false;

        void MeasureFps()
        {
            if (!showFps) return;
            if (page != ExpeditionPage.None || session.Progress == null || !Application.isFocused)
            {
                sampling = false;
                return;
            }
            if (!sampling)
            {
                sampling = true;
                return;
            }
            frames++;
            seconds += Time.unscaledDeltaTime;
            if (seconds < 1) return;
            totalFrames += frames;
            totalSeconds += seconds;
            string avg = Language == "pl" ? "\u015arednia" : "Avg";
            fpsText.text = $"FPS {frames/seconds:F0}   {avg} {totalFrames/totalSeconds:F1}   {totalSeconds:F0} s";
            frames = 0;
            seconds = 0;
        }

        void Settings()
        {
            bool pl = Language == "pl";
            Stepper(Tr("Language"), () => pl ? "Polski" : "English", _ => ApplyLanguage(pl ? "en" : "pl"));
            Volume(pl ? "Głośność ogólna" : "Master volume", "Master");
            Volume(pl ? "Muzyka" : "Music", "Music");
            Volume(pl ? "Efekty" : "Effects", "Effects");
            var presets = QualitySettings.names;
            Stepper(pl ? "Grafika" : "Graphics", () => presets[QualitySettings.GetQualityLevel()], delta =>
            {
                int next = (QualitySettings.GetQualityLevel()+delta+presets.Length)%presets.Length;
                QualitySettings.SetQualityLevel(next);
                PlayerPrefs.SetString(Quality,presets[next]);
                if (!Application.isMobilePlatform && PlayerPrefs.HasKey(Sync))
                    QualitySettings.vSyncCount = PlayerPrefs.GetInt(Sync);
            });
            Stepper(pl ? "Licznik FPS" : "FPS counter",
                () => showFps ? (pl ? "W\u0142." : "On") : (pl ? "Wy\u0142." : "Off"), _ =>
                {
                    SetFps(!showFps);
                    PlayerPrefs.SetInt(FpsKey, showFps ? 1 : 0);
                });
            if (Application.isMobilePlatform) return;
            Stepper("VSync", () => QualitySettings.vSyncCount > 0 ? (pl ? "Wł." : "On") : (pl ? "Wył." : "Off"), _ =>
            {
                QualitySettings.vSyncCount = QualitySettings.vSyncCount == 0 ? 1 : 0;
                PlayerPrefs.SetInt(Sync,QualitySettings.vSyncCount);
            });
            var sizes = Sizes();
            if (sizes.Length == 0) return;
            int index = Array.FindIndex(sizes,s => SizeName(s)==PlayerPrefs.GetString(ScreenSize));
            if (index < 0) index = Array.FindIndex(sizes,s => s.x == Screen.width && s.y == Screen.height);
            if (index < 0) index = sizes.Length-1;
            bool full = PlayerPrefs.GetInt(Full,Screen.fullScreen?1:0) == 1;
            Stepper(pl ? "Rozdzielczość" : "Resolution", () => SizeName(sizes[index]),
                delta => index = (index+delta+sizes.Length)%sizes.Length);
            Stepper(pl ? "Ekran" : "Display", () => full ? (pl ? "Pełny ekran" : "Fullscreen") :
                (pl ? "Okno" : "Windowed"), _ => full = !full);
            Row(pl ? "Zastosuj ustawienia ekranu" : "Apply display settings",
                Application.isEditor ? (pl ? "Zmiana rozmiaru okna działa w wersji PC." : "Window resizing applies in the desktop build.") : "",
                () =>
                {
                    if (!Application.isEditor) SetDisplay(sizes[index],full);
                    PlayerPrefs.SetString(ScreenSize,SizeName(sizes[index]));
                    PlayerPrefs.SetInt(Full,full?1:0);
                    PlayerPrefs.Save();
                });
        }

        void Volume(string title, string channel)
        {
            int value = Mathf.RoundToInt(ExpeditionAudio.Read(channel)*100);
            Stepper(title, () => value+"%", delta =>
            {
                value = Mathf.Clamp(value+delta*5,0,100);
                ExpeditionAudio.Set(channel,value/100f);
            });
        }

        void Stepper(string title, Func<string> value, Action<int> adjust)
        {
            var row = Box(content,title,Panel);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 50;
            var caption = Label(row,title,19,TextAnchor.MiddleLeft);
            Stretch(caption.rectTransform);
            caption.rectTransform.offsetMin = new Vector2(12,0);
            caption.rectTransform.offsetMax = new Vector2(-254,0);
            var current = Label(row,value(),18,TextAnchor.MiddleCenter);
            current.color = Teal;
            Place(current.rectTransform,1,.5f,-127,0,144,46);
            void Change(int delta)
            {
                adjust(delta);
                current.text = value();
                PlayerPrefs.Save();
            }
            Place(Button(row,"-",()=>Change(-1)),1,.5f,-224,0,46,44);
            Place(Button(row,"+",()=>Change(1)),1,.5f,-30,0,46,44);
        }
    }

    public static class ExpeditionAudio
    {
        const string Prefix = "Evolvir.Audio.";
        public static float Master => Read("Master");
        public static float Music => Read("Music");
        public static float Effects => Read("Effects");
        public static event Action VolumesChanged;
        internal static float Read(string channel) => Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+channel,1));
        internal static void Set(string channel, float volume)
        {
            PlayerPrefs.SetFloat(Prefix+channel,Mathf.Clamp01(volume));
            AudioListener.volume = Master;
            VolumesChanged?.Invoke();
        }
    }
}
