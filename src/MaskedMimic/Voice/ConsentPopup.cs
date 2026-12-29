using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MaskedMimic.Voice
{
    // Zeigt einmal pro Profil eine Warnung zur Stimmaufnahme (Lethal-Company-Look) und speichert die Entscheidung.
    internal class ConsentPopup : MonoBehaviour
    {
        private GameObject root;
        private float readySince = -1f;

        private void Update()
        {
            if (Plugin.RecordMyVoice.Value != "Ask")
            {
                if (root != null) Close();
                return;
            }

            var local = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.localPlayerController : null;
            var hud = HUDManager.Instance;
            bool ready = local != null && !local.isPlayerDead && StartOfRound.Instance != null && hud != null
                         && hud.controlTipLines != null && hud.controlTipLines.Length > 0 && hud.controlTipLines[0] != null;
            if (!ready)
            {
                readySince = -1f;
                return;
            }

            if (readySince < 0f) readySince = Time.time;

            if (root == null)
            {
                if (Time.time - readySince > 6f) Build(hud.controlTipLines[0].font);
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.jKey.wasPressedThisFrame || keyboard.yKey.wasPressedThisFrame)
                Decide("Yes");
            else if (keyboard.nKey.wasPressedThisFrame)
                Decide("No");
        }

        private void Decide(string value)
        {
            Plugin.RecordMyVoice.Value = value;
            Plugin.RecordMyVoice.ConfigFile.Save();
            Close();
            bool german = Plugin.VoiceLanguage.Value == "de";
            string message = value == "Yes"
                ? (german ? "Stimmaufnahme erlaubt." : "Voice recording allowed.")
                : (german ? "Keine Aufnahme deiner Stimme." : "Your voice will not be recorded.");
            HUDManager.Instance?.DisplayTip("MaskedMimic", message);
        }

        private void Close()
        {
            if (root != null) Destroy(root);
            root = null;
        }

        private void Build(TMP_FontAsset font)
        {
            bool german = Plugin.VoiceLanguage.Value == "de";
            string title = german ? "MASKEDMIMIC - STIMMAUFNAHME" : "MASKEDMIMIC - VOICE RECORDING";
            string body = german
                ? "Diese Mod kann kurze Ausschnitte deiner Stimme aufnehmen, damit Mimics spaeter wie du klingen.\n\n" +
                  "- Die Clips werden lokal auf dem Rechner des Hosts gespeichert und verarbeitet.\n" +
                  "- Sie gehen ueber die Spielverbindung (ggf. uebers Internet) nur an den Host, nichts an Dritte.\n" +
                  "- Aufgenommen wird nur, was du ohnehin im Voice-Chat sagst.\n" +
                  "- Du kannst das jederzeit in der Config aendern (Voice > RecordMyVoice)."
                : "This mod can record short clips of your voice so mimics can sound like you later.\n\n" +
                  "- Clips are stored and processed locally on the host's computer.\n" +
                  "- They travel over the game connection (possibly the internet) to the host only, never to third parties.\n" +
                  "- Only what you already say in voice chat is recorded.\n" +
                  "- You can change this anytime in the config (Voice > RecordMyVoice).";
            string footer = german ? "[J] Einverstanden          [N] Keine Aufnahme" : "[Y] I agree          [N] Do not record";

            root = new GameObject("MaskedMimicConsent");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var orange = new Color(1f, 0.5f, 0f, 1f);
            var border = NewImage(root.transform, "Border", orange, new Vector2(960f, 480f));
            var panel = NewImage(border.transform, "Panel", new Color(0.04f, 0.04f, 0.04f, 0.97f), new Vector2(940f, 460f));

            NewText(panel.transform, font, title, 34, orange, new Vector2(0f, 190f), new Vector2(880f, 60f), TextAlignmentOptions.Left);
            NewText(panel.transform, font, body, 26, new Color(0.88f, 0.88f, 0.88f, 1f), new Vector2(0f, 20f), new Vector2(880f, 280f), TextAlignmentOptions.TopLeft);
            NewText(panel.transform, font, footer, 30, orange, new Vector2(0f, -190f), new Vector2(880f, 60f), TextAlignmentOptions.Center);
        }

        private static GameObject NewImage(Transform parent, string name, Color color, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static void NewText(Transform parent, TMP_FontAsset font, string text, float size, Color color,
            Vector2 position, Vector2 area, TextAlignmentOptions alignment)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = area;
            rect.anchoredPosition = position;

            var label = go.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.enableWordWrapping = true;
            label.raycastTarget = false;
        }
    }
}