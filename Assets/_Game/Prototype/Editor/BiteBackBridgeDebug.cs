using UnityEditor;
using UnityEngine;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackBridgeDebug
    {
        const string MenuPath = "Bite Back/Diagnostics/Locate Nearest Bridge";

        [MenuItem(MenuPath, false, 30)]
        public static void Locate()
        {
            if (!CanLocate()) return;
            var root = GameObject.Find("Generated City");
            var world = root == null ? null : root.GetComponent<BiteBackWorld>();
            if (world == null || world.Grid == null)
            {
                Debug.LogWarning("Bite Back: uruchom Play Mode i rozpocznij rundę, aby znaleźć most w wygenerowanej mapie.");
                return;
            }
            var center = world.Grid.CenterChunk;
            var reference = new Vector3(center.X * BiteBackCityLayout.ChunkSize + CityCanal.Middle, 0,
                center.Z * BiteBackCityLayout.ChunkSize + CityCanal.Middle);
            var player = GameObject.Find("Player");
            if (player != null) reference = player.transform.position;
            CityChunk nearest = null;
            float best = float.MaxValue;
            Vector3 position = Vector3.zero;
            foreach (var chunk in world.Grid.Chunks)
            {
                if (chunk.Canal == null) continue;
                var deck = chunk.Canal.Deck;
                var candidate = new Vector3(deck.X, 0, deck.Z);
                float distance = (candidate - reference).sqrMagnitude;
                if (distance >= best) continue;
                nearest = chunk; position = candidate; best = distance;
            }
            if (nearest == null)
            {
                var config = Resources.Load<BiteBackBridgeSettings>("BiteBackBridgeSettings");
                Debug.LogWarning(config != null && !config.enabledInGame
                    ? "Bite Back: mosty są wyłączone. Zatrzymaj Play Mode, otwórz Bite Back > Settings > Bridges, włącz Enabled In Game i rozpocznij nową rundę."
                    : "Bite Back: w obecnie załadowanych dzielnicach nie ma kanału. Położenie kanałów zależy od ziarna mapy; poszukaj dalej i sprawdź ponownie.");
                return;
            }
            if (!world.ReadyAt(position))
            {
                Debug.LogWarning("Bite Back: dzielnica z mostem jeszcze się ładuje. Wywołaj Locate Nearest Bridge ponownie za chwilę.");
                return;
            }
            var scene = EditorWindow.GetWindow<SceneView>();
            scene.Frame(new Bounds(position, new Vector3(30, 12, 30)), false);
            scene.Focus();
            Debug.Log("Bite Back: most w dzielnicy " + nearest.Key + ", X=" + position.x.ToString("0.0") +
                ", Z=" + position.z.ToString("0.0") + ", liczba wraków: " + nearest.Vehicles.Count +
                ". Widok Scene został ustawiony na most; gracz pozostaje na swoim miejscu.", world);
        }

        [MenuItem(MenuPath, true)]
        public static bool CanLocate() { return EditorApplication.isPlaying && !BuildPipeline.isBuildingPlayer; }
    }
}
