using UnityEditor;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Deneme kolaylığı (yalnızca editör; sahneyi, ayarları ve yapılan oyunu değiştirmez): işaretliyken Play'e
    /// basınca Yengeç Koyu'na kadar her şey alınmış olarak başlanır ve balıkçı koya konur.
    /// </summary>
    [InitializeOnLoad]
    internal static class TideboundTestStart
    {
        private const string Key = "Tidebound.TestStart.CrabCove";
        private const string StartMenu = "Tidebound/Test - Yengeç Koyu'ndan Başla";
        private const string GoldMenu = "Tidebound/Test - 1000 Altın Ekle (Play'de)";
        private const int StartingGold = 350;

        private static readonly Vector3 CoveSpot = new Vector3(-18.4f, 0.62f, 3.4f);

        private static bool skipped;
        private static double muteUntil;

        static TideboundTestStart() => EditorApplication.playModeStateChanged += OnPlayMode;

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(Key, false);
            set => EditorPrefs.SetBool(Key, value);
        }

        [MenuItem(StartMenu, priority = 40)]
        private static void Toggle() => Enabled = !Enabled;

        [MenuItem(StartMenu, true)]
        private static bool ShowToggle()
        {
            Menu.SetChecked(StartMenu, Enabled);
            return !EditorApplication.isPlaying;
        }

        [MenuItem(GoldMenu, priority = 41)]
        private static void AddGold()
        {
            var harbor = Object.FindFirstObjectByType<Harbor>();
            if (harbor != null) harbor.AddBonus(1000);
        }

        [MenuItem(GoldMenu, true)]
        private static bool CanAddGold() => EditorApplication.isPlaying;

        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && Enabled)
            {
                skipped = false;
                EditorApplication.update += Step;
            }
            else if (change == PlayModeStateChange.ExitingPlayMode) Finish();
        }

        private static void Step()
        {
            // Bütün nesnelerin Start'ı çalışmış olsun.
            if (!EditorApplication.isPlaying || Time.frameCount < 3) return;

            var harbor = Object.FindFirstObjectByType<Harbor>();
            var progression = Object.FindFirstObjectByType<HarborProgression>();
            var player = Object.FindFirstObjectByType<HarborPlayer>();
            var area = Object.FindFirstObjectByType<WalkArea>();
            if (harbor == null || progression == null || player == null || area == null)
            {
                Finish();
                return;
            }

            if (!skipped)
            {
                skipped = true;
                // On beş satın alma sesi aynı anda çalmasın.
                AudioListener.volume = 0f;
                muteUntil = EditorApplication.timeSinceStartup + 1.5;
                harbor.TestSkipTo(UpgradeId.CrabCove);
                harbor.AddBonus(StartingGold);
                progression.TestSkipHorizon();
                Debug.Log("Tidebound: deneme başlangıcı açık, Yengeç Koyu'ndan başlanıyor (Tidebound menüsünden kapatılır).");
            }

            if (EditorApplication.timeSinceStartup < muteUntil) return;
            AudioListener.volume = 1f;

            // Balıkçı ancak koy döşenince oraya konabilir.
            if (!area.CrabOpen) return;
            player.transform.position = CoveSpot;
            var view = Object.FindFirstObjectByType<HarborCamera>();
            if (view != null) view.Snap();
            Finish();
        }

        private static void Finish()
        {
            EditorApplication.update -= Step;
            AudioListener.volume = 1f;
        }
    }
}
